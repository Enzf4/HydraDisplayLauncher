using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;

namespace HDL.Core
{
    /// <summary>The headless flow run at Windows logon (--startup, --dry-run, --force).</summary>
    internal static class StartupRunner
    {
        public const int ExitOk = 0;
        public const int ExitNoConfig = 2;
        public const int ExitHydraNotFound = 3;
        public const int ExitLaunchFailed = 4;

        public static int Run(bool dryRun, Mode? forced)
        {
            var total = Stopwatch.StartNew();

            // Two HDL runs at the same logon (e.g. a duplicated Run entry) must not launch Hydra twice.
            using (var mutex = new Mutex(false, @"Local\HydraDisplayLauncher.Startup"))
            {
                bool owned;
                try { owned = mutex.WaitOne(0); }
                catch (AbandonedMutexException) { owned = true; }
                if (!owned)
                {
                    Log.Info("another HDL startup is already running; exiting");
                    return ExitOk;
                }

                try { return RunCore(dryRun, forced, total); }
                finally { mutex.ReleaseMutex(); }
            }
        }

        private static int RunCore(bool dryRun, Mode? forced, Stopwatch total)
        {
            var store = new ConfigStore(AppPaths.ConfigFile);
            var status = store.Load(out var config);
            Log.Init(AppPaths.LogFile, Log.ParseLevel(config.LogLevel));
            Log.Info($"start v{Program.Version} mode={(dryRun ? "dry-run" : "startup")}{(forced.HasValue ? " force=" + forced : "")} config={status}");

            if (status == LoadStatus.Missing && !dryRun && !forced.HasValue)
            {
                Log.Error($"no config at {store.FilePath}; open HDL.exe once to configure it");
                return ExitNoConfig;
            }

            var registrar = new StartupRegistrar(new WindowsRegistry());
            var conflict = registrar.FindHydraAutostart();
            if (conflict != null && conflict.Enabled)
                Log.Warn($"Hydra's own autostart is enabled (Run\\{conflict.Name} = {conflict.Command}). Disable it in HDL or in Hydra's settings, or Desktop mode will not work.");

            var hydraPath = new HydraLocator(new WindowsRegistry()).Locate(config.HydraPath);
            if (hydraPath == null)
            {
                Log.Error("Hydra.exe not found. Open HDL.exe and choose it with [Browse…].");
                if (!dryRun) return ExitHydraNotFound;
            }
            else
            {
                Log.Info($"hydra={hydraPath} running={HydraLauncher.IsRunning(hydraPath)}");
            }

            var decision = forced.HasValue
                ? new Decision { Mode = forced.Value, Reason = "--force" }
                : WaitForDecision(config, new DisplayDetector(), new SystemClock());

            Log.Info($"decision={decision.Mode} reason=\"{decision.Reason}\" waited={decision.WaitedMs}ms");
            foreach (var d in decision.Snapshot)
                Log.Info($"  display {d.Describe()} {d.Connector} {d.Resolution}{(d.IsPrimary ? " primary" : "")}{(RuleEngine.IsMarked(config, d) ? " bigPicture" : "")}");

            if (dryRun)
            {
                Log.Info($"dry-run: nothing launched (total={total.ElapsedMilliseconds}ms)");
                return ExitOk;
            }

            var code = HydraLauncher.Execute(hydraPath, decision.Mode, config);
            Log.Info($"done exit={code} total={total.ElapsedMilliseconds}ms");
            return code;
        }

        /// <summary>
        /// Polls the displays until the rule says Big Picture for <c>stableReadings</c> readings in a row,
        /// or until <c>detectTimeoutMs</c> passes (then Desktop). An HDMI TV often shows up a few
        /// seconds after logon, which is why this waits instead of reading once.
        /// </summary>
        public static Decision WaitForDecision(AppConfig config, IDisplaySource source, IClock clock)
        {
            var t = config.Timing;
            var start = clock.ElapsedMs;
            if (t.InitialDelayMs > 0) clock.Sleep(t.InitialDelayMs);

            int stable = 0;
            Decision last = null;
            string lastSnapshot = null;

            while (true)
            {
                IList<DisplayInfo> active;
                try { active = source.GetActive(); }
                catch (Exception ex)
                {
                    Log.Warn("display query failed: " + ex.Message);
                    active = new List<DisplayInfo>();
                }

                var snapshot = string.Join(", ", active.Select(d => d.Describe() + (d.IsPrimary ? "*" : "")));
                if (snapshot != lastSnapshot) Log.Debug($"t={clock.ElapsedMs - start}ms displays=[{snapshot}]");
                lastSnapshot = snapshot;

                last = RuleEngine.Decide(active, config);
                long elapsed = clock.ElapsedMs - start;

                if (last.Mode == Mode.BigPicture)
                {
                    stable++;
                    // At the deadline, a Big Picture reading still wins: the TV just arrived.
                    if (stable >= t.StableReadings || elapsed >= t.DetectTimeoutMs) return Done(last, elapsed);
                }
                else
                {
                    stable = 0;
                    if (t.FastDesktop && active.Count > 0 && active.All(d => d.Connector != "HDMI"))
                    {
                        last.Reason += " (fastDesktop)";
                        return Done(last, elapsed);
                    }
                    if (elapsed >= t.DetectTimeoutMs) return Done(last, elapsed);
                }

                clock.Sleep(t.PollIntervalMs);
            }
        }

        private static Decision Done(Decision d, long waitedMs)
        {
            d.WaitedMs = waitedMs;
            return d;
        }
    }
}
