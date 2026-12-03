using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using static HDL.Native.DisplayConfigApi;

namespace HDL.Core
{
    /// <summary>Reads the active displays with QueryDisplayConfig (CCD API) and their EDID names.</summary>
    internal sealed class DisplayDetector : IDisplaySource
    {
        public IList<DisplayInfo> GetActive()
        {
            var result = new List<DisplayInfo>();
            DISPLAYCONFIG_PATH_INFO[] paths;
            DISPLAYCONFIG_MODE_INFO[] modes;
            uint pathCount, modeCount;
            int err;

            // The topology can change between the two calls: retry while the buffer is too small.
            do
            {
                err = GetDisplayConfigBufferSizes(QDC_ONLY_ACTIVE_PATHS, out pathCount, out modeCount);
                if (err != ERROR_SUCCESS) throw new InvalidOperationException("GetDisplayConfigBufferSizes failed: " + err);
                paths = new DISPLAYCONFIG_PATH_INFO[pathCount];
                modes = new DISPLAYCONFIG_MODE_INFO[modeCount];
                err = QueryDisplayConfig(QDC_ONLY_ACTIVE_PATHS, ref pathCount, paths, ref modeCount, modes, IntPtr.Zero);
            } while (err == ERROR_INSUFFICIENT_BUFFER);

            if (err != ERROR_SUCCESS) throw new InvalidOperationException("QueryDisplayConfig failed: " + err);

            for (int i = 0; i < pathCount; i++)
            {
                var path = paths[i];
                var info = new DisplayInfo { IsActive = true };

                var name = new DISPLAYCONFIG_TARGET_DEVICE_NAME();
                name.header.type = DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME;
                name.header.size = (uint)Marshal.SizeOf(typeof(DISPLAYCONFIG_TARGET_DEVICE_NAME));
                name.header.adapterId = path.targetInfo.adapterId;
                name.header.id = path.targetInfo.id;
                if (DisplayConfigGetDeviceInfo(ref name) == ERROR_SUCCESS)
                {
                    info.FriendlyName = name.monitorFriendlyDeviceName;
                    info.DevicePath = name.monitorDevicePath;
                }

                info.Connector = ConnectorName(path.targetInfo.outputTechnology);
                info.HardwareId = HardwareIdFromDevicePath(info.DevicePath) ?? ("TARGET" + path.targetInfo.id);
                if (string.IsNullOrWhiteSpace(info.FriendlyName))
                    info.FriendlyName = info.Connector == "Internal" ? "Internal display" : "Display " + info.HardwareId;

                var rr = path.targetInfo.refreshRate;
                if (rr.Denominator != 0) info.RefreshHz = (int)Math.Round((double)rr.Numerator / rr.Denominator);

                uint srcIdx = path.sourceInfo.modeInfoIdx;
                if (srcIdx < modeCount && modes[srcIdx].infoType == DISPLAYCONFIG_MODE_INFO_TYPE_SOURCE)
                {
                    var src = modes[srcIdx].sourceMode;
                    info.Width = (int)src.width;
                    info.Height = (int)src.height;
                    // The primary display is the one whose desktop starts at (0,0).
                    // Mirrored targets share the source, so all of them count as primary.
                    info.IsPrimary = src.position.x == 0 && src.position.y == 0;
                }

                result.Add(info);
            }
            return result;
        }

        /// <summary>"\\?\DISPLAY#GSM5B7F#5&amp;1a2b3c&amp;0&amp;UID4352#{...}" → "GSM5B7F".</summary>
        internal static string HardwareIdFromDevicePath(string devicePath)
        {
            if (string.IsNullOrEmpty(devicePath)) return null;
            var parts = devicePath.Split('#');
            return parts.Length >= 2 && parts[1].Length > 0 ? parts[1].ToUpperInvariant() : null;
        }

        internal static string ConnectorName(uint outputTechnology)
        {
            switch (outputTechnology)
            {
                case 0: return "VGA";
                case 4: return "DVI";
                case 5: return "HDMI";
                case 10:
                case 18: return "DisplayPort";
                case 6:
                case 11:
                case 13:
                case 0x80000000: return "Internal";
                case 15: return "Wireless";
                default: return "Other";
            }
        }
    }
}
