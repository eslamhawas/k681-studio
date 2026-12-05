using HidSharp;

namespace K681Studio.Core.Hid;

/// <summary>
/// Wired transport: 520-byte HID feature reports, report id 6.
/// Frame layout: [0]=reportId [1]=cmd [2]=param [3]=0 [4]=packets [5]=index
/// [6..7]=payload length (LE) [8..]=payload.
/// </summary>
public sealed class WiredLink : IDisposable
{
    private readonly HidDevice _device;
    private readonly HidStream _stream;
    private readonly object _gate = new();

    public WiredLink(HidDevice device)
    {
        _device = device;
        if (!device.TryOpen(out _stream!))
            throw new ProtocolException("Cannot open the wired HID device (it may be in use by the OEM driver).");
        _stream.ReadTimeout = 2000;
        _stream.WriteTimeout = 2000;
    }

    public string Kind => "wired";
    public string DevicePath => _device.DevicePath;
    public string ProductName
    {
        get
        {
            try { return _device.GetProductName(); } catch { return "K681MG-RGB-PRO"; }
        }
    }

    public byte[] ReadRaw(byte code, byte param, int length)
    {
        lock (_gate)
        {
            int total = Math.Max(1, (length + DeviceIds.WiredPageLength - 1) / DeviceIds.WiredPageLength);
            var output = new List<byte>(length);

            for (int index = 0; index < total; index++)
            {
                int want = Math.Min(DeviceIds.WiredPageLength, length - index * DeviceIds.WiredPageLength);
                var request = new byte[DeviceIds.WiredReportLength];
                request[0] = DeviceIds.WiredReportId;
                request[1] = code;
                request[2] = param;
                request[4] = (byte)total;
                request[5] = (byte)index;
                request[6] = (byte)(want & 0xFF);
                request[7] = (byte)((want >> 8) & 0xFF);

                Thread.Sleep(15);
                _stream.SetFeature(request);
                Thread.Sleep(30);

                var response = new byte[DeviceIds.WiredReportLength];
                response[0] = DeviceIds.WiredReportId;
                _stream.GetFeature(response);
                int got = response.Length;
                if (got < DeviceIds.WiredHeaderLength)
                    throw new ProtocolException($"Wired read failed: response too short ({got} bytes).");
                if ((response[1] & 0x7F) != (code & 0x7F))
                    throw new ProtocolException($"Wired response command mismatch: expected 0x{code:X2}, got 0x{response[1]:X2}.");

                int payloadLength = response[6] | (response[7] << 8);
                if (payloadLength <= 0 || payloadLength > DeviceIds.WiredPageLength)
                    payloadLength = want;
                if (payloadLength > got - DeviceIds.WiredHeaderLength)
                    payloadLength = Math.Max(0, got - DeviceIds.WiredHeaderLength);

                output.AddRange(response.AsSpan(DeviceIds.WiredHeaderLength, payloadLength).ToArray());
                if (output.Count >= length)
                    break;
            }

            return output.Take(length).ToArray();
        }
    }

    private void WriteRaw(byte code, byte param, ReadOnlySpan<byte> data)
    {
        lock (_gate)
        {
            int total = Math.Max(1, (data.Length + DeviceIds.WiredPageLength - 1) / DeviceIds.WiredPageLength);
            for (int index = 0; index < total; index++)
            {
                int offset = index * DeviceIds.WiredPageLength;
                int count = Math.Min(DeviceIds.WiredPageLength, data.Length - offset);
                var packet = new byte[DeviceIds.WiredReportLength];
                packet[0] = DeviceIds.WiredReportId;
                packet[1] = code;
                packet[2] = param;
                packet[4] = (byte)total;
                packet[5] = (byte)index;
                packet[6] = (byte)(count & 0xFF);
                packet[7] = (byte)((count >> 8) & 0xFF);
                data.Slice(offset, count).CopyTo(packet.AsSpan(DeviceIds.WiredHeaderLength));

                Thread.Sleep(15);
                _stream.SetFeature(packet);
                Thread.Sleep(50);
            }
        }
    }

    public byte[] Identity() => ReadRaw(0x82, 0x01, 6);

    public (int Percent, byte Flags) Power()
    {
        var data = ReadRaw(0x87, 0x02, 2);
        if (data.Length < 2)
            throw new ProtocolException("Battery response is too short.");
        return (data[0], data[1]);
    }

    public byte[] ReadConfigPage()
    {
        var page = ReadRaw(0x84, 0x00, DeviceIds.ConfigPageLength);
        if (page.Length < DeviceIds.ConfigPageLength)
            throw new ProtocolException($"Config page is too short: {page.Length} bytes.");
        return page;
    }

    public void WriteConfigPage(ReadOnlySpan<byte> page)
    {
        if (page.Length != DeviceIds.ConfigPageLength)
            throw new ProtocolException("Config page must be 128 bytes.");
        if (page[^2] != DeviceIds.PageMarker0 || page[^1] != DeviceIds.PageMarker1)
            throw new ProtocolException("Config page is missing the 5A A5 marker.");
        WriteRaw(0x04, 0x00, page);
    }

    public byte[] ReadMatrix(int layer)
    {
        var data = ReadRaw(0x83, (byte)(layer & 3), DeviceIds.MatrixPageLength);
        if (data.Length < DeviceIds.MatrixPageLength)
            throw new ProtocolException($"Matrix page is too short: {data.Length} bytes.");
        return data;
    }

    public void WriteMatrix(int layer, ReadOnlySpan<byte> matrix)
    {
        if (matrix.Length != DeviceIds.MatrixPageLength)
            throw new ProtocolException("Matrix page must be 512 bytes.");
        WriteRaw(0x03, (byte)(layer & 3), matrix);
    }

    public byte[] ReadRgbPlanes(int length)
    {
        var data = ReadRaw(0x86, 0x00, length);
        if (data.Length < length)
            throw new ProtocolException($"RGB table is too short: {data.Length}/{length} bytes.");
        return data;
    }

    public void WriteRgbPlanes(ReadOnlySpan<byte> planes) => WriteRaw(0x06, 0x00, planes);

    /// <summary>Low-latency RGB frame write used by the music visualizer (no read-back).</summary>
    public void WriteRgbPlanesFast(ReadOnlySpan<byte> planes)
    {
        lock (_gate)
        {
            var packet = new byte[DeviceIds.WiredReportLength];
            packet[0] = DeviceIds.WiredReportId;
            packet[1] = 0x06;
            packet[2] = 0x00;
            packet[4] = 1;
            packet[5] = 0;
            packet[6] = (byte)(planes.Length & 0xFF);
            packet[7] = (byte)((planes.Length >> 8) & 0xFF);
            planes.CopyTo(packet.AsSpan(DeviceIds.WiredHeaderLength));
            _stream.SetFeature(packet);
            Thread.Sleep(2);
        }
    }

    public byte[] ReadMacroBank(int length = DeviceIds.MacroBankLength) => ReadRaw(0x85, 0x00, length);

    public void WriteMacroBank(ReadOnlySpan<byte> bank) => WriteRaw(0x05, 0x00, bank);

    public void Dispose()
    {
        _stream.Dispose();
    }
}
