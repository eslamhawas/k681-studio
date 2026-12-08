using System.Runtime.InteropServices;
using System.Text;

namespace K681Studio.App.Services;

/// <summary>
/// Passive raw-input listener for the K681 keyboard. The first key press
/// triggers a wake/reconnect callback without polling the device.
/// </summary>
public sealed class KeyboardWakeWatcher : IDisposable
{
    private const int WM_INPUT = 0x00FF;
    private const uint RID_INPUT = 0x10000003;
    private const uint RIDI_DEVICENAME = 0x20000007;
    private const uint RIDEV_INPUTSINK = 0x00000100;
    private const ushort HID_USAGE_PAGE_GENERIC = 0x01;
    private const ushort HID_USAGE_GENERIC_KEYBOARD = 0x06;
    private static readonly IntPtr HWND_MESSAGE = new(-3);
    private const string ClassName = "K681StudioKeyboardWake";

    private delegate IntPtr WndProcDelegate(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);
    private static WndProcDelegate? _wndProc;
    private static KeyboardWakeWatcher? _active;

    private readonly Action _onKey;
    private IntPtr _hwnd;
    private long _lastKeyTick;

    public KeyboardWakeWatcher(Action onKey)
    {
        _onKey = onKey;
    }

    public bool Start()
    {
        if (_hwnd != IntPtr.Zero) return true;
        _active = this;
        _wndProc ??= WindowProc;

        var instance = GetModuleHandle(null);
        var wc = new WNDCLASSEX
        {
            cbSize = Marshal.SizeOf<WNDCLASSEX>(),
            lpfnWndProc = _wndProc,
            hInstance = instance,
            lpszClassName = ClassName,
        };
        RegisterClassEx(ref wc);

        _hwnd = CreateWindowEx(0, ClassName, "", 0, 0, 0, 0, 0,
            HWND_MESSAGE, IntPtr.Zero, instance, IntPtr.Zero);
        if (_hwnd == IntPtr.Zero)
        {
            App.LogCrash("WakeWatcher", new InvalidOperationException(
                $"CreateWindowEx failed: {Marshal.GetLastWin32Error()}"));
            return false;
        }

        var device = new RAWINPUTDEVICE
        {
            usUsagePage = HID_USAGE_PAGE_GENERIC,
            usUsage = HID_USAGE_GENERIC_KEYBOARD,
            dwFlags = RIDEV_INPUTSINK,
            hwndTarget = _hwnd,
        };
        if (!RegisterRawInputDevices(new[] { device }, 1, (uint)Marshal.SizeOf<RAWINPUTDEVICE>()))
        {
            App.LogCrash("WakeWatcher", new InvalidOperationException(
                $"RegisterRawInputDevices failed: {Marshal.GetLastWin32Error()}"));
        }
        return true;
    }

    public void Dispose()
    {
        if (_hwnd != IntPtr.Zero)
        {
            DestroyWindow(_hwnd);
            _hwnd = IntPtr.Zero;
        }
        if (ReferenceEquals(_active, this))
            _active = null;
    }

    private static IntPtr WindowProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        if (msg == WM_INPUT && _active is { } watcher)
        {
            try
            {
                string name = GetDeviceName(lParam);
                long now = Environment.TickCount64;
                if (IsK681Link(name))
                {
                    if (now - watcher._lastKeyTick > 400)
                    {
                        watcher._lastKeyTick = now;
                        watcher._onKey();
                    }
                }
            }
            catch { }
        }
        return DefWindowProc(hwnd, msg, wParam, lParam);
    }

    private static bool IsK681Link(string name)
    {
        if (string.IsNullOrEmpty(name)) return false;
        bool vendor = name.Contains("VID_3554", StringComparison.OrdinalIgnoreCase) ||
                      name.Contains("VID&023554", StringComparison.OrdinalIgnoreCase);
        if (!vendor) return false;
        return name.Contains("PID_FA07", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("PID&FA07", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("PID_FA09", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("PID&FA09", StringComparison.OrdinalIgnoreCase);
    }

    private static string GetDeviceName(IntPtr rawInput)
    {
        uint size = 0;
        uint headerSize = (uint)Marshal.SizeOf<RAWINPUTHEADER>();
        if (GetRawInputData(rawInput, RID_INPUT, IntPtr.Zero, ref size, headerSize) != 0 || size == 0)
            return "";

        IntPtr buffer = Marshal.AllocHGlobal((int)size);
        try
        {
            if (GetRawInputData(rawInput, RID_INPUT, buffer, ref size, headerSize) != size)
                return "";
            var header = Marshal.PtrToStructure<RAWINPUTHEADER>(buffer);
            if (header.dwType != 1) return "";

            uint nameSize = 0;
            GetRawInputDeviceInfo(header.hDevice, RIDI_DEVICENAME, null, ref nameSize);
            if (nameSize == 0) return "";
            var builder = new StringBuilder((int)nameSize + 1);
            GetRawInputDeviceInfo(header.hDevice, RIDI_DEVICENAME, builder, ref nameSize);
            return builder.ToString();
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWINPUTDEVICE
    {
        public ushort usUsagePage;
        public ushort usUsage;
        public uint dwFlags;
        public IntPtr hwndTarget;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWINPUTHEADER
    {
        public uint dwType;
        public uint dwSize;
        public IntPtr hDevice;
        public IntPtr wParam;
    }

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
        public string? lpszMenuName;
        public string lpszClassName;
        public IntPtr hIconSm;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern ushort RegisterClassEx(ref WNDCLASSEX wc);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateWindowEx(uint exStyle, string className, string windowName,
        uint style, int x, int y, int width, int height,
        IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);

    [DllImport("user32.dll")]
    private static extern bool DestroyWindow(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern IntPtr DefWindowProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterRawInputDevices(RAWINPUTDEVICE[] devices,
        uint count, uint size);

    [DllImport("user32.dll")]
    private static extern uint GetRawInputData(IntPtr rawInput, uint command,
        IntPtr data, ref uint size, uint headerSize);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern uint GetRawInputDeviceInfo(IntPtr device, uint command,
        StringBuilder? data, ref uint size);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? name);
}
