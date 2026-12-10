namespace K681Studio.Core.Device;

public readonly record struct EffectSlot(byte Light, byte Packed)
{
    public int Speed => (Packed >> 4) & 0x0F;
    public int Color => Packed & 0x0F;
    public EffectSlot WithLight(byte light) => new(
        (byte)Math.Clamp((int)light, ConfigPage.MinBrightness, ConfigPage.MaxBrightness), Packed);
    public EffectSlot WithSpeed(int speed) => new(Light, (byte)(((speed & 0x0F) << 4) | (Packed & 0x0F)));
    public EffectSlot WithColor(int color) => new(Light, (byte)((Packed & 0xF0) | (color & 0x0F)));
}

/// <summary>
/// 128-byte device configuration page. Offsets verified against the K681
/// firmware: 0x09 custom flag, 0x0A effect, 0x18 sleep, 0x3A effect table,
/// 0x75 custom brightness, 0x7E/0x7F marker.
/// </summary>
public sealed class ConfigPage
{
    public const int Length = 128;
    public const int OffsetCustom = 0x09;
    public const int OffsetEffect = 0x0A;
    public const int OffsetSleep = 0x18;
    public const int OffsetTable = 0x3A;
    public const int OffsetCustomBrightness = 0x75;
    public const int SlotCount = 19;
    public const int MinBrightness = 0;
    public const int MaxBrightness = 4;

    private readonly byte[] _raw;

    public ConfigPage(byte[] raw)
    {
        if (raw.Length != Length)
            throw new ArgumentException($"Config page must be {Length} bytes");
        _raw = raw.ToArray();

        // The last two bytes are always the fixed 5A A5 marker. A dropped BLE
        // notification can leave them missing even when the rest of the page is
        // valid; restore the constant marker so writes are not rejected.
        if (_raw[^2] != 0x5A || _raw[^1] != 0xA5)
        {
            _raw[^2] = 0x5A;
            _raw[^1] = 0xA5;
        }

        // Normalize brightness from older profiles and cached pages. The
        // firmware exposes five levels (0..4).
        for (int i = 0; i < SlotCount; i++)
        {
            int off = OffsetTable + i * 2;
            if (off + 1 < Length - 2 && _raw[off] > MaxBrightness)
                _raw[off] = MaxBrightness;
        }
        if (_raw[OffsetCustomBrightness] > MaxBrightness)
            _raw[OffsetCustomBrightness] = MaxBrightness;
    }

    public static ConfigPage From(ReadOnlySpan<byte> raw) => new(raw.ToArray());

    public byte[] Raw => _raw.ToArray();
    public byte this[int index] { get => _raw[index]; set => _raw[index] = value; }

    public bool HasMarker => _raw[^2] == 0x5A && _raw[^1] == 0xA5;
    public bool CustomFlag => _raw[OffsetCustom] != 0;
    public int Effect => _raw[OffsetEffect];
    public int SleepHw => _raw[OffsetSleep];
    public int CustomBrightness =>
        Math.Clamp((int)_raw[OffsetCustomBrightness], MinBrightness, MaxBrightness);

    public EffectSlot Slot(int oneBasedIndex)
    {
        int off = OffsetTable + (oneBasedIndex - 1) * 2;
        if (oneBasedIndex < 1 || off + 1 >= Length - 2)
            throw new ArgumentOutOfRangeException(nameof(oneBasedIndex));
        return new EffectSlot(_raw[off], _raw[off + 1]);
    }

    public void SetSlot(int oneBasedIndex, EffectSlot slot)
    {
        int off = OffsetTable + (oneBasedIndex - 1) * 2;
        if (oneBasedIndex < 1 || off + 1 >= Length - 2)
            throw new ArgumentOutOfRangeException(nameof(oneBasedIndex));
        _raw[off] = (byte)Math.Clamp((int)slot.Light, MinBrightness, MaxBrightness);
        _raw[off + 1] = slot.Packed;
    }

    public void SetEffect(int effect) => _raw[OffsetEffect] = (byte)effect;
    public void SetCustomFlag(bool value) => _raw[OffsetCustom] = (byte)(value ? 1 : 0);
    public void SetSleepHw(int value) => _raw[OffsetSleep] = (byte)value;
    public void SetCustomBrightness(int value) =>
        _raw[OffsetCustomBrightness] = (byte)Math.Clamp(value, MinBrightness, MaxBrightness);

    public (int Light, int Speed, int Color) CurrentLighting()
    {
        if (Effect == 0)
            return (0, 0, 0);
        if (CustomFlag)
            return (CustomBrightness, 4, 7);
        int slot = Math.Clamp(Effect, 1, SlotCount);
        var s = Slot(slot);
        return (s.Light, s.Speed, s.Color);
    }

    public int SleepUiIndex()
    {
        int[] hw = { 2, 3, 4, 6, 8, 10, 20, 30, 40 };
        int idx = Array.IndexOf(hw, SleepHw);
        return idx >= 0 ? idx : 0;
    }
}
