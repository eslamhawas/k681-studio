using HidSharp;

namespace K681Studio.Core.Hid;

public static class DeviceDiscovery
{
    public sealed record Found(IKbdLink Link, string Detail);

    /// <summary>
    /// Finds a usable keyboard. Wired is preferred because the 2.4G channel is
    /// read-only on the sibling BYCOMBO firmware.
    /// </summary>
    public static Found? Find(bool preferWired = true)
    {
        var wired = FindWired();
        if (wired is not null) return wired;
        return FindWireless();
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
                    $"wired identity={Convert.ToHexString(identity)}");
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
                var identity = link.Identity();
                if (identity.Length == 0)
                    continue;

                return new Found(new WirelessKbdLink(link),
                    $"wireless identity={Convert.ToHexString(identity)}");
            }
            catch
            {
                link?.Dispose();
            }
        }
        return null;
    }
}
