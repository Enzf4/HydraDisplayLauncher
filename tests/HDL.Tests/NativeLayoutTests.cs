using System.Runtime.InteropServices;
using HDL.Native;
using Xunit;
using static HDL.Native.DisplayConfigApi;

namespace HDL.Tests
{
    /// <summary>The CCD structs must match the Windows SDK byte for byte, or QueryDisplayConfig returns garbage.</summary>
    public class NativeLayoutTests
    {
        [Fact]
        public void StructSizes_MatchWindowsSdk()
        {
            Assert.Equal(72, Marshal.SizeOf(typeof(DISPLAYCONFIG_PATH_INFO)));
            Assert.Equal(64, Marshal.SizeOf(typeof(DISPLAYCONFIG_MODE_INFO)));
            Assert.Equal(420, Marshal.SizeOf(typeof(DISPLAYCONFIG_TARGET_DEVICE_NAME)));
            Assert.Equal(40, Marshal.SizeOf(typeof(User32.MONITORINFO)));
        }
    }
}
