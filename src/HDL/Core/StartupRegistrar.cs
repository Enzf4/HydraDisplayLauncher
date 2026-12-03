using System;

namespace HDL.Core
{
    internal sealed class RunEntry
    {
        public string Name { get; set; }
        public string Command { get; set; }

        /// <summary>False when the entry was turned off in Task Manager (Startup apps).</summary>
        public bool Enabled { get; set; }
    }

    /// <summary>Manages HKCU\...\Run for HDL itself and for Hydra's own autostart entry.</summary>
    internal sealed class StartupRegistrar
    {
        public const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
        public const string HdlValueName = "HydraDisplayLauncher";

        private readonly IRegistry _registry;

        public StartupRegistrar(IRegistry registry) => _registry = registry;

        public static string BuildHdlCommand(string exePath) => $"\"{exePath}\" --startup";

        public RunEntry GetHdlEntry()
        {
            var cmd = _registry.GetValue(Hive.CurrentUser, RunKey, HdlValueName) as string;
            return cmd == null ? null : new RunEntry { Name = HdlValueName, Command = cmd, Enabled = IsApproved(HdlValueName) };
        }

        /// <summary>True when the Run entry exists and points to <paramref name="exePath"/>.</summary>
        public bool IsHdlRegisteredFor(string exePath)
        {
            var entry = GetHdlEntry();
            return entry != null && AppPaths.SamePath(HydraLocator.ExtractExe(entry.Command), exePath);
        }

        public void RegisterHdl(string exePath)
        {
            _registry.SetString(Hive.CurrentUser, RunKey, HdlValueName, BuildHdlCommand(exePath));
            // A value left disabled in Task Manager would silently keep HDL off: clear it.
            _registry.DeleteValue(Hive.CurrentUser, ApprovedKey, HdlValueName);
        }

        public void UnregisterHdl()
        {
            _registry.DeleteValue(Hive.CurrentUser, RunKey, HdlValueName);
            _registry.DeleteValue(Hive.CurrentUser, ApprovedKey, HdlValueName);
        }

        /// <summary>Finds Hydra's own autostart: the value "Hydra" or any value whose command runs Hydra.exe.</summary>
        public RunEntry FindHydraAutostart()
        {
            foreach (var name in _registry.GetValueNames(Hive.CurrentUser, RunKey))
            {
                if (name == HdlValueName) continue;
                var cmd = _registry.GetValue(Hive.CurrentUser, RunKey, name) as string;
                bool byName = string.Equals(name, "Hydra", StringComparison.OrdinalIgnoreCase);
                bool byExe = HydraLocator.IsHydraExe(HydraLocator.ExtractExe(cmd) ?? "");
                if (byName || byExe)
                    return new RunEntry { Name = name, Command = cmd, Enabled = IsApproved(name) };
            }
            return null;
        }

        /// <summary>Removes Hydra's Run value, keeping a copy in the config so it can be restored.</summary>
        public bool DisableHydraAutostart(AppConfig config)
        {
            var entry = FindHydraAutostart();
            if (entry == null) return false;
            config.Backup.HydraRunName = entry.Name;
            config.Backup.HydraRunValue = entry.Command;
            _registry.DeleteValue(Hive.CurrentUser, RunKey, entry.Name);
            return true;
        }

        public bool RestoreHydraAutostart(AppConfig config)
        {
            var b = config.Backup;
            if (string.IsNullOrEmpty(b.HydraRunValue)) return false;
            _registry.SetString(Hive.CurrentUser, RunKey, string.IsNullOrEmpty(b.HydraRunName) ? "Hydra" : b.HydraRunName, b.HydraRunValue);
            b.HydraRunName = null;
            b.HydraRunValue = null;
            return true;
        }

        /// <summary>
        /// StartupApproved\Run holds a binary flag per Run value: an even first byte (02, 06) means
        /// enabled, an odd one (03, 07) means disabled in Task Manager. No value means enabled.
        /// </summary>
        private bool IsApproved(string valueName)
            => !(_registry.GetValue(Hive.CurrentUser, ApprovedKey, valueName) is byte[] flags && flags.Length > 0 && (flags[0] & 1) == 1);
    }
}
