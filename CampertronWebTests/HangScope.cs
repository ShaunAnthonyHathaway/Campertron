namespace CampertronWebTests
{
    // A test's hang watch (CI run 461's investigation, D155): its trace is the running test's (the hosts it starts report into
    // it), its lifetime is bounded (the evidence at TestBound, the process ends after TestGrace more, instead of the runner's
    // ten-minute backstop), and so is its teardown (TeardownBound). The bounds follow the measured durations (§EX): the slowest
    // Beam page test took seconds, its waits are each bounded at 30 seconds, and a host's stop has its own watch.
    internal sealed class HangScope
    {
        internal static readonly TimeSpan TestBound = TimeSpan.FromSeconds(180);
        internal static readonly TimeSpan TestGrace = TimeSpan.FromSeconds(60);
        internal static readonly TimeSpan TeardownBound = TimeSpan.FromSeconds(30);

        private readonly HangWatch _Watch;
        private readonly TimeSpan _TeardownBound;
        private readonly Action<string> _LastResort;
        private readonly Action<string>? _Evidence;

        // the bounds and the last resort are a self-test's to change (HangWatchTests); every other test takes the measured ones
        internal HangScope(Action<string>? LastResort = null, TimeSpan? Bound = null, TimeSpan? Grace = null, TimeSpan? TeardownBound = null, Action<string>? Evidence = null)
        {
            Trace = new HangTrace(TestContext.CurrentContext.Test.MethodName ?? "a web test");
            HangTrace.Active = Trace;
            Trace.Mark(HangPoint.TestStarted);
            _LastResort = LastResort ?? HangWatch.FailFast;
            _TeardownBound = TeardownBound ?? HangScope.TeardownBound;
            _Evidence = Evidence;
            _Watch = new HangWatch("the test", Bound ?? TestBound, Grace ?? TestGrace, Trace, LastResort: _LastResort, Expired: _Evidence);
        }

        internal HangTrace Trace { get; }
        internal HangWatch Watch => _Watch;
        internal HangWatch? TeardownWatch { get; private set; }

        // the teardown, bounded on its own; the spans' and the test's watches stopped; nothing of the trace left active
        internal void TearDown(Action Body)
        {
            Trace.Mark(HangPoint.TeardownBegan);
            try
            {
                using var Down = TeardownWatch = new HangWatch("the test's teardown", _TeardownBound, TestGrace, Trace, LastResort: _LastResort, Expired: _Evidence);
                Body();
            }
            finally
            {
                Trace.EndAll();
                _Watch.Dispose();
                Trace.Mark(HangPoint.TeardownEnded);
                if (ReferenceEquals(HangTrace.Active, Trace))
                {
                    HangTrace.Active = null;
                }
            }
        }
    }
}
