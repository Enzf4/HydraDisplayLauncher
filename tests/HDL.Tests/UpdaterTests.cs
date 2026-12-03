using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using HDL.Core;
using Xunit;

namespace HDL.Tests
{
    public class UpdaterTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "hdl-update-tests-" + Guid.NewGuid().ToString("N"));

        public UpdaterTests() => Directory.CreateDirectory(_dir);

        public void Dispose()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        // ── versions ──

        [Theory]
        [InlineData("v1.2.0", "1.2.0")]
        [InlineData("1.3", "1.3.0")]
        [InlineData("v2.0.1-beta.1", "2.0.1")]
        [InlineData("1.2.0+abc123", "1.2.0")]
        [InlineData(" V1.10.0 ", "1.10.0")]
        public void ParseVersion_ReadsTheNumbers(string text, string expected)
            => Assert.Equal(Version.Parse(expected), Updater.ParseVersion(text));

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("latest")]
        [InlineData("v")]
        public void ParseVersion_RejectsNonVersions(string text) => Assert.Null(Updater.ParseVersion(text));

        [Theory]
        [InlineData("1.3.0", "1.2.0", true)]
        [InlineData("1.10.0", "1.9.0", true)]
        [InlineData("1.2.0", "1.2.0", false)]
        [InlineData("1.2.0", "1.3.0", false)]
        public void IsNewer_ComparesNumerically(string latest, string current, bool newer)
            => Assert.Equal(newer, Updater.IsNewer(Version.Parse(latest), Version.Parse(current)));

        [Fact]
        public void IsNewer_FalseWhenUnknown()
        {
            Assert.False(Updater.IsNewer(null, new Version(1, 2, 0)));
            Assert.False(Updater.IsNewer(new Version(1, 3, 0), null));
        }

        // ── latest release ──

        [Fact]
        public void FromTagUrl_BuildsThePageAndAssetLinks()
        {
            var r = Updater.FromTagUrl("https://github.com/Enzf4/HydraDisplayLauncher/releases/tag/v1.3.0");
            Assert.Equal(new Version(1, 3, 0), r.Version);
            Assert.Equal("https://github.com/Enzf4/HydraDisplayLauncher/releases/tag/v1.3.0", r.PageUrl);
            Assert.Equal("https://github.com/Enzf4/HydraDisplayLauncher/releases/download/v1.3.0/HDL-1.3.0-win-x64.zip", r.ZipUrl);
            Assert.Equal("https://github.com/Enzf4/HydraDisplayLauncher/releases/download/v1.3.0/HDL-1.3.0-win-x64.zip.sha256", r.ShaUrl);
        }

        [Fact]
        public void FromTagUrl_AcceptsARelativeLocation()
            => Assert.Equal(new Version(2, 0, 0), Updater.FromTagUrl("/Enzf4/HydraDisplayLauncher/releases/tag/v2.0.0").Version);

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("https://github.com/Enzf4/HydraDisplayLauncher/releases")] // no release published yet
        [InlineData("https://github.com/Enzf4/HydraDisplayLauncher/releases/tag/nightly")]
        [InlineData("https://github.com/login?return_to=x")]
        public void FromTagUrl_IgnoresAnythingElse(string location) => Assert.Null(Updater.FromTagUrl(location));

        // ── checksum ──

        [Fact]
        public void ParseSha256_ReadsTheHashBeforeTheFileName()
        {
            var hash = new string('a', 60) + "B0C1";
            Assert.Equal(hash.ToLowerInvariant(), Updater.ParseSha256(hash + "  HDL-1.3.0-win-x64.zip\r\n"));
        }

        [Theory]
        [InlineData("")]
        [InlineData("not a hash  HDL.zip")]
        [InlineData("abc123  HDL.zip")]
        public void ParseSha256_RejectsAnythingElse(string text) => Assert.Null(Updater.ParseSha256(text));

        [Fact]
        public void Sha256Of_HashesTheFile()
        {
            var file = Path.Combine(_dir, "a.txt");
            File.WriteAllText(file, "abc");
            Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", Updater.Sha256Of(file));
        }

        // ── zip ──

        private string Zip(params (string Name, string Content)[] entries)
        {
            var path = Path.Combine(_dir, "release.zip");
            using (var zip = ZipFile.Open(path, ZipArchiveMode.Create))
                foreach (var (name, content) in entries)
                    using (var w = new StreamWriter(zip.CreateEntry(name).Open(), Encoding.UTF8))
                        w.Write(content);
            return path;
        }

        [Fact]
        public void ExtractExe_FindsItInsideTheReleaseFolder()
        {
            var zip = Zip(("HDL-1.3.0-win-x64/README.md", "readme"), ("HDL-1.3.0-win-x64/HDL.exe", "new exe"));
            var exe = Updater.ExtractExe(zip, Path.Combine(_dir, "out"));
            Assert.Equal("HDL.exe", Path.GetFileName(exe));
            Assert.Equal("new exe", File.ReadAllText(exe));
        }

        [Fact]
        public void ExtractExe_WithoutExe_Throws()
        {
            var zip = Zip(("HDL-1.3.0-win-x64/README.md", "readme"));
            Assert.Throws<InvalidDataException>(() => Updater.ExtractExe(zip, Path.Combine(_dir, "out")));
        }

        // ── swap ──

        [Fact]
        public void Swap_PutsTheNewExeInPlaceAndKeepsTheOldAside()
        {
            var installed = Path.Combine(_dir, "HDL.exe");
            var fresh = Path.Combine(_dir, "new.exe");
            File.WriteAllText(installed, "old");
            File.WriteAllText(fresh, "new");

            Updater.Swap(installed, fresh);

            Assert.Equal("new", File.ReadAllText(installed));
            Assert.Equal("old", File.ReadAllText(installed + ".old"));
        }

        [Fact]
        public void Swap_ReplacesALeftoverOldFile()
        {
            var installed = Path.Combine(_dir, "HDL.exe");
            var fresh = Path.Combine(_dir, "new.exe");
            File.WriteAllText(installed, "current");
            File.WriteAllText(installed + ".old", "older");
            File.WriteAllText(fresh, "new");

            Updater.Swap(installed, fresh);

            Assert.Equal("new", File.ReadAllText(installed));
            Assert.Equal("current", File.ReadAllText(installed + ".old"));
        }

        [Fact]
        public void Swap_WhenTheCopyFails_RestoresTheInstalledExe()
        {
            var installed = Path.Combine(_dir, "HDL.exe");
            File.WriteAllText(installed, "old");

            Assert.ThrowsAny<IOException>(() => Updater.Swap(installed, Path.Combine(_dir, "missing.exe")));

            Assert.Equal("old", File.ReadAllText(installed));
            Assert.False(File.Exists(installed + ".old"));
        }

        [Fact]
        public void CleanupOld_DeletesTheLeftover()
        {
            var installed = Path.Combine(_dir, "HDL.exe");
            File.WriteAllText(installed, "new");
            File.WriteAllText(installed + ".old", "old");

            Assert.True(Updater.CleanupOld(installed));

            Assert.False(File.Exists(installed + ".old"));
            Assert.True(File.Exists(installed));
        }
    }
}
