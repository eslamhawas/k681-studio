using System.Text;

namespace K681Studio.Core.Device;

public sealed class MacroStep
{
    public int Kind { get; set; } // 0 key, 1 modifier, 2 mouse, 3 X, 4 Y, 5 wheel
    public int DelayMs { get; set; }
    public bool Press { get; set; } = true;
    public int Usage { get; set; }

    public string KeyName => HidTables.KeyName(Usage);
    public string KindName => Kind == 0 ? (Press ? "Press" : "Release") : $"Type {Kind}";
    public MacroStep Clone() => new() { Kind = Kind, DelayMs = DelayMs, Press = Press, Usage = Usage };
}

public sealed class MacroDefinition
{
    public string Name { get; set; } = "New macro";
    public List<MacroStep> Steps { get; set; } = new();
    public MacroDefinition Clone() => new() { Name = Name, Steps = Steps.Select(s => s.Clone()).ToList() };
}

/// <summary>
/// The keyboard macro bank is a 4-byte little-endian directory
/// [offset][length] per macro, followed by records:
/// [u8 nameLengthBytes][UTF-16LE name][4-byte steps].
/// The 8051 helper code lives at bank offset 4096 and must be preserved;
/// only the directory + records (the returned blob) are written.
/// </summary>
public static class MacroBank
{
    public const int MaxBytes = 0x2800;
    public const int NameMaxChars = 30;

    public static byte[] Build(IReadOnlyList<MacroDefinition> macros)
    {
        if (macros.Count == 0) return Array.Empty<byte>();
        int header = macros.Count * 4;
        var records = new List<byte[]>(macros.Count);
        int offset = header;

        foreach (var macro in macros)
        {
            string name = macro.Name.Length > NameMaxChars ? macro.Name[..NameMaxChars] : macro.Name;
            byte[] nameBytes = Encoding.Unicode.GetBytes(name);
            var rec = new List<byte>(1 + nameBytes.Length + macro.Steps.Count * 4);
            rec.Add((byte)nameBytes.Length);
            rec.AddRange(nameBytes);
            foreach (var step in macro.Steps)
                rec.AddRange(EncodeStep(step));
            records.Add(rec.ToArray());
            offset += rec.Count;
        }

        if (offset > MaxBytes)
            throw new InvalidOperationException($"Macro bank is {offset} bytes; the firmware limit is {MaxBytes}.");

        var blob = new byte[offset];
        offset = header;
        for (int i = 0; i < macros.Count; i++)
        {
            int len = records[i].Length;
            blob[i * 4] = (byte)(offset & 0xFF);
            blob[i * 4 + 1] = (byte)(offset >> 8);
            blob[i * 4 + 2] = (byte)(len & 0xFF);
            blob[i * 4 + 3] = (byte)(len >> 8);
            records[i].CopyTo(blob, offset);
            offset += len;
        }
        return blob;
    }

    public static List<MacroDefinition> Parse(ReadOnlySpan<byte> bank)
    {
        var result = new List<MacroDefinition>();
        for (int i = 0; i + 4 <= bank.Length; i += 4)
        {
            int offset = bank[i] | (bank[i + 1] << 8);
            int length = bank[i + 2] | (bank[i + 3] << 8);
            if (offset < 4 || length == 0 || offset + length > bank.Length)
                break;

            var rec = bank.Slice(offset, length);
            int nameLength = rec[0];
            if (1 + nameLength > rec.Length) break;
            string name = Encoding.Unicode.GetString(rec.Slice(1, nameLength));
            var macro = new MacroDefinition { Name = string.IsNullOrWhiteSpace(name) ? $"Macro {result.Count + 1}" : name };
            for (int j = 1 + nameLength; j + 3 < rec.Length; j += 4)
                macro.Steps.Add(DecodeStep(rec.Slice(j, 4)));
            result.Add(macro);
            if (i + 4 >= offset) break; // directory ends where records begin
        }
        return result;
    }

    public static byte[] EncodeStep(MacroStep step)
    {
        int delay = Math.Clamp(step.DelayMs, 0, 0xFFFFF);
        int b0 = ((delay >> 16) & 0x0F) | ((step.Kind & 0x07) << 4);
        if (step.Press && step.Kind is not (3 or 4 or 5))
            b0 |= 0x80;
        return new byte[]
        {
            (byte)b0,
            (byte)((delay >> 8) & 0xFF),
            (byte)(delay & 0xFF),
            (byte)(step.Usage & 0xFF),
        };
    }

    public static MacroStep DecodeStep(ReadOnlySpan<byte> b)
    {
        if (b.Length < 4) throw new ArgumentException("Macro step must be 4 bytes.");
        int kind = (b[0] >> 4) & 0x07;
        int delay = ((b[0] & 0x0F) << 16) | (b[1] << 8) | b[2];
        return new MacroStep
        {
            Kind = kind,
            DelayMs = delay,
            Press = (b[0] & 0x80) != 0,
            Usage = b[3],
        };
    }
}
