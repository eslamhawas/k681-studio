using K681Studio.Core.Device;

namespace K681Studio.Tests;

public class MacroBankTests
{
    [Fact]
    public void RoundTrip_OneMacro()
    {
        var macros = new List<MacroDefinition>
        {
            new()
            {
                Name = "Hello",
                Steps =
                {
                    new MacroStep { Usage = 0x04, DelayMs = 0, Press = true },
                    new MacroStep { Usage = 0x04, DelayMs = 40, Press = false },
                },
            },
        };

        var blob = MacroBank.Build(macros);
        Assert.True(blob.Length > 4);
        var parsed = MacroBank.Parse(blob);
        Assert.Single(parsed);
        Assert.Equal("Hello", parsed[0].Name);
        Assert.Equal(2, parsed[0].Steps.Count);
        Assert.Equal(0x04, parsed[0].Steps[0].Usage);
        Assert.True(parsed[0].Steps[0].Press);
        Assert.False(parsed[0].Steps[1].Press);
        Assert.Equal(40, parsed[0].Steps[1].DelayMs);
    }

    [Fact]
    public void EmptyBank_ParsesToNothing()
    {
        Assert.Empty(MacroBank.Parse(new byte[4096]));
    }

    [Fact]
    public void Step_Encoding_MatchesDocumentedLayout()
    {
        var press = MacroBank.EncodeStep(new MacroStep { Usage = 0x04, DelayMs = 0, Press = true });
        Assert.Equal(new byte[] { 0x80, 0x00, 0x00, 0x04 }, press);

        var release = MacroBank.EncodeStep(new MacroStep { Usage = 0x04, DelayMs = 0, Press = false });
        Assert.Equal(new byte[] { 0x00, 0x00, 0x00, 0x04 }, release);
    }

    [Fact]
    public void MultipleMacros_DirectoryOffsetsAreCorrect()
    {
        var macros = new List<MacroDefinition>
        {
            new() { Name = "A", Steps = { new MacroStep { Usage = 0x04 } } },
            new() { Name = "B", Steps = { new MacroStep { Usage = 0x05 } } },
        };
        var blob = MacroBank.Build(macros);
        var parsed = MacroBank.Parse(blob);
        Assert.Equal(2, parsed.Count);
        Assert.Equal("A", parsed[0].Name);
        Assert.Equal("B", parsed[1].Name);
    }
}
