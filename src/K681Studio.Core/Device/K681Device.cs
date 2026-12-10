using K681Studio.Core.Hid;

namespace K681Studio.Core.Device;

public sealed class DeviceState
{
    public bool Connected { get; set; }
    public string LinkKind { get; set; } = "none";
    public string IdentityHex { get; set; } = "";
    public int BatteryPercent { get; set; } = -1;
    public byte BatteryFlags { get; set; }
    public string PowerSource { get; set; } = "unknown";
    public string Error { get; set; } = "";
    public DateTimeOffset Updated { get; set; } = DateTimeOffset.Now;

    public bool IsWireless => LinkKind == "wireless";
    public bool IsBluetooth => LinkKind == "bluetooth";
    public bool IsCharging => (BatteryFlags & 0x10) != 0;
}

/// <summary>
/// High-level device session. Every write is preceded by a read-back snapshot
/// and followed by verification; a mismatch triggers an automatic restore.
/// </summary>
public sealed class K681Device : IDisposable
{
    public IKbdLink Link { get; }
    public K681Profile Profile { get; }
    public DeviceState State { get; } = new();

    public K681Device(IKbdLink link, K681Profile profile)
    {
        Link = link;
        Profile = profile;
        State.Connected = true;
        State.LinkKind = link.Kind;
    }

    public static K681Device? Connect(K681Profile? profile = null)
    {
        var found = DeviceDiscovery.Find();
        if (found is null) return null;
        var device = new K681Device(found.Link, profile ?? K681Profile.Load());
        device.State.IdentityHex = Convert.ToHexString(found.Identity);
        return device;
    }

    public void RefreshBasic()
    {
        try
        {
            State.IdentityHex = Convert.ToHexString(Link.Identity());
            var (pct, flags) = Link.Power();
            State.BatteryFlags = flags;
            if (Link.Kind == "wired")
            {
                // The K681 wired 0x87 reply is not a reliable percentage on
                // this firmware (0x03 00 was observed while Fn+Alt showed
                // 40-60%). Only trust the documented status bits.
                if ((flags & 0x10) != 0)
                {
                    State.BatteryPercent = pct;
                    State.PowerSource = "charging";
                }
                else if ((flags & 0x01) != 0)
                {
                    State.BatteryPercent = pct;
                    State.PowerSource = "battery";
                }
                else
                {
                    State.BatteryPercent = -1;
                    State.PowerSource = "usb";
                }
            }
            else if (Link.Kind == "bluetooth")
            {
                State.BatteryPercent = -1;
                State.PowerSource = "bluetooth";
            }
            else
            {
                State.BatteryPercent = -1;
                State.PowerSource = "wireless-link";
            }
            State.Connected = true;
            State.Error = "";
            State.Updated = DateTimeOffset.Now;
        }
        catch (Exception ex)
        {
            State.Error = ex.Message;
        }
    }

    public ConfigPage ReadPage() => ConfigPage.From(Link.ReadConfigPage());

    public ConfigPage ReadPageFast() => ConfigPage.From(Link.ReadConfigPageFast());

    public byte[] ReadMatrix(int layer) => Link.ReadMatrix(layer);

    public RgbColor[] ReadRgb()
    {
        var planes = Link.ReadRgbPlanes();
        int slots = planes.Length / 3;
        if (slots <= 0)
            throw new ProtocolException($"RGB table length is invalid: {planes.Length} bytes.");
        return RgbPlanes.FromPlanes(planes, slots);
    }

    public DeviceSnapshot CaptureSnapshot(bool includeMacros = false)
    {
        var snapshot = new DeviceSnapshot
        {
            LinkKind = Link.Kind,
            IdentityHex = State.IdentityHex,
        };

        snapshot.Page = Link.ReadConfigPage();
        int layers = Link.Kind == "wired" ? Profile.LayerCount : 1;
        for (int i = 0; i < layers; i++)
            snapshot.Matrices.Add(Link.ReadMatrix(i));
        try { snapshot.RgbPlanes = Link.ReadRgbPlanes(); } catch { }
        if (includeMacros && Link.Kind == "wired")
        {
            try { snapshot.MacroBank = Link.DebugRead(0x85); } catch { }
        }
        return snapshot;
    }

    public string Backup(bool includeMacros = false)
    {
        var snapshot = CaptureSnapshot(includeMacros);
        return BackupStore.Save(snapshot);
    }

    /// <summary>Writes the config page and optionally verifies the read-back. Restores on mismatch.</summary>
    public bool WritePage(ConfigPage page, bool verify = true)
    {
        byte[]? before = verify ? Link.ReadConfigPage() : null;
        byte[] target = page.Raw;
        try
        {
            Link.WriteConfigPage(target);
            if (!verify) return true;

            Thread.Sleep(180);
            var after = Link.ReadConfigPage();
            if (!after.AsSpan().SequenceEqual(target))
                throw new ProtocolException("The device did not accept the config page write.");
            return true;
        }
        catch
        {
            // Verification can itself fail on a flaky 2.4G link. Always put the
            // old page back rather than leaving a half-applied setting.
            if (before is not null)
            {
                try { Link.WriteConfigPage(before); } catch { }
            }
            throw;
        }
    }

    public bool WriteMatrix(int layer, ReadOnlySpan<byte> matrix, bool verify = true)
    {
        if (Link.Kind != "wired")
            throw new ProtocolException("Key remapping requires the USB cable (2.4G is read-only).");
        var before = Link.ReadMatrix(layer);
        try
        {
            Link.WriteMatrix(layer, matrix);
            if (!verify) return true;

            Thread.Sleep(150);
            var after = Link.ReadMatrix(layer);
            if (!after.AsSpan().SequenceEqual(matrix))
                throw new ProtocolException($"Matrix L{layer} write was not accepted by the device.");
            return true;
        }
        catch
        {
            try { Link.WriteMatrix(layer, before); } catch { }
            throw;
        }
    }

    public bool WriteRgb(IReadOnlyList<RgbColor> colors, bool verify = true)
    {
        if (Link.Kind != "wired")
            throw new ProtocolException("Per-key colors require the USB cable (2.4G is read-only).");
        var before = Link.ReadRgbPlanes();
        var target = RgbPlanes.ToPlanes(colors);
        try
        {
            Link.WriteRgbPlanes(target);
            if (!verify) return true;

            Thread.Sleep(150);
            var after = Link.ReadRgbPlanes();
            if (!after.AsSpan(0, target.Length).SequenceEqual(target))
                throw new ProtocolException("The device did not accept the per-key color write.");
            return true;
        }
        catch
        {
            try { Link.WriteRgbPlanes(before); } catch { }
            throw;
        }
    }

    public byte[] ReadMacroBankRaw() => Link.ReadMacroBank();

    public List<MacroDefinition> ReadMacros() => MacroBank.Parse(Link.ReadMacroBank());

    /// <summary>
    /// Writes the macro directory + records. The helper code at bank offset
    /// 4096 is intentionally left untouched by writing only the built blob.
    /// </summary>
    public bool WriteMacros(IReadOnlyList<MacroDefinition> macros, bool verify = true)
    {
        if (Link.Kind != "wired")
            throw new ProtocolException("Macro editing requires the USB cable.");
        var before = Link.ReadMacroBank();
        BackupStore.Save(new DeviceSnapshot
        {
            LinkKind = Link.Kind,
            IdentityHex = State.IdentityHex,
            MacroBank = before,
        });

        byte[] blob = MacroBank.Build(macros);
        if (blob.Length == 0)
            blob = new byte[4]; // empty directory

        try
        {
            Link.WriteMacroBank(blob);
            if (!verify) return true;
            Thread.Sleep(180);
            var after = Link.ReadMacroBank();
            if (!after.AsSpan(0, blob.Length).SequenceEqual(blob))
                throw new ProtocolException("Macro bank write was not accepted by the device.");
            return true;
        }
        catch
        {
            try { Link.WriteMacroBank(before); } catch { }
            throw;
        }
    }

    /// <summary>Low-latency unverified frame write for the music visualizer.</summary>
    public void WriteRgbFast(IReadOnlyList<RgbColor> colors)
    {
        if (Link.Kind != "wired")
            throw new ProtocolException("Music frames require the USB cable.");
        Link.WriteRgbPlanesFast(RgbPlanes.ToPlanes(colors));
    }

    public void SetEffect(int uiEffect)
    {
        var page = ReadPage();
        var effect = Profile.EffectByUi(uiEffect);
        if (effect is null) throw new ArgumentOutOfRangeException(nameof(uiEffect));
        if (effect.IsOff)
        {
            page.SetEffect(0);
        }
        else if (effect.IsCustom)
        {
            page.SetCustomFlag(true);
            page.SetEffect(19);
        }
        else
        {
            page.SetCustomFlag(false);
            page.SetEffect(uiEffect);
        }
        WritePage(page);
    }

    public void SetBrightness(int value)
    {
        var page = ReadPage();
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
        WritePage(page);
    }

    public void SetSpeed(int value)
    {
        var page = ReadPage();
        value = Math.Clamp(value, 0, 4);
        int slot = Math.Clamp(page.Effect, 1, ConfigPage.SlotCount);
        page.SetSlot(slot, page.Slot(slot).WithSpeed(value));
        WritePage(page);
    }

    public void SetColor(int colorIndex)
    {
        var page = ReadPage();
        int slot = Math.Clamp(page.Effect, 1, ConfigPage.SlotCount);
        page.SetSlot(slot, page.Slot(slot).WithColor(colorIndex & 0x0F));
        WritePage(page);
    }

    public void SetSleep(int uiIndex)
    {
        var page = ReadPage();
        int idx = Math.Clamp(uiIndex, 0, Profile.SleepHwValues.Length - 1);
        page.SetSleepHw(Profile.SleepHwValues[idx]);
        WritePage(page);
    }

    public void SetKey(int layer, int keyIndex, KeyBinding binding)
    {
        var matrix = ReadMatrix(layer);
        int off = keyIndex * 4;
        if (off < 0 || off + 4 > matrix.Length)
            throw new ArgumentOutOfRangeException(nameof(keyIndex));
        binding.Encode().CopyTo(matrix, off);
        WriteMatrix(layer, matrix);
    }

    public void Dispose() => Link.Dispose();
}
