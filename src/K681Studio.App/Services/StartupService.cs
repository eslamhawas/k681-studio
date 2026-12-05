using Microsoft.Win32;

namespace K681Studio.App.Services;

/// <summary>HKCU Run-key startup entry for the portable application.</summary>
public static class StartupService
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "K681Studio";

    public static bool IsEnabled
    {
        get
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(RunKey);
                return key?.GetValue(ValueName) is string value && !string.IsNullOrWhiteSpace(value);
            }
            catch { return false; }
        }
    }

    public static string BuildCommand()
    {
        string exe = Environment.ProcessPath ?? "K681Studio.App.exe";
        return $"\"{exe}\" --autostart";
    }

    public static void SetEnabled(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true)
                ?? Registry.CurrentUser.CreateSubKey(RunKey);
            if (enabled)
                key.SetValue(ValueName, BuildCommand());
            else
                key.DeleteValue(ValueName, throwOnMissingValue: false);
        }
        catch (Exception ex)
        {
            App.LogCrash("StartupService", ex);
        }
    }

    /// <summary>Repairs a stale path after the portable folder has moved.</summary>
    public static void RepairIfEnabled()
    {
        if (!IsEnabled) return;
        try
        {
            string want = BuildCommand();
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            if (key?.GetValue(ValueName) is string current && !string.Equals(current, want, StringComparison.OrdinalIgnoreCase))
                SetEnabled(true);
        }
        catch { }
    }
}
