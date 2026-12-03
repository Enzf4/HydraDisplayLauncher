using System;
using System.Collections.Generic;
using System.Linq;

namespace HDL.Core
{
    internal sealed class Decision
    {
        public Mode Mode { get; set; }
        public string Reason { get; set; }
        public IList<DisplayInfo> Snapshot { get; set; } = new List<DisplayInfo>();
        public long WaitedMs { get; set; }
    }

    /// <summary>Pure function: active displays + config → Big Picture or Desktop.</summary>
    internal static class RuleEngine
    {
        public static Decision Decide(IList<DisplayInfo> active, AppConfig config)
        {
            active = active ?? new List<DisplayInfo>();
            if (active.Count == 0) return Make(Mode.Desktop, Strings.ReasonNoDisplay, active);

            switch (config.Rule)
            {
                case Rule.AnyBigPictureActive:
                {
                    var marked = active.FirstOrDefault(d => IsMarked(config, d));
                    return marked != null
                        ? Make(Mode.BigPicture, string.Format(Strings.ReasonActiveMarked, marked.Describe()), active)
                        : Make(Mode.Desktop, Strings.ReasonNoMarkedActive, active);
                }

                case Rule.OnlyBigPictureActive:
                {
                    var unmarked = active.FirstOrDefault(d => !IsMarked(config, d));
                    return unmarked == null
                        ? Make(Mode.BigPicture, Strings.ReasonAllMarked, active)
                        : Make(Mode.Desktop, string.Format(Strings.ReasonActiveNotMarked, unmarked.Describe()), active);
                }

                default: // PrimaryIsBigPicture
                {
                    // Mirrored displays share the primary source, so more than one can be primary.
                    var primaries = active.Where(d => d.IsPrimary).ToList();
                    if (primaries.Count == 0) primaries.Add(active[0]);
                    var marked = primaries.FirstOrDefault(d => IsMarked(config, d));
                    return marked != null
                        ? Make(Mode.BigPicture, string.Format(Strings.ReasonPrimaryMarked, marked.Describe()), active)
                        : Make(Mode.Desktop, string.Format(Strings.ReasonPrimaryNotMarked, primaries[0].Describe()), active);
                }
            }
        }

        public static bool IsMarked(AppConfig config, DisplayInfo display)
            => FindSaved(config.Displays, display)?.BigPicture == true;

        /// <summary>
        /// Finds the saved entry for a display. HardwareId is the key; when more than one saved
        /// entry shares it (two identical displays), the full DevicePath breaks the tie.
        /// </summary>
        public static SavedDisplay FindSaved(IList<SavedDisplay> saved, DisplayInfo display)
        {
            if (saved == null || display == null) return null;

            var sameHardware = saved.Where(s => Eq(s.HardwareId, display.HardwareId)).ToList();
            if (sameHardware.Count == 1) return sameHardware[0];
            if (sameHardware.Count > 1) return sameHardware.FirstOrDefault(s => Eq(s.DevicePath, display.DevicePath));
            return saved.FirstOrDefault(s => Eq(s.DevicePath, display.DevicePath));
        }

        private static bool Eq(string a, string b)
            => !string.IsNullOrEmpty(a) && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        private static Decision Make(Mode mode, string reason, IList<DisplayInfo> snapshot)
            => new Decision { Mode = mode, Reason = reason, Snapshot = snapshot };
    }
}
