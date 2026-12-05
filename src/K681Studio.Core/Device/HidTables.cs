namespace K681Studio.Core.Device;

public static class HidTables
{
    private static readonly Dictionary<int, string> Keyboard = new()
    {
        [0x04] = "A", [0x05] = "B", [0x06] = "C", [0x07] = "D", [0x08] = "E", [0x09] = "F",
        [0x0A] = "G", [0x0B] = "H", [0x0C] = "I", [0x0D] = "J", [0x0E] = "K", [0x0F] = "L",
        [0x10] = "M", [0x11] = "N", [0x12] = "O", [0x13] = "P", [0x14] = "Q", [0x15] = "R",
        [0x16] = "S", [0x17] = "T", [0x18] = "U", [0x19] = "V", [0x1A] = "W", [0x1B] = "X",
        [0x1C] = "Y", [0x1D] = "Z",
        [0x1E] = "1", [0x1F] = "2", [0x20] = "3", [0x21] = "4", [0x22] = "5", [0x23] = "6",
        [0x24] = "7", [0x25] = "8", [0x26] = "9", [0x27] = "0",
        [0x28] = "Enter", [0x29] = "Esc", [0x2A] = "Backspace", [0x2B] = "Tab", [0x2C] = "Space",
        [0x2D] = "-", [0x2E] = "=", [0x2F] = "[", [0x30] = "]", [0x31] = "\\", [0x32] = "Non-US #",
        [0x33] = ";", [0x34] = "'", [0x35] = "`", [0x36] = ",", [0x37] = ".", [0x38] = "/",
        [0x39] = "CapsLock", [0x3A] = "F1", [0x3B] = "F2", [0x3C] = "F3", [0x3D] = "F4",
        [0x3E] = "F5", [0x3F] = "F6", [0x40] = "F7", [0x41] = "F8", [0x42] = "F9", [0x43] = "F10",
        [0x44] = "F11", [0x45] = "F12", [0x46] = "PrintScreen", [0x47] = "ScrollLock", [0x48] = "Pause",
        [0x49] = "Insert", [0x4A] = "Home", [0x4B] = "PageUp", [0x4C] = "Delete", [0x4D] = "End",
        [0x4E] = "PageDown", [0x4F] = "Right", [0x50] = "Left", [0x51] = "Down", [0x52] = "Up",
        [0x53] = "NumLock", [0x54] = "Num /", [0x55] = "Num *", [0x56] = "Num -", [0x57] = "Num +",
        [0x58] = "Num Enter", [0x59] = "Num 1", [0x5A] = "Num 2", [0x5B] = "Num 3",
        [0x5C] = "Num 4", [0x5D] = "Num 5", [0x5E] = "Num 6", [0x5F] = "Num 7",
        [0x60] = "Num 8", [0x61] = "Num 9", [0x62] = "Num 0", [0x63] = "Num .", [0x64] = "Non-US \\",
        [0x65] = "Application", [0x66] = "Power", [0x67] = "Num =",
        [0x68] = "F13", [0x69] = "F14", [0x6A] = "F15", [0x6B] = "F16", [0x6C] = "F17",
        [0x6D] = "F18", [0x6E] = "F19", [0x6F] = "F20", [0x70] = "F21", [0x71] = "F22",
        [0x72] = "F23", [0x73] = "F24",
        [0xE0] = "Left Ctrl", [0xE1] = "Left Shift", [0xE2] = "Left Alt", [0xE3] = "Left Win",
        [0xE4] = "Right Ctrl", [0xE5] = "Right Shift", [0xE6] = "Right Alt", [0xE7] = "Right Win",
        [0xFA] = "Fn",
    };

    private static readonly Dictionary<int, string> Consumer = new()
    {
        [0x006F] = "Brightness +", [0x0070] = "Brightness -", [0x0071] = "Auto Brightness",
        [0x00E9] = "Volume +", [0x00EA] = "Volume -", [0x00E2] = "Mute",
        [0x00B5] = "Next Track", [0x00B6] = "Previous Track", [0x00CD] = "Play / Pause",
        [0x00B7] = "Stop", [0x00B3] = "Fast Forward", [0x00B4] = "Rewind",
        [0x018A] = "Email", [0x0192] = "Calculator", [0x0194] = "My Computer",
        [0x0196] = "Media Player", [0x0197] = "Browser", [0x019C] = "Favorites",
        [0x0221] = "Search", [0x0223] = "Home", [0x0224] = "Back", [0x0225] = "Forward",
        [0x0227] = "Refresh", [0x0183] = "Settings", [0x0181] = "New", [0x0182] = "Open",
        [0x0184] = "Exit", [0x0185] = "Help", [0x0186] = "File", [0x0187] = "Edit",
        [0x0188] = "View", [0x0189] = "Print", [0x018B] = "Undo", [0x018C] = "Cut",
        [0x018D] = "Copy", [0x018E] = "Paste", [0x018F] = "Select All", [0x0190] = "Find",
        [0x0191] = "Save As", [0x0067] = "Find", [0x0068] = "Scroll Up", [0x0069] = "Scroll Down",
        [0x00E0] = "Volume", [0x00E5] = "Volume Restore", [0x00E7] = "Mute (alt)",
        [0x00B0] = "Play", [0x00B1] = "Pause", [0x00CF] = "Media Select",
    };

    private static readonly Dictionary<int, string> Commands = new()
    {
        [1] = "Close Window", [2] = "Lock Computer", [3] = "Run", [4] = "Show Desktop",
        [5] = "Zoom In", [6] = "Zoom Out", [7] = "Task Manager", [8] = "Undo",
        [9] = "Save", [10] = "Command 10", [11] = "Lock Win", [12] = "Lock Keyboard",
        [13] = "Reset Keyboard",
    };

    private static readonly Dictionary<int, string> Builtin7 = new()
    {
        [0x01] = "Lock Win", [0x04] = "Factory Reset", [0x05] = "Bluetooth 1", [0x06] = "Bluetooth 2",
        [0x07] = "Bluetooth 3", [0x08] = "2.4G Channel", [0x0A] = "Game Mode", [0x0C] = "Show Battery",
        [0x18] = "Windows Mode", [0x19] = "Android Mode", [0x1A] = "macOS Mode", [0x1B] = "Linux Mode",
        [0x1D] = "Knob / Mode Key",
    };

    private static readonly Dictionary<(int, int, int), string> Builtin8 = new()
    {
        [(2, 0, 0)] = "Next Effect", [(2, 0, 2)] = "Effect Direction",
        [(3, 1, 0)] = "Brightness +", [(3, 2, 0)] = "Brightness -", [(3, 0, 2)] = "Brightness Reset",
        [(4, 1, 0)] = "Speed +", [(4, 2, 0)] = "Speed -", [(4, 0, 2)] = "Speed Reset",
    };

    private static readonly (int Bit, string Name)[] ModifierBits =
    {
        (0x01, "Ctrl"), (0x02, "Shift"), (0x04, "Alt"), (0x08, "Win"),
        (0x10, "Right Ctrl"), (0x20, "Right Shift"), (0x40, "Right Alt"),
    };

    public static string KeyName(int usage) =>
        Keyboard.TryGetValue(usage, out var name) ? name : $"Key 0x{usage:X2}";

    public static string ConsumerName(int usage) =>
        Consumer.TryGetValue(usage, out var name) ? name : $"Media 0x{usage:X2}";

    public static string CommandName(int command) =>
        Commands.TryGetValue(command, out var name) ? name : $"Command {command}";

    public static string BuiltinName(int group, int b1, int b2, int b3) =>
        group == 7
            ? (Builtin7.TryGetValue(b3, out var n7) ? n7 : $"Builtin 7-{b3:X2}")
            : (Builtin8.TryGetValue((b1, b2, b3), out var n8) ? n8 : $"Builtin 8-{b1}-{b2}-{b3}");

    public static string ModifierName(int mask)
    {
        var parts = ModifierBits.Where(m => (mask & m.Bit) != 0).Select(m => m.Name).ToList();
        return parts.Count == 0 ? "Modifier" : string.Join(" + ", parts);
    }

    public static string ComboName(int mask, int usage)
    {
        var parts = ModifierBits.Where(m => (mask & m.Bit) != 0).Select(m => m.Name).ToList();
        parts.Add(KeyName(usage));
        return string.Join(" + ", parts);
    }

    public static IReadOnlyList<(int Bit, string Name)> Modifiers => ModifierBits;
    public static IEnumerable<int> ConsumerUsages => Consumer.Keys.OrderBy(x => x);
    public static IEnumerable<int> KeyboardUsages => Keyboard.Keys.Where(x => x >= 0x04 && x <= 0xE7).OrderBy(x => x);
}
