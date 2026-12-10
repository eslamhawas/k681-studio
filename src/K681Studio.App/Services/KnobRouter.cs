using System.Diagnostics;
using System.Runtime.InteropServices;

namespace K681Studio.App.Services;

/// <summary>
/// Adds a media playback mode to the keyboard knob.
///
/// Normal mode:
///   single press  -> Mute (delayed by the double-press window)
///   double press  -> enter media mode
///   rotation      -> firmware volume (untouched)
///
/// Media mode:
///   single press  -> Play/Pause
///   double press  -> exit media mode
///   turn right    -> Next track  (swallows volume up)
///   turn left     -> Previous track (swallows volume down)
///   idle timeout  -> exits automatically when auto-exit is enabled
///
/// The low-level hook runs on its own thread. The callback never touches the
/// disk or waits on UI work, because Windows silently drops low-level hooks
/// whose callback stalls. Logging is queued to the thread pool instead.
/// </summary>
public sealed class KnobRouter : IDisposable
{
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_KEYUP = 0x0101;
    private const int WM_SYSKEYDOWN = 0x0104;
    private const int WM_SYSKEYUP = 0x0105;
    private const int WM_APP_STOP = 0x8000 + 1;
    private const int VK_VOLUME_MUTE = 0xAD;
    private const int VK_VOLUME_DOWN = 0xAE;
    private const int VK_VOLUME_UP = 0xAF;
    private const int VK_MEDIA_NEXT_TRACK = 0xB0;
    private const int VK_MEDIA_PREV_TRACK = 0xB1;
    private const int VK_MEDIA_PLAY_PAUSE = 0xB3;
    private const int DOUBLE_PRESS_MS = 300;
    private const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const uint INPUT_KEYBOARD = 1;
    private const uint PM_NOREMOVE = 0;
    private static readonly IntPtr Marker = new(0x4B363831); // "K681"

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
    private static readonly LowLevelKeyboardProc Proc = Callback;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);
    [DllImport("user32.dll")]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);
    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);
    [DllImport("user32.dll")]
    private static extern int GetMessage(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);
    [DllImport("user32.dll")]
    private static extern bool PeekMessage(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax, uint wRemoveMsg);
    [DllImport("user32.dll")]
    private static extern bool TranslateMessage(ref MSG lpMsg);
    [DllImport("user32.dll")]
    private static extern IntPtr DispatchMessage(ref MSG lpMsg);
    [DllImport("user32.dll", SetLastError = true)]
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

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public InputUnion U;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public KEYBDINPUT ki;
        [FieldOffset(0)] public HARDWAREINPUT hi;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HARDWAREINPUT
    {
        public uint uMsg;
        public ushort wParamL;
        public ushort wParamH;
    }

    private static KnobRouter? _instance;
    private static IntPtr _hook;
    private static Thread? _hookThread;
    private static uint _hookThreadId;
    private static ManualResetEventSlim? _hookReady;
    private static volatile bool _stopping;
    private static int _hookError;
    private static Timer? _singleTimer;
    private static Timer? _modeTimer;
    private static readonly object Gate = new();
    private static bool _pending;
    private static long _lastTrackTick;

    public static KnobRouter Current { get; } = new();

    public bool IsRunning => _hook != IntPtr.Zero && _hookThread?.IsAlive == true;
    public bool IsMediaMode { get; private set; }
    public bool SinglePressMutes { get; set; } = true;
    public bool AutoExitEnabled { get; set; } = true;
    public int DoublePressWindowMs { get; set; } = DOUBLE_PRESS_MS;
    public int TrackDebounceMs { get; set; } = 180;
    public int ModeTimeoutSeconds { get; set; } = 45;
    public event Action<bool>? MediaModeChanged;

    public bool Start()
    {
        if (IsRunning) return true;
        bool ok = StartHookThread(this);
        if (ok)
        {
            LogEvent("hook started");
        }
        else
        {
            App.LogCrash("KnobRouter", new InvalidOperationException($"SetWindowsHookEx failed: {_hookError}"));
            LogEvent("hook failed");
        }
        return ok;
    }

    /// <summary>Restarts only the hook thread; media mode and timers are kept.</summary>
    public bool RestartHook()
    {
        bool wasRunning = IsRunning;
        StopHook();
        if (!wasRunning)
            return Start();

        bool ok = StartHookThread(this);
        LogEvent(ok ? "hook restarted" : "hook restart failed");
        return ok;
    }

    private static bool StartHookThread(KnobRouter router)
    {
        _instance = router;
        _stopping = false;
        _hookError = 0;
        _hookReady = new ManualResetEventSlim(false);
        _hookThread = new Thread(HookThreadMain)
        {
            IsBackground = true,
            Name = "K681 knob hook",
            Priority = ThreadPriority.AboveNormal,
        };
        _hookThread.SetApartmentState(ApartmentState.STA);
        _hookThread.Start();
        _hookReady.Wait(2000);
        return _hook != IntPtr.Zero;
    }

    private static void HookThreadMain()
    {
        _hookThreadId = GetCurrentThreadId();
        _hook = SetWindowsHookEx(WH_KEYBOARD_LL, Proc, GetModuleHandle(null), 0);
        if (_hook == IntPtr.Zero)
        {
            _hookError = Marshal.GetLastWin32Error();
            _hookReady?.Set();
            return;
        }

        // Create this thread's message queue before Stop() can post to it.
        PeekMessage(out _, IntPtr.Zero, 0, 0, PM_NOREMOVE);
        _hookReady?.Set();

        while (!_stopping)
        {
            int result = GetMessage(out var msg, IntPtr.Zero, 0, 0);
            if (result <= 0) break;
            if (msg.message == WM_APP_STOP) break;
            TranslateMessage(ref msg);
            DispatchMessage(ref msg);
        }

        if (_hook != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hook);
            _hook = IntPtr.Zero;
        }
    }

    private static void StopHook()
    {
        _stopping = true;
        uint threadId = _hookThreadId;
        if (threadId != 0)
            PostThreadMessage(threadId, WM_APP_STOP, IntPtr.Zero, IntPtr.Zero);

        var thread = _hookThread;
        if (thread is not null && thread != Thread.CurrentThread)
            thread.Join(1500);

        _hookThread = null;
        _hookThreadId = 0;
        if (thread is null || !thread.IsAlive)
            _hookReady?.Dispose();
        _hookReady = null;

        // Last-resort cleanup if the hook thread did not exit in time.
        if (_hook != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hook);
            _hook = IntPtr.Zero;
        }
    }

    public void Stop()
    {
        StopHook();
        lock (Gate)
        {
            _singleTimer?.Dispose();
            _singleTimer = null;
            _modeTimer?.Dispose();
            _modeTimer = null;
            _pending = false;
        }
        if (IsMediaMode)
        {
            IsMediaMode = false;
            MediaModeChanged?.Invoke(false);
        }
        LogEvent("hook stopped");
    }

    public void SetMediaMode(bool enabled)
    {
        if (IsMediaMode == enabled) return;
        IsMediaMode = enabled;
        if (enabled)
        {
            ArmModeTimeout();
        }
        else
        {
            _modeTimer?.Dispose();
            _modeTimer = null;
        }
        LogEvent(enabled ? "media mode ON" : "media mode OFF");
        MediaModeChanged?.Invoke(enabled);
    }

    public void ToggleMediaMode() => SetMediaMode(!IsMediaMode);

    /// <summary>Re-arms the idle timeout after a settings change.</summary>
    public void RefreshModeTimeout()
    {
        _modeTimer?.Dispose();
        _modeTimer = null;
        if (IsMediaMode && AutoExitEnabled)
            ArmModeTimeout();
    }

    private static void ArmModeTimeout()
    {
        var router = _instance;
        if (router is null) return;
        _modeTimer?.Dispose();
        _modeTimer = null;
        if (!router.IsMediaMode || !router.AutoExitEnabled) return;

        int seconds = Math.Clamp(router.ModeTimeoutSeconds, 5, 3600);
        _modeTimer = new Timer(_ =>
        {
            if (router.IsMediaMode && router.AutoExitEnabled)
            {
                router.SetMediaMode(false);
                LogEvent("media mode timeout");
            }
        }, null, TimeSpan.FromSeconds(seconds), Timeout.InfiniteTimeSpan);
    }

    private static IntPtr Callback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            try
            {
                var info = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
                int message = (int)wParam;
                bool down = message is WM_KEYDOWN or WM_SYSKEYDOWN;
                bool up = message is WM_KEYUP or WM_SYSKEYUP;

                if (info.dwExtraInfo == Marker)
                    return CallNextHookEx(_hook, nCode, wParam, lParam);

                if (info.vkCode == VK_VOLUME_MUTE)
                {
                    if (down)
                    {
                        HandleMuteDown();
                        return (IntPtr)1;
                    }
                    if (up) return (IntPtr)1;
                }

                if ((info.vkCode == VK_VOLUME_UP || info.vkCode == VK_VOLUME_DOWN) &&
                    _instance?.IsMediaMode == true)
                {
                    if (down)
                        HandleRotation((int)info.vkCode);
                    if (down || up)
                        return (IntPtr)1;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Knob hook callback failed: {ex}");
            }
        }
        return CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    private static void HandleMuteDown()
    {
        var router = _instance;
        if (router is null) return;

        lock (Gate)
        {
            ArmModeTimeout();
            if (_pending)
            {
                _pending = false;
                _singleTimer?.Dispose();
                _singleTimer = null;
                router.ToggleMediaMode();
                return;
            }

            _pending = true;
            int window = Math.Clamp(router.DoublePressWindowMs, 150, 600);
            _singleTimer = new Timer(_ =>
            {
                bool media;
                lock (Gate)
                {
                    if (!_pending) return;
                    _pending = false;
                    _singleTimer?.Dispose();
                    _singleTimer = null;
                    media = router.IsMediaMode;
                }
                if (media)
                {
                    LogEvent("single press (media) -> play/pause");
                    SendKey(VK_MEDIA_PLAY_PAUSE);
                }
                else if (router.SinglePressMutes)
                {
                    LogEvent("single press -> mute");
                    SendKey(VK_VOLUME_MUTE);
                }
            }, null, window, Timeout.Infinite);
        }
    }

    private static void HandleRotation(int vk)
    {
        long now = Environment.TickCount64;
        if (now - Interlocked.Read(ref _lastTrackTick) < (_instance?.TrackDebounceMs ?? 180))
            return;
        Interlocked.Exchange(ref _lastTrackTick, now);

        int target = vk == VK_VOLUME_UP ? VK_MEDIA_NEXT_TRACK : VK_MEDIA_PREV_TRACK;
        ThreadPool.QueueUserWorkItem(_ => SendKey(target));
        ArmModeTimeout();
    }

    private static void SendKey(int vk)
    {
        var inputs = new INPUT[2];
        inputs[0].type = INPUT_KEYBOARD;
        inputs[0].U.ki = new KEYBDINPUT
        {
            wVk = (ushort)vk,
            dwFlags = KEYEVENTF_EXTENDEDKEY,
            dwExtraInfo = Marker,
        };
        inputs[1].type = INPUT_KEYBOARD;
        inputs[1].U.ki = new KEYBDINPUT
        {
            wVk = (ushort)vk,
            dwFlags = KEYEVENTF_EXTENDEDKEY | KEYEVENTF_KEYUP,
            dwExtraInfo = Marker,
        };
        uint sent = SendInput(2, inputs, Marshal.SizeOf<INPUT>());
        if (sent != 2)
            LogEvent($"SendInput vk=0x{vk:X2} failed (sent={sent}, error={Marshal.GetLastWin32Error()}, size={Marshal.SizeOf<INPUT>()})");
    }

    /// <summary>Queued so the hook callback never blocks on disk I/O.</summary>
    private static void LogEvent(string text)
    {
        try
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    var dir = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "K681Studio");
                    Directory.CreateDirectory(dir);
                    File.AppendAllText(Path.Combine(dir, "knob.log"),
                        $"{DateTimeOffset.Now:O} {text}\n");
                }
                catch { }
            });
        }
        catch { }
    }

    public void Dispose() => Stop();
}
