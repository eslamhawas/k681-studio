using K681Studio.Core.Device;

namespace K681Studio.Tests;

public class ProfileTests
{
    [Fact]
    public void Profile_Loads_WithExpectedShape()
    {
        var profile = K681Profile.Load();
        Assert.Equal("K681MG-RGB-PRO", profile.Model);
        Assert.Equal(4, profile.LayerCount);
        Assert.Equal(126, profile.RgbSlots);
        Assert.Equal(82, profile.Keys.Count);
        Assert.Equal(81, profile.VisibleKeys.Count());
        Assert.Equal(20, profile.Effects.Count);
        Assert.Equal(0, profile.KeyByK(1)!.Index);
        Assert.Equal(90, profile.KeyByK(82)!.Index);
        Assert.False(profile.KeyByK(82)!.IsVisible);
    }

    [Fact]
    public void Profile_EffectTable_MatchesKbIni()
    {
        var profile = K681Profile.Load();
        Assert.Equal(1, profile.EffectByUi(1)!.Hw);
        Assert.Equal(7, profile.EffectByUi(11)!.Hw);
        Assert.Equal(29, profile.EffectByUi(18)!.Hw);
        Assert.True(profile.EffectByUi(19)!.IsCustom);
        Assert.True(profile.EffectByUi(20)!.IsOff);
    }
}

public class RgbPlaneTests
{
    [Fact]
    public void Planes_RoundTrip()
    {
        int slots = 126;
        var colors = Enumerable.Range(0, slots)
            .Select(i => new RgbColor((byte)i, (byte)(255 - i), (byte)(i * 2)))
            .ToArray();
        var planes = RgbPlanes.ToPlanes(colors);
        Assert.Equal(slots * 3, planes.Length);
        var back = RgbPlanes.FromPlanes(planes, slots);
        Assert.Equal(colors, back);
    }

    [Fact]
    public void Planes_AreNotInterleaved()
    {
        var colors = new[] { new RgbColor(1, 2, 3), new RgbColor(4, 5, 6) };
        var planes = RgbPlanes.ToPlanes(colors);
        Assert.Equal(new byte[] { 1, 4, 2, 5, 3, 6 }, planes);
    }
}

public class ConfigPageTests
{
    private static ConfigPage MakePage(int effect = 11, int light = 4, int speed = 4, int color = 7)
    {
        var raw = new byte[128];
        raw[0x09] = 0;
        raw[0x0A] = (byte)effect;
        raw[0x18] = 6;
        raw[0x75] = 4;
        for (int i = 0; i < 19; i++)
        {
            raw[0x3A + i * 2] = (byte)light;
            raw[0x3A + i * 2 + 1] = (byte)((speed << 4) | color);
        }
        raw[0x7E] = 0x5A;
        raw[0x7F] = 0xA5;
        return ConfigPage.From(raw);
    }

    [Fact]
    public void Parses_Known_Offsets()
    {
        var page = MakePage();
        Assert.True(page.HasMarker);
        Assert.Equal(11, page.Effect);
        Assert.Equal(6, page.SleepHw);
        Assert.Equal(4, page.CustomBrightness);
        var slot = page.Slot(11);
        Assert.Equal(4, slot.Light);
        Assert.Equal(4, slot.Speed);
        Assert.Equal(7, slot.Color);
        Assert.Equal((4, 4, 7), page.CurrentLighting());
    }

    [Fact]
    public void CustomFlag_Changes_CurrentLighting()
    {
        var page = MakePage();
        page.SetCustomFlag(true);
        page.SetEffect(19);
        page.SetCustomBrightness(9);
        Assert.Equal(ConfigPage.MaxBrightness, page.CustomBrightness);
        Assert.Equal((4, 4, 7), page.CurrentLighting());
    }

    [Fact]
    public void Brightness_Clamps_To_Four()
    {
        var page = MakePage();
        page.SetCustomBrightness(9);
        Assert.Equal(4, page.CustomBrightness);

        page.SetSlot(3, page.Slot(3).WithLight(9));
        Assert.Equal(4, page.Slot(3).Light);

        page.SetSlot(3, new EffectSlot(9, 0x47));
        Assert.Equal(4, page.Slot(3).Light);

        var raw = new byte[128];
        raw[0x3A] = 9;
        raw[0x75] = 9;
        raw[0x7E] = 0x5A;
        raw[0x7F] = 0xA5;
        var normalized = ConfigPage.From(raw);
        Assert.Equal(4, normalized.Slot(1).Light);
        Assert.Equal(4, normalized.CustomBrightness);
    }

    [Fact]
    public void Slot_Edits_Preserve_Other_Nibble()
    {
        var page = MakePage();
        var slot = page.Slot(3).WithSpeed(2).WithColor(3);
        page.SetSlot(3, slot);
        Assert.Equal(2, page.Slot(3).Speed);
        Assert.Equal(3, page.Slot(3).Color);
    }
}

public class KeyBindingTests
{
    [Fact]
    public void Decodes_Plain_Key()
    {
        var b = KeyBinding.Decode(new byte[] { 0, 0, 0, 0x29 });
        Assert.Equal(BindingKind.Key, b.Kind);
        Assert.Equal(0x29, b.Usage);
        Assert.Equal("Esc", b.DisplayName);
        Assert.Equal(new byte[] { 0, 0, 0, 0x29 }, b.Encode());
    }

    [Fact]
    public void Decodes_Modifier_And_Combo()
    {
        var mod = KeyBinding.Decode(new byte[] { 0, 0x01, 0, 0 });
        Assert.Equal(BindingKind.Modifier, mod.Kind);
        Assert.Equal("Ctrl", mod.DisplayName);

        var combo = KeyBinding.Decode(new byte[] { 0, 0x03, 0, 0x06 });
        Assert.Equal(BindingKind.Combo, combo.Kind);
        Assert.Equal("Ctrl + Shift + C", combo.DisplayName);
    }

    [Fact]
    public void Decodes_Consumer_And_Macro_And_Builtin()
    {
        var consumer = KeyBinding.Decode(new byte[] { 2, 0, 0x00, 0xE2 });
        Assert.Equal(BindingKind.Consumer, consumer.Kind);
        Assert.Equal(0xE2, consumer.Usage);
        Assert.Equal("Mute", consumer.DisplayName);

        var macro = KeyBinding.Decode(new byte[] { 3, 1, 1, 4 });
        Assert.Equal(BindingKind.Macro, macro.Kind);
        Assert.Equal(5, macro.MacroSlot);

        var builtin = KeyBinding.Decode(new byte[] { 7, 0, 0, 0x1D });
        Assert.Equal(BindingKind.Builtin, builtin.Kind);
        Assert.Equal("Knob / Mode Key", builtin.DisplayName);
    }

    [Fact]
    public void Empty_And_Sentinel_Are_Empty()
    {
        Assert.Equal(BindingKind.Empty, KeyBinding.Decode(new byte[4]).Kind);
        Assert.Equal(BindingKind.Empty, KeyBinding.Decode(new byte[] { 0, 0, 0x5A, 0xA5 }).Kind);
    }
}
