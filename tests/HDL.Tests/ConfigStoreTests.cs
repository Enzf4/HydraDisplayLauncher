using System;
using System.IO;
using HDL.Core;
using Xunit;

namespace HDL.Tests
{
    public class ConfigStoreTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "hdl-tests-" + Guid.NewGuid().ToString("N"));
        private string ConfigPath => Path.Combine(_dir, "config.json");

        public void Dispose()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        [Fact]
        public void Missing_ReturnsDefaults()
        {
            var status = new ConfigStore(ConfigPath).Load(out var config);
            Assert.Equal(LoadStatus.Missing, status);
            Assert.Equal(Rule.PrimaryIsBigPicture, config.Rule);
            Assert.Equal(DesktopMode.Tray, config.DesktopMode);
            Assert.Equal(12000, config.Timing.DetectTimeoutMs);
            Assert.True(config.Timing.FocusRetry);
        }

        [Fact]
        public void SaveAndLoad_RoundTrips()
        {
            var store = new ConfigStore(ConfigPath);
            var config = D.Config(Rule.OnlyBigPictureActive);
            config.HydraPath = @"C:\Users\me\AppData\Local\Programs\Hydra\Hydra.exe";
            config.DesktopMode = DesktopMode.Taskbar;
            config.Timing.DetectTimeoutMs = 20000;
            store.Save(config);
            store.Save(config); // second save goes through File.Replace

            Assert.Equal(LoadStatus.Ok, store.Load(out var loaded));
            Assert.Equal(config.HydraPath, loaded.HydraPath);
            Assert.Equal(Rule.OnlyBigPictureActive, loaded.Rule);
            Assert.Equal(DesktopMode.Taskbar, loaded.DesktopMode);
            Assert.Equal(20000, loaded.Timing.DetectTimeoutMs);
            Assert.Equal(2, loaded.Displays.Count);
            Assert.True(loaded.Displays[0].BigPicture);
        }

        [Fact]
        public void Json_UsesReadableNames()
        {
            var json = System.Text.RegularExpressions.Regex.Replace(ConfigStore.Serialize(D.Config()), @"\s", "");
            Assert.Contains("\"rule\":\"PrimaryIsBigPicture\"", json);
            Assert.Contains("\"desktopMode\":\"tray\"", json);
            Assert.Contains("\"hardwareId\":\"GSM5B7F\"", json);
        }

        [Fact]
        public void MissingFields_GetDefaults_AndUnknownFieldsAreIgnored()
        {
            var config = ConfigStore.Deserialize("{\"version\":1,\"timing\":{\"detectTimeoutMs\":5000},\"futureOption\":42}");
            Assert.Equal(5000, config.Timing.DetectTimeoutMs);
            Assert.Equal(1000, config.Timing.PollIntervalMs);
            Assert.Equal(2, config.Timing.StableReadings);
            Assert.True(config.Timing.FocusRetry);
            Assert.Equal(Rule.PrimaryIsBigPicture, config.Rule);
            Assert.NotNull(config.Displays);
        }

        [Fact]
        public void CheckForUpdates_IsOnByDefault_AndRoundTripsOff()
        {
            Assert.True(new AppConfig().CheckForUpdates);
            Assert.True(ConfigStore.Deserialize("{\"version\":1}").CheckForUpdates);

            var config = D.Config();
            config.CheckForUpdates = false;
            var json = ConfigStore.Serialize(config);
            Assert.Contains("\"checkForUpdates\":false", System.Text.RegularExpressions.Regex.Replace(json, @"\s", ""));
            Assert.False(ConfigStore.Deserialize(json).CheckForUpdates);
        }

        [Fact]
        public void OutOfRangeValues_AreClamped()
        {
            var config = ConfigStore.Deserialize(
                "{\"rule\":\"nonsense\",\"desktopMode\":\"TASKBAR\",\"timing\":{\"pollIntervalMs\":1,\"detectTimeoutMs\":999999,\"stableReadings\":0,\"initialDelayMs\":-5}}");
            Assert.Equal(Rule.PrimaryIsBigPicture, config.Rule);
            Assert.Equal(DesktopMode.Taskbar, config.DesktopMode);
            Assert.Equal(250, config.Timing.PollIntervalMs);
            Assert.Equal(60000, config.Timing.DetectTimeoutMs);
            Assert.Equal(1, config.Timing.StableReadings);
            Assert.Equal(0, config.Timing.InitialDelayMs);
        }

        [Fact]
        public void Corrupt_IsMovedAside_AndDefaultsAreWritten()
        {
            Directory.CreateDirectory(_dir);
            File.WriteAllText(ConfigPath, "{ this is not json");

            var status = new ConfigStore(ConfigPath).Load(out var config);

            Assert.Equal(LoadStatus.Corrupt, status);
            Assert.Equal("{ this is not json", File.ReadAllText(Path.Combine(_dir, "config.bad.json")));
            Assert.Equal(LoadStatus.Ok, new ConfigStore(ConfigPath).Load(out _));
            Assert.Empty(config.Displays);
        }
    }
}
