using System.Collections.Generic;
using HDL.Core;
using Xunit;

namespace HDL.Tests
{
    [Collection("Strings")]
    public class RuleEngineTests
    {
        public RuleEngineTests() => Strings.Portuguese = false;

        [Fact]
        public void NoDisplays_IsDesktop()
        {
            var d = RuleEngine.Decide(new List<DisplayInfo>(), D.Config());
            Assert.Equal(Mode.Desktop, d.Mode);
        }

        [Fact]
        public void Primary_TvPrimary_IsBigPicture()
        {
            var d = RuleEngine.Decide(new[] { D.Tv(primary: true), D.Monitor(primary: false) }, D.Config());
            Assert.Equal(Mode.BigPicture, d.Mode);
            Assert.Contains("GSM5B7F", d.Reason);
        }

        [Fact]
        public void Primary_MonitorPrimaryWithTvSecondary_IsDesktop()
        {
            var d = RuleEngine.Decide(new[] { D.Tv(primary: false), D.Monitor(primary: true) }, D.Config());
            Assert.Equal(Mode.Desktop, d.Mode);
        }

        [Fact]
        public void Primary_Mirrored_TvAndMonitorBothPrimary_IsBigPicture()
        {
            var d = RuleEngine.Decide(new[] { D.Monitor(primary: true), D.Tv(primary: true) }, D.Config());
            Assert.Equal(Mode.BigPicture, d.Mode);
        }

        [Fact]
        public void Primary_NoPrimaryFlag_UsesFirstDisplay()
        {
            var d = RuleEngine.Decide(new[] { D.Tv(primary: false) }, D.Config());
            Assert.Equal(Mode.BigPicture, d.Mode);
        }

        [Fact]
        public void Any_TvAsSecondDisplay_IsBigPicture()
        {
            var d = RuleEngine.Decide(new[] { D.Monitor(primary: true), D.Tv(primary: false) }, D.Config(Rule.AnyBigPictureActive));
            Assert.Equal(Mode.BigPicture, d.Mode);
        }

        [Fact]
        public void Any_MonitorOnly_IsDesktop()
        {
            var d = RuleEngine.Decide(new[] { D.Monitor() }, D.Config(Rule.AnyBigPictureActive));
            Assert.Equal(Mode.Desktop, d.Mode);
        }

        [Fact]
        public void Only_TvAlone_IsBigPicture()
        {
            var d = RuleEngine.Decide(new[] { D.Tv() }, D.Config(Rule.OnlyBigPictureActive));
            Assert.Equal(Mode.BigPicture, d.Mode);
        }

        [Fact]
        public void Only_TvPlusMonitor_IsDesktop()
        {
            var d = RuleEngine.Decide(new[] { D.Tv(primary: true), D.Monitor(primary: false) }, D.Config(Rule.OnlyBigPictureActive));
            Assert.Equal(Mode.Desktop, d.Mode);
            Assert.Contains("DEL41F2", d.Reason);
        }

        [Fact]
        public void UnknownDisplay_IsNotMarked()
        {
            var stranger = D.Make("Projector", "EPS0001", "HDMI", primary: true);
            Assert.Equal(Mode.Desktop, RuleEngine.Decide(new[] { stranger }, D.Config()).Mode);
        }

        [Fact]
        public void Match_IsCaseInsensitive_AndIgnoresPort()
        {
            var tvOnOtherPort = D.Make("LG TV SSCR2", "gsm5b7f", "HDMI", primary: true, devicePath: @"\\?\DISPLAY#GSM5B7F#other-port");
            Assert.Equal(Mode.BigPicture, RuleEngine.Decide(new[] { tvOnOtherPort }, D.Config()).Mode);
        }

        [Fact]
        public void IdenticalDisplays_AreToldApartByDevicePath()
        {
            var config = new AppConfig();
            config.Displays.Add(new SavedDisplay { HardwareId = "SAM0001", DevicePath = "path-A", BigPicture = true });
            config.Displays.Add(new SavedDisplay { HardwareId = "SAM0001", DevicePath = "path-B", BigPicture = false });

            var a = D.Make("Samsung", "SAM0001", "HDMI", primary: true, devicePath: "path-A");
            var b = D.Make("Samsung", "SAM0001", "HDMI", primary: true, devicePath: "path-B");

            Assert.True(RuleEngine.IsMarked(config, a));
            Assert.False(RuleEngine.IsMarked(config, b));
        }

        [Fact]
        public void HardwareId_IsParsedFromDevicePath()
        {
            Assert.Equal("GSM5B7F", DisplayDetector.HardwareIdFromDevicePath(@"\\?\DISPLAY#GSM5B7F#5&1a2b3c&0&UID4352#{e6f07b5f}"));
            Assert.Null(DisplayDetector.HardwareIdFromDevicePath(""));
            Assert.Null(DisplayDetector.HardwareIdFromDevicePath(null));
        }

        [Theory]
        [InlineData(5u, "HDMI")]
        [InlineData(10u, "DisplayPort")]
        [InlineData(0x80000000u, "Internal")]
        [InlineData(0xFFFFFFFFu, "Other")]
        public void Connector_IsMapped(uint tech, string expected)
            => Assert.Equal(expected, DisplayDetector.ConnectorName(tech));
    }
}
