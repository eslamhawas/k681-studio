using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace K681Studio.App.Services;

/// <summary>
/// A small layered Win32 window that draws a Lenovo-style OSD at the top of
/// the screen. It is topmost, click-through, never activates, and fades in/out.
/// </summary>
public static class OsdOverlay
{
    private const string ClassName = "K681StudioOsd";
    private const int Width = 176;
    private const int Height = 104;
    private const float CardLeft = 4f;
    private const float CardTop = 2f;
    private const float CardWidth = 168f;
    private const float CardHeight = 92f;
    private const float CardRadius = 14f;
    private const int BottomMargin = 24;
    private const int WM_CLOSE = 0x0010;
    private const int WM_TIMER = 0x0113;
    private const int WM_DESTROY = 0x0002;
    private const int WM_NCHITTEST = 0x0084;
    private const int HTTRANSPARENT = -1;
    private const int SW_SHOWNOACTIVATE = 4;
    private const int ULW_ALPHA = 0x00000002;
    private const byte AC_SRC_OVER = 0x00;
    private const byte AC_SRC_ALPHA = 0x01;
    private const uint WS_POPUP = 0x80000000;
    private const uint WS_EX_LAYERED = 0x00080000;
    private const uint WS_EX_TRANSPARENT = 0x00000020;
    private const uint WS_EX_TOPMOST = 0x00000008;
    private const uint WS_EX_TOOLWINDOW = 0x00000080;
    private const uint WS_EX_NOACTIVATE = 0x08000000;
    private const int TIMER_ID = 1;
    private const int FADE_IN_MS = 100;
    private const int HOLD_MS = 1100;
    private const int FADE_OUT_MS = 240;

    private sealed class OsdState
    {
        public required Bitmap Frame { get; init; }
        public required POINT Origin { get; init; }
        public required SIZE Size { get; init; }
        public long Start { get; init; }
    }

    private static readonly object Gate = new();
    private static readonly Dictionary<IntPtr, OsdState> States = new();
    private static IntPtr _current;

    private delegate IntPtr WndProcDelegate(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);
    private static readonly WndProcDelegate WndProcInstance = WindowProc;

    public static void ShowMediaMode(bool active)
    {
        lock (Gate)
        {
            if (_current != IntPtr.Zero)
                PostMessage(_current, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);

            var thread = new Thread(() => Run(active))
            {
                IsBackground = true,
                Name = "K681 OSD",
            };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
        }
    }

    private static void Run(bool active)
    {
        var hInstance = GetModuleHandle(null);
        var wc = new WNDCLASSEX
        {
            cbSize = Marshal.SizeOf<WNDCLASSEX>(),
            style = 0,
            lpfnWndProc = WndProcInstance,
            hInstance = hInstance,
            hCursor = LoadCursor(IntPtr.Zero, 32512),
            lpszClassName = ClassName,
        };
        RegisterClassEx(ref wc);

        int dpi = GetDpiForSystem();
        double scale = Math.Max(1.0, dpi / 96.0);
        int w = (int)(Width * scale);
        int h = (int)(Height * scale);
        var work = GetWorkArea();
        var origin = new POINT
        {
            X = work.Left + (work.Right - work.Left - w) / 2,
            Y = work.Bottom - h - (int)(BottomMargin * scale),
        };
        var size = new SIZE { CX = w, CY = h };

        var hwnd = CreateWindowEx(
            WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE,
            ClassName, "K681 OSD", WS_POPUP,
            origin.X, origin.Y, w, h,
            IntPtr.Zero, IntPtr.Zero, hInstance, IntPtr.Zero);

        if (hwnd == IntPtr.Zero)
            return;

        var frame = RenderBitmap(active, scale);
        var state = new OsdState
        {
            Frame = frame,
            Origin = origin,
            Size = size,
            Start = Environment.TickCount64,
        };
        lock (States) States[hwnd] = state;
        _current = hwnd;
        try
        {
            UpdateLayered(hwnd, frame, origin, size, 0);
            ShowWindow(hwnd, SW_SHOWNOACTIVATE);
            SetTimer(hwnd, TIMER_ID, 15, IntPtr.Zero);

            while (GetMessage(out var msg, IntPtr.Zero, 0, 0) > 0)
            {
                TranslateMessage(ref msg);
                DispatchMessage(ref msg);
            }
        }
        finally
        {
            KillTimer(hwnd, TIMER_ID);
            if (_current == hwnd) _current = IntPtr.Zero;
            lock (States) States.Remove(hwnd);
            frame.Dispose();
        }
    }

    private static Bitmap RenderBitmap(bool active, double scale)
    {
        int w = (int)(Width * scale);
        int h = (int)(Height * scale);
        var bmp = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.Clear(Color.Transparent);
        g.ScaleTransform((float)scale, (float)scale);

        // Soft layered drop shadow behind the rounded card.
        for (int i = 0; i < 4; i++)
        {
            float spread = i * 1.5f;
            using var shadowPath = RoundedRect(
                CardLeft - spread * 0.4f, CardTop + 4 + spread, CardWidth + spread * 0.8f, CardHeight + spread * 0.4f, CardRadius + spread);
            using var shadow = new SolidBrush(Color.FromArgb(20 - i * 4, 0, 0, 0));
            g.FillPath(shadow, shadowPath);
        }

        // Woven Desk card: olive charcoal with a subtle top-to-bottom falloff.
        using var card = RoundedRect(CardLeft, CardTop, CardWidth, CardHeight, CardRadius);
        using (var fill = new LinearGradientBrush(
            new PointF(0, CardTop),
            new PointF(0, CardTop + CardHeight),
            Color.FromArgb(242, 30, 37, 26),
            Color.FromArgb(236, 15, 19, 13)))
        {
            g.FillPath(fill, card);
        }

        // Woven diagonal thread lines, clipped to the card.
        g.SetClip(card);
        using (var thread = new Pen(Color.FromArgb(11, 238, 232, 216), 1f))
        {
            for (float x = -CardHeight; x < CardWidth + CardHeight; x += 7f)
            {
                g.DrawLine(thread, CardLeft + x, CardTop + CardHeight, CardLeft + x + CardHeight, CardTop);
            }
        }
        g.ResetClip();

        using (var border = new Pen(Color.FromArgb(46, 238, 232, 216), 1f))
        {
            g.DrawPath(border, card);
        }

        // Stitched inner rule.
        using (var stitchPath = RoundedRect(CardLeft + 7, CardTop + 7, CardWidth - 14, CardHeight - 14, 9f))
        using (var stitch = new Pen(Color.FromArgb(70, 238, 232, 216), 1f))
        {
            stitch.DashStyle = DashStyle.Custom;
            stitch.DashPattern = new[] { 2.2f, 2.6f };
            g.DrawPath(stitch, stitchPath);
        }

        float cx = CardLeft + CardWidth / 2f;
        float cy = CardTop + CardHeight / 2f;
        const float R = 22f;
        if (active)
        {
            using var badge = new SolidBrush(Color.FromArgb(255, 232, 106, 51));
            g.FillEllipse(badge, cx - R, cy - R, R * 2, R * 2);
            using var highlight = new Pen(Color.FromArgb(80, 255, 255, 255), 1f);
            g.DrawArc(highlight, cx - R + 3, cy - R + 3, (R - 3) * 2, (R - 3) * 2, 200, 70);

            // Double eighth note in deep ink.
            using var ink = new SolidBrush(Color.FromArgb(255, 27, 14, 6));
            using var stem = new Pen(Color.FromArgb(255, 27, 14, 6), 2.2f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
            };
            g.FillEllipse(ink, cx - 12.5f, cy + 3.5f, 10.5f, 7.5f);
            g.FillEllipse(ink, cx + 0.5f, cy + 0.5f, 10.5f, 7.5f);
            g.DrawLine(stem, cx - 3.2f, cy + 7.5f, cx - 3.2f, cy - 9.5f);
            g.DrawLine(stem, cx + 9.8f, cy + 4.5f, cx + 9.8f, cy - 12.5f);
            using var beam = new SolidBrush(Color.FromArgb(255, 27, 14, 6));
            g.FillPolygon(beam, new[]
            {
                new PointF(cx - 4.2f, cy - 10.5f),
                new PointF(cx + 10.8f, cy - 13.5f),
                new PointF(cx + 10.8f, cy - 8.2f),
                new PointF(cx - 4.2f, cy - 5.2f),
            });
        }
        else
        {
            using var badge = new SolidBrush(Color.FromArgb(255, 32, 40, 30));
            g.FillEllipse(badge, cx - R, cy - R, R * 2, R * 2);
            using var ring = new Pen(Color.FromArgb(58, 238, 232, 216), 1f);
            g.DrawEllipse(ring, cx - R, cy - R, R * 2, R * 2);
            using var bar = new SolidBrush(Color.FromArgb(214, 238, 232, 216));
            using var barPath1 = RoundedRect(cx - 8.5f, cy - 9f, 6f, 18f, 2f);
            using var barPath2 = RoundedRect(cx + 2.5f, cy - 9f, 6f, 18f, 2f);
            g.FillPath(bar, barPath1);
            g.FillPath(bar, barPath2);
        }

        return bmp;
    }

    private static GraphicsPath RoundedRect(float x, float y, float w, float h, float radius)
    {
        var path = new GraphicsPath();
        float d = radius * 2;
        path.AddArc(x, y, d, d, 180, 90);
        path.AddArc(x + w - d, y, d, d, 270, 90);
        path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        path.AddArc(x, y + h - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static void UpdateLayered(IntPtr hwnd, Bitmap bitmap, POINT origin, SIZE size, byte alpha)
    {
        IntPtr screenDc = GetDC(IntPtr.Zero);
        IntPtr memDc = CreateCompatibleDC(screenDc);
        IntPtr hBitmap = bitmap.GetHbitmap(Color.FromArgb(0));
        IntPtr oldBitmap = SelectObject(memDc, hBitmap);
        try
        {
            var src = new POINT { X = 0, Y = 0 };
            var blend = new BLENDFUNCTION
            {
                BlendOp = AC_SRC_OVER,
                BlendFlags = 0,
                SourceConstantAlpha = alpha,
                AlphaFormat = AC_SRC_ALPHA,
            };
            UpdateLayeredWindow(hwnd, screenDc, ref origin, ref size, memDc, ref src, 0, ref blend, ULW_ALPHA);
        }
        finally
        {
            SelectObject(memDc, oldBitmap);
            DeleteObject(hBitmap);
            DeleteDC(memDc);
            ReleaseDC(IntPtr.Zero, screenDc);
        }
    }

    private static IntPtr WindowProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        if (msg == WM_NCHITTEST)
            return new IntPtr(HTTRANSPARENT);

        if (msg == WM_TIMER)
        {
            OsdState? state;
            lock (States) States.TryGetValue(hwnd, out state);
            if (state is null)
                return IntPtr.Zero;

            long elapsed = Environment.TickCount64 - state.Start;
            byte alpha;
            if (elapsed < FADE_IN_MS) alpha = (byte)(255 * elapsed / FADE_IN_MS);
            else if (elapsed < FADE_IN_MS + HOLD_MS) alpha = 255;
            else if (elapsed < FADE_IN_MS + HOLD_MS + FADE_OUT_MS)
                alpha = (byte)(255 * (FADE_IN_MS + HOLD_MS + FADE_OUT_MS - elapsed) / FADE_OUT_MS);
            else
            {
                PostMessage(hwnd, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                return IntPtr.Zero;
            }

            UpdateLayered(hwnd, state.Frame, state.Origin, state.Size, alpha);
            return IntPtr.Zero;
        }

        if (msg == WM_CLOSE)
        {
            DestroyWindow(hwnd);
            return IntPtr.Zero;
        }

        if (msg == WM_DESTROY)
        {
            PostQuitMessageNative(0);
            return IntPtr.Zero;
        }

        return DefWindowProc(hwnd, msg, wParam, lParam);
    }

    private static RECT GetWorkArea()
    {
        var mi = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        IntPtr monitor = MonitorFromPoint(new POINT { X = 0, Y = 0 }, 1);
        if (monitor != IntPtr.Zero)
            GetMonitorInfo(monitor, ref mi);
        return mi.rcWork;
    }

    // ---- Win32 interop ----

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WNDCLASSEX
    {
        public int cbSize;
        public uint style;
        public WndProcDelegate lpfnWndProc;
        public int cbClsExtra;
        public int cbWndExtra;
        public IntPtr hInstance;
        public IntPtr hIcon;
        public IntPtr hCursor;
        public IntPtr hbrBackground;
        public string lpszMenuName;
        public string lpszClassName;
        public IntPtr hIconSm;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X; public int Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct SIZE { public int CX; public int CY; }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct BLENDFUNCTION { public byte BlendOp; public byte BlendFlags; public byte SourceConstantAlpha; public byte AlphaFormat; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSG
    {
        public IntPtr hwnd;
        public uint message;
        public IntPtr wParam;
        public IntPtr lParam;
        public uint time;
        public POINT pt;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern ushort RegisterClassEx(ref WNDCLASSEX wc);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateWindowEx(uint exStyle, string className, string windowName, uint style,
        int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);
    [DllImport("user32.dll")]
    private static extern bool DestroyWindow(IntPtr hwnd);
    [DllImport("user32.dll")]
    private static extern IntPtr DefWindowProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hwnd, int cmd);
    [DllImport("user32.dll")]
    private static extern IntPtr SetTimer(IntPtr hwnd, int id, int ms, IntPtr callback);
    [DllImport("user32.dll")]
    private static extern bool KillTimer(IntPtr hwnd, int id);
    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")]
    private static extern int GetMessage(out MSG msg, IntPtr hwnd, uint min, uint max);
    [DllImport("user32.dll")]
    private static extern bool TranslateMessage(ref MSG msg);
    [DllImport("user32.dll")]
    private static extern IntPtr DispatchMessage(ref MSG msg);
    [DllImport("user32.dll", EntryPoint = "PostQuitMessage")]
    private static extern void PostQuitMessageNative(int code);
    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr hwnd);
    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);
    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")]
    private static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr obj);
    [DllImport("user32.dll")]
    private static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr dstDc, ref POINT dst, ref SIZE size,
        IntPtr srcDc, ref POINT src, int colorKey, ref BLENDFUNCTION blend, int flags);
    [DllImport("user32.dll")]
    private static extern IntPtr LoadCursor(IntPtr instance, int cursor);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? name);
    [DllImport("user32.dll")]
    private static extern int GetDpiForSystem();
    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromPoint(POINT pt, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFO info);
}