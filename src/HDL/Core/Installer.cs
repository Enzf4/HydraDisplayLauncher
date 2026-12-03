using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace HDL.Core
{
    /// <summary>"Portable" install: copy the exe to %LOCALAPPDATA%\Programs, Start Menu shortcut, Run entry.</summary>
    internal static class Installer
    {
        /// <summary>
        /// A first install turns on Start with Windows. An update keeps the user's choice, so a
        /// disabled autostart stays disabled.
        /// </summary>
        /// <returns>Path of the installed exe.</returns>
        public static string Install()
        {
            bool update = File.Exists(AppPaths.InstalledExe);
            var registrar = new StartupRegistrar(new WindowsRegistry());
            bool startup = !update || registrar.GetHdlEntry() != null;

            Directory.CreateDirectory(AppPaths.InstallDir);
            if (!AppPaths.IsRunningInstalled)
                File.Copy(AppPaths.CurrentExe, AppPaths.InstalledExe, true);
            CreateShortcut(AppPaths.StartMenuShortcut, AppPaths.InstalledExe);
            if (startup) registrar.RegisterHdl(AppPaths.InstalledExe);
            Log.Info($"{(update ? "updated" : "installed")} at {AppPaths.InstalledExe} (startup={startup})");
            return AppPaths.InstalledExe;
        }

        /// <summary>Removes the Run entry, shortcut, settings, logs and the install folder.</summary>
        public static void Uninstall(AppConfig config, bool restoreHydraAutostart)
        {
            var registrar = new StartupRegistrar(new WindowsRegistry());
            registrar.UnregisterHdl();
            if (restoreHydraAutostart) registrar.RestoreHydraAutostart(config);

            TryDelete(() => File.Delete(AppPaths.StartMenuShortcut));
            Log.Init(null, LogLevel.Error); // stop writing before the log folder goes away
            TryDelete(() => Directory.Delete(AppPaths.ConfigDir, true));
            TryDelete(() => Directory.Delete(AppPaths.LogDir, true));

            if (!Directory.Exists(AppPaths.InstallDir)) return;
            if (AppPaths.IsRunningInstalled)
            {
                // The running exe cannot delete itself: let cmd do it once we have exited.
                Process.Start(new ProcessStartInfo("cmd.exe",
                    $"/c ping 127.0.0.1 -n 3 > nul & rmdir /s /q \"{AppPaths.InstallDir}\"")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden,
                })?.Dispose();
            }
            else
            {
                TryDelete(() => Directory.Delete(AppPaths.InstallDir, true));
            }
        }

        private static void CreateShortcut(string lnkPath, string target)
        {
            var shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return;
            dynamic shell = Activator.CreateInstance(shellType);
            try
            {
                dynamic lnk = shell.CreateShortcut(lnkPath);
                lnk.TargetPath = target;
                lnk.WorkingDirectory = Path.GetDirectoryName(target);
                lnk.Description = "Hydra Display Launcher";
                lnk.Save();
                Marshal.FinalReleaseComObject(lnk);
            }
            finally
            {
                Marshal.FinalReleaseComObject(shell);
            }
        }

        private static void TryDelete(Action delete)
        {
            try { delete(); }
            catch (DirectoryNotFoundException) { }
            catch (FileNotFoundException) { }
            catch (Exception ex) { Log.Warn("uninstall: " + ex.Message); }
        }
    }
}
