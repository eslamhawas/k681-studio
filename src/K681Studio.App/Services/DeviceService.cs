using System.ComponentModel;
using System.Runtime.CompilerServices;
using K681Studio.Core.Device;
using K681Studio.Core.Hid;
using Microsoft.UI.Dispatching;

namespace K681Studio.App.Services;

/// <summary>
/// UI-facing singleton that serializes all HID access and exposes a snapshot
/// state suitable for binding. Runs blocking HID work on the thread pool.
/// </summary>
public sealed class DeviceService : INotifyPropertyChanged
{
    public static DeviceService Current { get; } = new();

    public K681Profile Profile { get; } = K681Profile.Load();
    public K681Device? Device { get; private set; }
    public DeviceState State { get; private set; } = new();
    public ConfigPage? Page { get; private set; }
    public bool PageIsFresh { get; private set; }
    public RgbColor[]? Rgb { get; private set; }
    public Dictionary<int, byte[]> Matrices { get; } = new();
    public bool IsDemo { get; private set; }
    public bool IsReading { get; private set; }
    public bool IsConnected => State.Connected;
    public bool SupportsWrites => !IsDemo && Device?.Link.Kind == "wired";

    public event EventHandler? Changed;
    public event PropertyChangedEventHandler? PropertyChanged;

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly DispatcherQueue? _dispatcher = DispatcherQueue.GetForCurrentThread();
    private int _reconnecting;
    private long _lastReconnectAttempt;
    private bool _startupSyncPending;
    private bool _startupSyncAttempted;

    private DeviceService()
    {
        EnterDemo();
    }

    public async Task InitializeAsync(bool adoptKeyboardConfig = false)
    {
        _startupSyncPending = adoptKeyboardConfig;
        if (!await TryConnectAsync())
            EnterFallback();
        Notify();
    }

    /// <summary>Bluetooth idle when paired but asleep, otherwise demo mode.</summary>
    public void EnterFallback()
    {
        if (DeviceDiscovery.HasBluetoothHid())
            EnterBluetoothIdle();
        else
            EnterDemo();
    }

    /// <summary>
    /// Marks the cached page as possibly stale after the window loses focus
    /// or is hidden. The next write reads the keyboard first, so app actions
    /// cannot overwrite changes made with the keyboard's own shortcuts.
    /// </summary>
    public void MarkPageStale()
    {
        if (!IsDemo && Device is not null)
            PageIsFresh = false;
    }

    public async Task<bool> TryConnectAsync(bool onlyIfDisconnected = false)
    {
        await _gate.WaitAsync();
        try
        {
            if (onlyIfDisconnected && Device is not null && !IsDemo)
                return true;

            bool wasDemo = IsDemo;
            var device = await Task.Run(() => K681Device.Connect(Profile));
            if (device is null)
                return false;

            Device = device;
            IsDemo = false;
            State = device.State;
            if (wasDemo)
            {
                Page = null;
                PageIsFresh = false;
                Rgb = null;
                Matrices.Clear();
            }

            // Reuse the last successfully read page until a fresh read is
            // requested. Bluetooth config reads are fragile, so they only run
            // once at startup when no profile is active.
            if (Page is null)
            {
                Page = LoadCachedPage(device.Link.Kind);
                PageIsFresh = false;
            }

            if (device.Link.Kind == "bluetooth")
            {
                // Discovery already verified identity; don't block the
                // reconnect on link-state chatter.
                State.PowerSource = "bluetooth";
                State.BatteryPercent = -1;
                State.BatteryFlags = 0;
            }
            else
            {
                await Task.Run(() => device.RefreshBasic());
            }

            if (_startupSyncPending && !_startupSyncAttempted)
            {
                _startupSyncAttempted = true;
                IsReading = true;
                Notify();
                try
                {
                    await ReadPageLockedAsync(startup: true);
                }
                catch (Exception ex)
                {
                    // Keep the cached page, but mark it stale so the first
                    // write reads the keyboard before changing anything.
                    PageIsFresh = false;
                    System.Diagnostics.Debug.WriteLine($"Startup config sync failed: {ex.Message}");
                }
                finally
                {
                    IsReading = false;
                }
            }

            State.Error = "";
            Notify();
            return true;
        }
        catch (Exception ex)
        {
            State.Error = ex.Message;
            return false;
        }
        finally
        {
            _gate.Release();
        }
    }

    private static string PageCachePath(string kind) => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "K681Studio", $"page-{kind}.bin");

    private static ConfigPage? LoadCachedPage(string kind)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(kind) || kind == "demo") return null;
            var path = PageCachePath(kind);
            if (!File.Exists(path)) return null;
            var bytes = File.ReadAllBytes(path);
            return bytes.Length == ConfigPage.Length ? ConfigPage.From(bytes) : null;
        }
        catch { return null; }
    }

    private static void SaveCachedPage(string kind, ConfigPage page)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(kind) || kind == "demo") return;
            var path = PageCachePath(kind);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, page.Raw);
        }
        catch { }
    }

    /// <summary>
    /// Reads a fresh config page. The caller must hold <see cref="_gate"/>.
    /// Bluetooth gets one gentle read with the same retry policy as the
    /// explicit Refresh action; nothing here runs in the background.
    /// </summary>
    private async Task ReadPageLockedAsync(bool startup = false)
    {
        var device = Device ?? throw new InvalidOperationException("No device connected.");
        if (startup && device.Link.Kind == "bluetooth")
            await Task.Delay(350);

        Page = await Task.Run(() =>
            device.Link.Kind == "bluetooth" ? device.ReadPageFast() : device.ReadPage());
        PageIsFresh = true;
        SaveCachedPage(device.Link.Kind, Page);
    }

    /// <summary>
    /// Reconnects after the keyboard wakes. Demo mode is included so a
    /// keyboard that was asleep at launch connects on its first key press.
    /// Never reads the fragile BT config page automatically.
    /// </summary>
    public async Task TryReconnectIfIdleAsync()
    {
        if (Device is not null)
            return;
        if (!State.IsBluetooth && !IsDemo)
            return;
        if (Environment.TickCount64 - _lastReconnectAttempt < 3000)
            return;
        if (Interlocked.Exchange(ref _reconnecting, 1) == 1)
            return;
        _lastReconnectAttempt = Environment.TickCount64;
        try
        {
            await TryConnectAsync(onlyIfDisconnected: true);
        }
        finally
        {
            Interlocked.Exchange(ref _reconnecting, 0);
        }
    }

    public void EnterDemo()
    {
        Device = null;
        IsDemo = true;
        State = new DeviceState
        {
            Connected = false,
            LinkKind = "demo",
            BatteryPercent = 82,
            BatteryFlags = 0,
            PowerSource = "demo",
            IdentityHex = "DEMO",
        };
        Page = DemoData.CreatePage();
        PageIsFresh = true;
        Rgb = DemoData.CreateRgb();
        Matrices.Clear();
        for (int i = 0; i < 4; i++)
            Matrices[i] = DemoData.CreateMatrix(Profile, i);
        Notify();
    }

    /// <summary>The paired keyboard is present over BLE but its vendor channel is idle/asleep.</summary>
    public void EnterBluetoothIdle()
    {
        bool keepLastValues = Device is not null && !IsDemo && Page is not null;
        Device = null;
        IsDemo = false;
        if (!keepLastValues)
        {
            Page = LoadCachedPage("bluetooth");
            Rgb = null;
            Matrices.Clear();
        }
        // A sleeping keyboard may have changed settings with its own
        // shortcuts. Force a read before the next write after wake.
        PageIsFresh = false;
        State = new DeviceState
        {
            Connected = true,
            LinkKind = "bluetooth",
            BatteryPercent = -1,
            BatteryFlags = 0,
            PowerSource = "bluetooth",
            IdentityHex = "",
            Updated = DateTimeOffset.Now,
        };
        Notify();
    }

    public async Task RefreshAsync(bool loadRgb = false, bool loadMatrix = false, bool fast = false, bool force = false)
    {
        if (Device is null || IsDemo) return;

        bool bluetooth = Device.Link.Kind == "bluetooth";
        bool readPage = force || (!bluetooth && (fast || Page is null));
        bool readRgb = !bluetooth && loadRgb && (force || Rgb is null);
        bool readMatrix = !bluetooth && loadMatrix && (force || !Matrices.ContainsKey(0));

        if (!readPage && !readRgb && !readMatrix)
        {
            Notify();
            return;
        }

        IsReading = true;
        Notify();
        await _gate.WaitAsync();
        try
        {
            await Task.Run(() =>
            {
                if (readPage)
                    Page = fast ? Device.ReadPageFast() : Device.ReadPage();

                if (readRgb)
                {
                    try { Rgb = Device.ReadRgb(); } catch { }
                }
                if (readMatrix)
                {
                    Matrices.Clear();
                    int layers = Device.Link.Kind == "wired" ? Profile.LayerCount : 1;
                    for (int i = 0; i < layers; i++)
                    {
                        try { Matrices[i] = Device.ReadMatrix(i); } catch { }
                    }
                }

                if (force)
                {
                    State.Updated = DateTimeOffset.Now;
                    State.Error = "";
                }
            });

            if (readPage)
                PageIsFresh = true;
            State.Error = "";
            if (Page is not null)
                SaveCachedPage(Device.Link.Kind, Page);
        }
        catch (Exception ex)
        {
            if (readPage)
                PageIsFresh = false;
            // Never surface automatic read failures; explicit Refresh reports
            // a clean message in the UI instead.
            if (!fast && force)
                State.Error = ex.Message;
        }
        finally
        {
            _gate.Release();
            IsReading = false;
            Notify();
        }
    }

    public async Task<byte[]> ReadMatrixAsync(int layer)
    {
        if (Matrices.TryGetValue(layer, out var cached))
            return cached;
        if (Device is null || IsDemo)
            return Matrices.TryGetValue(layer, out var demo) ? demo : new byte[512];

        await _gate.WaitAsync();
        try
        {
            var data = await Task.Run(() => Device.ReadMatrix(layer));
            Matrices[layer] = data;
            return data;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task SetKeyAsync(int layer, int keyIndex, KeyBinding binding)
    {
        if (IsDemo)
        {
            var data = Matrices.TryGetValue(layer, out var demo) ? demo : new byte[512];
            binding.Encode().CopyTo(data, keyIndex * 4);
            Matrices[layer] = data;
            Notify();
            return;
        }
        if (Device is null) throw new InvalidOperationException("No device connected.");
        await _gate.WaitAsync();
        try
        {
            await Task.Run(() => Device.SetKey(layer, keyIndex, binding));
            Matrices[layer] = await Task.Run(() => Device.ReadMatrix(layer));
        }
        finally
        {
            _gate.Release();
        }
        Notify();
    }

    public async Task ApplyPageAsync(Action<ConfigPage> mutate, bool verify = true)
    {
        if (Page is null) return;
        if (IsDemo)
        {
            var demo = ConfigPage.From(Page.Raw);
            mutate(demo);
            Page = demo;
            PageIsFresh = true;
            Notify();
            return;
        }
        if (Device is null) throw new InvalidOperationException("No device connected.");

        await _gate.WaitAsync();
        try
        {
            // Never write a stale cached page over changes made with the
            // keyboard's own shortcuts. Read once, then apply the edit.
            if (!PageIsFresh)
            {
                IsReading = true;
                Notify();
                try
                {
                    await ReadPageLockedAsync();
                }
                finally
                {
                    IsReading = false;
                    Notify();
                }
            }

            if (Page is null)
                throw new InvalidOperationException("The keyboard configuration is not loaded.");

            var page = ConfigPage.From(Page.Raw);
            mutate(page);
            await Task.Run(() => Device.WritePage(page, verify));
            Page = page;
            PageIsFresh = true;
            SaveCachedPage(Device.Link.Kind, page);
            State.Error = "";
        }
        catch (Exception ex)
        {
            State.Error = ex.Message;
            throw;
        }
        finally
        {
            _gate.Release();
        }
        Notify();
    }

    private void MutateEffect(ConfigPage page, int ui)
    {
        var effect = Profile.EffectByUi(ui);
        if (effect is null) return;
        if (effect.IsOff)
        {
            page.SetEffect(0);
            page.SetCustomFlag(false);
        }
        else if (effect.IsCustom)
        {
            page.SetCustomFlag(true);
            page.SetEffect(19);
        }
        else
        {
            page.SetCustomFlag(false);
            page.SetEffect(ui);
        }
    }

    private static void MutateBrightness(ConfigPage page, int value)
    {
        value = Math.Clamp(value, ConfigPage.MinBrightness, ConfigPage.MaxBrightness);
        if (page.CustomFlag || page.Effect == 19)
        {
            page.SetCustomBrightness(value);
        }
        else
        {
            int slot = Math.Clamp(page.Effect, 1, ConfigPage.SlotCount);
            page.SetSlot(slot, page.Slot(slot).WithLight((byte)value));
        }
    }

    public Task SetEffectAsync(int ui) => ApplyPageAsync(page => MutateEffect(page, ui), verify: false);

    /// <summary>Optimistic effect write used by the tray flyout.</summary>
    public Task SetEffectFastAsync(int ui) => SetEffectAsync(ui);

    public Task SetBrightnessAsync(int value) => ApplyPageAsync(page => MutateBrightness(page, value), verify: false);

    /// <summary>Optimistic brightness write used by the tray flyout.</summary>
    public Task SetBrightnessFastAsync(int value) => SetBrightnessAsync(value);

    public Task SetSpeedAsync(int value) => ApplyPageAsync(page =>
    {
        value = Math.Clamp(value, 0, 4);
        int slot = Math.Clamp(page.Effect, 1, ConfigPage.SlotCount);
        page.SetSlot(slot, page.Slot(slot).WithSpeed(value));
    }, verify: false);

    public Task SetColorAsync(int color) => ApplyPageAsync(page =>
    {
        int slot = Math.Clamp(page.Effect, 1, ConfigPage.SlotCount);
        page.SetSlot(slot, page.Slot(slot).WithColor(color & 0x0F));
    }, verify: false);

    public Task SetSleepAsync(int uiIndex) => ApplyPageAsync(page =>
    {
        int idx = Math.Clamp(uiIndex, 0, Profile.SleepHwValues.Length - 1);
        page.SetSleepHw(Profile.SleepHwValues[idx]);
    }, verify: false);

    public async Task WriteRgbAsync(IReadOnlyList<RgbColor> colors)
    {
        if (IsDemo)
        {
            Rgb = colors.ToArray();
            Notify();
            return;
        }
        if (Device is null) throw new InvalidOperationException("No device connected.");
        await _gate.WaitAsync();
        try
        {
            await Task.Run(() => Device.WriteRgb(colors));
            Rgb = await Task.Run(() => Device.ReadRgb());
        }
        finally
        {
            _gate.Release();
        }
        Notify();
    }

    public async Task<List<MacroDefinition>> ReadMacrosAsync()
    {
        if (IsDemo)
        {
            return new List<MacroDefinition>
            {
                new()
                {
                    Name = "Demo macro",
                    Steps =
                    {
                        new MacroStep { Usage = 0x04, DelayMs = 0, Press = true },
                        new MacroStep { Usage = 0x04, DelayMs = 80, Press = false },
                    },
                },
            };
        }
        if (Device is null) throw new InvalidOperationException("No device connected.");
        if (Device.Link.Kind != "wired")
            throw new InvalidOperationException("Macro editing requires the USB cable.");

        await _gate.WaitAsync();
        try
        {
            return await Task.Run(() => Device.ReadMacros());
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task SaveMacrosAsync(IReadOnlyList<MacroDefinition> macros)
    {
        if (IsDemo) return;
        if (Device is null) throw new InvalidOperationException("No device connected.");
        if (Device.Link.Kind != "wired")
            throw new InvalidOperationException("Macro editing requires the USB cable.");

        await _gate.WaitAsync();
        try
        {
            await Task.Run(() => Device.WriteMacros(macros));
        }
        finally
        {
            _gate.Release();
        }
        Notify();
    }

    public async Task WritePageAsync(ConfigPage page)
    {
        if (IsDemo)
        {
            Page = page;
            PageIsFresh = true;
            Notify();
            return;
        }
        if (Device is null) throw new InvalidOperationException("No device connected.");

        await _gate.WaitAsync();
        try
        {
            await Task.Run(() => Device.WritePage(page));
            Page = page;
            PageIsFresh = true;
            SaveCachedPage(Device.Link.Kind, page);
            State.Error = "";
        }
        catch (Exception ex)
        {
            State.Error = ex.Message;
            throw;
        }
        finally
        {
            _gate.Release();
        }
        Notify();
    }

    public async Task WriteMatrixAsync(int layer, byte[] matrix)
    {
        if (IsDemo)
        {
            Matrices[layer] = matrix.ToArray();
            Notify();
            return;
        }
        if (Device is null) throw new InvalidOperationException("No device connected.");
        if (Device.Link.Kind != "wired")
            throw new InvalidOperationException("Keymap writes require the USB cable.");

        await _gate.WaitAsync();
        try
        {
            await Task.Run(() => Device.WriteMatrix(layer, matrix));
            Matrices[layer] = await Task.Run(() => Device.ReadMatrix(layer));
        }
        finally
        {
            _gate.Release();
        }
        Notify();
    }

    public void ApplyDemoProfile(AppProfile profile)
    {
        if (!IsDemo) return;
        if (!string.IsNullOrWhiteSpace(profile.Page))
        {
            try { Page = ConfigPage.From(Convert.FromBase64String(profile.Page)); } catch { }
        }
        if (!string.IsNullOrWhiteSpace(profile.Rgb))
        {
            try { Rgb = RgbPlanes.FromPlanes(Convert.FromBase64String(profile.Rgb), Profile.RgbSlots); } catch { }
        }
        if (profile.MatricesCaptured)
        {
            Matrices.Clear();
            foreach (var (layer, encoded) in profile.Matrices)
            {
                try { Matrices[layer] = Convert.FromBase64String(encoded); } catch { }
            }
        }
        Notify();
    }

    public async Task WriteRgbFastAsync(IReadOnlyList<RgbColor> colors)
    {
        if (IsDemo)
        {
            Rgb = colors.ToArray();
            return;
        }
        if (Device is null) throw new InvalidOperationException("No device connected.");
        if (Device.Link.Kind != "wired")
            throw new InvalidOperationException("Music frames require the USB cable.");

        await _gate.WaitAsync();
        try
        {
            await Task.Run(() => Device.WriteRgbFast(colors));
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<string?> BackupAsync(bool includeMacros = false)
    {
        if (Device is null || IsDemo) return null;
        await _gate.WaitAsync();
        try
        {
            return await Task.Run(() => Device.Backup(includeMacros));
        }
        finally
        {
            _gate.Release();
        }
    }

    private void Notify()
    {
        void Raise()
        {
            Changed?.Invoke(this, EventArgs.Empty);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsConnected)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsDemo)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(State)));
        }

        if (_dispatcher is null || _dispatcher.HasThreadAccess)
            Raise();
        else
            _dispatcher.TryEnqueue(Raise);
    }
}

internal static class DemoData
{
    public static ConfigPage CreatePage()
    {
        var raw = new byte[128];
        raw[0x0A] = 11;
        raw[0x18] = 6;
        raw[0x75] = 4;
        for (int i = 0; i < 19; i++)
        {
            raw[0x3A + i * 2] = 4;
            raw[0x3A + i * 2 + 1] = 0x47;
        }
        raw[0x3A + 10 * 2 + 1] = 0x07;
        raw[0x7E] = 0x5A;
        raw[0x7F] = 0xA5;
        return ConfigPage.From(raw);
    }

    public static RgbColor[] CreateRgb()
    {
        var colors = new RgbColor[126];
        foreach (int i in new[] { 0, 9, 14, 15, 21, 83, 88, 89, 95 })
            colors[i] = new RgbColor(255, 0, 0);
        return colors;
    }

    public static byte[] CreateMatrix(K681Profile profile, int layer)
    {
        var matrix = new byte[512];
        foreach (var key in profile.Keys)
        {
            int off = key.Index * 4;
            if (off + 4 > matrix.Length) continue;
            if (key.Action.Length >= 3 && key.Action[0] == 2)
            {
                matrix[off] = 0;
                matrix[off + 3] = (byte)key.Action[1];
            }
            else if (key.Action.Length >= 3 && key.Action[0] == 9)
            {
                matrix[off] = 2;
                matrix[off + 2] = (byte)((key.Action[2] >> 8) & 0xFF);
                matrix[off + 3] = (byte)(key.Action[2] & 0xFF);
            }
        }
        if (layer == 1)
        {
            foreach (var fn in profile.Fn1)
            {
                var key = profile.KeyByK(fn.K);
                if (key is null || fn.Action.Length < 3) continue;
                int off = key.Index * 4;
                if (off + 4 > matrix.Length) continue;
                matrix[off] = 2;
                matrix[off + 2] = (byte)((fn.Action[2] >> 8) & 0xFF);
                matrix[off + 3] = (byte)(fn.Action[2] & 0xFF);
            }
        }
        return matrix;
    }
}
