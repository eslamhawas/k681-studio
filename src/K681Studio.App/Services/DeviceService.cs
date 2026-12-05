using System.ComponentModel;
using System.Runtime.CompilerServices;
using K681Studio.Core.Device;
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
    public RgbColor[]? Rgb { get; private set; }
    public Dictionary<int, byte[]> Matrices { get; } = new();
    public bool IsDemo { get; private set; }
    public bool IsConnected => Device?.State.Connected == true;
    public bool SupportsWrites => !IsDemo && Device?.Link.Kind == "wired";

    public event EventHandler? Changed;
    public event PropertyChangedEventHandler? PropertyChanged;

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly DispatcherQueue? _dispatcher = DispatcherQueue.GetForCurrentThread();
    private Timer? _pollTimer;
    private int _polling;

    private DeviceService()
    {
        EnterDemo();
    }

    public async Task InitializeAsync()
    {
        if (await TryConnectAsync())
        {
            StartPolling();
        }
        else
        {
            EnterDemo();
        }
        Notify();
    }

    public async Task<bool> TryConnectAsync()
    {
        await _gate.WaitAsync();
        try
        {
            var device = await Task.Run(() => K681Device.Connect(Profile));
            if (device is null)
                return false;

            Device = device;
            IsDemo = false;
            State = device.State;
            await Task.Run(() =>
            {
                device.RefreshBasic();
                try { Page = device.ReadPage(); } catch { }
            });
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

    public void EnterDemo()
    {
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
        Rgb = DemoData.CreateRgb();
        Matrices.Clear();
        for (int i = 0; i < 4; i++)
            Matrices[i] = DemoData.CreateMatrix(Profile, i);
        Notify();
    }

    public async Task RefreshAsync(bool loadRgb = false, bool loadMatrix = false, bool fast = false)
    {
        if (Device is null || IsDemo) return;
        await _gate.WaitAsync();
        try
        {
            await Task.Run(() =>
            {
                if (fast && Device.Link.Kind == "wireless")
                {
                    // Background poll: skip identity/power chatter and use a short,
                    // single-attempt read so a sleeping keyboard never blocks actions.
                    Page = Device.ReadPageFast();
                    State.Updated = DateTimeOffset.Now;
                    State.Error = "";
                    return;
                }

                Device.RefreshBasic();
                Page = fast ? Device.ReadPageFast() : Device.ReadPage();
                if (loadRgb)
                {
                    try { Rgb = Device.ReadRgb(); } catch { }
                }
                if (loadMatrix)
                {
                    Matrices.Clear();
                    int layers = Device.Link.Kind == "wired" ? Profile.LayerCount : 1;
                    for (int i = 0; i < layers; i++)
                    {
                        try { Matrices[i] = Device.ReadMatrix(i); } catch { }
                    }
                }
            });
            State.Error = "";
        }
        catch (Exception ex)
        {
            // A background poll is best-effort. The keyboard sleeps after a few
            // minutes, and a missed 2.4G read should not raise a UI error.
            if (!fast)
                State.Error = ex.Message;
        }
        finally
        {
            _gate.Release();
        }
        Notify();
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
            Notify();
            return;
        }
        if (Device is null) throw new InvalidOperationException("No device connected.");

        await _gate.WaitAsync();
        try
        {
            var page = ConfigPage.From(Page.Raw);
            mutate(page);
            await Task.Run(() => Device.WritePage(page, verify));
            Page = page;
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
        value = Math.Clamp(value, 0, 9);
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

    public Task SetEffectAsync(int ui) => ApplyPageAsync(page => MutateEffect(page, ui));

    /// <summary>Optimistic effect write used by the tray flyout (no read-back wait).</summary>
    public Task SetEffectFastAsync(int ui) =>
        ApplyPageAsync(page => MutateEffect(page, ui), verify: false);

    public Task SetBrightnessAsync(int value) => ApplyPageAsync(page => MutateBrightness(page, value));

    /// <summary>Optimistic brightness write used by the tray flyout (no read-back wait).</summary>
    public Task SetBrightnessFastAsync(int value) =>
        ApplyPageAsync(page => MutateBrightness(page, value), verify: false);

    public Task SetSpeedAsync(int value) => ApplyPageAsync(page =>
    {
        value = Math.Clamp(value, 0, 4);
        int slot = Math.Clamp(page.Effect, 1, ConfigPage.SlotCount);
        page.SetSlot(slot, page.Slot(slot).WithSpeed(value));
    });

    public Task SetColorAsync(int color) => ApplyPageAsync(page =>
    {
        int slot = Math.Clamp(page.Effect, 1, ConfigPage.SlotCount);
        page.SetSlot(slot, page.Slot(slot).WithColor(color & 0x0F));
    });

    public Task SetSleepAsync(int uiIndex) => ApplyPageAsync(page =>
    {
        int idx = Math.Clamp(uiIndex, 0, Profile.SleepHwValues.Length - 1);
        page.SetSleepHw(Profile.SleepHwValues[idx]);
    });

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
            Notify();
            return;
        }
        if (Device is null) throw new InvalidOperationException("No device connected.");

        await _gate.WaitAsync();
        try
        {
            await Task.Run(() => Device.WritePage(page));
            Page = page;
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

    private void StartPolling()
    {
        _pollTimer?.Dispose();
        _pollTimer = new Timer(async _ =>
        {
            if (Interlocked.Exchange(ref _polling, 1) == 1) return;
            try
            {
                if (Device is not null && !IsDemo)
                    await RefreshAsync(fast: true);
            }
            catch { }
            finally
            {
                Interlocked.Exchange(ref _polling, 0);
            }
        }, null, TimeSpan.FromSeconds(6), TimeSpan.FromSeconds(6));
    }

    public void StopPolling()
    {
        _pollTimer?.Dispose();
        _pollTimer = null;
    }

    public void ResumePolling()
    {
        if (Device is not null && !IsDemo)
            StartPolling();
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
