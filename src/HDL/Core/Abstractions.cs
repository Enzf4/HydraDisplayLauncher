using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

namespace HDL.Core
{
    /// <summary>Source of the currently active displays (real: <see cref="DisplayDetector"/>).</summary>
    internal interface IDisplaySource
    {
        IList<DisplayInfo> GetActive();
    }

    /// <summary>Monotonic time + sleep, so the detection loop can be tested without waiting.</summary>
    internal interface IClock
    {
        long ElapsedMs { get; }
        void Sleep(int ms);
    }

    internal sealed class SystemClock : IClock
    {
        private readonly Stopwatch _sw = Stopwatch.StartNew();
        public long ElapsedMs => _sw.ElapsedMilliseconds;
        public void Sleep(int ms) => Thread.Sleep(ms);
    }
}
