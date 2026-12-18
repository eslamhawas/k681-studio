using System.Runtime.InteropServices;
using K681Studio.App;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;
using WinRT.Interop;

namespace K681Studio.App.Services;

/// <summary>
/// Borderless topmost window that hosts the WebView2 tray flyout. It hides on
/// deactivation so clicking elsewhere dismisses it, and follows the height
/// reported by the web UI for its rounded card.
/// </summary>
public sealed class TrayFlyoutWindow : Window
{
    private const uint WS_EX_TOOLWINDOW = 0x00000080;
    private const int GWL_STYLE = -16;
    private const int GWL_EXSTYLE = -20;
    private const long WS_CAPTION = 0x00C00000;
    private const long WS_BORDER = 0x00800000;
    private const long WS_SYSMENU = 0x00080000;
    private const long WS_THICKFRAME = 0x00040000;
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOZORDER = 0x0004;
    private const uint SWP_NOACTIVATE = 0x0010;
    private const uint SWP_FRAMECHANGED = 0x0020;
    private const int DWMWA_TRANSITIONS_FORCEDISABLED = 3;
    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWCP_ROUND = 2;
    private const int MDT_EFFECTIVE_DPI = 0;
    private const uint MONITOR_DEFAULTTONEAREST = 2;
    private const double ClientWidth = 404;
    private const double MinHeight = 180;
    private const double MaxHeight = 640;

    private readonly WebBridge _bridge = WebBridge.Current;
    private readonly AppWindow _appWindow;
    private readonly IntPtr _hwnd;
    private readonly Grid _rootGrid;
    private readonly WebView2 _browser;
    private DispatcherQueueTimer? _hideTimer;
    private DispatcherQueueTimer? _activateTimer;
    private int _activateTries;
    private bool _initializing;
    private long _openedAt;
    private int _frameHeight;
    private double _heightDip = 430;
    private double _scale = 1.0;
    private bool _hasAnchor;
    private int _anchorX;
    private int _anchorY;
    private bool _attachStarted;

    public bool IsOpen { get; private set; }
    public event EventHandler? Opened;
    public event EventHandler? Dismissed;

    public TrayFlyoutWindow()
    {
        Title = "K681 Studio Flyout";
        _rootGrid = new Grid { Background = new SolidColorBrush(Colors.Transparent) };
        _browser = new WebView2
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
        };
        try { _browser.DefaultBackgroundColor = Colors.Transparent; } catch { }
        _rootGrid.Children.Add(_browser);
        Content = _rootGrid;

        _hwnd = WindowNative.GetWindowHandle(this);
        _appWindow = AppWindow.GetFromWindowId(Win32Interop.GetWindowIdFromWindow(_hwnd));
        _appWindow.IsShownInSwitchers = false;

        var presenter = (OverlappedPresenter)_appWindow.Presenter;
        presenter.IsMaximizable = false;
        presenter.IsMinimizable = false;
        presenter.IsResizable = false;
        presenter.IsAlwaysOnTop = true;
        presenter.SetBorderAndTitleBar(false, false);

        try
        {
            var style = GetWindowLongPtr(_hwnd, GWL_EXSTYLE);
            SetWindowLongPtr(_hwnd, GWL_EXSTYLE, style | (nint)WS_EX_TOOLWINDOW);
            RemoveFrame();

            int round = DWMWCP_ROUND;
            DwmSetWindowAttribute(_hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref round, sizeof(int));
            int noTransitions = 1;
            DwmSetWindowAttribute(_hwnd, DWMWA_TRANSITIONS_FORCEDISABLED, ref noTransitions, sizeof(int));
        }
        catch { }

        // Load the content once while completely off-screen. The window is never
        // activated here, so startup focus stays on the main window.
        _initializing = true;
        _appWindow.MoveAndResize(new RectInt32(-32000, -32000, 410, (int)Math.Ceiling(_heightDip)));
        try { _appWindow.Show(false); } catch { Activate(); }
        _initializing = false;

        // Fallback: make sure the pre-warmed window is hidden even if the
        // WebView2 attach takes longer than expected.
        var hidePrewarm = DispatcherQueue.CreateTimer();
        hidePrewarm.Interval = TimeSpan.FromMilliseconds(1400);
        hidePrewarm.IsRepeating = false;
        hidePrewarm.Tick += (_, _) =>
        {
            if (IsOpen) return;
            try { _appWindow.Hide(); } catch { }
        };
        hidePrewarm.Start();

        _rootGrid.Loaded += async (_, _) =>
        {
            if (_attachStarted) return;
            _attachStarted = true;
            try
            {
                await _bridge.AttachFlyoutAsync(_browser, "flyout");
            }
            catch (Exception ex)
            {
                App.LogCrash("Flyout WebView", ex);
            }
            if (!IsOpen)
            {
                try { _appWindow.Hide(); } catch { }
            }
        };

        _bridge.FlyoutHeightChanged += OnFlyoutHeightChanged;
        Activated += OnActivated;
        Closed += (_, _) => _bridge.FlyoutHeightChanged -= OnFlyoutHeightChanged;
    }

    private void OnFlyoutHeightChanged(double height)
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            double clamped = Math.Clamp(height, MinHeight, MaxHeight);
            if (Math.Abs(clamped - _heightDip) < 0.5) return;
            _heightDip = clamped;
            if (IsOpen)
                ApplyGeometry();
        });
    }

    public void ShowAt(System.Drawing.Point cursor)
    {
        _hideTimer?.Stop();
        _anchorX = cursor.X;
        _anchorY = cursor.Y;
        _scale = GetScaleAt(cursor);
        _hasAnchor = true;
        _heightDip = Math.Clamp(_heightDip, MinHeight, MaxHeight);

        ApplyGeometry();
        IsOpen = true;
        _openedAt = Environment.TickCount64;
        _appWindow.Show();
        Activate();
        EnsureForeground();
        _browser.Focus(FocusState.Programmatic);
        _bridge.BroadcastState();
        StartForegroundRetries();
        Opened?.Invoke(this, EventArgs.Empty);
    }

    private void ApplyGeometry()
    {
        if (!_hasAnchor) return;
        var cursor = new System.Drawing.Point(_anchorX, _anchorY);
        double scale = _scale;
        int widthDip = (int)Math.Ceiling(ClientWidth);
        int heightDip = (int)Math.Ceiling(_heightDip);

        // Move to the target monitor first so the Win32 frame is measured at its DPI.
        _appWindow.Move(new PointInt32(cursor.X, cursor.Y));
        GetWindowRect(_hwnd, out var windowRect);
        GetClientRect(_hwnd, out var clientRect);
        int frameWidth = Math.Max(0, (windowRect.Right - windowRect.Left) - (clientRect.Right - clientRect.Left));
        _frameHeight = Math.Max(0, (windowRect.Bottom - windowRect.Top) - (clientRect.Bottom - clientRect.Top));

        int width = (int)Math.Ceiling(widthDip * scale) + frameWidth;
        int height = (int)Math.Ceiling(heightDip * scale) + _frameHeight;
        int gap = (int)Math.Round(10 * scale);

        var display = DisplayArea.GetFromPoint(new PointInt32(cursor.X, cursor.Y), DisplayAreaFallback.Nearest);
        var work = display.WorkArea;
        int x = Math.Clamp(cursor.X - width / 2,
            work.X + gap, Math.Max(work.X + gap, work.X + work.Width - width - gap));

        int y;
        if (cursor.Y >= work.Y + work.Height - 2)
            y = work.Y + work.Height - height - gap; // bottom taskbar
        else if (cursor.Y <= work.Y + 2)
            y = work.Y + gap; // top taskbar
        else
            y = cursor.Y - height - gap; // side taskbar / general cursor
        y = Math.Clamp(y,
            work.Y + gap, Math.Max(work.Y + gap, work.Y + work.Height - height - gap));

        _appWindow.MoveAndResize(new RectInt32(x, y, width, height));
        ApplyRoundedRegion(width, height, scale);
    }

    private void StartForegroundRetries()
    {
        _activateTries = 0;
        _activateTimer ??= DispatcherQueue.CreateTimer();
        _activateTimer.Interval = TimeSpan.FromMilliseconds(90);
        _activateTimer.IsRepeating = true;
        _activateTimer.Tick -= OnActivateRetryTick;
        _activateTimer.Tick += OnActivateRetryTick;
        _activateTimer.Start();
    }

    private void OnActivateRetryTick(DispatcherQueueTimer sender, object args)
    {
        if (!IsOpen || ++_activateTries > 4)
        {
            sender.Stop();
            return;
        }

        if (GetForegroundWindow() == _hwnd)
        {
            sender.Stop();
            return;
        }

        EnsureForeground();
    }

    /// <summary>
    /// The tray click lands on the shell, which keeps foreground for a moment
    /// after our flyout appears. Attach to its input queue and pull focus back.
    /// </summary>
    private void EnsureForeground()
    {
        var foreground = GetForegroundWindow();
        if (foreground == _hwnd) return;

        uint foregroundThread = foreground == IntPtr.Zero
            ? 0
            : GetWindowThreadProcessId(foreground, out _);
        uint currentThread = GetCurrentThreadId();
        bool attached = foregroundThread != 0 &&
                        foregroundThread != currentThread &&
                        AttachThreadInput(currentThread, foregroundThread, true);
        try
        {
            SetForegroundWindow(_hwnd);
            BringWindowToTop(_hwnd);
            SetFocus(_hwnd);
        }
        finally
        {
            if (attached)
                AttachThreadInput(currentThread, foregroundThread, false);
        }
    }

    public void HideFlyout()
    {
        bool wasOpen = IsOpen;
        IsOpen = false;
        _hideTimer?.Stop();
        _activateTimer?.Stop();
        try { _appWindow.Hide(); } catch { }
        if (wasOpen)
            Dismissed?.Invoke(this, EventArgs.Empty);
    }

    private void OnActivated(object sender, WindowActivatedEventArgs args)
    {
        if (_initializing) return;
        if (args.WindowActivationState == WindowActivationState.Deactivated)
        {
            if (!IsOpen) return;
            if (Environment.TickCount64 - _openedAt < 400) return;
            _hideTimer ??= DispatcherQueue.CreateTimer();
            _hideTimer.Interval = TimeSpan.FromMilliseconds(220);
            _hideTimer.IsRepeating = false;
            _hideTimer.Tick -= OnHideTimer;
            _hideTimer.Tick += OnHideTimer;
            _hideTimer.Start();
        }
        else
        {
            _hideTimer?.Stop();
        }
    }

    private void OnHideTimer(DispatcherQueueTimer sender, object args)
    {
        sender.Stop();
        if (IsOpen) HideFlyout();
    }

    private void RemoveFrame()
    {
        var style = GetWindowLongPtr(_hwnd, GWL_STYLE);
        long newStyle = style.ToInt64() & ~(WS_CAPTION | WS_BORDER | WS_SYSMENU | WS_THICKFRAME);
        SetWindowLongPtr(_hwnd, GWL_STYLE, (nint)newStyle);
        SetWindowPos(_hwnd, IntPtr.Zero, 0, 0, 0, 0,
            SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);
    }

    /// <summary>Clips the whole window to the same rounded shape as the card.</summary>
    private void ApplyRoundedRegion(int width, int height, double scale)
    {
        try
        {
            int radius = (int)Math.Round(18 * scale);
            var region = CreateRoundRectRgn(0, 0, width + 1, height + 1, radius * 2, radius * 2);
            if (region == IntPtr.Zero) return;
            if (SetWindowRgn(_hwnd, region, true) == 0)
                DeleteObject(region);
        }
        catch { }
    }

    private double GetScaleAt(System.Drawing.Point point)
    {
        try
        {
            var monitor = MonitorFromPoint(
                new NativePoint { X = point.X, Y = point.Y }, MONITOR_DEFAULTTONEAREST);
            if (monitor != IntPtr.Zero &&
                GetDpiForMonitor(monitor, MDT_EFFECTIVE_DPI, out uint dpiX, out _) == 0 &&
                dpiX > 0)
            {
                return dpiX / 96.0;
            }
        }
        catch { }
        return _rootGrid.XamlRoot?.RasterizationScale ?? 1.0;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint { public int X; public int Y; }

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromPoint(NativePoint point, uint flags);

    [DllImport("user32.dll")]
    private static extern bool GetClientRect(IntPtr hwnd, out NativeRect rect);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hwnd, out NativeRect rect);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { public int Left; public int Top; public int Right; public int Bottom; }

    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(IntPtr monitor, int dpiType, out uint dpiX, out uint dpiY);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool attach);

    [DllImport("user32.dll")]
    private static extern bool BringWindowToTop(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern IntPtr SetFocus(IntPtr hwnd);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr GetWindowLongPtr(IntPtr hwnd, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr SetWindowLongPtr(IntPtr hwnd, int index, IntPtr value);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter,
        int x, int y, int width, int height, uint flags);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateRoundRectRgn(int left, int top, int right, int bottom,
        int widthEllipse, int heightEllipse);

    [DllImport("user32.dll")]
    private static extern int SetWindowRgn(IntPtr hwnd, IntPtr region, bool redraw);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr obj);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
