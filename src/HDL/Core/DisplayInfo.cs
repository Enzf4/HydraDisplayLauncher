using System.Runtime.Serialization;

namespace HDL.Core
{
    /// <summary>One active display, as reported by Windows.</summary>
    [DataContract]
    internal sealed class DisplayInfo
    {
        /// <summary>Name from the EDID, e.g. "LG TV SSCR2".</summary>
        [DataMember(Name = "friendlyName", Order = 0)] public string FriendlyName { get; set; }

        /// <summary>Manufacturer + product code, e.g. "GSM5B7F". Stable across boots and ports: the primary match key.</summary>
        [DataMember(Name = "hardwareId", Order = 1)] public string HardwareId { get; set; }

        /// <summary>Full device interface path. Used only to tell identical displays apart.</summary>
        [DataMember(Name = "devicePath", Order = 2)] public string DevicePath { get; set; }

        /// <summary>HDMI, DisplayPort, Internal, DVI, VGA, Wireless or Other.</summary>
        [DataMember(Name = "connector", Order = 3)] public string Connector { get; set; }

        [DataMember(Name = "isPrimary", Order = 4)] public bool IsPrimary { get; set; }
        [DataMember(Name = "isActive", Order = 5)] public bool IsActive { get; set; } = true;
        [DataMember(Name = "width", Order = 6)] public int Width { get; set; }
        [DataMember(Name = "height", Order = 7)] public int Height { get; set; }
        [DataMember(Name = "refreshHz", Order = 8)] public int RefreshHz { get; set; }

        /// <summary>"LG TV SSCR2 (GSM5B7F)" — used in logs and decision reasons.</summary>
        public string Describe() => $"{FriendlyName} ({HardwareId})";

        public string Resolution => Width > 0 ? $"{Width}×{Height}@{RefreshHz}" : "";
    }
}
