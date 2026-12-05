using CommunityToolkit.Mvvm.Input;
using H.NotifyIcon.Core;
using K681Studio.App.Services;
using K681Studio.App.Views;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;

namespace K681Studio.App;

public sealed partial class MainWindow : Window
{
    private readonly AppSettings _settings = AppSettings.Load();
    private readonly string? _initialPage;
    private string _currentTag = "Dashboard";
    private bool _forceExit;

    public MainWindow(string? initialPage = null)
    {
        _initialPage = initialPage;
        InitializeComponent();
        Title = "K681 Studio";
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(TitleBarDragRegion);

        try
        {
            SystemBackdrop = new MicaBackdrop();
        }
        catch
        {
            RootGrid.Background = (Brush)Application.Current.Resources["AppBackgroundBrush"];
        }

        try
        {
            var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "app.ico");
            if (File.Exists(iconPath))
                AppWindow.SetIcon(iconPath);
        }
        catch { }

        AppWindow.Resize(new SizeInt32(1280, 820));
        RootGrid.SizeChanged += (_, _) => UpdateTitleBarInset();
        Activated += (_, _) => UpdateTitleBarInset();
        try
        {
            var display = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary);
            var work = display.WorkArea;
            AppWindow.Move(new PointInt32(
                Math.Max(0, (work.Width - 1280) / 2),
                Math.Max(0, (work.Height - 820) / 2)));
        }
        catch { }

        Loc.Language = _settings.Language;
        ApplyTheme(_settings.Theme);
        RootGrid.FlowDirection = Loc.FlowDirection;
        Loc.LanguageChanged += (_, _) => ApplyLanguage();
        ApplyLanguage();

        TrayIcon.LeftClickCommand = new RelayCommand(ShowFromTray);
        TrayIcon.DoubleClickCommand = new RelayCommand(ShowFromTray);
        AppWindow.Closing += OnWindowClosing;
        KnobRouter.Current.MediaModeChanged += OnMediaModeChanged;

        if (_settings.KnobDoublePress)
        {
            KnobRouter.Current.SinglePressMutes = _settings.KnobSinglePressMutes;
            KnobRouter.Current.Start();
        }

        DeviceService.Current.Changed += (_, _) => UpdateStatus();
        RootGrid.Loaded += async (_, _) =>
        {
            try { TrayIcon.ForceCreate(); } catch (Exception ex) { App.LogCrash("Tray", ex); }
            UpdateStatus();
            await DeviceService.Current.InitializeAsync();
            UpdateStatus();
            Navigate(_initialPage ?? "Dashboard");
        };

        Closed += (_, _) =>
        {
            DeviceService.Current.StopPolling();
            KnobRouter.Current.Dispose();
            try { TrayIcon.Dispose(); } catch { }
        };
    }

    private void OnWindowClosing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        if (_forceExit)
            return;
        if (_settings.CloseToTray && TrayIcon.IsCreated)
        {
            args.Cancel = true;
            AppWindow.Hide();
        }
    }

    private void ShowFromTray()
    {
        try
        {
            AppWindow.Show();
            Activate();
        }
        catch { }
    }

    private void OnMediaModeChanged(bool active)
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            MediaModePill.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
            try
            {
                if (TrayIcon.IsCreated)
                {
                    TrayIcon.ShowNotification(
                        "K681 Studio",
                        active
                            ? "Media mode ON — click: play/pause · turn right: next · turn left: previous · double-click: exit."
                            : "Media mode OFF — knob returned to mute/volume.",
                        NotificationIcon.Info);
                }
            }
            catch { }
        });
    }

    private void TrayOpen_Click(object sender, RoutedEventArgs e) => ShowFromTray();

    private void TrayMedia_Click(object sender, RoutedEventArgs e) => KnobRouter.Current.ToggleMediaMode();

    private void TrayExit_Click(object sender, RoutedEventArgs e)
    {
        _forceExit = true;
        Close();
    }

    private void UpdateTitleBarInset()
    {
        try
        {
            double scale = RootGrid.XamlRoot?.RasterizationScale ?? 1.0;
            double inset = AppWindow.TitleBar.RightInset / Math.Max(0.1, scale) + 10;
            TitleBarActions.Margin = new Thickness(0, 0, inset, 0);
        }
        catch { }
    }

    private void ApplyLanguage()
    {
        RootGrid.FlowDirection = Loc.FlowDirection;
        TitleBar.FlowDirection = FlowDirection.LeftToRight;
        AppTitleText.Text = Loc.T("app.name");
        NavDashboard.Content = Loc.T("nav.dashboard");
        NavLighting.Content = Loc.T("nav.lighting");
        NavPerKey.Content = Loc.T("nav.perkey");
        NavKeymap.Content = Loc.T("nav.keymap");
        NavMacros.Content = Loc.T("nav.macros");
        NavKnob.Content = Loc.T("nav.knob");
        NavMusic.Content = Loc.T("nav.music");
        NavProfiles.Content = Loc.T("nav.profiles");
        NavSettings.Content = Loc.T("nav.settings");
        LanguageButton.Content = Loc.IsArabic ? "EN" : "AR";
        UpdateStatus();
    }

    private void ApplyTheme(string theme)
    {
        RootGrid.RequestedTheme = theme switch
        {
            "Dark" => ElementTheme.Dark,
            "Light" => ElementTheme.Light,
            _ => ElementTheme.Default,
        };
        ThemeButton.Content = new FontIcon
        {
            Glyph = theme == "Light" ? "\uE708" : "\uE706",
            FontSize = 14,
        };
    }

    private void UpdateStatus()
    {
        var service = DeviceService.Current;
        var state = service.State;
        bool connected = service.IsConnected;
        bool demo = service.IsDemo;

        StatusText.Text = demo
            ? Loc.T("status.demo")
            : connected
                ? (state.IsWireless ? Loc.T("status.wireless") : Loc.T("status.wired"))
                : Loc.T("status.disconnected");

        StatusDot.Fill = (Brush)Application.Current.Resources[
            connected ? "AppSuccessBrush" : demo ? "AppWarningBrush" : "AppTextSecondaryBrush"];

        FooterModeText.Text = demo
            ? Loc.T("status.demo")
            : connected
                ? (state.IsWireless ? Loc.T("status.wireless") : Loc.T("status.wired"))
                : Loc.T("status.disconnected");
        FooterDeviceText.Text = service.Profile.DisplayName;
    }

    public void NavigateTo(string tag)
    {
        foreach (var item in Nav.MenuItems.OfType<NavigationViewItem>())
        {
            if (item.Tag is string t && t == tag)
            {
                Nav.SelectedItem = item;
                break;
            }
        }
        Navigate(tag);
    }

    private void Navigate(string tag)
    {
        _currentTag = tag;
        Type? page = tag switch
        {
            "Dashboard" => typeof(DashboardPage),
            "Lighting" => typeof(LightingPage),
            "PerKey" => typeof(PerKeyPage),
            "Keymap" => typeof(KeymapPage),
            "Macros" => typeof(MacrosPage),
            "Knob" => typeof(KnobPage),
            "Music" => typeof(MusicPage),
            "Profiles" => typeof(ProfilesPage),
            "Settings" => typeof(SettingsPage),
            _ => typeof(DashboardPage),
        };
        if (ContentFrame.CurrentSourcePageType != page)
            ContentFrame.Navigate(page);
        _settings.LastPage = tag;
        _settings.Save();
    }

    private void Nav_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItem is NavigationViewItem item && item.Tag is string tag)
            Navigate(tag);
    }

    private void LanguageButton_Click(object sender, RoutedEventArgs e)
    {
        _settings.Language = Loc.IsArabic ? "en" : "ar";
        Loc.Language = _settings.Language;
        _settings.Save();
    }

    private void ThemeButton_Click(object sender, RoutedEventArgs e)
    {
        _settings.Theme = _settings.Theme switch
        {
            "Default" => "Dark",
            "Dark" => "Light",
            _ => "Default",
        };
        ApplyTheme(_settings.Theme);
        _settings.Save();
    }

    private async void ReconnectButton_Click(object sender, RoutedEventArgs e)
    {
        ReconnectButton.IsEnabled = false;
        try
        {
            DeviceService.Current.StopPolling();
            if (!await DeviceService.Current.TryConnectAsync())
                DeviceService.Current.EnterDemo();
            else
                await DeviceService.Current.RefreshAsync(loadRgb: true, loadMatrix: true);
            UpdateStatus();
            Navigate(_currentTag);
        }
        finally
        {
            ReconnectButton.IsEnabled = true;
        }
    }
}
