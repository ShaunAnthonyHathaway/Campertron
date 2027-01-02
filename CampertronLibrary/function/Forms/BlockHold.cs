namespace CampertronLibrary.function.Forms
{
    // The wait after a block (GS2), for every UI: five minutes after a search of the user's, and since v0.7.2's PR 2 (D212) the
    // monitoring's own fifteen after one of its checks; a run that recreation.gov blocks (its block page or HTTP 429)
    // keeps Start unavailable for that time, where it happened only (a window, a session), by the host's monotonic
    // clock. The host asks for the hold's line every second while it lasts; once it has passed the block is
    // forgotten. Safe from any thread (v0.4.0's phase 4): the desktop GUI shares one hold between its Results tab, on the
    // UI thread, and its monitoring, whose controller asks for the line and begins a hold on its own threads (the web UI
    // shares one between its results page and its monitoring under a lock of its own).
    internal sealed class BlockHold
    {
        internal static readonly TimeSpan Duration = TimeSpan.FromMinutes(5);
        // after a check of the monitoring: its own wait, so that no search or restart asks sooner than it does
        internal static TimeSpan AfterMonitoring => RecDotOrg.monitoring.MonitoringService.BlockWait;
        private readonly TimeProvider _Time;
        private readonly object _Lock = new object();
        private long? _BlockedAt;
        private TimeSpan _For;

        internal BlockHold(TimeProvider Time)
        {
            _Time = Time;
        }

        // recreation.gov blocked a run that just ended (Duration), or a check of the monitoring, which waits longer. A hold that
        // would last longer stays
        internal void Begin(TimeSpan? For = null)
        {
            TimeSpan Lasts = For ?? Duration;
            lock (_Lock)
            {
                if (_BlockedAt.HasValue && _For - _Time.GetElapsedTime(_BlockedAt.Value) > Lasts)
                {
                    return;
                }
                _BlockedAt = _Time.GetTimestamp();
                _For = Lasts;
            }
        }

        // a block is remembered (its time may have just passed: Text then forgets it)
        internal bool IsSet
        {
            get
            {
                lock (_Lock)
                {
                    return _BlockedAt.HasValue;
                }
            }
        }

        // Start is unavailable: the hold lasts
        internal bool IsActive
        {
            get
            {
                lock (_Lock)
                {
                    return _BlockedAt.HasValue && _Time.GetElapsedTime(_BlockedAt.Value) < _For;
                }
            }
        }

        // the hold's line with the time left, or null when nothing is held; the block is forgotten once its time has passed
        internal string? Text()
        {
            lock (_Lock)
            {
                if (!_BlockedAt.HasValue)
                {
                    return null;
                }
                TimeSpan Left = _For - _Time.GetElapsedTime(_BlockedAt.Value);
                if (Left <= TimeSpan.Zero)
                {
                    _BlockedAt = null;
                    return null;
                }
                return ResultsWording.Cooldown(Left);
            }
        }
    }
}
