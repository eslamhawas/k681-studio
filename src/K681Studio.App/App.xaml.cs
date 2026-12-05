using System.Runtime.InteropServices;
using K681Studio.App.Services;
using Microsoft.UI.Xaml;

namespace K681Studio.App;

public partial class App : Application
{
    public static MainWindow? MainWindow { get; private set; }
    private static Mutex? _instanceMutex;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string? className, string windowName);
    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hwnd, int command);
    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hwnd);

    public App()
    {
        InitializeComponent();
        UnhandledException += (_, e) =>
        {
            LogCrash("XAML", e.Exception);
            e.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            LogCrash("AppDomain", e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            LogCrash("Task", e.Exception);
            e.SetObserved();
        };
    }

    public static void LogCrash(string source, Exception? ex)
    {
        try
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "K681Studio");
            Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir, "crash.log"),
                $"{DateTimeOffset.Now:O} [{source}]\n{ex}\n\n");
        }
        catch { }
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        var settings = AppSettings.Load();
        bool autostart = false;
        bool forceMinimized = false;
        string? page = null;
        foreach (var arg in Environment.GetCommandLineArgs())
        {
            if (arg.StartsWith("--page=", StringComparison.OrdinalIgnoreCase))
                page = arg["--page=".Length..];
            else if (arg.Equals("--autostart", StringComparison.OrdinalIgnoreCase))
                autostart = true;
            else if (arg.Equals("--minimized", StringComparison.OrdinalIgnoreCase))
                forceMinimized = true;
        }

        StartupService.RepairIfEnabled();

        _instanceMutex = new Mutex(true, "K681Studio.SingleInstance", out bool isFirst);
        if (!isFirst)
        {
            var existing = FindWindow(null, "K681 Studio");
            if (existing != IntPtr.Zero)
            {
                ShowWindow(existing, 9); // SW_RESTORE
                SetForegroundWindow(existing);
            }
            Exit();
            return;
        }

        bool startMinimized = forceMinimized || (autostart && settings.StartMinimized);
        MainWindow = new MainWindow(page, startMinimized);
        MainWindow.Activate();
    }
}
