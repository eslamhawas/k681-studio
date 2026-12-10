using System.Runtime.InteropServices;
using CommunityToolkit.Mvvm.Input;
using H.NotifyIcon.Core;
using K681Studio.App.Controls;
using K681Studio.App.Services;
using K681Studio.App.Views;
using K681Studio.Core.Device;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.Win32;
using Windows.Graphics;

namespace K681Studio.App;

public sealed partial class MainWindow : Window
{
    private readonly AppSettings _settings = AppSettings.Load();
    private readonly DeviceService _device = DeviceService.Current;
    private readonly string? _initialPage;
    private readonly bool _startMinimized;
    private string _currentTag = "Dashboard";
    private bool _forceExit;
    private bool _hiddenToTray;
    private DispatcherQueueTimer? _trayClickTimer;
    private System.Drawing.Point _trayClickPoint;
    private TrayFlyoutWindow? _flyoutWindow;
    private KeyboardWakeWatcher? _wakeWatcher;

    public TrayFlyout TrayFlyout { get; } = new();

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint { public int X; public int Y; }

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out NativePoint point);

    private static System.Drawing.Point CursorPoint()
    {
        GetCursorPos(out var point);
        return new System.Drawing.Point(point.X, point.Y);
    }

    public MainWindow(string? initialPage = null, bool startMinimized = false)
    {
        _initialPage = initialPage;
        _startMinimized = startMinimized;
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
        Activated += (_, e) =>
        {
            if (e.WindowActivationState == WindowActivationState.Deactivated)
                _device.MarkPageStale();
            UpdateTitleBarInset();
            _ = _device.TryReconnectIfIdleAsync();
        };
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

        try
        {
            _wakeWatcher = new KeyboardWakeWatcher(() => _ = _device.TryReconnectIfIdleAsync());
            _wakeWatcher.Start();
        }
        catch (Exception ex)
        {
            App.LogCrash("WakeWatcher", ex);
        }

        TrayIcon.LeftClickCommand = new RelayCommand(OnTrayLeftClick);
        TrayIcon.DoubleClickCommand = new RelayCommand(OnTrayDoubleClick);
        TrayIcon.RightClickCommand = new RelayCommand(OnTrayRightClick);
        TrayFlyout.OpenRequested += (_, _) => { CloseTrayFlyout(); ShowFromTray(); };
        TrayFlyout.SettingsRequested += (_, _) => { CloseTrayFlyout(); ShowFromTray(); NavigateTo("Settings"); };
        TrayFlyout.ManageProfilesRequested += (_, _) => { CloseTrayFlyout(); ShowFromTray(); NavigateTo("Profiles"); };
        TrayFlyout.ExitRequested += (_, _) => { CloseTrayFlyout(); _forceExit = true; Close(); };
        AppWindow.Closing += OnWindowClosing;
        KnobRouter.Current.MediaModeChanged += OnMediaModeChanged;
        _device.Changed += OnDeviceChanged;
        SystemEvents.SessionEnding += OnSessionEnding;

        KnobRouter.Current.SinglePressMutes = _settings.KnobSinglePressMutes;
        KnobRouter.Current.AutoExitEnabled = _settings.KnobMediaAutoExit;
        KnobRouter.Current.ModeTimeoutSeconds = _settings.KnobMediaTimeoutSeconds;
        KnobRouter.Current.DoublePressWindowMs = _settings.KnobDoublePressWindowMs;
        if (_settings.KnobDoublePress)
            KnobRouter.Current.Start();

        RootGrid.Loaded += async (_, _) =>
        {
            try { TrayIcon.ForceCreate(); } catch (Exception ex) { App.LogCrash("Tray", ex); }
            try { EnsureFlyoutWindow(); } catch (Exception ex) { App.LogCrash("TrayFlyout prewarm", ex); }
            if (_startMinimized && TrayIcon.IsCreated)
            {
                _hiddenToTray = true;
                AppWindow.Hide();
            }
            UpdateStatus();
            await _device.InitializeAsync(
                adoptKeyboardConfig: ProfileService.Current.ActiveProfile is null);
            UpdateStatus();
            Navigate(_initialPage ?? "Dashboard");
            TrayFlyout.Refresh();
        };

        Closed += (_, _) =>
        {
            SystemEvents.SessionEnding -= OnSessionEnding;
            _device.Changed -= OnDeviceChanged;
            KnobRouter.Current.Dispose();
            _wakeWatcher?.Dispose();
            try { _flyoutWindow?.Close(); } catch { }
            try { TrayIcon.Dispose(); } catch { }
        };
    }

    private void OnDeviceChanged(object? sender, EventArgs e) =>
        DispatcherQueue.TryEnqueue(UpdateStatus);

    private void OnSessionEnding(object sender, SessionEndingEventArgs e) => _forceExit = true;

    private void OnWindowClosing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        if (_forceExit)
            return;
        if (_settings.CloseToTray && TrayIcon.IsCreated)
        {
            args.Cancel = true;
            _hiddenToTray = true;
            _device.MarkPageStale();
            AppWindow.Hide();
            if (!_settings.TrayCloseHintShown)
            {
                _settings.TrayCloseHintShown = true;
                _settings.Save();
                ShowTrayNotification("K681 Studio", "Still running in the notification area. Use Exit in the tray menu to quit.");
            }
            return;
        }
        _forceExit = true;
    }

    private void ShowFromTray()
    {
        bool wasHidden = _hiddenToTray;
        _hiddenToTray = false;
        try
        {
            AppWindow.Show();
            Activate();
        }
        catch { }

        // Reopening the window is an explicit sync point: the keyboard may
        // have changed while the app was in the tray. Only one page read.
        if (wasHidden && !_device.IsReading && ProfileService.Current.ActiveProfile is null)
            _ = _device.RefreshAsync(force: true, fast: true);
    }

    private void OnMediaModeChanged(bool active)
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            MediaModePill.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
            OsdOverlay.ShowMediaMode(active);
        });
    }

    private void ShowTrayNotification(string title, string message)
    {
        try
        {
            if (TrayIcon.IsCreated)
                TrayIcon.ShowNotification(title, message, NotificationIcon.Info);
        }
        catch { }
    }

    private bool IsTrayFlyoutOpen() => _flyoutWindow?.IsOpen == true;

    private void CloseTrayFlyout() => _flyoutWindow?.HideFlyout();

    private void OnTrayLeftClick()
    {
        if (!DispatcherQueue.HasThreadAccess)
        {
            DispatcherQueue.TryEnqueue(OnTrayLeftClick);
            return;
        }

        _trayClickPoint = CursorPoint();
        if (IsTrayFlyoutOpen())
        {
            CloseTrayFlyout();
            return;
        }

        _trayClickTimer ??= DispatcherQueue.CreateTimer();
        _trayClickTimer.Interval = TimeSpan.FromMilliseconds(300);
        _trayClickTimer.IsRepeating = false;
        _trayClickTimer.Tick -= OnTrayClickTimerTick;
        _trayClickTimer.Tick += OnTrayClickTimerTick;
        _trayClickTimer.Start();
    }

    private void OnTrayClickTimerTick(DispatcherQueueTimer sender, object args)
    {
        sender.Stop();
        if (IsTrayFlyoutOpen())
            CloseTrayFlyout();
        else
            ShowTrayFlyout(_trayClickPoint);
    }

    private void OnTrayDoubleClick()
    {
        if (!DispatcherQueue.HasThreadAccess)
        {
            DispatcherQueue.TryEnqueue(OnTrayDoubleClick);
            return;
        }

        _trayClickTimer?.Stop();
        CloseTrayFlyout();
        ShowFromTray();
    }

    private void OnTrayRightClick()
    {
        if (!DispatcherQueue.HasThreadAccess)
        {
            DispatcherQueue.TryEnqueue(OnTrayRightClick);
            return;
        }

        _trayClickTimer?.Stop();
        if (IsTrayFlyoutOpen())
            CloseTrayFlyout();
        else
            ShowTrayFlyout(CursorPoint());
    }

    private TrayFlyoutWindow EnsureFlyoutWindow()
    {
        if (_flyoutWindow is null)
        {
            _flyoutWindow = new TrayFlyoutWindow(TrayFlyout);
        }
        return _flyoutWindow;
    }

    private void ShowTrayFlyout(System.Drawing.Point point)
    {
        try
        {
            EnsureFlyoutWindow();
            if (_hiddenToTray)
                _device.MarkPageStale();
            TrayFlyout.Refresh();
            _flyoutWindow!.ShowAt(point);
            _ = RetryBluetoothWakeAsync();
        }
        catch (Exception ex)
        {
            App.LogCrash("TrayFlyout show", ex);
        }
    }

    private async Task RetryBluetoothWakeAsync()
    {
        int[] delays = { 1200, 2300, 2400, 3000, 3000 };
        foreach (int delay in delays)
        {
            await Task.Delay(delay);
            if (_flyoutWindow?.IsOpen != true)
                return;
            if (_device.Device is not null && _device.Page is not null)
                return;
            await _device.TryReconnectIfIdleAsync();
        }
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
        TrayFlyout.FlowDirection = Loc.FlowDirection;
        TrayFlyout.Refresh();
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
        TrayFlyout.RequestedTheme = RootGrid.RequestedTheme;
        TrayFlyout.Refresh();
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
                ? LinkText(state)
                : Loc.T("status.disconnected");

        StatusDot.Fill = (Brush)Application.Current.Resources[
            connected ? "AppSuccessBrush" : demo ? "AppWarningBrush" : "AppTextSecondaryBrush"];

        FooterModeText.Text = demo
            ? Loc.T("status.demo")
            : connected
                ? LinkText(state)
                : Loc.T("status.disconnected");
        FooterDeviceText.Text = service.Profile.DisplayName;
    }

    private static string LinkText(DeviceState state) =>
        state.IsBluetooth
            ? Loc.T("status.bluetooth")
            : state.IsWireless
                ? Loc.T("status.wireless")
                : Loc.T("status.wired");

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
            if (!await DeviceService.Current.TryConnectAsync())
                DeviceService.Current.EnterFallback();
            UpdateStatus();
            Navigate(_currentTag);
        }
        finally
        {
            ReconnectButton.IsEnabled = true;
        }
    }
}