using HidSharp;

namespace K681Studio.Core.Hid;

public static class DeviceDiscovery
{
    public sealed record Found(IKbdLink Link, string Detail, byte[] Identity);

    /// <summary>
    /// Finds a usable keyboard. Prefer USB for full writes, then 2.4G, then Bluetooth.
    /// </summary>
    public static Found? Find(bool preferWired = true)
    {
        var wired = FindWired();
        if (wired is not null) return wired;

        // A paired BLE keyboard is the common path here. Try it before the
        // always-present 2.4G dongle so a BT reconnect is quick.
        bool bluetoothPresent = HasBluetoothHid();
        if (bluetoothPresent)
        {
            var bluetooth = FindBluetooth();
            if (bluetooth is not null) return bluetooth;
        }

        var wireless = FindWireless();
        if (wireless is not null) return wireless;

        return bluetoothPresent ? null : FindBluetooth();
    }

    public static Found? FindWired()
    {
        foreach (var device in DeviceList.Local.GetHidDevices(DeviceIds.WiredVendorId, DeviceIds.WiredProductId))
        {
            WiredLink? link = null;
            try
            {
                if (device.GetMaxFeatureReportLength() < DeviceIds.WiredReportLength)
                    continue;

                link = new WiredLink(device);
                var identity = link.Identity();
                if (identity.Length == 0)
                    continue;

                return new Found(new WiredKbdLink(link),
                    $"wired identity={Convert.ToHexString(identity)}", identity);
            }
            catch
            {
                link?.Dispose();
            }
        }
        return null;
    }

    public static Found? FindWireless()
    {
        foreach (var device in DeviceList.Local.GetHidDevices(DeviceIds.WirelessVendorId, DeviceIds.WirelessProductId))
        {
            WirelessLink? link = null;
            try
            {
                if (device.GetMaxInputReportLength() < DeviceIds.WirelessReportLength ||
                    device.GetMaxOutputReportLength() < DeviceIds.WirelessReportLength)
                    continue;

                link = new WirelessLink(device);
                // Keep discovery quick: the dongle may be present while the
                // keyboard is on Bluetooth, in which case identity never replies.
                var identity = link.Read(0x05, 500, 1);
                if (identity.Length == 0)
                    continue;

                return new Found(new WirelessKbdLink(link),
                    $"wireless identity={Convert.ToHexString(identity)}", identity);
            }
            catch
            {
                link?.Dispose();
            }
        }
        return null;
    }

    public static Found? FindBluetooth()
    {
        foreach (var device in DeviceList.Local.GetHidDevices(DeviceIds.BluetoothVendorId, DeviceIds.BluetoothProductId))
        {
            WirelessLink? link = null;
            try
            {
                // The BLE HID vendor collection is the 20-byte report interface.
                if (device.GetMaxInputReportLength() != DeviceIds.WirelessReportLength ||
                    device.GetMaxOutputReportLength() != DeviceIds.WirelessReportLength)
                    continue;

                link = new WirelessLink(device, "bluetooth", readStartDelayMs: 1, writePacketDelayMs: 40);
                var identity = link.Read(0x05, 800, 1);
                if (identity.Length == 0)
                    continue;

                return new Found(new WirelessKbdLink(link),
                    $"bluetooth identity={Convert.ToHexString(identity)}", identity);
            }
            catch
            {
                link?.Dispose();
            }
        }
        return null;
    }

    /// <summary>
    /// True when the paired Bluetooth keyboard exposes its vendor HID
    /// collection, even if it is currently idle/asleep and does not answer.
    /// </summary>
    public static bool HasBluetoothHid()
    {
        try
        {
            foreach (var device in DeviceList.Local.GetHidDevices(DeviceIds.BluetoothVendorId, DeviceIds.BluetoothProductId))
            {
                if (device.GetMaxInputReportLength() == DeviceIds.WirelessReportLength &&
                    device.GetMaxOutputReportLength() == DeviceIds.WirelessReportLength)
                    return true;
            }
        }
        catch { }
        return false;
    }
}
