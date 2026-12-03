using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace HDL.Core
{
    internal enum Mode { BigPicture, Desktop }

    internal enum Rule { PrimaryIsBigPicture, AnyBigPictureActive, OnlyBigPictureActive }

    /// <summary>How to open Hydra when the decision is Desktop.</summary>
    internal enum DesktopMode { Tray, Taskbar, None }

    /// <summary>Contents of config.json. Constructors and initializers are not run by the
    /// serializer, so defaults live in <see cref="SetDefaults"/>, called from both paths.</summary>
    [DataContract]
    internal sealed class AppConfig
    {
        public const int CurrentVersion = 1;

        [DataMember(Name = "version", Order = 0)] public int Version;
        [DataMember(Name = "hydraPath", Order = 1, EmitDefaultValue = false)] public string HydraPath;
        [DataMember(Name = "rule", Order = 2)] public string RuleName;
        [DataMember(Name = "desktopMode", Order = 3)] public string DesktopModeName;
        [DataMember(Name = "timing", Order = 4)] public TimingConfig Timing;
        [DataMember(Name = "displays", Order = 5)] public List<SavedDisplay> Displays;
        [DataMember(Name = "backup", Order = 6)] public BackupConfig Backup;
        [DataMember(Name = "logLevel", Order = 7)] public string LogLevel;
        [DataMember(Name = "checkForUpdates", Order = 8)] public bool CheckForUpdates;

        public AppConfig() => SetDefaults();

        [OnDeserializing]
        private void OnDeserializing(StreamingContext _) => SetDefaults();

        private void SetDefaults()
        {
            Version = CurrentVersion;
            RuleName = nameof(Core.Rule.PrimaryIsBigPicture);
            DesktopModeName = "tray";
            Timing = new TimingConfig();
            Displays = new List<SavedDisplay>();
            Backup = new BackupConfig();
            LogLevel = "info";
            CheckForUpdates = true;
        }

        public Rule Rule
        {
            get => ParseEnum(RuleName, Rule.PrimaryIsBigPicture);
            set => RuleName = value.ToString();
        }

        public DesktopMode DesktopMode
        {
            get => ParseEnum(DesktopModeName, DesktopMode.Tray);
            set => DesktopModeName = value.ToString().ToLowerInvariant();
        }

        /// <summary>Fills missing sections and clamps values to their allowed range.</summary>
        public AppConfig Normalize()
        {
            Version = CurrentVersion;
            Timing = Timing ?? new TimingConfig();
            Displays = Displays ?? new List<SavedDisplay>();
            Displays.RemoveAll(d => d == null || (string.IsNullOrEmpty(d.HardwareId) && string.IsNullOrEmpty(d.DevicePath)));
            Backup = Backup ?? new BackupConfig();
            RuleName = Rule.ToString();
            DesktopMode = DesktopMode;
            LogLevel = string.IsNullOrWhiteSpace(LogLevel) ? "info" : LogLevel.Trim().ToLowerInvariant();
            Timing.Clamp();
            return this;
        }

        public AppConfig Clone() => ConfigStore.Deserialize(ConfigStore.Serialize(this));

        private static T ParseEnum<T>(string value, T fallback) where T : struct
            => Enum.TryParse(value, true, out T parsed) && Enum.IsDefined(typeof(T), parsed) ? parsed : fallback;
    }

    [DataContract]
    internal sealed class TimingConfig
    {
        [DataMember(Name = "initialDelayMs", Order = 0)] public int InitialDelayMs;
        [DataMember(Name = "pollIntervalMs", Order = 1)] public int PollIntervalMs;
        [DataMember(Name = "detectTimeoutMs", Order = 2)] public int DetectTimeoutMs;
        [DataMember(Name = "stableReadings", Order = 3)] public int StableReadings;
        [DataMember(Name = "focusTimeoutMs", Order = 4)] public int FocusTimeoutMs;
        [DataMember(Name = "focusRetry", Order = 5)] public bool FocusRetry;
        [DataMember(Name = "fastDesktop", Order = 6)] public bool FastDesktop;

        public TimingConfig() => SetDefaults();

        [OnDeserializing]
        private void OnDeserializing(StreamingContext _) => SetDefaults();

        private void SetDefaults()
        {
            InitialDelayMs = 0;
            PollIntervalMs = 1000;
            DetectTimeoutMs = 12000;
            StableReadings = 2;
            FocusTimeoutMs = 15000;
            FocusRetry = true;
            FastDesktop = false;
        }

        public void Clamp()
        {
            InitialDelayMs = Range(InitialDelayMs, 0, 30000);
            PollIntervalMs = Range(PollIntervalMs, 250, 5000);
            DetectTimeoutMs = Range(DetectTimeoutMs, 0, 60000);
            StableReadings = Range(StableReadings, 1, 5);
            FocusTimeoutMs = Range(FocusTimeoutMs, 1000, 60000);
        }

        private static int Range(int v, int min, int max) => v < min ? min : v > max ? max : v;
    }

    /// <summary>A display seen at least once, and whether it means "Big Picture".</summary>
    [DataContract]
    internal sealed class SavedDisplay
    {
        [DataMember(Name = "hardwareId", Order = 0)] public string HardwareId;
        [DataMember(Name = "devicePath", Order = 1)] public string DevicePath;
        [DataMember(Name = "friendlyName", Order = 2)] public string FriendlyName;
        [DataMember(Name = "connector", Order = 3, EmitDefaultValue = false)] public string Connector;
        [DataMember(Name = "bigPicture", Order = 4)] public bool BigPicture;
        [DataMember(Name = "lastSeen", Order = 5, EmitDefaultValue = false)] public string LastSeen;

        public static SavedDisplay From(DisplayInfo d) => new SavedDisplay
        {
            HardwareId = d.HardwareId,
            DevicePath = d.DevicePath,
            FriendlyName = d.FriendlyName,
            Connector = d.Connector,
            LastSeen = DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz"),
        };
    }

    /// <summary>What HDL changed outside its own files, so it can be undone.</summary>
    [DataContract]
    internal sealed class BackupConfig
    {
        [DataMember(Name = "hydraRunName", Order = 0, EmitDefaultValue = false)] public string HydraRunName;
        [DataMember(Name = "hydraRunValue", Order = 1, EmitDefaultValue = false)] public string HydraRunValue;
    }
}
