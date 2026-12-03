using System.Collections.Generic;
using Microsoft.Win32;

namespace HDL.Core
{
    internal enum Hive { CurrentUser, LocalMachine }

    /// <summary>The few registry operations HDL needs, behind an interface for tests.</summary>
    internal interface IRegistry
    {
        object GetValue(Hive hive, string key, string name);
        IList<string> GetValueNames(Hive hive, string key);
        IList<string> GetSubKeyNames(Hive hive, string key);
        void SetString(Hive hive, string key, string name, string value);
        void DeleteValue(Hive hive, string key, string name);
    }

    internal sealed class WindowsRegistry : IRegistry
    {
        private static RegistryKey Root(Hive hive) => hive == Hive.LocalMachine ? Registry.LocalMachine : Registry.CurrentUser;

        public object GetValue(Hive hive, string key, string name)
        {
            using (var k = Root(hive).OpenSubKey(key)) return k?.GetValue(name);
        }

        public IList<string> GetValueNames(Hive hive, string key)
        {
            using (var k = Root(hive).OpenSubKey(key)) return k?.GetValueNames() ?? new string[0];
        }

        public IList<string> GetSubKeyNames(Hive hive, string key)
        {
            using (var k = Root(hive).OpenSubKey(key)) return k?.GetSubKeyNames() ?? new string[0];
        }

        public void SetString(Hive hive, string key, string name, string value)
        {
            using (var k = Root(hive).CreateSubKey(key)) k.SetValue(name, value, RegistryValueKind.String);
        }

        public void DeleteValue(Hive hive, string key, string name)
        {
            using (var k = Root(hive).OpenSubKey(key, true)) k?.DeleteValue(name, false);
        }
    }
}
