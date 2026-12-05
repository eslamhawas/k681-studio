using System.Diagnostics;
using System.Runtime.InteropServices;

namespace K681Studio.Probe;

/// <summary>Temporary diagnostic: logs low-level keyboard events so we can see what the knob emits.</summary>
internal static class KeyLogger
{
    private const int WH_KEYBOARD_LL = 13;
    private const uint WM_QUIT = 0x0012;
    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);
    [DllImport("user32.dll")]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);
    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);
    [DllImport("user32.dll")]
    private static extern int GetMessage(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);
    [DllImport("user32.dll")]
    private static extern bool PostThreadMessage(uint idThread, uint msg, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT
    {
        public uint vkCode;
        public uint scanCode;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSG
    {
        public IntPtr hwnd;
        public uint message;
        public IntPtr wParam;
        public IntPtr lParam;
        public uint time;
        public int ptX;
        public int ptY;
    }

    private static readonly LowLevelKeyboardProc Proc = Callback;
    private static IntPtr _hook;
    private static StreamWriter? _log;

    public static void Run(int seconds)
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "captures");
        Directory.CreateDirectory(dir);
        var logPath = Path.GetFullPath(Path.Combine(dir, $"knob-keys-{DateTime.Now:yyyyMMdd-HHmmss}.log"));
        _log = new StreamWriter(logPath, append: false) { AutoFlush = true };
        Console.WriteLine($"Knob key logger for {seconds}s.");
        Console.WriteLine("Press the knob once, double-press it, and rotate it now.");
        Console.WriteLine($"Log: {logPath}");
        Log("START");

        _hook = SetWindowsHookEx(WH_KEYBOARD_LL, Proc, GetModuleHandle(null), 0);
        if (_hook == IntPtr.Zero)
        {
            Console.WriteLine($"SetWindowsHookEx failed: {Marshal.GetLastWin32Error()}");
            return;
        }

        uint threadId = GetCurrentThreadId();
        var timer = new Timer(_ => PostThreadMessage(threadId, WM_QUIT, IntPtr.Zero, IntPtr.Zero), null, seconds * 1000, Timeout.Infinite);
        while (GetMessage(out var msg, IntPtr.Zero, 0, 0) > 0) { }
        timer.Dispose();
        UnhookWindowsHookEx(_hook);
        Log("STOP");
        _log.Dispose();
        Console.WriteLine("Done.");
    }

    private static IntPtr Callback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var info = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
            string message = ((uint)wParam) switch
            {
                0x0100 => "DOWN",
                0x0101 => "UP",
                0x0104 => "SYS_DOWN",
                0x0105 => "SYS_UP",
                _ => $"0x{(uint)wParam:X4}",
            };
            Log($"{message,-8} vk=0x{info.vkCode:X2} ({info.vkCode}) scan=0x{info.scanCode:X2} flags=0x{info.flags:X2} injected={(info.flags & 0x10) != 0}");
        }
        return CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    private static void Log(string line)
    {
        var text = $"{DateTime.Now:HH:mm:ss.fff} {line}";
        Console.WriteLine(text);
        _log?.WriteLine(text);
    }
}
