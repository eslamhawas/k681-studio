using System.Text.Json;
using System.Text.Json.Serialization;

namespace K681Studio.Core.Device;

public sealed class DeviceIdsConfig
{
    public int Vid { get; set; }
    public int Pid { get; set; }
}

public sealed class KeyDef
{
    public int K { get; set; }
    public string Label { get; set; } = "";
    public int Index { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int W { get; set; }
    public int H { get; set; }
    public int[] Action { get; set; } = Array.Empty<int>();

    [JsonIgnore] public bool IsVisible => W > 0 && H > 0;
    [JsonIgnore] public int Right => X + W;
    [JsonIgnore] public int Bottom => Y + H;
}

public sealed class FnBinding
{
    public int K { get; set; }
    public int[] Action { get; set; } = Array.Empty<int>();
}

public sealed class EffectDef
{
    public int Ui { get; set; }
    public string Name { get; set; } = "";
    public int Hw { get; set; }
    public int[] Flags { get; set; } = Array.Empty<int>();
    public int[] Raw { get; set; } = Array.Empty<int>();

    [JsonIgnore] public bool IsCustom => Ui == 19;
    [JsonIgnore] public bool IsOff => Ui == 20;
}

public sealed class K681Profile
{
    public string Model { get; set; } = "K681MG-RGB-PRO";
    public string DisplayName { get; set; } = "Redragon K681MG-RGB-PRO";
    public int IdentityByte { get; set; } = 0xBA;
    public DeviceIdsConfig Wired { get; set; } = new() { Vid = 0x258A, Pid = 0x010C };
    public DeviceIdsConfig Wireless { get; set; } = new() { Vid = 0x3554, Pid = 0xFA09 };
    public int LayerCount { get; set; } = 4;
    public int RgbSlots { get; set; } = 126;
    public int MatrixSlots { get; set; } = 126;
    public List<KeyDef> Keys { get; set; } = new();
    public List<FnBinding> Fn1 { get; set; } = new();
    public List<EffectDef> Effects { get; set; } = new();
    public int[] SleepUiSeconds { get; set; } = { 60, 90, 120, 180, 240, 300, 600, 900, 1200 };
    public int[] SleepHwValues { get; set; } = { 2, 3, 4, 6, 8, 10, 20, 30, 40 };

    [JsonIgnore]
    public IEnumerable<KeyDef> VisibleKeys => Keys.Where(k => k.IsVisible);

    public KeyDef? KeyByIndex(int index) => Keys.FirstOrDefault(k => k.Index == index);
    public KeyDef? KeyByK(int k) => Keys.FirstOrDefault(x => x.K == k);

    public EffectDef? EffectByUi(int ui) => Effects.FirstOrDefault(e => e.Ui == ui);

    public double LayoutWidth => VisibleKeys.Select(k => (double)k.Right).DefaultIfEmpty(1).Max();
    public double LayoutHeight => VisibleKeys.Select(k => (double)k.Bottom).DefaultIfEmpty(1).Max();

    public static K681Profile Load()
    {
        using var stream = typeof(K681Profile).Assembly.GetManifestResourceStream("K681Studio.Core.Device.k681-profile.json")
            ?? throw new InvalidOperationException("Embedded k681-profile.json is missing.");
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
        };
        return JsonSerializer.Deserialize<K681Profile>(stream, options)
            ?? throw new InvalidOperationException("Could not parse k681-profile.json.");
    }
}
