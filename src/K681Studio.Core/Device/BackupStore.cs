using System.Text.Json;

namespace K681Studio.Core.Device;

public sealed class DeviceSnapshot
{
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.Now;
    public string LinkKind { get; set; } = "";
    public string IdentityHex { get; set; } = "";
    public byte[]? Page { get; set; }
    public List<byte[]> Matrices { get; set; } = new();
    public byte[]? RgbPlanes { get; set; }
    public byte[]? MacroBank { get; set; }
    public string? Directory { get; set; }
}

/// <summary>Persists read-back snapshots before any write so a bad write can be reverted.</summary>
public static class BackupStore
{
    public static string Root { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "K681Studio", "backups");

    public static string Save(DeviceSnapshot snapshot)
    {
        string stamp = snapshot.Timestamp.ToString("yyyyMMdd-HHmmss-fff");
        string dir = Path.Combine(Root, stamp);
        int n = 2;
        while (Directory.Exists(dir))
            dir = Path.Combine(Root, stamp + "-" + n++);
        Directory.CreateDirectory(dir);

        WriteIfPresent(dir, "page.bin", snapshot.Page);
        WriteIfPresent(dir, "rgb.bin", snapshot.RgbPlanes);
        WriteIfPresent(dir, "macros.bin", snapshot.MacroBank);
        for (int i = 0; i < snapshot.Matrices.Count; i++)
            WriteIfPresent(dir, $"matrix-L{i}.bin", snapshot.Matrices[i]);

        snapshot.Directory = dir;
        var meta = JsonSerializer.Serialize(snapshot, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(Path.Combine(dir, "snapshot.json"), meta);
        return dir;
    }

    public static IReadOnlyList<string> List()
    {
        if (!Directory.Exists(Root)) return Array.Empty<string>();
        return Directory.GetDirectories(Root).OrderByDescending(d => d).ToList();
    }

    private static void WriteIfPresent(string dir, string name, byte[]? data)
    {
        if (data is not null && data.Length > 0)
            File.WriteAllBytes(Path.Combine(dir, name), data);
    }
}
