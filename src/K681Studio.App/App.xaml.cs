using Microsoft.UI.Xaml;

namespace K681Studio.App;

public partial class App : Application
{
    public static MainWindow? MainWindow { get; private set; }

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
        string? page = null;
        foreach (var arg in Environment.GetCommandLineArgs())
        {
            if (arg.StartsWith("--page=", StringComparison.OrdinalIgnoreCase))
                page = arg["--page=".Length..];
        }
        MainWindow = new MainWindow(page);
        MainWindow.Activate();
    }
}
