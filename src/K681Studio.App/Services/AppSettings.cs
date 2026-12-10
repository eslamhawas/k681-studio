using System.Text.Json;

namespace K681Studio.App.Services;

public sealed class AppSettings
{
    public string Language { get; set; } = "en";
    public string Theme { get; set; } = "Default";
    public bool StartWithWindows { get; set; }
    public bool StartMinimized { get; set; } = true;
    public bool MinimizeToTray { get; set; } = true;
    public bool CloseToTray { get; set; } = true;
    public bool AutoConnect { get; set; } = true;
    public string LastPage { get; set; } = "Dashboard";
    public string? ActiveProfileId { get; set; }
    public bool TrayCloseHintShown { get; set; }
    public bool MusicEnabled { get; set; }
    public int MusicStyle { get; set; } = 1;
    public int MusicGain { get; set; } = 60;
    public bool KnobDoublePress { get; set; } = true;
    public bool KnobSinglePressMutes { get; set; } = true;
    public bool KnobMediaAutoExit { get; set; } = true;
    public int KnobMediaTimeoutSeconds { get; set; } = 45;
    public int KnobDoublePressWindowMs { get; set; } = 300;

    private static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "K681Studio", "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new AppSettings();
        }
        catch { }
        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
    }
}
