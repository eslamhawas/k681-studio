namespace K681Studio.Core.Hid;

public interface IKbdLink : IDisposable
{
    string Kind { get; }
    string DevicePath { get; }
    string ProductName { get; }

    byte[] Identity();
    (int Percent, byte Flags) Power();
    byte[] ReadConfigPage();
    void WriteConfigPage(ReadOnlySpan<byte> page);

    /// <summary>Short-timeout config read for periodic polling; links may override.</summary>
    byte[] ReadConfigPageFast() => ReadConfigPage();

    byte[] ReadMatrix(int layer);
    void WriteMatrix(int layer, ReadOnlySpan<byte> matrix);

    byte[] ReadRgbPlanes();
    void WriteRgbPlanes(ReadOnlySpan<byte> planes);
    void WriteRgbPlanesFast(ReadOnlySpan<byte> planes);

    byte[] ReadMacroBank();
    void WriteMacroBank(ReadOnlySpan<byte> bank);

    /// <summary>Diagnostic escape hatch for protocol probing (never used by the UI).</summary>
    byte[] DebugRead(byte command);

    /// <summary>Diagnostic read with an explicit parameter byte (wired only).</summary>
    byte[] DebugReadParam(byte command, byte param, int length);

    /// <summary>Optional packet-level trace used by the probe tool.</summary>
    Action<string>? Trace { get; set; }

    bool SupportsWrites { get; }
}

/// <summary>Wireless adapter exposing only the commands the 2.4G firmware implements.</summary>
public sealed class WirelessKbdLink : IKbdLink
{
    private readonly WirelessLink _inner;
    public WirelessKbdLink(WirelessLink inner) => _inner = inner;

    public string Kind => _inner.Kind;
    public string DevicePath => _inner.DevicePath;
    public string ProductName => _inner.ProductName;
    public bool SupportsWrites => false;

    public byte[] Identity() => _inner.Identity();
    public (int Percent, byte Flags) Power()
    {
        if (_inner.IsBluetooth)
            return (-1, 0);
        var (pct, flags, _) = _inner.Power();
        return (pct, flags);
    }
    public byte[] ReadConfigPage() =>
        _inner.ReadConfigPage(_inner.IsBluetooth ? 2200 : 4000, _inner.IsBluetooth ? 8 : 5);
    public byte[] ReadConfigPageFast() =>
        _inner.ReadConfigPage(_inner.IsBluetooth ? 3000 : 700, _inner.IsBluetooth ? 5 : 1);
    public void WriteConfigPage(ReadOnlySpan<byte> page) => _inner.WriteConfigPage(page);
    public byte[] ReadMatrix(int layer)
    {
        if (layer != 0)
            throw new ProtocolException("This link can only read layer 0; connect the USB cable.");
        return _inner.ReadMatrixLayer0(_inner.IsBluetooth ? 6000 : 3000);
    }
    public void WriteMatrix(int layer, ReadOnlySpan<byte> matrix)
        => throw new ProtocolException("Key remapping requires the USB cable.");
    public byte[] ReadRgbPlanes() => _inner.ReadRgbPlanes(_inner.IsBluetooth ? 6000 : 2500);
    public void WriteRgbPlanes(ReadOnlySpan<byte> planes)
        => throw new ProtocolException("Per-key colors require the USB cable.");
    public void WriteRgbPlanesFast(ReadOnlySpan<byte> planes)
        => throw new ProtocolException("Music frames require the USB cable.");
    public byte[] ReadMacroBank()
        => throw new ProtocolException("Macro editing requires the USB cable.");
    public void WriteMacroBank(ReadOnlySpan<byte> bank)
        => throw new ProtocolException("Macro editing requires the USB cable.");
    public byte[] DebugRead(byte command) => _inner.Read(command, 900, 1);
    public byte[] DebugReadParam(byte command, byte param, int length) => DebugRead(command);
    public Action<string>? Trace
    {
        get => _inner.Trace;
        set => _inner.Trace = value;
    }
    public void Dispose() => _inner.Dispose();
}

/// <summary>Wired adapter with the full command set.</summary>
public sealed class WiredKbdLink : IKbdLink
{
    private readonly WiredLink _inner;
    public WiredKbdLink(WiredLink inner) => _inner = inner;

    public string Kind => "wired";
    public string DevicePath => _inner.DevicePath;
    public string ProductName => _inner.ProductName;
    public bool SupportsWrites => true;

    public byte[] Identity() => _inner.Identity();
    public (int Percent, byte Flags) Power() => _inner.Power();
    public byte[] ReadConfigPage() => _inner.ReadConfigPage();
    public void WriteConfigPage(ReadOnlySpan<byte> page) => _inner.WriteConfigPage(page);
    public byte[] ReadMatrix(int layer) => _inner.ReadMatrix(layer);
    public void WriteMatrix(int layer, ReadOnlySpan<byte> matrix) => _inner.WriteMatrix(layer, matrix);
    public byte[] ReadRgbPlanes() => _inner.ReadRgbPlanes(378);
    public void WriteRgbPlanes(ReadOnlySpan<byte> planes) => _inner.WriteRgbPlanes(planes);
    public void WriteRgbPlanesFast(ReadOnlySpan<byte> planes) => _inner.WriteRgbPlanesFast(planes);
    public byte[] ReadMacroBank() => _inner.ReadMacroBank();
    public void WriteMacroBank(ReadOnlySpan<byte> bank) => _inner.WriteMacroBank(bank);
    public byte[] DebugRead(byte command) => _inner.ReadRaw(command, 0, 512);
    public byte[] DebugReadParam(byte command, byte param, int length) => _inner.ReadRaw(command, param, length);
    public Action<string>? Trace
    {
        get => null;
        set { }
    }
    public void Dispose() => _inner.Dispose();
}
