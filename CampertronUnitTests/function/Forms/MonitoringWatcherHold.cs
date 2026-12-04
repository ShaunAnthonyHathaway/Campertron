using System.Collections.Concurrent;
using CampertronLibrary.function.Forms;

namespace CampertronUnitTests.function.Forms
{
    // TD-81: a monitoring run's watcher, held (MonitoringController.Watching, which only tests set). As a run's watcher
    // begins, on the thread that starts the run, the test's look is taken (Look: what was said and recorded until then);
    // then, for each generation Holds names, the watcher waits once the run has ended, before it records the end, until the
    // test lets it go (Release), never longer than Guard. No sleep: it waits only for the run's end and the test's release
    internal sealed class MonitoringWatcherHold : IDisposable
    {
        internal static readonly TimeSpan Guard = TimeSpan.FromSeconds(60);

        private readonly ConcurrentQueue<(long Generation, string Look)> _Began = new();
        private readonly SemaphoreSlim _Held = new(0);
        private readonly ManualResetEventSlim _Go = new(false);

        internal MonitoringWatcherHold(MonitoringController Controller, Func<long, string> Look, Func<long, bool>? Holds = null)
        {
            Controller.Watching = Generation =>
            {
                _Began.Enqueue((Generation, Look(Generation)));
                if (Holds != null && !Holds(Generation))
                {
                    return null;
                }
                return () =>
                {
                    _Held.Release();
                    if (!_Go.Wait(Guard))
                    {
                        HeldToItsBound = true;
                    }
                };
            };
        }

        // each watcher that began, in order, with the test's look at that moment
        internal IReadOnlyList<(long Generation, string Look)> Began => _Began.ToArray();

        // the watcher was let go by its bound, not by the test
        internal bool HeldToItsBound { get; private set; }

        // true once a held watcher's run has ended and the watcher waits for Release
        internal bool AwaitHeld() => _Held.Wait(Guard);

        internal void Release() => _Go.Set();

        // lets every held watcher go, now and later (a watcher that begins while the test ends, its host's stop, is never held)
        public void Dispose() => _Go.Set();
    }
}
