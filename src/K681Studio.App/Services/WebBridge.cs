using System.Diagnostics;
using System.Text.Json;
using K681Studio.Core.Device;
using Microsoft.UI.Dispatching;
using Microsoft.Web.WebView2.Core;
using Windows.Foundation;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace K681Studio.App.Services;

/// <summary>
/// JSON-RPC style bridge between the WebView2 UI and the existing C# services.
/// All device access still goes through DeviceService / ProfileService / KnobRouter
/// so the safety behavior is unchanged.
/// </summary>
public sealed class WebBridge
{
    public static WebBridge Current { get; } = new();

    public event Action<string?>? OpenMainRequested;
    public event Action? ExitRequested;
    public event Action<double>? FlyoutHeightChanged;
    public event Action? StateChanged;

    private readonly DeviceService _device = DeviceService.Current;
    private readonly ProfileService _profiles = ProfileService.Current;
    private readonly AppSettings _settings = AppSettings.Load();
    private readonly MusicService _music;
    private readonly Dictionary<string, CoreWebView2> _views = new();
    private readonly Dictionary<string, TypedEventHandler<CoreWebView2, CoreWebView2WebMessageReceivedEventArgs>> _messageHandlers = new();
    private DispatcherQueue? _dispatcher;
    private int _stateQueued;
    private bool _booting = true;
    private bool _musicStarted;
    private bool _musicWasCustom;
    private int _musicPrevEffect;
    private int _musicPrevBrightness;
    private volatile bool _musicVisible;
    private string _activePage = "Dashboard";
    private bool _mainReady;
    private string? _pendingNavigate;

    public string? InitialPage { get; set; }

    private WebBridge()
    {
        _music = new MusicService(_device.Profile, _device);
        _music.FrameReady += OnMusicFrame;
        _device.Changed += (_, _) => BroadcastState();
        _profiles.Changed += (_, _) => BroadcastState();
        KnobRouter.Current.MediaModeChanged += _ => BroadcastState();
    }

    public bool IsBooting => _booting;
    public string ActivePage => _activePage;

    public void SetBooting(bool value)
    {
        _booting = value;
        BroadcastState();
    }

    public async Task AttachMainAsync(Microsoft.UI.Xaml.Controls.WebView2 webView, string viewId, string page = "index.html")
    {
        if (_dispatcher is null)
            _dispatcher = DispatcherQueue.GetForCurrentThread();
        await webView.EnsureCoreWebView2Async();
        var core = webView.CoreWebView2;
        core.Settings.AreDefaultContextMenusEnabled = false;
        core.Settings.IsStatusBarEnabled = false;
        core.Settings.IsZoomControlEnabled = false;
        core.Settings.AreBrowserAcceleratorKeysEnabled = false;
        core.Settings.IsSwipeNavigationEnabled = false;
        core.SetVirtualHostNameToFolderMapping(
            "k681.local",
            Path.Combine(AppContext.BaseDirectory, "web"),
            CoreWebView2HostResourceAccessKind.Allow);
        bool isMain = string.Equals(viewId, "main", StringComparison.Ordinal);
        core.NavigationCompleted += (_, _) =>
        {
            if (isMain)
            {
                _mainReady = true;
                if (_pendingNavigate is not null)
                {
                    var pending = _pendingNavigate;
                    _pendingNavigate = null;
                    SendNavigate(pending);
                }
            }
            BroadcastState();
        };
        Attach(viewId, core);
        core.Navigate($"https://k681.local/{page}");
    }

    public async Task AttachFlyoutAsync(Microsoft.UI.Xaml.Controls.WebView2 webView, string viewId)
    {
        if (_dispatcher is null)
            _dispatcher = DispatcherQueue.GetForCurrentThread();
        await webView.EnsureCoreWebView2Async();
        var core = webView.CoreWebView2;
        core.Settings.AreDefaultContextMenusEnabled = false;
        core.Settings.IsStatusBarEnabled = false;
        core.Settings.IsZoomControlEnabled = false;
        core.Settings.AreBrowserAcceleratorKeysEnabled = false;
        core.Settings.IsSwipeNavigationEnabled = false;
        core.SetVirtualHostNameToFolderMapping(
            "k681.local",
            Path.Combine(AppContext.BaseDirectory, "web"),
            CoreWebView2HostResourceAccessKind.Allow);
        core.NavigationCompleted += (_, _) => BroadcastState();
        Attach(viewId, core);
        core.Navigate("https://k681.local/flyout.html");
    }

    private void Attach(string viewId, CoreWebView2 core)
    {
        if (_views.TryGetValue(viewId, out var old) && !ReferenceEquals(old, core))
        {
            if (_messageHandlers.TryGetValue(viewId, out var oldHandler))
            {
                try { old.WebMessageReceived -= oldHandler; } catch { }
            }
        }
        _views[viewId] = core;
        TypedEventHandler<CoreWebView2, CoreWebView2WebMessageReceivedEventArgs> handler = (sender, e) =>
        {
            string json;
            try { json = e.WebMessageAsJson; } catch { return; }
            var ignored = HandleMessageAsync(core, viewId, json);
        };
        _messageHandlers[viewId] = handler;
        core.WebMessageReceived += handler;
    }

    public void PostNavigate(string page)
    {
        if (!_mainReady)
        {
            _pendingNavigate = page;
            return;
        }
        SendNavigate(page);
    }

    private void SendNavigate(string page)
    {
        PostToView("main", new { type = "event", @event = "navigate", data = new { page } });
    }

    public void BroadcastState()
    {
        if (Interlocked.Exchange(ref _stateQueued, 1) == 1)
            return;

        void Send()
        {
            Interlocked.Exchange(ref _stateQueued, 0);
            var json = JsonSerializer.Serialize(new
            {
                type = "event",
                @event = "state",
                data = BuildSnapshot(),
            });
            StateChanged?.Invoke();
            foreach (var core in _views.Values.ToArray())
                PostTo(core, json);
        }

        if (_dispatcher is null || _dispatcher.HasThreadAccess)
            Send();
        else
            _dispatcher.TryEnqueue(Send);
    }

    private void PostToView(string viewId, object payload)
    {
        if (!_views.TryGetValue(viewId, out var core)) return;
        PostTo(core, JsonSerializer.Serialize(payload));
    }

    private void PostToAll(object payload)
    {
        var json = JsonSerializer.Serialize(payload);
        foreach (var core in _views.Values.ToArray())
            PostTo(core, json);
    }

    private void PostTo(CoreWebView2 core, string json)
    {
        void Send()
        {
            try { core.PostWebMessageAsJson(json); } catch { }
        }
        if (_dispatcher is null || _dispatcher.HasThreadAccess)
            Send();
        else
            _dispatcher.TryEnqueue(Send);
    }

    private async Task HandleMessageAsync(CoreWebView2 sender, string viewId, string json)
    {
        long id = 0;
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (!root.TryGetProperty("method", out var methodEl)) return;
            string method = methodEl.GetString() ?? "";
            if (root.TryGetProperty("id", out var idEl) && idEl.TryGetInt64(out var parsedId))
                id = parsedId;
            var args = root.TryGetProperty("args", out var argsEl) ? argsEl : default;
            object? result = await DispatchAsync(viewId, method, args);
            Respond(sender, id, true, result, null);
        }
        catch (Exception ex)
        {
            Respond(sender, id, false, null, ex.Message);
        }
    }

    private void Respond(CoreWebView2 sender, long id, bool ok, object? data, string? error)
    {
        var json = JsonSerializer.Serialize(new
        {
            type = "result",
            id,
            ok,
            data = ok ? data : null,
            error,
        });
        PostTo(sender, json);
    }

    private async Task<object?> DispatchAsync(string viewId, string method, JsonElement args)
    {
        switch (method)
        {
            case "app.getState":
                return BuildSnapshot();
            case "app.setBooting":
                SetBooting(Bool(args, "value", false));
                return null;
            case "app.refresh":
                await _device.RefreshAsync(
                    loadRgb: Bool(args, "loadRgb"),
                    loadMatrix: Bool(args, "loadMatrix"),
                    fast: Bool(args, "fast"),
                    force: Bool(args, "force"));
                return null;
            case "app.reconnect":
                if (!await _device.TryConnectAsync())
                    _device.EnterFallback();
                BroadcastState();
                return new { connected = _device.IsConnected };
            case "app.backup":
                return new { path = await _device.BackupAsync(Bool(args, "includeMacros")) };
            case "app.openBackupFolder":
                Directory.CreateDirectory(BackupStore.Root);
                Process.Start(new ProcessStartInfo { FileName = BackupStore.Root, UseShellExecute = true });
                return null;
            case "app.openMain":
                OpenMainRequested?.Invoke(Str(args, "page"));
                return null;
            case "app.exit":
                ExitRequested?.Invoke();
                return null;
            case "app.setLanguage":
                return SetLanguage(Str(args, "language"));
            case "app.setTheme":
                return SetTheme(Str(args, "theme"));
            case "app.setPage":
                await SetPageAsync(Str(args, "page") ?? "Dashboard");
                return null;
            case "app.openLogs":
            case "app.openDataFolder":
                OpenDataFolder();
                return null;
            case "flyout.resize":
                FlyoutHeightChanged?.Invoke(Math.Clamp(Dbl(args, "height", 360), 180, 640));
                return null;

            case "device.setEffect":
                await _device.SetEffectAsync(Int(args, "ui"));
                return null;
            case "device.setBrightness":
                await _device.SetBrightnessAsync(Int(args, "value"));
                return null;
            case "device.setSpeed":
                await _device.SetSpeedAsync(Int(args, "value"));
                return null;
            case "device.setColor":
                await _device.SetColorAsync(Int(args, "index"));
                return null;
            case "device.setSleep":
                await _device.SetSleepAsync(Int(args, "index"));
                return null;
            case "device.setBrightnessFast":
                await _device.SetBrightnessFastAsync(Int(args, "value"));
                return null;
            case "device.setEffectFast":
                await _device.SetEffectFastAsync(Int(args, "ui"));
                return null;

            case "perkey.write":
                await WritePerKeyAsync(args);
                return null;

            case "keymap.catalog":
                return BuildKeymapCatalog();
            case "keymap.load":
                return await LoadKeymapAsync(Int(args, "layer"));
            case "keymap.assign":
                return await AssignKeyAsync(args);

            case "macros.load":
                return await LoadMacrosAsync();
            case "macros.save":
                await SaveMacrosAsync(args);
                return null;

            case "profiles.create":
                return await CreateProfileAsync(Str(args, "name") ?? "New profile");
            case "profiles.apply":
                return await ApplyProfileAsync(Str(args, "id"));
            case "profiles.rename":
                RenameProfile(Str(args, "id"), Str(args, "name"));
                return null;
            case "profiles.delete":
                DeleteProfile(Str(args, "id"));
                return null;
            case "profiles.refresh":
                _profiles.Load();
                return null;
            case "profiles.export":
                return await ExportProfileAsync(Str(args, "id"));
            case "profiles.import":
                return await ImportProfileAsync();
            case "profiles.backup":
                return new { path = await _device.BackupAsync(includeMacros: true) };

            case "settings.update":
                UpdateSettings(args);
                return null;

            case "knob.setMediaMode":
                KnobRouter.Current.SetMediaMode(Bool(args, "enabled"));
                return null;
            case "knob.restart":
                return new { ok = KnobRouter.Current.RestartHook() };

            case "music.start":
                await StartMusicAsync();
                return null;
            case "music.stop":
                await StopMusicAsync(Bool(args, "restore", true));
                return null;
            case "music.update":
                UpdateMusic(args);
                return null;

            default:
                throw new InvalidOperationException($"Unknown method '{method}'.");
        }
    }

    // ------------------------------------------------------------------
    // Settings / app

    private object? SetLanguage(string? language)
    {
        if (language is not ("en" or "ar")) throw new InvalidOperationException("Unsupported language.");
        _settings.Language = language;
        _settings.Save();
        Loc.Language = language;
        App.MainWindow?.ApplyHostAppearance();
        BroadcastState();
        return null;
    }

    private object? SetTheme(string? theme)
    {
        if (theme is not ("Default" or "Dark" or "Light")) throw new InvalidOperationException("Unsupported theme.");
        _settings.Theme = theme;
        _settings.Save();
        App.MainWindow?.ApplyHostAppearance();
        BroadcastState();
        return null;
    }

    private async Task SetPageAsync(string page)
    {
        bool leavingMusic = _activePage == "Music" && page != "Music";
        _activePage = page;
        _musicVisible = page == "Music";
        _settings.LastPage = page == "Home" ? "Dashboard" : page;
        _settings.Save();
        if (leavingMusic && _music.IsRunning)
            await StopMusicAsync(restore: true);
    }

    private static void OpenDataFolder()
    {
        try
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "K681Studio");
            Directory.CreateDirectory(dir);
            Process.Start(new ProcessStartInfo { FileName = dir, UseShellExecute = true });
        }
        catch { }
    }

    private void UpdateSettings(JsonElement args)
    {
        if (args.ValueKind != JsonValueKind.Object ||
            !args.TryGetProperty("patch", out var patch) ||
            patch.ValueKind != JsonValueKind.Object)
            return;

        if (patch.TryGetProperty("language", out var v) && v.ValueKind == JsonValueKind.String)
        {
            var lang = v.GetString();
            if (lang is "en" or "ar")
            {
                _settings.Language = lang;
                Loc.Language = lang;
            }
        }
        if (patch.TryGetProperty("theme", out v) && v.ValueKind == JsonValueKind.String)
        {
            var theme = v.GetString();
            if (theme is "Default" or "Dark" or "Light")
                _settings.Theme = theme;
        }
        if (patch.TryGetProperty("startMinimized", out v) && v.ValueKind is JsonValueKind.True or JsonValueKind.False)
            _settings.StartMinimized = v.GetBoolean();
        if (patch.TryGetProperty("closeToTray", out v) && v.ValueKind is JsonValueKind.True or JsonValueKind.False)
            _settings.CloseToTray = v.GetBoolean();
        if (patch.TryGetProperty("autoConnect", out v) && v.ValueKind is JsonValueKind.True or JsonValueKind.False)
            _settings.AutoConnect = v.GetBoolean();
        if (patch.TryGetProperty("startup", out v) && v.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            _settings.StartWithWindows = v.GetBoolean();
            StartupService.SetEnabled(_settings.StartWithWindows);
        }
        if (patch.TryGetProperty("knobDoublePress", out v) && v.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            _settings.KnobDoublePress = v.GetBoolean();
            KnobRouter.Current.SinglePressMutes = _settings.KnobSinglePressMutes;
            if (_settings.KnobDoublePress)
                KnobRouter.Current.Start();
            else
                KnobRouter.Current.Stop();
        }
        if (patch.TryGetProperty("knobSinglePressMutes", out v) && v.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            _settings.KnobSinglePressMutes = v.GetBoolean();
            KnobRouter.Current.SinglePressMutes = _settings.KnobSinglePressMutes;
        }
        if (patch.TryGetProperty("knobMediaAutoExit", out v) && v.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            _settings.KnobMediaAutoExit = v.GetBoolean();
            KnobRouter.Current.AutoExitEnabled = _settings.KnobMediaAutoExit;
            KnobRouter.Current.RefreshModeTimeout();
        }
        if (patch.TryGetProperty("knobMediaTimeoutSeconds", out v) && v.ValueKind == JsonValueKind.Number)
        {
            _settings.KnobMediaTimeoutSeconds = Math.Clamp(v.GetInt32(), 5, 3600);
            KnobRouter.Current.ModeTimeoutSeconds = _settings.KnobMediaTimeoutSeconds;
            KnobRouter.Current.RefreshModeTimeout();
        }
        if (patch.TryGetProperty("knobDoublePressWindowMs", out v) && v.ValueKind == JsonValueKind.Number)
        {
            _settings.KnobDoublePressWindowMs = Math.Clamp(v.GetInt32(), 150, 600);
            KnobRouter.Current.DoublePressWindowMs = _settings.KnobDoublePressWindowMs;
        }

        _settings.Save();
        App.MainWindow?.ApplyHostAppearance();
        BroadcastState();
    }

    // ------------------------------------------------------------------
    // Per-key / keymap / macros

    private async Task WritePerKeyAsync(JsonElement args)
    {
        if (!args.TryGetProperty("colors", out var arr) || arr.ValueKind != JsonValueKind.Array)
            throw new InvalidOperationException("Missing color array.");
        var colors = new RgbColor[arr.GetArrayLength()];
        int i = 0;
        foreach (var item in arr.EnumerateArray())
        {
            var r = (byte)Math.Clamp(item[0].GetInt32(), 0, 255);
            var g = (byte)Math.Clamp(item[1].GetInt32(), 0, 255);
            var b = (byte)Math.Clamp(item[2].GetInt32(), 0, 255);
            colors[i++] = new RgbColor(r, g, b);
        }
        await _device.WriteRgbAsync(colors);
    }

    private object BuildKeymapCatalog()
    {
        var commands = new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 11, 12, 13 };
        var builtins = new (int Code, string Label)[]
        {
            (0x01, "Lock Win"), (0x08, "2.4G Channel"), (0x0A, "Game Mode"),
            (0x0C, "Show Battery"), (0x18, "Windows Mode"), (0x19, "Android Mode"),
            (0x1A, "macOS Mode"), (0x1B, "Linux Mode"), (0x1D, "Knob / Mode Key"),
        };
        return new
        {
            categories = new object[]
            {
                new
                {
                    kind = "key",
                    options = HidTables.KeyboardUsages
                        .Select(u => new { label = HidTables.KeyName(u), value = u }).ToArray(),
                },
                new
                {
                    kind = "media",
                    options = HidTables.ConsumerUsages
                        .Select(u => new { label = HidTables.ConsumerName(u), value = u }).ToArray(),
                },
                new
                {
                    kind = "command",
                    options = commands
                        .Select(c => new { label = HidTables.CommandName(c), value = c }).ToArray(),
                },
                new
                {
                    kind = "builtin",
                    options = builtins.Select(x => new { label = x.Label, value = x.Code }).ToArray(),
                },
                new
                {
                    kind = "mouse",
                    options = new[]
                    {
                        new { label = "Left", value = 1 },
                        new { label = "Right", value = 2 },
                        new { label = "Middle", value = 4 },
                    },
                },
                new
                {
                    kind = "macro",
                    options = Enumerable.Range(1, 34)
                        .Select(i => new { label = $"Macro {i}", value = i }).ToArray(),
                },
                new
                {
                    kind = "empty",
                    options = new[] { new { label = "Empty", value = 0 } },
                },
            },
        };
    }

    private async Task<object> LoadKeymapAsync(int layer)
    {
        layer = Math.Clamp(layer, 0, 3);
        bool demo = _device.IsDemo;
        string link = _device.Device?.Link.Kind ?? _device.State.LinkKind;
        bool wired = link == "wired";
        bool wireless = link == "wireless";
        bool canAssign = demo || wired;
        string? reason = null;

        if (!demo && !wired && !wireless)
            reason = "bluetooth-unsupported";
        else if (!demo && layer > 0 && !wired)
            reason = "layer-usb-only";

        if (reason is not null)
        {
            return new
            {
                layer,
                available = false,
                canAssign = false,
                reason,
                labels = new Dictionary<int, string>(),
                bindings = new Dictionary<int, string>(),
            };
        }

        byte[] matrix;
        try
        {
            matrix = await _device.ReadMatrixAsync(layer);
        }
        catch (Exception ex)
        {
            return new
            {
                layer,
                available = false,
                canAssign = false,
                reason = "read-failed:" + ex.Message,
                labels = new Dictionary<int, string>(),
                bindings = new Dictionary<int, string>(),
            };
        }

        var labels = new Dictionary<int, string>();
        var bindings = new Dictionary<int, string>();
        foreach (var key in _device.Profile.VisibleKeys)
        {
            int off = key.Index * 4;
            if (off + 4 > matrix.Length) continue;
            var binding = KeyBinding.Decode(matrix.AsSpan(off, 4));
            bindings[key.Index] = binding.DisplayName;
            if (binding.Kind == BindingKind.Empty) continue;
            if (IsDefaultKeyBinding(key, binding)) continue;
            labels[key.Index] = binding.DisplayName;
        }

        return new { layer, available = true, canAssign, reason = (string?)null, labels, bindings };
    }

    private static bool IsDefaultKeyBinding(KeyDef key, KeyBinding binding)
    {
        if (binding.Kind is not (BindingKind.Key or BindingKind.Modifier or BindingKind.Fn))
            return false;
        if (binding.Kind == BindingKind.Key && key.Action.Length >= 2 &&
            binding.Usage == key.Action[1])
            return true;
        return string.Equals(NormalizeKeyLabel(binding.DisplayName), NormalizeKeyLabel(key.Label), StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizeKeyLabel(string value)
    {
        string s = value.Replace(" ", "").Replace("-", "").Replace("_", "").ToLowerInvariant();
        return s switch
        {
            "leftshift" or "lshift" or "shift" => "lshift",
            "rightshift" or "rshift" => "rshift",
            "leftctrl" or "lctrl" or "ctrl" => "lctrl",
            "rightctrl" or "rctrl" => "rctrl",
            "leftalt" or "lalt" or "alt" => "lalt",
            "rightalt" or "ralt" => "ralt",
            "leftwin" or "lwin" or "win" => "lwin",
            "rightwin" or "rwin" => "rwin",
            "pageup" or "pgup" => "pgup",
            "pagedown" or "pgdn" => "pgdn",
            "backspace" or "bksp" => "backspace",
            "capslock" or "caps" => "capslock",
            "delete" or "del" => "delete",
            "insert" or "ins" => "insert",
            "escape" or "esc" => "esc",
            _ => s,
        };
    }

    private async Task<object> AssignKeyAsync(JsonElement args)
    {
        int layer = Math.Clamp(Int(args, "layer"), 0, 3);
        int keyIndex = Int(args, "keyIndex");
        if (!args.TryGetProperty("action", out var action))
            throw new InvalidOperationException("Missing action.");
        string kind = Str(action, "kind") ?? "empty";
        int value = Int(action, "value");
        KeyBinding binding = kind switch
        {
            "key" => new KeyBinding(BindingKind.Key, Usage: value),
            "media" => new KeyBinding(BindingKind.Consumer, Usage: value),
            "command" => new KeyBinding(BindingKind.Command, Command: value),
            "builtin" => new KeyBinding(BindingKind.Builtin, Group: 7, Raw3: (byte)value),
            "mouse" => new KeyBinding(BindingKind.Mouse, MouseMask: value),
            "macro" => new KeyBinding(BindingKind.Macro, MacroSlot: value),
            _ => KeyBinding.Empty,
        };
        await _device.SetKeyAsync(layer, keyIndex, binding);
        return await LoadKeymapAsync(layer);
    }

    private async Task<object> LoadMacrosAsync()
    {
        bool demo = _device.IsDemo;
        bool wired = _device.Device?.Link.Kind == "wired";
        if (!demo && !wired)
        {
            return new
            {
                available = false,
                reason = "usb-required",
                macros = Array.Empty<object>(),
            };
        }
        var macros = await _device.ReadMacrosAsync();
        return new
        {
            available = true,
            reason = (string?)null,
            macros = macros.Select(m => new
            {
                name = m.Name,
                steps = m.Steps.Select(s => new
                {
                    kind = s.Kind,
                    delayMs = s.DelayMs,
                    press = s.Press,
                    usage = s.Usage,
                    keyName = s.KeyName,
                    kindName = s.KindName,
                }).ToArray(),
            }).ToArray(),
        };
    }

    private async Task SaveMacrosAsync(JsonElement args)
    {
        if (!args.TryGetProperty("macros", out var arr) || arr.ValueKind != JsonValueKind.Array)
            throw new InvalidOperationException("Missing macro list.");
        var macros = new List<MacroDefinition>();
        foreach (var item in arr.EnumerateArray())
        {
            var macro = new MacroDefinition
            {
                Name = Str(item, "name") ?? "Macro",
            };
            if (item.TryGetProperty("steps", out var steps) && steps.ValueKind == JsonValueKind.Array)
            {
                foreach (var s in steps.EnumerateArray())
                {
                    macro.Steps.Add(new MacroStep
                    {
                        Kind = Int(s, "kind"),
                        DelayMs = Math.Clamp(Int(s, "delayMs"), 0, 5000),
                        Press = Bool(s, "press", true),
                        Usage = Int(s, "usage"),
                    });
                }
            }
            macros.Add(macro);
        }
        await _device.SaveMacrosAsync(macros);
    }

    // ------------------------------------------------------------------
    // Profiles

    private async Task<object> CreateProfileAsync(string name)
    {
        var profile = await _profiles.CreateFromCurrentAsync(_device, name);
        return new { id = profile.Id, name = profile.Name };
    }

    private async Task<object> ApplyProfileAsync(string? id)
    {
        var profile = _profiles.Profiles.FirstOrDefault(p => p.Id == id)
            ?? throw new InvalidOperationException("Profile not found.");
        var result = await _profiles.ApplyAsync(profile, _device);
        return new { partial = result.Partial, message = result.Message };
    }

    private void RenameProfile(string? id, string? name)
    {
        var profile = _profiles.Profiles.FirstOrDefault(p => p.Id == id)
            ?? throw new InvalidOperationException("Profile not found.");
        if (string.IsNullOrWhiteSpace(name)) return;
        _profiles.Rename(profile, name.Trim());
    }

    private void DeleteProfile(string? id)
    {
        var profile = _profiles.Profiles.FirstOrDefault(p => p.Id == id)
            ?? throw new InvalidOperationException("Profile not found.");
        _profiles.Delete(profile);
    }

    private async Task<object> ExportProfileAsync(string? id)
    {
        var profile = _profiles.Profiles.FirstOrDefault(p => p.Id == id)
            ?? throw new InvalidOperationException("Profile not found.");
        var picker = new FileSavePicker
        {
            SuggestedFileName = profile.Name,
        };
        picker.FileTypeChoices.Add("K681 profile", new List<string> { ".json" });
        if (App.MainWindow is null) throw new InvalidOperationException("Main window unavailable.");
        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(App.MainWindow));
        var file = await picker.PickSaveFileAsync();
        if (file is null) return new { canceled = true, path = (string?)null };
        await _profiles.ExportAsync(profile, file.Path);
        return new { canceled = false, path = (string?)file.Path };
    }

    private async Task<object> ImportProfileAsync()
    {
        var picker = new FileOpenPicker();
        picker.FileTypeFilter.Add(".json");
        if (App.MainWindow is null) throw new InvalidOperationException("Main window unavailable.");
        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(App.MainWindow));
        var file = await picker.PickSingleFileAsync();
        if (file is null) return new { canceled = true, id = (string?)null, name = (string?)null };
        var profile = await _profiles.ImportAsync(file.Path);
        return new { canceled = false, id = (string?)profile.Id, name = (string?)profile.Name };
    }

    // ------------------------------------------------------------------
    // Music

    private async Task StartMusicAsync()
    {
        if (_device.Device?.Link.Kind != "wired" && !_device.IsDemo)
            throw new InvalidOperationException("Music-reactive lighting requires the USB cable.");
        var page = _device.Page;
        if (page is not null)
        {
            _musicWasCustom = page.CustomFlag;
            _musicPrevEffect = page.Effect;
            _musicPrevBrightness = page.CustomBrightness;
            await _device.ApplyPageAsync(p =>
            {
                p.SetCustomFlag(true);
                p.SetEffect(19);
            });
        }
        _music.Start();
        _musicStarted = true;
        BroadcastState();
    }

    private async Task StopMusicAsync(bool restore)
    {
        _music.Stop();
        if (!_musicStarted)
        {
            BroadcastState();
            return;
        }
        _musicStarted = false;
        if (restore && _device.Page is not null && _device.Device?.Link.Kind == "wired")
        {
            try
            {
                await _device.ApplyPageAsync(p =>
                {
                    p.SetCustomFlag(_musicWasCustom);
                    p.SetEffect(_musicPrevEffect);
                    p.SetCustomBrightness(_musicPrevBrightness);
                });
            }
            catch { }
        }
        BroadcastState();
    }

    private void UpdateMusic(JsonElement args)
    {
        if (args.ValueKind != JsonValueKind.Object) return;
        if (args.TryGetProperty("style", out var v) && v.ValueKind == JsonValueKind.Number)
            _music.Style = Math.Clamp(v.GetInt32(), 1, 10);
        if (args.TryGetProperty("gain", out v) && v.ValueKind == JsonValueKind.Number)
            _music.Gain = Math.Clamp(v.GetDouble(), 0, 2);
        if (args.TryGetProperty("smoothness", out v) && v.ValueKind == JsonValueKind.Number)
            _music.Smoothness = Math.Clamp(v.GetInt32(), 0, 4);
        if (args.TryGetProperty("baseHue", out v))
        {
            if (v.ValueKind == JsonValueKind.Number)
                _music.BaseHue = v.GetDouble();
            else if (v.ValueKind == JsonValueKind.Null)
                _music.BaseHue = double.NaN;
        }
    }

    private void OnMusicFrame(object? sender, RgbColor[] frame)
    {
        if (!_musicVisible) return;
        var colors = new int[frame.Length][];
        for (int i = 0; i < frame.Length; i++)
            colors[i] = new int[] { frame[i].R, frame[i].G, frame[i].B };
        var json = JsonSerializer.Serialize(new
        {
            type = "event",
            @event = "musicFrame",
            data = new { colors },
        });
        if (_dispatcher is null || _dispatcher.HasThreadAccess)
            PostToViewJson("main", json);
        else
            _dispatcher.TryEnqueue(() => PostToViewJson("main", json));
    }

    private void PostToViewJson(string viewId, string json)
    {
        if (_views.TryGetValue(viewId, out var core))
            PostTo(core, json);
    }

    // ------------------------------------------------------------------
    // Snapshot

    private object BuildSnapshot()
    {
        var state = _device.State;
        var p = _device.Profile;
        var page = _device.Page;
        bool demo = _device.IsDemo;
        string linkKind = demo ? "demo" : state.LinkKind;
        bool wired = linkKind == "wired";
        bool connected = _device.IsConnected;
        bool canWrite = demo || wired;
        bool pageLoaded = page is not null;
        bool hasDevice = _device.Device is not null;

        object? pageDto = null;
        if (page is not null)
        {
            bool custom = page.CustomFlag || page.Effect == 19;
            bool supported = custom || page.Effect == 0 || IsOemEffect(page.Effect);
            var (light, speed, color) = page.CurrentLighting();
            int ui = custom ? 19 : supported && page.Effect != 0 ? page.Effect : 20;
            int sleepIndex = Array.IndexOf(p.SleepHwValues, page.SleepHw);
            pageDto = new
            {
                effect = page.Effect,
                custom,
                effectUi = ui,
                effectName = custom
                    ? "Self-define"
                    : ui == 20
                        ? "Off"
                        : p.EffectByUi(page.Effect)?.Name.Replace('_', ' ') ?? $"Effect {page.Effect}",
                brightness = light,
                speed,
                color,
                customBrightness = page.CustomBrightness,
                sleepHw = page.SleepHw,
                sleepIndex = sleepIndex >= 0 ? sleepIndex : 0,
            };
        }

        int[][]? rgb = null;
        if (_device.Rgb is not null)
        {
            rgb = _device.Rgb.Select(c => new int[] { c.R, c.G, c.B }).ToArray();
        }

        return new
        {
            app = new
            {
                version = typeof(App).Assembly.GetName().Version?.ToString(3) ?? "1.5.0",
                booting = _booting,
                language = _settings.Language,
                theme = _settings.Theme,
                startupEnabled = StartupService.IsEnabled,
                startMinimized = _settings.StartMinimized,
                closeToTray = _settings.CloseToTray,
                autoConnect = _settings.AutoConnect,
                knobDoublePress = _settings.KnobDoublePress,
                knobSinglePressMutes = _settings.KnobSinglePressMutes,
                knobMediaAutoExit = _settings.KnobMediaAutoExit,
                knobMediaTimeoutSeconds = _settings.KnobMediaTimeoutSeconds,
                knobDoublePressWindowMs = _settings.KnobDoublePressWindowMs,
                backupRoot = BackupStore.Root,
                profileRoot = _profiles.Root,
                lastPage = _settings.LastPage,
                initialPage = InitialPage,
                activePage = _activePage,
            },
            profile = new
            {
                model = p.Model,
                displayName = p.DisplayName,
                layerCount = p.LayerCount,
                rgbSlots = p.RgbSlots,
                matrixSlots = p.MatrixSlots,
                layoutWidth = p.LayoutWidth,
                layoutHeight = p.LayoutHeight,
                sleep = p.SleepUiSeconds.Select((seconds, index) => new
                {
                    index,
                    seconds,
                    label = $"{seconds / 60.0:0.#} min",
                }).ToArray(),
                keys = p.VisibleKeys.OrderBy(k => k.Index).Select(k => new
                {
                    index = k.Index,
                    label = k.Label,
                    x = k.X,
                    y = k.Y,
                    w = k.W,
                    h = k.H,
                }).ToArray(),
                effects = p.Effects.Where(e => IsOemEffect(e.Ui)).OrderBy(e => e.Ui).Select(e => new
                {
                    ui = e.Ui,
                    name = e.Name.Replace('_', ' '),
                    hw = e.Hw,
                    custom = e.IsCustom,
                    off = e.IsOff,
                    accent = EffectAccent(e.Ui),
                }).ToArray(),
                colors = new[]
                {
                    new { index = 0, hex = "#FF3B30" },
                    new { index = 1, hex = "#34C759" },
                    new { index = 2, hex = "#0A84FF" },
                    new { index = 3, hex = "#FFD60A" },
                    new { index = 4, hex = "#FF2D92" },
                    new { index = 5, hex = "#32D5F5" },
                    new { index = 6, hex = "#F2F5FA" },
                    new { index = 7, hex = "#5B6472" },
                },
            },
            device = new
            {
                connected,
                isDemo = demo,
                isReading = _device.IsReading,
                linkKind,
                wired,
                wireless = linkKind == "wireless",
                bluetooth = linkKind == "bluetooth",
                hasDevice,
                idle = connected && !demo && linkKind == "bluetooth" && !hasDevice,
                identity = state.IdentityHex,
                powerSource = state.PowerSource,
                batteryPercent = state.BatteryPercent,
                batteryFlags = state.BatteryFlags,
                error = state.Error,
                supportsWrites = _device.SupportsWrites,
                canWrite,
                canWriteLighting = demo || (hasDevice && pageLoaded),
                pageLoaded,
                pageFresh = _device.PageIsFresh,
                page = pageDto,
                rgb,
            },
            profiles = _profiles.Profiles.Select(pr => new
            {
                id = pr.Id,
                name = pr.Name,
                active = pr.Id == _profiles.ActiveProfileId,
                createdAt = pr.CreatedAt,
                modifiedAt = pr.ModifiedAt,
                matricesCaptured = pr.MatricesCaptured,
                rgbCaptured = pr.RgbCaptured,
                macrosCaptured = pr.MacrosCaptured,
            }).ToArray(),
            activeProfileId = _profiles.ActiveProfileId,
            knob = new
            {
                running = KnobRouter.Current.IsRunning,
                mediaMode = KnobRouter.Current.IsMediaMode,
                autoExit = _settings.KnobMediaAutoExit,
                timeoutSeconds = _settings.KnobMediaTimeoutSeconds,
                doublePressWindowMs = _settings.KnobDoublePressWindowMs,
                singlePressMutes = _settings.KnobSinglePressMutes,
                doublePress = _settings.KnobDoublePress,
            },
            music = new
            {
                running = _music.IsRunning,
                style = _music.Style,
                gain = _music.Gain,
                smoothness = _music.Smoothness,
                baseHue = double.IsNaN(_music.BaseHue) ? (double?)null : _music.BaseHue,
                canRun = demo || wired,
            },
        };
    }

    /// <summary>
    /// Effects exposed by the original Redragon K681MG-RGB-PRO light-effect list.
    /// Rainbow_wheel (6), Retinue scanning (14) and Rotating storm (18) exist only
    /// in the shared KB.ini table and are not selectable in the OEM software; the
    /// firmware leaves the lighting off when those codes are written.
    /// </summary>
    private static bool IsOemEffect(int ui) => ui is
        1 or 2 or 3 or 4 or 5 or 7 or 8 or 9 or 10 or 11 or 12 or 13 or 15 or 16 or 17 or 19 or 20;

    private static string EffectAccent(int ui) => ui switch
    {
        1 => "#FF3B30",
        2 => "#FF9F0A",
        3 => "#5E5CE6",
        4 => "#30D158",
        5 => "#64D2FF",
        6 => "#BF5AF2",
        7 => "#FFD60A",
        8 => "#FFFFFF",
        9 => "#8E8E93",
        10 => "#30D158",
        11 => "#FF2D55",
        12 => "#FF9F0A",
        13 => "#64D2FF",
        14 => "#BF5AF2",
        15 => "#FFD60A",
        16 => "#5E5CE6",
        17 => "#FF375F",
        18 => "#FF9F0A",
        19 => "#F05252",
        _ => "#5B6472",
    };

    // ------------------------------------------------------------------
    // JSON helpers

    private static string? Str(JsonElement args, string name)
    {
        if (args.ValueKind != JsonValueKind.Object) return null;
        if (!args.TryGetProperty(name, out var v)) return null;
        return v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    }

    private static int Int(JsonElement args, string name, int fallback = 0)
    {
        if (args.ValueKind != JsonValueKind.Object) return fallback;
        if (!args.TryGetProperty(name, out var v)) return fallback;
        if (v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i)) return i;
        if (v.ValueKind == JsonValueKind.String && int.TryParse(v.GetString(), out i)) return i;
        return fallback;
    }

    private static double Dbl(JsonElement args, string name, double fallback = 0)
    {
        if (args.ValueKind != JsonValueKind.Object) return fallback;
        if (!args.TryGetProperty(name, out var v)) return fallback;
        if (v.ValueKind == JsonValueKind.Number && v.TryGetDouble(out var d)) return d;
        if (v.ValueKind == JsonValueKind.String && double.TryParse(v.GetString(), out d)) return d;
        return fallback;
    }

    private static bool Bool(JsonElement args, string name, bool fallback = false)
    {
        if (args.ValueKind != JsonValueKind.Object) return fallback;
        if (!args.TryGetProperty(name, out var v)) return fallback;
        if (v.ValueKind is JsonValueKind.True or JsonValueKind.False) return v.GetBoolean();
        return fallback;
    }

    public void Dispose()
    {
        try { _music.Stop(); } catch { }
        foreach (var pair in _views.ToArray())
        {
            if (_messageHandlers.TryGetValue(pair.Key, out var handler))
            {
                try { pair.Value.WebMessageReceived -= handler; } catch { }
            }
        }
        _views.Clear();
        _messageHandlers.Clear();
    }
}
