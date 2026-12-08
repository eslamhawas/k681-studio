using HidSharp;

namespace K681Studio.Core.Hid;

/// <summary>
/// 20-byte HID vendor transport used by both the 2.4G receiver and the
/// Bluetooth LE keyboard. Report id 0x13, 14-byte payload fragments.
/// Frame: [0]=0x13 [1]=cmd [2]=packets [3]=index [4]=(op&lt;&lt;4)|len
/// [5..18]=payload [19]=sum(first 19 bytes)&amp;0xFF.
/// </summary>
public sealed class WirelessLink : IDisposable
{
    private readonly HidDevice _device;
    private readonly HidStream _stream;
    private readonly object _gate = new();
    private readonly string _kind;
    private readonly string _label;
    private readonly int _preCommandDelayMs;
    private readonly int _readStartDelayMs;
    private readonly int _writePacketDelayMs;

    public WirelessLink(
        HidDevice device,
        string kind = "wireless",
        int readStartDelayMs = 40,
        int writePacketDelayMs = 20)
    {
        _device = device;
        _kind = kind;
        _label = kind == "bluetooth" ? "Bluetooth" : "2.4G";
        _preCommandDelayMs = kind == "bluetooth" ? 5 : 30;
        _readStartDelayMs = readStartDelayMs;
        _writePacketDelayMs = writePacketDelayMs;

        if (!device.TryOpen(out _stream!))
            throw new ProtocolException($"Cannot open the {_label} HID interface (it may be in use).");
        _stream.ReadTimeout = IsBluetooth ? 200 : 350;
        _stream.WriteTimeout = 3000;
    }

    public string Kind => _kind;
    public bool IsBluetooth => _kind == "bluetooth";
    public string DevicePath => _device.DevicePath;

    /// <summary>Optional packet-level trace used by the probe tool.</summary>
    public Action<string>? Trace { get; set; }

    public string ProductName
    {
        get
        {
            try
            {
                var name = _device.GetProductName();
                if (!string.IsNullOrWhiteSpace(name)) return name;
            }
            catch { }
            return IsBluetooth ? "Bluetooth Keyboard" : "2.4G Wireless Receiver";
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
            // Pending reports arrive immediately; don't block when idle.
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

    /// <summary>
    /// Reads one logical command. BLE HID can drop individual notifications,
    /// so complete chunks are accumulated across retry attempts.
    /// </summary>
    public byte[] Read(byte cmd, int timeoutMs = 2000, int attempts = 5)
    {
        var chunks = new Dictionary<int, byte[]>();
        int total = 0;
        Exception? last = null;
        attempts = Math.Max(1, attempts);

        for (int attempt = 0; attempt < attempts; attempt++)
        {
            try
            {
                if (ReadOnce(cmd, timeoutMs, chunks, ref total, drain: attempt == 0))
                {
                    Thread.Sleep(20);
                    return Assemble(chunks, total);
                }

                // The config page's final fragment is only the fixed 5A A5
                // marker. If BLE dropped just that last fragment, reconstruct
                // it instead of failing the whole page read.
                if (cmd == 0x44 && total >= 10 && chunks.Count == total - 1 &&
                    !chunks.ContainsKey(total - 1))
                {
                    chunks[total - 1] = new[] { DeviceIds.PageMarker0, DeviceIds.PageMarker1 };
                    Trace?.Invoke("filled config page marker chunk");
                    return Assemble(chunks, total);
                }

                var missing = total > 0
                    ? string.Join(",", Enumerable.Range(0, total).Where(i => !chunks.ContainsKey(i)))
                    : "?";
                last = new ProtocolException(
                    $"{_label} command 0x{cmd:X2} returned an incomplete packet set " +
                    $"({chunks.Count}/{total}; missing {missing}).");
            }
            catch (Exception ex)
            {
                last = ex;
            }

            Trace?.Invoke($"retry cmd=0x{cmd:X2} attempt={attempt + 1} reason={last.Message}");
            if (attempt + 1 < attempts)
                Thread.Sleep(IsBluetooth ? 60 : 120);
        }

        throw last as ProtocolException
              ?? new ProtocolException(
                  $"{_label} command 0x{cmd:X2} timed out (the keyboard may be asleep or disconnected).",
                  last!);
    }

    private bool ReadOnce(byte cmd, int timeoutMs, Dictionary<int, byte[]> chunks, ref int total,
        bool drain, int requestTotal = 1, int requestIndex = 0)
    {
        lock (_gate)
        {
            if (drain)
                Drain();
            if (_preCommandDelayMs > 0)
                Thread.Sleep(_preCommandDelayMs);

            _stream.Write(Build(cmd, 0, ReadOnlySpan<byte>.Empty, requestTotal, requestIndex));
            if (_readStartDelayMs > 0)
                Thread.Sleep(_readStartDelayMs);

            var deadline = Environment.TickCount64 + timeoutMs;
            long firstPacketDeadline = Environment.TickCount64 + (IsBluetooth ? 1000 : 700);
            int quietTimeoutMs = IsBluetooth ? 1000 : 220;
            long lastPacket = 0;
            var buffer = new byte[DeviceIds.WirelessReportLength];

            while (Environment.TickCount64 < deadline)
            {
                int n;
                try
                {
                    n = _stream.Read(buffer);
                }
                catch (TimeoutException)
                {
                    long now = Environment.TickCount64;
                    if (lastPacket == 0)
                    {
                        if (now >= firstPacketDeadline) break;
                    }
                    else if (now - lastPacket >= quietTimeoutMs)
                    {
                        break;
                    }
                    continue;
                }
                catch (IOException ex)
                {
                    throw new ProtocolException($"{_label} read failed (the keyboard may be asleep).", ex);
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
                Trace?.Invoke(
                    $"rx cmd=0x{cmd:X2} total={total} idx={index} len={length} data={Convert.ToHexString(buffer, 5, length)}");

                chunks[index] = buffer.AsSpan(5, length).ToArray();
                lastPacket = Environment.TickCount64;

                if (total > 0 && chunks.Count >= total && AllChunksPresent(chunks, total))
                    return true;
            }

            return false;
        }
    }

    private static bool AllChunksPresent(IReadOnlyDictionary<int, byte[]> chunks, int total)
    {
        for (int i = 0; i < total; i++)
            if (!chunks.ContainsKey(i)) return false;
        return true;
    }

    private static byte[] Assemble(IReadOnlyDictionary<int, byte[]> chunks, int total)
    {
        var output = new List<byte>(total * DeviceIds.WirelessPayloadLength);
        for (int i = 0; i < total; i++)
        {
            if (!chunks.TryGetValue(i, out var chunk))
                throw new ProtocolException($"Missing {i + 1}/{total} response packet.");
            output.AddRange(chunk);
        }
        return output.ToArray();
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
                Thread.Sleep(_writePacketDelayMs);
            }
            Thread.Sleep(IsBluetooth ? 250 : 50);
        }
    }

    public byte[] Identity() => Read(0x05, IsBluetooth ? 1500 : 2000, IsBluetooth ? 3 : 5);

    /// <summary>
    /// The K681 wireless firmware exposes link state (0x07) but no verified
    /// battery percentage. Bluetooth has no equivalent link-state read.
    /// </summary>
    public (int Percent, byte Flags, string Source) Power()
    {
        if (IsBluetooth)
            return (-1, 0, "bluetooth");
        var link = Read(0x07, 900);
        byte state = link.Length > 0 ? link[0] : (byte)0;
        return (-1, state, "0x07-link");
    }

    public int LinkState(byte[] linkResponse) => linkResponse.Length > 0 ? linkResponse[0] : 0;

    public byte[] ReadConfigPage(int timeoutMs = 4000, int attempts = 5)
    {
        var chunks = new Dictionary<int, byte[]>();
        int total = 0;
        int rounds = Math.Clamp(attempts, 2, 4);
        Exception? last = null;

        for (int round = 0; round < rounds; round++)
        {
            if (round > 0 && IsBluetooth)
                Thread.Sleep(150);
            int requestTotal = 1;
            int requestIndex = 0;
            if (round > 0 && total > 0)
            {
                var missing = MissingChunks(chunks, total);
                if (missing.Count == 0) break;
                requestTotal = total;
                requestIndex = missing[round % missing.Count];
            }

            try
            {
                bool complete = ReadOnce(0x44, timeoutMs, chunks, ref total,
                    drain: round == 0, requestTotal, requestIndex);
                if (complete)
                    return NormalizePage(Assemble(chunks, total));

                if (total >= 10 && chunks.Count == total - 1 && !chunks.ContainsKey(total - 1))
                {
                    chunks[total - 1] = new[] { DeviceIds.PageMarker0, DeviceIds.PageMarker1 };
                    Trace?.Invoke("filled config page marker chunk");
                    return NormalizePage(Assemble(chunks, total));
                }
            }
            catch (Exception ex)
            {
                last = ex;
            }
        }

        if (total >= 10 && chunks.Count == total - 1 && !chunks.ContainsKey(total - 1))
        {
            chunks[total - 1] = new[] { DeviceIds.PageMarker0, DeviceIds.PageMarker1 };
            return NormalizePage(Assemble(chunks, total));
        }

        if (total > 0 && chunks.Count >= total)
            return NormalizePage(Assemble(chunks, total));

        var missingText = total > 0
            ? string.Join(",", Enumerable.Range(0, total).Where(i => !chunks.ContainsKey(i)))
            : "?";
        throw last as ProtocolException
              ?? new ProtocolException(
                  $"{_label} config page read failed ({chunks.Count}/{total}; missing {missingText}).", last!);
    }

    private static List<int> MissingChunks(IReadOnlyDictionary<int, byte[]> chunks, int total)
    {
        var missing = new List<int>();
        for (int i = 0; i < total; i++)
            if (!chunks.ContainsKey(i)) missing.Add(i);
        return missing;
    }

    private byte[] NormalizePage(byte[] page)
    {
        if (page.Length < DeviceIds.ConfigPageLength)
            throw new ProtocolException($"{_label} config page is too short: {page.Length} bytes.");
        var result = page.Take(DeviceIds.ConfigPageLength).ToArray();
        if (result[^2] != DeviceIds.PageMarker0 || result[^1] != DeviceIds.PageMarker1)
        {
            Trace?.Invoke($"filled config page marker {result[^2]:X2}{result[^1]:X2}");
            result[^2] = DeviceIds.PageMarker0;
            result[^1] = DeviceIds.PageMarker1;
        }
        return result;
    }

    public void WriteConfigPage(ReadOnlySpan<byte> page)
    {
        if (page.Length != DeviceIds.ConfigPageLength)
            throw new ProtocolException("Config page must be 128 bytes.");
        if (page[^2] != DeviceIds.PageMarker0 || page[^1] != DeviceIds.PageMarker1)
            throw new ProtocolException("Config page is missing the 5A A5 marker.");
        Write(0x04, page);
    }

    /// <summary>Wireless/BT matrix reads return layer 0 only.</summary>
    public byte[] ReadMatrixLayer0(int timeoutMs = 3000)
    {
        var data = Read(0x41, timeoutMs, IsBluetooth ? 3 : 5);
        if (data.Length < 4)
            throw new ProtocolException($"{_label} matrix length is invalid: {data.Length} bytes.");
        return data;
    }

    /// <summary>Reads the per-key RGB plane table. Length is firmware-defined (288 or 378).</summary>
    public byte[] ReadRgbPlanes(int timeoutMs = 2500) =>
        Read(0x42, timeoutMs, IsBluetooth ? 3 : 5);

    public void Dispose() => _stream.Dispose();
}
