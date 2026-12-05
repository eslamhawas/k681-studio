using HidSharp;

namespace K681Studio.Core.Hid;

/// <summary>
/// 2.4G receiver transport: 20-byte HID interrupt reports, report id 0x13.
/// Frame: [0]=0x13 [1]=cmd [2]=packets [3]=index [4]=(op&lt;&lt;4)|len
/// [5..18]=payload [19]=sum(first 19 bytes)&amp;0xFF.
/// </summary>
public sealed class WirelessLink : IDisposable
{
    private readonly HidDevice _device;
    private readonly HidStream _stream;
    private readonly object _gate = new();

    public WirelessLink(HidDevice device)
    {
        _device = device;
        if (!device.TryOpen(out _stream!))
            throw new ProtocolException("Cannot open the 2.4G receiver HID interface (it may be in use).");
        _stream.ReadTimeout = 350;
        _stream.WriteTimeout = 2000;
    }

    public string Kind => "wireless";
    public string DevicePath => _device.DevicePath;

    /// <summary>Optional packet-level trace used by the probe tool.</summary>
    public Action<string>? Trace { get; set; }
    public string ProductName
    {
        get
        {
            try { return _device.GetProductName(); } catch { return "2.4G Wireless Receiver"; }
        }
    }

    private static byte Checksum(ReadOnlySpan<byte> packet)
    {
        int sum = 0;
        for (int i = 0; i < 19; i++) sum += packet[i];
        return (byte)(sum & 0xFF);
    }

    private static byte[] Build(byte cmd, byte op, ReadOnlySpan<byte> data, int total, int index)
    {
        var packet = new byte[DeviceIds.WirelessReportLength];
        packet[0] = DeviceIds.WirelessReportId;
        packet[1] = cmd;
        packet[2] = (byte)total;
        packet[3] = (byte)index;
        packet[4] = (byte)((op << 4) | data.Length);
        data.CopyTo(packet.AsSpan(5));
        packet[19] = Checksum(packet);
        return packet;
    }

    private void Drain()
    {
        var buffer = new byte[DeviceIds.WirelessReportLength];
        int originalTimeout = _stream.ReadTimeout;
        try
        {
            // Pending reports arrive immediately; don't block 350 ms when idle.
            _stream.ReadTimeout = 10;
            for (int i = 0; i < 32; i++)
            {
                try
                {
                    int n = _stream.Read(buffer);
                    if (n <= 0) return;
                }
                catch (TimeoutException) { return; }
                catch (IOException) { return; }
            }
        }
        finally
        {
            _stream.ReadTimeout = originalTimeout;
        }
    }

    /// <summary>Reads one logical command, reassembling 14-byte fragments (with retries).</summary>
    public byte[] Read(byte cmd, int timeoutMs = 2000, int attempts = 5)
    {
        Exception? last = null;
        for (int attempt = 0; attempt < attempts; attempt++)
        {
            try
            {
                var data = ReadOnce(cmd, timeoutMs);
                Thread.Sleep(80);
                return data;
            }
            catch (Exception ex)
            {
                last = ex;
                Trace?.Invoke($"retry cmd=0x{cmd:X2} attempt={attempt + 1} reason={ex.Message}");
                Thread.Sleep(180);
            }
        }
        throw last as ProtocolException
              ?? new ProtocolException($"2.4G command 0x{cmd:X2} failed.", last!);
    }

    private byte[] ReadOnce(byte cmd, int timeoutMs)
    {
        lock (_gate)
        {
            Drain();
            Thread.Sleep(30);
            _stream.Write(Build(cmd, 0, ReadOnlySpan<byte>.Empty, 1, 0));
            Thread.Sleep(40);

            var chunks = new Dictionary<int, byte[]>();
            int total = 0;
            var deadline = Environment.TickCount64 + timeoutMs;
            var buffer = new byte[DeviceIds.WirelessReportLength];

            while (Environment.TickCount64 < deadline)
            {
                int n;
                try
                {
                    n = _stream.Read(buffer);
                }
                catch (TimeoutException) { continue; }
                catch (IOException ex)
                {
                    throw new ProtocolException("2.4G read failed (the keyboard may be asleep).", ex);
                }

                if (n < 6) continue;
                if (buffer[0] != DeviceIds.WirelessReportId) continue;
                if (buffer[19] != Checksum(buffer)) continue;
                if ((buffer[1] & 0x7F) != (cmd & 0x7F)) continue;
                if ((buffer[1] & 0x80) != 0)
                    throw new ProtocolException($"The device rejected read command 0x{cmd:X2}.");

                total = buffer[2] == 0 ? total : buffer[2];
                int index = buffer[3];
                int length = buffer[4] & 0x0F;
                if (length > DeviceIds.WirelessPayloadLength) length = DeviceIds.WirelessPayloadLength;
                Trace?.Invoke($"rx cmd=0x{cmd:X2} total={total} idx={index} len={length} data={Convert.ToHexString(buffer, 5, length)}");
                chunks[index] = buffer.AsSpan(5, length).ToArray();

                if (total > 0 && chunks.Count >= total)
                {
                    bool complete = true;
                    for (int i = 0; i < total; i++)
                    {
                        if (!chunks.ContainsKey(i)) { complete = false; break; }
                    }
                    if (complete)
                    {
                        return Enumerable.Range(0, total)
                            .SelectMany(i => chunks[i])
                            .ToArray();
                    }
                }
            }

            if (total > 0 && chunks.Count < total)
                throw new ProtocolException($"2.4G command 0x{cmd:X2} returned an incomplete packet set ({chunks.Count}/{total}).");

            if (chunks.Count > 0)
                return chunks.OrderBy(kv => kv.Key).SelectMany(kv => kv.Value).ToArray();

            throw new ProtocolException($"2.4G command 0x{cmd:X2} timed out (the keyboard may be asleep or disconnected).");
        }
    }

    public void Write(byte cmd, ReadOnlySpan<byte> data)
    {
        lock (_gate)
        {
            Drain();
            int total = Math.Max(1, (data.Length + DeviceIds.WirelessPayloadLength - 1) / DeviceIds.WirelessPayloadLength);
            for (int index = 0; index < total; index++)
            {
                int offset = index * DeviceIds.WirelessPayloadLength;
                int count = Math.Min(DeviceIds.WirelessPayloadLength, data.Length - offset);
                var packet = Build(cmd, 1, data.Slice(offset, count), total, index);
                _stream.Write(packet);
                Thread.Sleep(20);
            }
            Thread.Sleep(50);
        }
    }

    public byte[] Identity() => Read(0x05);

    /// <summary>
    /// The K681 2.4G firmware exposes link state (0x07) but no verified battery
    /// percentage. Returns -1 for percent rather than inventing a value.
    /// </summary>
    public (int Percent, byte Flags, string Source) Power()
    {
        var link = Read(0x07, 900);
        byte state = link.Length > 0 ? link[0] : (byte)0;
        return (-1, state, "0x07-link");
    }

    public int LinkState(byte[] linkResponse) => linkResponse.Length > 0 ? linkResponse[0] : 0;

    public byte[] ReadConfigPage(int timeoutMs = 4000, int attempts = 5)
    {
        var page = Read(0x44, timeoutMs, attempts);
        if (page.Length < DeviceIds.ConfigPageLength)
            throw new ProtocolException($"2.4G config page is too short: {page.Length} bytes.");
        return page.Take(DeviceIds.ConfigPageLength).ToArray();
    }

    public void WriteConfigPage(ReadOnlySpan<byte> page)
    {
        if (page.Length != DeviceIds.ConfigPageLength)
            throw new ProtocolException("Config page must be 128 bytes.");
        if (page[^2] != DeviceIds.PageMarker0 || page[^1] != DeviceIds.PageMarker1)
            throw new ProtocolException("Config page is missing the 5A A5 marker.");
        Write(0x04, page);
    }

    /// <summary>Wireless matrix reads always return layer 0 (504 bytes on the sibling device).</summary>
    public byte[] ReadMatrixLayer0(int timeoutMs = 3000)
    {
        var data = Read(0x41, timeoutMs);
        if (data.Length < 4)
            throw new ProtocolException($"2.4G matrix length is invalid: {data.Length} bytes.");
        return data;
    }

    /// <summary>Reads the per-key RGB plane table. Length is firmware-defined (288 or 378).</summary>
    public byte[] ReadRgbPlanes(int timeoutMs = 2500) => Read(0x42, timeoutMs);

    public void Dispose() => _stream.Dispose();
}
