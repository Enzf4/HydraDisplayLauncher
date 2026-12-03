using System;
using System.IO;
using System.Text.RegularExpressions;

namespace HDL.Core
{
    /// <summary>Finds Hydra.exe: saved path → protocol handler → uninstall entries → default folder.</summary>
    internal sealed class HydraLocator
    {
        private const string ProtocolCommandKey = @"Software\Classes\hydralauncher\shell\open\command";
        private static readonly string[] UninstallKeys =
        {
            @"Software\Microsoft\Windows\CurrentVersion\Uninstall",
            @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall",
        };

        // electron-builder writes "Hydra" or "Hydra 3.x.y" as DisplayName.
        private static readonly Regex HydraDisplayName = new Regex(@"^Hydra(\s+v?\d[\w.\-]*)?$", RegexOptions.IgnoreCase);

        private readonly IRegistry _registry;
        private readonly Func<string, bool> _fileExists;
        private readonly string _localAppData;

        public HydraLocator(IRegistry registry, Func<string, bool> fileExists = null, string localAppData = null)
        {
            _registry = registry;
            _fileExists = fileExists ?? File.Exists;
            _localAppData = localAppData ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        }

        /// <returns>The full path to Hydra.exe, or null.</returns>
        public string Locate(string savedPath)
        {
            if (Exists(savedPath)) return savedPath;

            var fromProtocol = ExtractExe(_registry.GetValue(Hive.CurrentUser, ProtocolCommandKey, "") as string);
            if (Exists(fromProtocol) && IsHydraExe(fromProtocol)) return fromProtocol;

            foreach (var hive in new[] { Hive.CurrentUser, Hive.LocalMachine })
            {
                var found = FromUninstall(hive);
                if (found != null) return found;
            }

            var fallback = Path.Combine(_localAppData, "Programs", "Hydra", "Hydra.exe");
            return Exists(fallback) ? fallback : null;
        }

        private string FromUninstall(Hive hive)
        {
            foreach (var root in UninstallKeys)
            {
                foreach (var sub in SafeSubKeys(hive, root))
                {
                    var key = root + "\\" + sub;
                    var name = _registry.GetValue(hive, key, "DisplayName") as string;
                    if (name == null || !HydraDisplayName.IsMatch(name.Trim())) continue;

                    var location = _registry.GetValue(hive, key, "InstallLocation") as string;
                    if (!string.IsNullOrWhiteSpace(location))
                    {
                        var exe = Path.Combine(location.Trim().Trim('"'), "Hydra.exe");
                        if (Exists(exe)) return exe;
                    }

                    var icon = ExtractExe(_registry.GetValue(hive, key, "DisplayIcon") as string);
                    if (Exists(icon) && IsHydraExe(icon)) return icon;
                }
            }
            return null;
        }

        private System.Collections.Generic.IList<string> SafeSubKeys(Hive hive, string key)
        {
            try { return _registry.GetSubKeyNames(hive, key); }
            catch { return new string[0]; }
        }

        private bool Exists(string path) => !string.IsNullOrWhiteSpace(path) && _fileExists(path);

        public static bool IsHydraExe(string path)
            => string.Equals(Path.GetFileName(path), "Hydra.exe", StringComparison.OrdinalIgnoreCase);

        /// <summary>Gets the executable out of a command line: <c>"C:\x\Hydra.exe" "%1"</c> → <c>C:\x\Hydra.exe</c>.</summary>
        public static string ExtractExe(string command)
        {
            if (string.IsNullOrWhiteSpace(command)) return null;
            command = command.Trim();

            if (command[0] == '"')
            {
                int end = command.IndexOf('"', 1);
                return end > 1 ? command.Substring(1, end - 1) : null;
            }

            int exe = command.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
            if (exe > 0) return command.Substring(0, exe + 4);

            int comma = command.IndexOf(',');   // DisplayIcon may be "path,0"
            if (comma > 0) return command.Substring(0, comma);

            int space = command.IndexOf(' ');
            return space > 0 ? command.Substring(0, space) : command;
        }
    }
}
