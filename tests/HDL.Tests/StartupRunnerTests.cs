using HDL.Core;
using Xunit;

namespace HDL.Tests
{
    public class StartupRunnerTests
    {
        [Fact]
        public void TvAppearsAfterFiveSeconds_IsBigPicture()
        {
            var clock = new FakeClock();
            var source = new TimelineDisplaySource(clock)
                .At(0, D.Monitor(primary: true))
                .At(5000, D.Tv(primary: true));

            var d = StartupRunner.WaitForDecision(D.Config(), source, clock);

            Assert.Equal(Mode.BigPicture, d.Mode);
            // Seen at 5 s, confirmed by the 2nd stable reading 1 s later.
            Assert.Equal(6000, d.WaitedMs);
        }

        [Fact]
        public void TvNeverAppears_IsDesktopAtTimeout()
        {
            var clock = new FakeClock();
            var source = new TimelineDisplaySource(clock).At(0, D.Monitor());

            var d = StartupRunner.WaitForDecision(D.Config(), source, clock);

            Assert.Equal(Mode.Desktop, d.Mode);
            Assert.Equal(12000, d.WaitedMs);
            Assert.Equal(13, source.Reads);
        }

        [Fact]
        public void TvPresentFromTheStart_DecidesAfterStableReadings()
        {
            var clock = new FakeClock();
            var config = D.Config();
            config.Timing.StableReadings = 3;
            var source = new TimelineDisplaySource(clock).At(0, D.Tv());

            var d = StartupRunner.WaitForDecision(config, source, clock);

            Assert.Equal(Mode.BigPicture, d.Mode);
            Assert.Equal(2000, d.WaitedMs);
            Assert.Equal(3, source.Reads);
        }

        [Fact]
        public void TransientTv_IsNotEnough()
        {
            // The TV flickers for one reading (e.g. HDMI handshake) and then the monitor takes over.
            var clock = new FakeClock();
            var source = new TimelineDisplaySource(clock)
                .At(0, D.Monitor())
                .At(2000, D.Tv())
                .At(3000, D.Monitor());

            var d = StartupRunner.WaitForDecision(D.Config(), source, clock);

            Assert.Equal(Mode.Desktop, d.Mode);
        }

        [Fact]
        public void TvArrivingExactlyAtTheDeadline_StillWins()
        {
            var clock = new FakeClock();
            var source = new TimelineDisplaySource(clock)
                .At(0, D.Monitor())
                .At(12000, D.Tv());

            Assert.Equal(Mode.BigPicture, StartupRunner.WaitForDecision(D.Config(), source, clock).Mode);
        }

        [Fact]
        public void NoDisplaysAtFirst_KeepsPolling()
        {
            var clock = new FakeClock();
            var source = new TimelineDisplaySource(clock).At(3000, D.Tv());

            var d = StartupRunner.WaitForDecision(D.Config(), source, clock);

            Assert.Equal(Mode.BigPicture, d.Mode);
            Assert.Equal(4000, d.WaitedMs);
        }

        [Fact]
        public void InitialDelay_IsCountedInWaitedTime()
        {
            var clock = new FakeClock();
            var config = D.Config();
            config.Timing.InitialDelayMs = 3000;
            var source = new TimelineDisplaySource(clock).At(0, D.Tv());

            var d = StartupRunner.WaitForDecision(config, source, clock);

            Assert.Equal(4000, d.WaitedMs);
        }

        [Fact]
        public void ZeroTimeout_ReadsOnce()
        {
            var clock = new FakeClock();
            var config = D.Config();
            config.Timing.DetectTimeoutMs = 0;
            var source = new TimelineDisplaySource(clock).At(0, D.Monitor());

            var d = StartupRunner.WaitForDecision(config, source, clock);

            Assert.Equal(Mode.Desktop, d.Mode);
            Assert.Equal(1, source.Reads);
        }

        [Fact]
        public void FastDesktop_SkipsWaitWithoutHdmi()
        {
            var clock = new FakeClock();
            var config = D.Config();
            config.Timing.FastDesktop = true;
            var source = new TimelineDisplaySource(clock).At(0, D.Monitor()); // DisplayPort

            var d = StartupRunner.WaitForDecision(config, source, clock);

            Assert.Equal(Mode.Desktop, d.Mode);
            Assert.Equal(0, d.WaitedMs);
        }

        [Fact]
        public void FastDesktop_StillWaitsWhenAnHdmiDisplayIsOn()
        {
            var clock = new FakeClock();
            var config = D.Config();
            config.Timing.FastDesktop = true;
            var hdmiMonitor = D.Make("AOC 24G2", "AOC2402", "HDMI", primary: true);
            var source = new TimelineDisplaySource(clock).At(0, hdmiMonitor);

            Assert.Equal(12000, StartupRunner.WaitForDecision(config, source, clock).WaitedMs);
        }

        // Enums are internal to HDL, and xUnit test methods must be public: pass names instead.
        [Theory]
        [InlineData("BigPicture", "Tray", false, "StartBigPicture")]
        [InlineData("BigPicture", "Tray", true, "StartBigPicture")]
        [InlineData("Desktop", "Tray", false, "StartHidden")]
        [InlineData("Desktop", "Taskbar", false, "StartMinimized")]
        [InlineData("Desktop", "None", false, "None")]
        [InlineData("Desktop", "Tray", true, "None")]
        [InlineData("Desktop", "Taskbar", true, "None")]
        public void LaunchPlan_FollowsTheDecisionTable(string mode, string desktop, bool running, string expected)
        {
            var action = HydraLauncher.Plan(Parse<Mode>(mode), Parse<DesktopMode>(desktop), running);
            Assert.Equal(expected, action.ToString());
        }

        private static T Parse<T>(string name) where T : struct => (T)System.Enum.Parse(typeof(T), name);

        [Fact]
        public void LaunchArguments()
        {
            Assert.Equal("--big-picture", HydraLauncher.Arguments(LaunchAction.StartBigPicture));
            Assert.Equal("--hidden", HydraLauncher.Arguments(LaunchAction.StartHidden));
            Assert.Equal("", HydraLauncher.Arguments(LaunchAction.StartMinimized));
        }
    }
}
