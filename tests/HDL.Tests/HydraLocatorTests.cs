using System.Collections.Generic;
using HDL.Core;
using Xunit;

namespace HDL.Tests
{
    public class HydraLocatorTests
    {
        private const string LocalAppData = @"C:\Users\me\AppData\Local";
        private const string DefaultExe = @"C:\Users\me\AppData\Local\Programs\Hydra\Hydra.exe";
        private const string Protocol = @"Software\Classes\hydralauncher\shell\open\command";
        private const string Uninstall = @"Software\Microsoft\Windows\CurrentVersion\Uninstall";

        private static HydraLocator Locator(FakeRegistry reg, params string[] existingFiles)
        {
            var files = new HashSet<string>(existingFiles, System.StringComparer.OrdinalIgnoreCase);
            return new HydraLocator(reg, files.Contains, LocalAppData);
        }

        [Fact]
        public void SavedPath_WinsWhenItExists()
        {
            var reg = new FakeRegistry().Set(Hive.CurrentUser, Protocol, "", "\"D:\\Other\\Hydra.exe\" \"%1\"");
            Assert.Equal(@"E:\Games\Hydra\Hydra.exe", Locator(reg, @"E:\Games\Hydra\Hydra.exe", @"D:\Other\Hydra.exe").Locate(@"E:\Games\Hydra\Hydra.exe"));
        }

        [Fact]
        public void ProtocolHandler_IsUsedWhenSavedPathIsGone()
        {
            var reg = new FakeRegistry().Set(Hive.CurrentUser, Protocol, "", "\"D:\\Apps\\Hydra\\Hydra.exe\" \"%1\"");
            Assert.Equal(@"D:\Apps\Hydra\Hydra.exe", Locator(reg, @"D:\Apps\Hydra\Hydra.exe").Locate(@"C:\gone\Hydra.exe"));
        }

        [Fact]
        public void ProtocolHandler_PointingToElectronDev_IsIgnored()
        {
            var reg = new FakeRegistry().Set(Hive.CurrentUser, Protocol, "", "\"C:\\dev\\electron.exe\" \"C:\\dev\\hydra\" \"%1\"");
            Assert.Equal(DefaultExe, Locator(reg, @"C:\dev\electron.exe", DefaultExe).Locate(null));
        }

        [Fact]
        public void UninstallEntry_PerUser()
        {
            var reg = new FakeRegistry()
                .Set(Hive.CurrentUser, Uninstall + @"\{guid}", "DisplayName", "Hydra 3.7.2")
                .Set(Hive.CurrentUser, Uninstall + @"\{guid}", "InstallLocation", @"F:\Hydra");
            Assert.Equal(@"F:\Hydra\Hydra.exe", Locator(reg, @"F:\Hydra\Hydra.exe").Locate(null));
        }

        [Fact]
        public void UninstallEntry_PerMachine_UsesDisplayIconWhenNoLocation()
        {
            var reg = new FakeRegistry()
                .Set(Hive.LocalMachine, Uninstall + @"\{guid}", "DisplayName", "Hydra")
                .Set(Hive.LocalMachine, Uninstall + @"\{guid}", "DisplayIcon", @"C:\Program Files\Hydra\Hydra.exe,0");
            Assert.Equal(@"C:\Program Files\Hydra\Hydra.exe", Locator(reg, @"C:\Program Files\Hydra\Hydra.exe").Locate(null));
        }

        [Fact]
        public void UninstallEntry_OtherAppsNamedHydraSomething_AreIgnored()
        {
            var reg = new FakeRegistry()
                .Set(Hive.CurrentUser, Uninstall + @"\x", "DisplayName", "Hydrangea Photo Editor")
                .Set(Hive.CurrentUser, Uninstall + @"\x", "InstallLocation", @"C:\Hydrangea");
            Assert.Null(Locator(reg, @"C:\Hydrangea\Hydra.exe").Locate(null));
        }

        [Fact]
        public void DefaultFolder_IsTheLastResort()
            => Assert.Equal(DefaultExe, Locator(new FakeRegistry(), DefaultExe).Locate(null));

        [Fact]
        public void NothingFound_ReturnsNull()
            => Assert.Null(Locator(new FakeRegistry()).Locate(null));

        [Theory]
        [InlineData("\"C:\\A B\\Hydra.exe\" \"%1\"", @"C:\A B\Hydra.exe")]
        [InlineData(@"C:\Hydra\Hydra.exe --hidden", @"C:\Hydra\Hydra.exe")]
        [InlineData(@"C:\Hydra\Hydra.exe,0", @"C:\Hydra\Hydra.exe")]
        [InlineData("  ", null)]
        public void ExtractExe(string command, string expected)
            => Assert.Equal(expected, HydraLocator.ExtractExe(command));
    }

    public class StartupRegistrarTests
    {
        private const string Run = StartupRegistrar.RunKey;
        private const string Approved = StartupRegistrar.ApprovedKey;

        [Fact]
        public void FindsHydraAutostart_ByName()
        {
            var reg = new FakeRegistry().Set(Hive.CurrentUser, Run, "Hydra", "\"C:\\x\\Hydra.exe\" --hidden");
            var entry = new StartupRegistrar(reg).FindHydraAutostart();
            Assert.Equal("Hydra", entry.Name);
            Assert.True(entry.Enabled);
        }

        [Fact]
        public void FindsHydraAutostart_ByExecutable()
        {
            var reg = new FakeRegistry().Set(Hive.CurrentUser, Run, "electron.app.Hydra", @"C:\x\Hydra.exe");
            Assert.Equal("electron.app.Hydra", new StartupRegistrar(reg).FindHydraAutostart().Name);
        }

        [Fact]
        public void HydraAutostart_DisabledInTaskManager_IsReportedAsDisabled()
        {
            var reg = new FakeRegistry()
                .Set(Hive.CurrentUser, Run, "Hydra", @"C:\x\Hydra.exe")
                .Set(Hive.CurrentUser, Approved, "Hydra", new byte[] { 3, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 });
            Assert.False(new StartupRegistrar(reg).FindHydraAutostart().Enabled);
        }

        [Fact]
        public void HdlEntry_IsNotMistakenForHydra()
        {
            var reg = new FakeRegistry().Set(Hive.CurrentUser, Run, StartupRegistrar.HdlValueName, "\"C:\\x\\HDL.exe\" --startup");
            Assert.Null(new StartupRegistrar(reg).FindHydraAutostart());
        }

        [Fact]
        public void DisableThenRestore_RoundTrips()
        {
            var reg = new FakeRegistry().Set(Hive.CurrentUser, Run, "Hydra", "\"C:\\x\\Hydra.exe\" --hidden");
            var registrar = new StartupRegistrar(reg);
            var config = new AppConfig();

            Assert.True(registrar.DisableHydraAutostart(config));
            Assert.Null(registrar.FindHydraAutostart());
            Assert.Equal("\"C:\\x\\Hydra.exe\" --hidden", config.Backup.HydraRunValue);

            Assert.True(registrar.RestoreHydraAutostart(config));
            Assert.Equal("\"C:\\x\\Hydra.exe\" --hidden", reg.GetValue(Hive.CurrentUser, Run, "Hydra"));
            Assert.Null(config.Backup.HydraRunValue);
        }

        [Fact]
        public void RegisterHdl_WritesCommand_AndClearsTaskManagerDisable()
        {
            var reg = new FakeRegistry().Set(Hive.CurrentUser, Approved, StartupRegistrar.HdlValueName, new byte[] { 3 });
            var registrar = new StartupRegistrar(reg);

            registrar.RegisterHdl(@"C:\Apps\HDL.exe");

            Assert.Equal("\"C:\\Apps\\HDL.exe\" --startup", reg.GetValue(Hive.CurrentUser, Run, StartupRegistrar.HdlValueName));
            Assert.True(registrar.GetHdlEntry().Enabled);
        }
    }
}
