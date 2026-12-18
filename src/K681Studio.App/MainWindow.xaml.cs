using System.Runtime.InteropServices;
using CommunityToolkit.Mvvm.Input;
using H.NotifyIcon.Core;
using K681Studio.App.Services;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.Win32;
using Windows.Graphics;
using Windows.UI;

namespace K681Studio.App;

public sealed partial class MainWindow : Window
{
    private readonly AppSettings _settings = AppSettings.Load();
    private readonly DeviceService _device = DeviceService.Current;
    private readonly ProfileService _profiles = ProfileService.Current;
    private readonly WebBridge _bridge = WebBridge.Current;
    private readonly string? _initialPage;
    private readonly bool _startMinimized;
    private string _currentTag = "Home";
    private bool _forceExit;
    private bool _hiddenToTray;
    private DispatcherQueueTimer? _trayClickTimer;
    private System.Drawing.Point _trayClickPoint;
    private TrayFlyoutWindow? _flyoutWindow;
    private KeyboardWakeWatcher? _wakeWatcher;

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
        _bridge.InitialPage = string.IsNullOrWhiteSpace(initialPage) ? null : NormalizePage(initialPage!);
        InitializeComponent();
        Title = "K681 Studio";

        try
        {
            var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "app.ico");
            if (File.Exists(iconPath))
                AppWindow.SetIcon(iconPath);
        }
        catch { }

        const int width = 1320;
        const int height = 860;
        AppWindow.Resize(new SizeInt32(width, height));
        try
        {
            var display = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary);
            var work = display.WorkArea;
            AppWindow.Move(new PointInt32(
                Math.Max(work.X, work.X + (work.Width - width) / 2),
                Math.Max(work.Y, work.Y + (work.Height - height) / 2)));
        }
        catch { }

        Loc.Language = _settings.Language;
        ApplyHostAppearance();

        Activated += (_, e) =>
        {
            if (e.WindowActivationState == WindowActivationState.Deactivated)
                _device.MarkPageStale();
            _ = _device.TryReconnectIfIdleAsync();
        };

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
        AppWindow.Closing += OnWindowClosing;
        KnobRouter.Current.MediaModeChanged += OnMediaModeChanged;
        SystemEvents.SessionEnding += OnSessionEnding;

        _bridge.OpenMainRequested += OnOpenMainRequested;
        _bridge.ExitRequested += OnExitRequested;

        KnobRouter.Current.SinglePressMutes = _settings.KnobSinglePressMutes;
        KnobRouter.Current.AutoExitEnabled = _settings.KnobMediaAutoExit;
        KnobRouter.Current.ModeTimeoutSeconds = _settings.KnobMediaTimeoutSeconds;
        KnobRouter.Current.DoublePressWindowMs = _settings.KnobDoublePressWindowMs;
        if (_settings.KnobDoublePress)
            KnobRouter.Current.Start();

        RootGrid.Loaded += async (_, _) =>
        {
            try { TrayIcon.ForceCreate(); } catch (Exception ex) { App.LogCrash("Tray", ex); }

            try
            {
                await _bridge.AttachMainAsync(Browser, "main", "index.html");
            }
            catch (Exception ex)
            {
                App.LogCrash("WebView", ex);
            }

            if (_startMinimized && TrayIcon.IsCreated)
            {
                _hiddenToTray = true;
                AppWindow.Hide();
            }

            try
            {
                await _device.InitializeAsync(
                    adoptKeyboardConfig: _profiles.ActiveProfile is null);
            }
            catch (Exception ex)
            {
                App.LogCrash("Device init", ex);
            }

            _bridge.SetBooting(false);
            ApplyHostAppearance();

            if (!string.IsNullOrWhiteSpace(_initialPage))
                _bridge.PostNavigate(NormalizePage(_initialPage!));

            // Pre-warm the flyout WebView2 while off-screen so the first tray
            // click opens immediately, like the previous native flyout.
            _ = DispatcherQueue.TryEnqueue(() =>
            {
                if (_forceExit) return;
                try { EnsureFlyoutWindow(); } catch (Exception ex) { App.LogCrash("TrayFlyout prewarm", ex); }
            });
        };

        Closed += (_, _) =>
        {
            SystemEvents.SessionEnding -= OnSessionEnding;
            _bridge.OpenMainRequested -= OnOpenMainRequested;
            _bridge.ExitRequested -= OnExitRequested;
            _bridge.Dispose();
            KnobRouter.Current.Dispose();
            _wakeWatcher?.Dispose();
            try { _flyoutWindow?.Close(); } catch { }
            try { TrayIcon.Dispose(); } catch { }
        };
    }

    private static string NormalizePage(string page) =>
        string.Equals(page, "Dashboard", StringComparison.OrdinalIgnoreCase)
            ? "Home"
            : page;

    private void ReloadSettings()
    {
        var fresh = AppSettings.Load();
        _settings.Language = fresh.Language;
        _settings.Theme = fresh.Theme;
        _settings.StartWithWindows = fresh.StartWithWindows;
        _settings.StartMinimized = fresh.StartMinimized;
        _settings.MinimizeToTray = fresh.MinimizeToTray;
        _settings.CloseToTray = fresh.CloseToTray;
        _settings.AutoConnect = fresh.AutoConnect;
        _settings.LastPage = fresh.LastPage;
        _settings.ActiveProfileId = fresh.ActiveProfileId;
        _settings.TrayCloseHintShown = fresh.TrayCloseHintShown;
        _settings.MusicEnabled = fresh.MusicEnabled;
        _settings.MusicStyle = fresh.MusicStyle;
        _settings.MusicGain = fresh.MusicGain;
        _settings.KnobDoublePress = fresh.KnobDoublePress;
        _settings.KnobSinglePressMutes = fresh.KnobSinglePressMutes;
        _settings.KnobMediaAutoExit = fresh.KnobMediaAutoExit;
        _settings.KnobMediaTimeoutSeconds = fresh.KnobMediaTimeoutSeconds;
        _settings.KnobDoublePressWindowMs = fresh.KnobDoublePressWindowMs;
    }

    public void ApplyHostAppearance()
    {
        try
        {
            ReloadSettings();
            bool dark = IsDarkTheme();
            var bg = dark ? Color.FromArgb(255, 0x11, 0x14, 0x0F) : Color.FromArgb(255, 0xED, 0xE7, 0xD9);
            var fg = dark ? Color.FromArgb(255, 0xEE, 0xE8, 0xD8) : Color.FromArgb(255, 0x1B, 0x20, 0x18);
            var hover = dark ? Color.FromArgb(255, 0x2A, 0x33, 0x28) : Color.FromArgb(255, 0xE3, 0xDA, 0xC8);
            var pressed = dark ? Color.FromArgb(255, 0x34, 0x40, 0x34) : Color.FromArgb(255, 0xD2, 0xC8, 0xB4);
            try { Browser.DefaultBackgroundColor = bg; } catch { }
            try
            {
                var tb = AppWindow.TitleBar;
                tb.BackgroundColor = bg;
                tb.ForegroundColor = fg;
                tb.InactiveBackgroundColor = bg;
                tb.InactiveForegroundColor = dark
                    ? Color.FromArgb(255, 0xB9, 0xB6, 0xA0)
                    : Color.FromArgb(255, 0x5C, 0x61, 0x52);
                tb.ButtonBackgroundColor = bg;
                tb.ButtonForegroundColor = fg;
                tb.ButtonHoverBackgroundColor = hover;
                tb.ButtonHoverForegroundColor = fg;
                tb.ButtonPressedBackgroundColor = pressed;
                tb.ButtonPressedForegroundColor = fg;
                tb.ButtonInactiveBackgroundColor = bg;
                tb.ButtonInactiveForegroundColor = dark
                    ? Color.FromArgb(255, 0x8E, 0x8B, 0x78)
                    : Color.FromArgb(255, 0x7C, 0x80, 0x70);
            }
            catch { }
            try
            {
                RootGrid.Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(bg);
            }
            catch { }
        }
        catch { }
    }

    private bool IsDarkTheme()
    {
        if (string.Equals(_settings.Theme, "Dark", StringComparison.OrdinalIgnoreCase)) return true;
        if (string.Equals(_settings.Theme, "Light", StringComparison.OrdinalIgnoreCase)) return false;
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if (key?.GetValue("AppsUseLightTheme") is int light)
                return light == 0;
        }
        catch { }
        return true;
    }

    private void OnOpenMainRequested(string? page)
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            CloseTrayFlyout();
            ShowFromTray();
            if (!string.IsNullOrWhiteSpace(page))
                _bridge.PostNavigate(NormalizePage(page));
        });
    }

    private void OnExitRequested()
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            CloseTrayFlyout();
            _forceExit = true;
            Close();
        });
    }

    private void OnSessionEnding(object sender, SessionEndingEventArgs e) => _forceExit = true;

    private void OnWindowClosing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        if (_forceExit)
            return;
        ReloadSettings();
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

        if (wasHidden && !_device.IsReading && _profiles.ActiveProfile is null)
            _ = _device.RefreshAsync(force: true, fast: true);
    }

    private void OnMediaModeChanged(bool active)
    {
        DispatcherQueue.TryEnqueue(() => OsdOverlay.ShowMediaMode(active));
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
            _flyoutWindow = new TrayFlyoutWindow();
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

    public void NavigateTo(string tag)
    {
        _currentTag = NormalizePage(tag);
        _bridge.PostNavigate(_currentTag);
    }
}
