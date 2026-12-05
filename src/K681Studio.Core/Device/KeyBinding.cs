namespace K681Studio.Core.Device;

public enum BindingKind
{
    Empty = 0,
    Key = 1,
    Combo = 2,
    Modifier = 3,
    Consumer = 4,
    Command = 5,
    Macro = 6,
    Mouse = 7,
    Builtin = 8,
    Fn = 9,
    Unknown = 10,
}

/// <summary>
/// Decodes/encodes the 4-byte matrix records used by the BYCOMBO/3632 firmware.
/// Layout: [b0][b1][b2][b3].
/// </summary>
public sealed record KeyBinding(
    BindingKind Kind,
    int Usage = 0,
    int Modifiers = 0,
    int Command = 0,
    int MacroSlot = 0,
    int MouseMask = 0,
    int Group = 0,
    byte Raw0 = 0,
    byte Raw1 = 0,
    byte Raw2 = 0,
    byte Raw3 = 0)
{
    public static KeyBinding Empty => new(BindingKind.Empty);

    public static KeyBinding Decode(ReadOnlySpan<byte> rec)
    {
        if (rec.Length < 4) return new(BindingKind.Empty);
        byte b0 = rec[0], b1 = rec[1], b2 = rec[2], b3 = rec[3];
        if (b0 == 0 && b1 == 0 && b2 == 0 && b3 == 0)
            return Empty;
        if (b0 == 0x00 && b1 == 0x00 && b2 == 0x5A && b3 == 0xA5)
            return new(BindingKind.Empty); // sentinel
        if (b0 == 0x00)
        {
            if (b3 == 0 && b1 != 0)
                return new(BindingKind.Modifier, Modifiers: b1, Raw0: b0, Raw1: b1, Raw2: b2, Raw3: b3);
            return b1 != 0
                ? new(BindingKind.Combo, Usage: b3, Modifiers: b1, Raw0: b0, Raw1: b1, Raw2: b2, Raw3: b3)
                : new(BindingKind.Key, Usage: b3, Raw0: b0, Raw1: b1, Raw2: b2, Raw3: b3);
        }
        if (b0 == 0x01)
            return new(BindingKind.Command, Command: b1, Raw0: b0, Raw1: b1, Raw2: b2, Raw3: b3);
        if (b0 == 0x02)
            return new(BindingKind.Consumer, Usage: (b2 << 8) | b3, Raw0: b0, Raw1: b1, Raw2: b2, Raw3: b3);
        if (b0 == 0x03)
            return new(BindingKind.Macro, MacroSlot: b3 + 1, Raw0: b0, Raw1: b1, Raw2: b2, Raw3: b3);
        if (b0 == 0x05)
            return new(BindingKind.Mouse, MouseMask: b1, Raw0: b0, Raw1: b1, Raw2: b2, Raw3: b3);
        if (b0 == 0x0D)
            return new(BindingKind.Fn, Raw0: b0, Raw1: b1, Raw2: b2, Raw3: b3);
        if (b0 is 0x07 or 0x08)
            return new(BindingKind.Builtin, Group: b0, Raw0: b0, Raw1: b1, Raw2: b2, Raw3: b3);
        return new(BindingKind.Unknown, Raw0: b0, Raw1: b1, Raw2: b2, Raw3: b3);
    }

    public byte[] Encode() => Kind switch
    {
        BindingKind.Empty => new byte[4],
        BindingKind.Key => new byte[] { 0, 0, 0, (byte)Usage },
        BindingKind.Combo => new byte[] { 0, (byte)Modifiers, 0, (byte)Usage },
        BindingKind.Modifier => new byte[] { 0, (byte)Modifiers, 0, 0 },
        BindingKind.Consumer => new byte[] { 2, 0, (byte)(Usage >> 8), (byte)Usage },
        BindingKind.Command => new byte[] { 1, (byte)Command, 0, 0 },
        BindingKind.Macro => new byte[] { 3, 1, 1, (byte)(MacroSlot - 1) },
        BindingKind.Mouse => new byte[] { 5, (byte)MouseMask, 0, 0 },
        BindingKind.Fn => new byte[] { 0x0D, 0, 0, 0 },
        BindingKind.Builtin when Group == 7 => new byte[] { 7, 0, 0, Raw3 },
        BindingKind.Builtin => new byte[] { 8, Raw1, Raw2, Raw3 },
        _ => new byte[] { Raw0, Raw1, Raw2, Raw3 },
    };

    public string DisplayName => Kind switch
    {
        BindingKind.Empty => "No function",
        BindingKind.Key => HidTables.KeyName(Usage),
        BindingKind.Combo => HidTables.ComboName(Modifiers, Usage),
        BindingKind.Modifier => HidTables.ModifierName(Modifiers),
        BindingKind.Consumer => HidTables.ConsumerName(Usage),
        BindingKind.Command => HidTables.CommandName(Command),
        BindingKind.Macro => $"Macro {MacroSlot}",
        BindingKind.Mouse => MouseMask switch
        {
            0x01 => "Mouse Left",
            0x02 => "Mouse Right",
            0x04 => "Mouse Middle",
            _ => $"Mouse 0x{MouseMask:X2}",
        },
        BindingKind.Builtin => HidTables.BuiltinName(Group, Raw1, Raw2, Raw3),
        BindingKind.Fn => "Fn",
        _ => $"0x{Raw0:X2}{Raw1:X2}{Raw2:X2}{Raw3:X2}",
    };
}
