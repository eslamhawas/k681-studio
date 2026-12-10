using K681Studio.Core.Device;
using K681Studio.Core.Hid;
using K681Studio.Probe;

if (args.Contains("--listen"))
{
    KeyLogger.Run(25);
    return 0;
}

bool trace = args.Contains("--trace");
bool scan = args.Contains("--scan");
bool writeTest = args.Contains("--write-test");
bool powerScan = args.Contains("--power-scan");
bool macroScan = args.Contains("--macro");
bool writeMatrixTest = args.Contains("--write-matrix-test");
bool writeRgbTest = args.Contains("--write-rgb-test");
string? setEffectArg = args.FirstOrDefault(a => a.StartsWith("--set-effect=", StringComparison.OrdinalIgnoreCase));
bool forceWireless = args.Contains("--wireless");
bool forceWired = args.Contains("--wired");

string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
string captureDir = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "captures", stamp);
captureDir = Path.GetFullPath(captureDir);
Directory.CreateDirectory(captureDir);

Console.WriteLine("K681 Studio — read-only protocol probe");
Console.WriteLine("======================================");
Console.WriteLine($"Time:    {DateTimeOffset.Now:O}");
Console.WriteLine($"Capture: {captureDir}");
Console.WriteLine();

var wired = forceWireless ? null : DeviceDiscovery.FindWired();
var wireless = wired is null && !forceWired ? DeviceDiscovery.FindWireless() : null;

if (wired is null && wireless is null)
{
    Console.WriteLine("No K681 device found.");
    Console.WriteLine("  - wired:    VID 258A PID 010C (feature report length 520)");
    Console.WriteLine("  - wireless: VID 3554 PID FA09 (20-byte vendor collection)");
    return 1;
}

var found = wired ?? wireless!;
Console.WriteLine($"Using {found.Link.Kind} link: {found.Detail}");
Console.WriteLine($"  path    = {found.Link.DevicePath}");
Console.WriteLine($"  product = {found.Link.ProductName}");

if (trace && found.Link.Kind == "wireless")
{
    found.Link.Trace = line =>
    {
        Console.WriteLine($"  [trace] {line}");
        File.AppendAllText(Path.Combine(captureDir, "packets.log"), line + Environment.NewLine);
    };
}
Console.WriteLine();

using var link = found.Link;

var identity = link.Identity();
Save("identity", identity);
Console.WriteLine($"identity: {Convert.ToHexString(identity)}");

try
{
    var (pct, flags) = link.Power();
    Console.WriteLine($"power: percent={(pct < 0 ? "unknown" : pct)} flags=0x{flags:X2}");
}
catch (Exception ex)
{
    Console.WriteLine($"power: FAILED — {ex.Message}");
}
Console.WriteLine();

try
{
    var page = link.ReadConfigPage();
    Save("config-page", page);
    ParsePage(page);
}
catch (Exception ex)
{
    Console.WriteLine($"config-page: FAILED — {ex.Message}");
}
Console.WriteLine();

int layers = link.Kind == "wired" ? 4 : 1;
for (int layer = 0; layer < layers; layer++)
{
    try
    {
        var matrix = link.ReadMatrix(layer);
        Save($"matrix-L{layer}", matrix);
        Console.WriteLine($"matrix L{layer}: {matrix.Length} bytes");
        DumpMatrix(matrix);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"matrix L{layer}: FAILED — {ex.Message}");
    }
    Console.WriteLine();
}

try
{
    var rgb = link.ReadRgbPlanes();
    Save("rgb-planes", rgb);
    Console.WriteLine($"rgb-table: {rgb.Length} bytes (slots={(rgb.Length % 3 == 0 ? rgb.Length / 3 : -1)})");
    DumpRgb(rgb);
}
catch (Exception ex)
{
    Console.WriteLine($"rgb-table: FAILED — {ex.Message}");
}

if (scan && link.Kind == "wireless")
{
    Console.WriteLine();
    Console.WriteLine("wireless diagnostic reads:");
    foreach (byte cmd in new byte[] { 0x43, 0x49, 0x48, 0x45, 0x46, 0x47, 0x40, 0x4A })
    {
        var data = TryRead(link, cmd);
        Console.WriteLine($"  cmd 0x{cmd:X2}: {data.Length} bytes{(data.Length > 0 ? " — " + Convert.ToHexString(data.AsSpan(0, Math.Min(32, data.Length))) : "")}");
        if (data.Length > 0) Save($"debug-0x{cmd:X2}", data);
    }
}

if (powerScan)
{
    Console.WriteLine();
    Console.WriteLine("POWER SCAN (0x87 params 0..5)");
    for (byte param = 0; param <= 5; param++)
    {
        try
        {
            var data = link.DebugReadParam(0x87, param, 4);
            Console.WriteLine($"  param {param}: {data.Length} bytes — {Convert.ToHexString(data)}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"  param {param}: FAILED — {ex.Message}");
        }
    }
}

if (macroScan)
{
    Console.WriteLine();
    Console.WriteLine("MACRO BANK");
    try
    {
        var bank = link.ReadMacroBank();
        Save("macro-bank", bank);
        Console.WriteLine($"  length = {bank.Length}");
        Console.WriteLine($"  head   = {Convert.ToHexString(bank.AsSpan(0, Math.Min(64, bank.Length)))}");
        if (bank.Length >= 0x1000)
            Console.WriteLine($"  @4096  = {Convert.ToHexString(bank.AsSpan(0x1000, Math.Min(64, bank.Length - 0x1000)))}");
        int nonZero = bank.Count(b => b != 0);
        Console.WriteLine($"  nonzero bytes = {nonZero}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"  FAILED — {ex.Message}");
    }
}

if (writeMatrixTest)
{
    Console.WriteLine();
    Console.WriteLine("WRITE TEST (matrix L0 key A -> B)");
    if (link.Kind != "wired")
    {
        Console.WriteLine("  SKIPPED: connect the USB cable (2.4G is read-only).");
    }
    else
    {
        var profile = K681Profile.Load();
        using var device = new K681Device(link, profile);
        var backupDir = device.Backup();
        Console.WriteLine($"  snapshot: {backupDir}");
        var before = device.ReadMatrix(0);
        int off = 9 * 4;
        var original = before.AsSpan(off, 4).ToArray();
        var target = new byte[] { 0, 0, 0, 0x05 }; // B
        Console.WriteLine($"  before idx 9 = {Convert.ToHexString(original)}; target = {Convert.ToHexString(target)}");
        target.CopyTo(before, off);
        device.WriteMatrix(0, before);
        var after = device.ReadMatrix(0);
        Console.WriteLine($"  after  idx 9 = {Convert.ToHexString(after.AsSpan(off, 4))} ({(after.AsSpan(off, 4).SequenceEqual(target) ? "OK" : "MISMATCH")})");

        var restore = device.ReadMatrix(0);
        original.CopyTo(restore, off);
        device.WriteMatrix(0, restore);
        var restored = device.ReadMatrix(0);
        Console.WriteLine($"  restored idx 9 = {Convert.ToHexString(restored.AsSpan(off, 4))} ({(restored.AsSpan(off, 4).SequenceEqual(original) ? "OK" : "MISMATCH")})");
    }
}

if (writeRgbTest)
{
    Console.WriteLine();
    Console.WriteLine("WRITE TEST (RGB slot 0 -> green)");
    if (link.Kind != "wired")
    {
        Console.WriteLine("  SKIPPED: connect the USB cable (2.4G is read-only).");
    }
    else
    {
        var profile = K681Profile.Load();
        using var device = new K681Device(link, profile);
        var backupDir = device.Backup();
        Console.WriteLine($"  snapshot: {backupDir}");
        var before = device.ReadRgb();
        var original = before[0];
        var target = new RgbColor(0, 255, 0);
        Console.WriteLine($"  before slot 0 = {original.ToHex()}; target = {target.ToHex()}");
        before[0] = target;
        device.WriteRgb(before);
        var after = device.ReadRgb();
        Console.WriteLine($"  after  slot 0 = {after[0].ToHex()} ({(after[0] == target ? "OK" : "MISMATCH")})");

        var restore = device.ReadRgb();
        restore[0] = original;
        device.WriteRgb(restore);
        var restored = device.ReadRgb();
        Console.WriteLine($"  restored slot 0 = {restored[0].ToHex()} ({(restored[0] == original ? "OK" : "MISMATCH")})");
    }
}

if (setEffectArg is not null && int.TryParse(setEffectArg.Split('=')[1], out int effectUi))
{
    Console.WriteLine();
    Console.WriteLine($"SET EFFECT {effectUi}");
    var profile = K681Profile.Load();
    using var device = new K681Device(link, profile);
    device.SetEffect(effectUi);
    var page = device.ReadPage();
    Console.WriteLine($"  device effect = {page.Effect} (custom={page.CustomFlag})");
}

if (writeTest)
{
    Console.WriteLine();
    Console.WriteLine("WRITE TEST (config page sleep field)");
    var profile = K681Profile.Load();
    using var device = new K681Device(link, profile);
    device.RefreshBasic();
    var beforePage = device.ReadPage();
    var originalSleep = beforePage.SleepHw;
    var targetSleep = originalSleep == 6 ? 8 : 6;
    Console.WriteLine($"  original sleep hw = {originalSleep}, target = {targetSleep}");

    var backupDir = device.Backup();
    Console.WriteLine($"  snapshot: {backupDir}");

    beforePage.SetSleepHw(targetSleep);
    device.WritePage(beforePage);
    var after = device.ReadPage();
    Console.WriteLine($"  after write sleep hw = {after.SleepHw} ({(after.SleepHw == targetSleep ? "OK" : "MISMATCH")})");

    var restore = device.ReadPage();
    restore.SetSleepHw(originalSleep);
    device.WritePage(restore);
    var restored = device.ReadPage();
    Console.WriteLine($"  restored sleep hw = {restored.SleepHw} ({(restored.SleepHw == originalSleep ? "OK" : "MISMATCH")})");
}

return 0;

byte[] TryRead(IKbdLink l, byte cmd)
{
    try
    {
        var data = l.DebugRead(cmd);
        return data;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"  cmd 0x{cmd:X2}: FAILED — {ex.Message}");
        return Array.Empty<byte>();
    }
}

void Save(string name, byte[] data)
{
    if (data.Length == 0) return;
    File.WriteAllBytes(Path.Combine(captureDir, name + ".bin"), data);
    File.WriteAllText(Path.Combine(captureDir, name + ".hex"), Convert.ToHexString(data));
}

static void ParsePage(byte[] page)
{
    if (page.Length < DeviceIds.ConfigPageLength)
        return;

    Console.WriteLine($"  marker          = {page[^2]:X2} {page[^1]:X2} ({(page[^2] == 0x5A && page[^1] == 0xA5 ? "valid" : "INVALID")})");
    Console.WriteLine($"  custom flag 0x09= {page[0x09]}");
    Console.WriteLine($"  effect     0x0A= {page[0x0A]}");
    Console.WriteLine($"  sleep      0x18= {page[0x18]}");
    Console.WriteLine($"  custom br  0x75= {page[0x75]}");
    Console.WriteLine("  effect slots 0x3A:");
    for (int i = 0; i < 19; i++)
    {
        int off = 0x3A + i * 2;
        if (off + 1 >= page.Length - 2) break;
        byte light = page[off];
        byte packed = page[off + 1];
        Console.WriteLine($"    slot {i + 1,2}: light={light,3} packed=0x{packed:X2} speed={(packed >> 4) & 0x0F} color={packed & 0x0F}");
    }
}

static void DumpMatrix(byte[] matrix)
{
    int sentinel = -1;
    for (int i = 0; i + 3 < matrix.Length; i += 4)
    {
        if (matrix[i] == 0x00 && matrix[i + 1] == 0x00 && matrix[i + 2] == 0x5A && matrix[i + 3] == 0xA5)
        {
            sentinel = i / 4;
            break;
        }
    }

    Console.WriteLine($"  bytes mod 4     = {matrix.Length % 4}");
    Console.WriteLine($"  sentinel slot   = {(sentinel >= 0 ? sentinel : -1)}");
    for (int i = 0; i < Math.Min(120, matrix.Length / 4); i++)
    {
        var rec = matrix.AsSpan(i * 4, 4);
        if (rec.SequenceEqual(new byte[] { 0, 0, 0, 0 }))
            continue;
        Console.WriteLine($"    idx {i,3}: {Convert.ToHexString(rec)}");
    }
}

static void DumpRgb(byte[] rgb)
{
    if (rgb.Length % 3 != 0)
    {
        Console.WriteLine("  length is not divisible by 3; not a plane table?");
        return;
    }

    int slots = rgb.Length / 3;
    int shown = 0;
    for (int i = 0; i < slots && shown < 40; i++)
    {
        byte r = rgb[i], g = rgb[slots + i], b = rgb[slots * 2 + i];
        if (r == 0 && g == 0 && b == 0) continue;
        Console.WriteLine($"    slot {i,3}: #{r:X2}{g:X2}{b:X2}");
        shown++;
    }
    if (shown == 0) Console.WriteLine("  (all slots are black)");
}
