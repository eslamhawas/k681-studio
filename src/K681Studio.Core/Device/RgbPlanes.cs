namespace K681Studio.Core.Device;

public readonly record struct RgbColor(byte R, byte G, byte B)
{
    public static RgbColor FromHex(string hex)
    {
        hex = hex.TrimStart('#');
        if (hex.Length != 6) throw new FormatException("Expected RRGGBB");
        return new RgbColor(
            Convert.ToByte(hex[..2], 16),
            Convert.ToByte(hex.Substring(2, 2), 16),
            Convert.ToByte(hex.Substring(4, 2), 16));
    }

    public string ToHex() => $"#{R:X2}{G:X2}{B:X2}";
    public static RgbColor Black => new(0, 0, 0);
}

/// <summary>
/// The firmware stores per-key color as three separate planes:
/// R[0..n-1], G[0..n-1], B[0..n-1]. Not interleaved RGBRGB.
/// </summary>
public static class RgbPlanes
{
    public static RgbColor[] FromPlanes(ReadOnlySpan<byte> data, int slots)
    {
        if (data.Length < slots * 3)
            throw new ArgumentException($"RGB plane table needs {slots * 3} bytes, got {data.Length}");
        var result = new RgbColor[slots];
        for (int i = 0; i < slots; i++)
            result[i] = new RgbColor(data[i], data[slots + i], data[slots * 2 + i]);
        return result;
    }

    public static byte[] ToPlanes(IReadOnlyList<RgbColor> colors)
    {
        int slots = colors.Count;
        var data = new byte[slots * 3];
        for (int i = 0; i < slots; i++)
        {
            data[i] = colors[i].R;
            data[slots + i] = colors[i].G;
            data[slots * 2 + i] = colors[i].B;
        }
        return data;
    }
}
