namespace K681Studio.Core.Hid;

/// <summary>
/// USB identifiers and framing constants for the BYCOMBO/3632 keyboard family.
/// K681MG-RGB-PRO uses the same transport as the documented AULA F99 Pro.
/// </summary>
public static class DeviceIds
{
    public const int WiredVendorId = 0x258A;
    public const int WiredProductId = 0x010C;

    public const int WirelessVendorId = 0x3554;
    public const int WirelessProductId = 0xFA09;

    /// <summary>Bluetooth LE HID vendor collection (same 20-byte protocol).</summary>
    public const int BluetoothVendorId = 0x3554;
    public const int BluetoothProductId = 0xFA07;

    /// <summary>Wired HID feature report id (520-byte report).</summary>
    public const byte WiredReportId = 6;

    /// <summary>Wireless HID interrupt report id (20-byte report).</summary>
    public const byte WirelessReportId = 0x13;

    public const int WiredReportLength = 520;
    public const int WiredHeaderLength = 8;
    public const int WiredPageLength = 512;

    public const int WirelessReportLength = 20;
    public const int WirelessPayloadLength = 14;

    public const int ConfigPageLength = 128;
    public const int MatrixPageLength = 512;
    public const int MacroBankLength = 0x2800; // 10 KiB

    public const byte PageMarker0 = 0x5A;
    public const byte PageMarker1 = 0xA5;
}

/// <summary>Protocol-level failure with a user-presentable message.</summary>
public sealed class ProtocolException : Exception
{
    public ProtocolException(string message) : base(message) { }
    public ProtocolException(string message, Exception inner) : base(message, inner) { }
}
