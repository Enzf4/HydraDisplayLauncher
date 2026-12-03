using System;
using System.Collections.Generic;
using System.Linq;
using HDL.Core;

namespace HDL.Tests
{
    internal static class D
    {
        public static DisplayInfo Tv(bool primary = true) => Make("LG TV SSCR2", "GSM5B7F", "HDMI", primary);
        public static DisplayInfo Monitor(bool primary = true) => Make("DELL U2422H", "DEL41F2", "DisplayPort", primary);

        public static DisplayInfo Make(string name, string id, string connector, bool primary, string devicePath = null) => new DisplayInfo
        {
            FriendlyName = name,
            HardwareId = id,
            DevicePath = devicePath ?? $@"\\?\DISPLAY#{id}#5&1a2b3c&0&UID4352#{{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}}",
            Connector = connector,
            IsPrimary = primary,
            Width = 1920,
            Height = 1080,
            RefreshHz = 60,
        };

        /// <summary>Config with the TV marked as Big Picture and the monitor known but not marked.</summary>
        public static AppConfig Config(Rule rule = Rule.PrimaryIsBigPicture)
        {
            var c = new AppConfig { Rule = rule };
            c.Displays.Add(new SavedDisplay { HardwareId = "GSM5B7F", FriendlyName = "LG TV SSCR2", BigPicture = true });
            c.Displays.Add(new SavedDisplay { HardwareId = "DEL41F2", FriendlyName = "DELL U2422H", BigPicture = false });
            return c;
        }
    }

    /// <summary>Clock that only moves when the code under test sleeps.</summary>
    internal sealed class FakeClock : IClock
    {
        public long ElapsedMs { get; private set; }
        public void Sleep(int ms) => ElapsedMs += ms;
    }

    /// <summary>Returns a different set of displays depending on the (fake) time.</summary>
    internal sealed class TimelineDisplaySource : IDisplaySource
    {
        private readonly IClock _clock;
        private readonly List<(long from, DisplayInfo[] displays)> _timeline = new List<(long, DisplayInfo[])>();

        public TimelineDisplaySource(IClock clock) => _clock = clock;

        public int Reads { get; private set; }

        public TimelineDisplaySource At(long ms, params DisplayInfo[] displays)
        {
            _timeline.Add((ms, displays));
            return this;
        }

        public IList<DisplayInfo> GetActive()
        {
            Reads++;
            return _timeline.Where(t => t.from <= _clock.ElapsedMs).OrderBy(t => t.from).LastOrDefault().displays?.ToList()
                   ?? new List<DisplayInfo>();
        }
    }

    internal sealed class FakeRegistry : IRegistry
    {
        private readonly Dictionary<string, Dictionary<string, object>> _keys =
            new Dictionary<string, Dictionary<string, object>>(StringComparer.OrdinalIgnoreCase);

        private static string K(Hive hive, string key) => hive + "\\" + key.TrimEnd('\\');

        public FakeRegistry Set(Hive hive, string key, string name, object value)
        {
            if (!_keys.TryGetValue(K(hive, key), out var values))
                _keys[K(hive, key)] = values = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            values[name] = value;
            return this;
        }

        public object GetValue(Hive hive, string key, string name)
            => _keys.TryGetValue(K(hive, key), out var v) && v.TryGetValue(name, out var o) ? o : null;

        public IList<string> GetValueNames(Hive hive, string key)
            => _keys.TryGetValue(K(hive, key), out var v) ? v.Keys.ToList() : new List<string>();

        public IList<string> GetSubKeyNames(Hive hive, string key)
        {
            var prefix = K(hive, key) + "\\";
            return _keys.Keys.Where(k => k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                .Select(k => k.Substring(prefix.Length).Split('\\')[0]).Distinct().ToList();
        }

        public void SetString(Hive hive, string key, string name, string value) => Set(hive, key, name, value);

        public void DeleteValue(Hive hive, string key, string name)
        {
            if (_keys.TryGetValue(K(hive, key), out var v)) v.Remove(name);
        }
    }
}
