using System.Diagnostics;
using static CampertronUnitTests.function.Beam.BeamTesting;

namespace CampertronUnitTests.function.Beam
{
    // TD-80 (Release dry run #206): the setup of the tests that need the sender's reader between its look at the cancellation and
    // the gate (TD-67's guard test, phase 23c). HeldAt returns when the link says that the reader waits, and ReaderWaiting still
    // says so while a reader that the link's last change woke is on its way back to its wait: one wake-up sent then is spent
    // before that reader waits again, nothing wakes it afterwards, and the hook is never reached. So this setup wakes the reader,
    // and wakes it again each time the link tells that the reader took its wait again without the hook (a condition, never a
    // time), until the hook says that the reader is there. It stops at once when the hook was reached, when the cancellation came,
    // when either side ended, at its bound (a number of wake-ups, and the guard's time, never more) or at a failure; it never wakes
    // the reader after the hook was reached, and nothing wakes it once Reach returned. A test's synchronization only: nothing of
    // the product changes, and it says only states and counts, never a value.
    internal sealed class BeamBetweenWaits : IDisposable
    {
        // the wake-ups one setup may send: two are enough (one spent on a reader on its way back to its wait, one that wakes it)
        internal const int WakeLimit = 16;

        // why the setup stopped
        internal const string HookReached = "the hook was reached";
        internal const string CancellationCame = "the cancellation came";
        internal const string SenderEnded = "the sender ended";
        internal const string ReceiverEnded = "the receiver ended";
        internal const string WakeLimitReached = "the wake-up limit was reached";
        internal const string TimeBoundReached = "the time bound was reached";
        internal const string Failed = "a failure";

        private readonly Pair P;
        private readonly BeamPipe Pipe;
        private readonly CancellationTokenSource Cancel;
        private readonly TaskCompletionSource Between = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource GoOn = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        private TaskCompletionSource? Retook;
        private bool LetGone;
        private int Limit = WakeLimit;
        private TimeSpan Bound = Guard;

        // written under the link's gate
        internal int Wakes { get; private set; }
        internal int WakesWhenReached { get; private set; } = -1;
        internal int Retakes { get; private set; }
        internal bool Reached { get; private set; }
        internal bool CancelledWhenReached { get; private set; }
        internal string? Stopped { get; private set; }
        internal TimeSpan Elapsed { get; private set; }
        // the reader in the hook was let go by its own bound (the guard's time), not by the test's LetGo
        internal bool HeldToItsBound { get; private set; }

        // the hook in place on the sender's reader; the reader, once it is there, stays until LetGo
        internal BeamBetweenWaits(Pair P, CancellationTokenSource Cancel)
        {
            this.P = P;
            this.Cancel = Cancel;
            Pipe = P.Link.ToSender;
            lock (P.Link.Gate)
            {
                // under the gate: the reader took its wait again, so a wake-up sent before was spent
                Pipe.WaitTaken = () =>
                {
                    Retakes++;
                    Retook?.TrySetResult();
                };
                Pipe.BetweenCancelCheckAndGate = () =>
                {
                    lock (P.Link.Gate)
                    {
                        Pipe.BetweenCancelCheckAndGate = null;
                        if (LetGone)
                        {
                            return;
                        }
                        Reached = true;
                        WakesWhenReached = Wakes;
                        CancelledWhenReached = Cancel.IsCancellationRequested;
                    }
                    Between.TrySetResult();
                    if (!GoOn.Task.Wait(Guard))
                    {
                        lock (P.Link.Gate)
                        {
                            HeldToItsBound = true;
                        }
                    }
                };
            }
        }

        // wakes the sender's reader until the hook says that it is between its waits; true only then
        internal async Task<bool> Reach(int MaxWakes = WakeLimit, TimeSpan? TimeBound = null)
        {
            var Clock = Stopwatch.StartNew();
            var Cancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using CancellationTokenRegistration OnCancel = Cancel.Token.Register(() => Cancelled.TrySetResult());
            lock (P.Link.Gate)
            {
                Limit = MaxWakes;
                Bound = TimeBound ?? Guard;
                Stopped = null;
            }
            try
            {
                while (true)
                {
                    Task Retaken;
                    lock (P.Link.Gate)
                    {
                        // every reason to stop is looked at before each wake-up, under the gate the hook and the reader use
                        Elapsed = Clock.Elapsed;
                        Stopped = Reached ? HookReached
                            : Cancel.IsCancellationRequested ? CancellationCame
                            : P.SenderRun!.IsCompleted ? SenderEnded
                            : P.ReceiverRun!.IsCompleted ? ReceiverEnded
                            : Wakes >= Limit ? WakeLimitReached
                            : Elapsed >= Bound ? TimeBoundReached
                            : null;
                        if (Stopped != null)
                        {
                            return Reached;
                        }
                        Retook = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                        Retaken = Retook.Task;
                        P.Link.Pulse();
                        Wakes++;
                    }
                    // until the hook is reached, the reader waits again, the cancellation comes, a side ends or the bound (by the
                    // setup's own clock: a timer that ends a moment early is waited out, never answered by another wake-up)
                    Task Any = Task.WhenAny(Between.Task, Retaken, Cancelled.Task, P.SenderRun!, P.ReceiverRun!);
                    for (TimeSpan Left = Bound - Clock.Elapsed; Left > TimeSpan.Zero && !Any.IsCompleted; Left = Bound - Clock.Elapsed)
                    {
                        try
                        {
                            await Any.WaitAsync(Left).ConfigureAwait(false);
                        }
                        catch (TimeoutException)
                        {
                        }
                    }
                }
            }
            catch
            {
                lock (P.Link.Gate)
                {
                    Stopped ??= Failed;
                    Elapsed = Clock.Elapsed;
                }
                throw;
            }
        }

        // what the setup saw when it stopped: states and counts only
        internal string Describe()
        {
            lock (P.Link.Gate)
            {
                return $"The sender's reader was not seen between its look at the cancellation and the gate; the setup stopped because {Stopped ?? "it had not run"}. "
                    + $"Hook reached: {Reached}. The reader waiting: {Pipe.ReaderWaiting}; awaiting the next change: {Pipe.ReaderAwaitsTheNextChange}; took its wait again: {Retakes} times. "
                    + $"Wake-ups: {Wakes} of at most {Limit}. Elapsed: {(long)Elapsed.TotalMilliseconds} ms of at most {(long)Bound.TotalMilliseconds} ms. "
                    + $"The sender: {P.Sender!.State}, its run {P.SenderRun!.Status}; the receiver: {P.Receiver!.State}, its run {P.ReceiverRun!.Status}. "
                    + $"The link stalled: {P.Link.Stalled(P.SenderRun.IsCompleted, P.ReceiverRun.IsCompleted)}; unread: {P.Link.ToSender.Unread} to the sender, {P.Link.ToReceiver.Unread} to the receiver; time limits running: {P.Time.ActiveTimers}.";
            }
        }

        // what a stopped setup leaves to do: the hook taken away and a reader in it let go, the sender cancelled, the pair run to
        // its end; says what that cleanup left
        internal async Task<string> CleanUp()
        {
            LetGo();
            Cancel.Cancel();
            string Ended;
            try
            {
                await P.Finish().ConfigureAwait(false);
                Ended = "ended";
            }
            catch (Exception Failure)
            {
                Ended = "did not end (" + Failure.GetType().Name + ")";
            }
            lock (P.Link.Gate)
            {
                bool Waiting = P.Link.ToReceiver.ReaderWaiting || P.Link.ToSender.ReaderWaiting || P.Link.ToReceiver.WriterWaiting || P.Link.ToSender.WriterWaiting;
                return $"Cleanup: the hook taken away, the sender cancelled, the pair {Ended}: the sender {P.Sender!.State}, the receiver {P.Receiver!.State}; time limits running: {P.Time.ActiveTimers}; anything left waiting: {Waiting}.";
            }
        }

        // the hook taken away (a reader that has not reached it yet goes by) and a reader in it let go on to the gate
        internal void LetGo()
        {
            lock (P.Link.Gate)
            {
                LetGone = true;
                Pipe.BetweenCancelCheckAndGate = null;
                Pipe.WaitTaken = null;
                Retook = null;
            }
            GoOn.TrySetResult();
        }

        public void Dispose() => LetGo();
    }
}
