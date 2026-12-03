using System;
using System.IO;

namespace HDL.Core
{
    /// <summary>Every location HDL reads or writes. All per-user: no admin rights needed.</summary>
    internal static class AppPaths
    {
        public const string AppFolderName = "HydraDisplayLauncher";
        public const string ExeName = "HDL.exe";

        private static string Env(Environment.SpecialFolder f) => Environment.GetFolderPath(f);

        public static string ConfigDir => Path.Combine(Env(Environment.SpecialFolder.ApplicationData), AppFolderName);
        public static string ConfigFile => Path.Combine(ConfigDir, "config.json");
        public static string LogDir => Path.Combine(Env(Environment.SpecialFolder.LocalApplicationData), AppFolderName);
        public static string LogFile => Path.Combine(LogDir, "hdl.log");
        public static string InstallDir => Path.Combine(Env(Environment.SpecialFolder.LocalApplicationData), "Programs", AppFolderName);
        public static string InstalledExe => Path.Combine(InstallDir, ExeName);
        public static string StartMenuShortcut => Path.Combine(Env(Environment.SpecialFolder.Programs), "Hydra Display Launcher.lnk");

        public static string CurrentExe => System.Reflection.Assembly.GetEntryAssembly()?.Location ?? ExeName;

        public static bool IsRunningInstalled => SamePath(CurrentExe, InstalledExe);

        public static bool SamePath(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return false;
            try { return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase); }
            catch { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }
        }
    }
}
