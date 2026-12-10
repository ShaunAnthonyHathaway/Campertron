namespace CampertronLibrary.function.Transfer.Beam.Network
{
    // The one Beam activity of an application (v0.4.0's phase 21b; v0.4.0-beam.md §Roles, §Concurrency and coordination): at
    // most one receiver or one send at a time, never both. An application keeps one (as it keeps one monitoring controller);
    // the library has no static state, so two of them are two owners, and their receivers are kept apart only by their address
    // and port (a second bind of the same is refused by the system: no new lock). It starts nothing by itself: a receiver or a
    // send only on its host's call, which follows a person's action. A start while the last one has not ended (Stopping
    // included) is refused in fixed words; a new start replaces an ended one and discards what that one held.
    internal sealed class BeamActivity : IDisposable
    {
        private readonly object Gate = new object();
        private BeamListener? Receiver;
        private BeamSend? Send;
        private bool Disposed;

        internal BeamListener? CurrentReceiver
        {
            get
            {
                lock (Gate)
                {
                    return Receiver;
                }
            }
        }

        internal BeamSend? CurrentSend
        {
            get
            {
                lock (Gate)
                {
                    return Send;
                }
            }
        }

        // whether a receiver or a send has not ended
        internal bool Busy
        {
            get
            {
                lock (Gate)
                {
                    return BusyLocked();
                }
            }
        }

        // A receiver for one transfer, started now from the person's settings: the listener and None when it listens; the listener
        // (ended as Failed) and the category when its start failed; no listener and the category when the activity is busy or the
        // settings can't be used.
        internal (BeamListener? Listener, BeamProblem Problem) StartReceiver(BeamReceiverSettings Settings, BeamPackageJudge Judge, BeamListenerOptions? Options = null)
        {
            ArgumentNullException.ThrowIfNull(Settings);
            BeamListener? Ended;
            BeamListener Listener;
            BeamProblem Started;
            lock (Gate)
            {
                ObjectDisposedException.ThrowIf(Disposed, this);
                if (BusyLocked())
                {
                    return (null, BeamProblem.ActivityRunning);
                }
                // the host's word on the container (D188) decides which scopes exist here, before anything is bound
                BeamProblem Problem = BeamBinding.Resolve(Settings, Options?.LocalAddresses ?? BeamAddresses.LocalNetwork, Options?.InContainer ?? false, out IReadOnlyList<System.Net.IPAddress> Addresses);
                if (Problem != BeamProblem.None)
                {
                    return (null, Problem);
                }
                Listener = new BeamListener(Settings.Scope, Addresses, Settings.Port, Judge, Options);
                Ended = Receiver;
                Receiver = Listener;
                Send = null;
                // bound under the activity's gate, so no other start can come between
                Started = Listener.Start();
            }
            Ended?.Dispose();
            return (Listener, Started);
        }

        // A send to the address and port the person typed, with the code the person typed; started now. The send and its run,
        // or no send and the category when the activity is busy.
        internal (BeamSend? Send, Task<BeamResult>? Run, BeamProblem Problem) StartSend(string Address, int Port, ReadOnlySpan<char> EnteredCode, BeamPackageBuilder Build, BeamSendOptions? Options = null)
        {
            BeamListener? Ended;
            BeamSend Sending;
            Task<BeamResult> Run;
            lock (Gate)
            {
                ObjectDisposedException.ThrowIf(Disposed, this);
                if (BusyLocked())
                {
                    return (null, null, BeamProblem.ActivityRunning);
                }
                Sending = new BeamSend(Address, Port, EnteredCode, Build, Options);
                Ended = Receiver;
                Receiver = null;
                Send = Sending;
                Run = Task.Run(async () =>
                {
                    try
                    {
                        return await Sending.RunAsync().ConfigureAwait(false);
                    }
                    catch (ObjectDisposedException)
                    {
                        // the application ended before the send began
                        return BeamWording.Sender(BeamOutcome.Cancelled, BeamProblem.Cancelled);
                    }
                });
            }
            Ended?.Dispose();
            return (Sending, Run, BeamProblem.None);
        }

        // every end of the application: the receiver or the send stops and what it held is discarded
        public void Dispose()
        {
            BeamListener? Listener;
            BeamSend? Sending;
            lock (Gate)
            {
                if (Disposed)
                {
                    return;
                }
                Disposed = true;
                Listener = Receiver;
                Sending = Send;
                Receiver = null;
                Send = null;
            }
            Listener?.Dispose();
            Sending?.Dispose();
        }

        private bool BusyLocked() => (Receiver != null && !Receiver.Status().Ended) || (Send != null && !Send.Status().Ended);
    }
}
