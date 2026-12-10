using System.Net;
using System.Net.Sockets;

namespace CampertronLibrary.function.Transfer.Beam.Network
{
    // A receiver start's states (v0.4.0-beam.md §Receiver lifecycle, up to the delivery; the preview, the confirmation and the
    // apply are the adapters' phases): Off until Start; Starting while it binds; Listening for a sender (also during the second's
    // pause after a failed proof); Pairing while one connection's handshake runs; Receiving once that sender's proof was right
    // (the port closed, the code used up); Validating while the host judges the package for the receipt; Stopping while every
    // socket, connection, task and timer ends; then one end, published only after all of that; Disposed.
    internal enum BeamListenerState
    {
        Off,
        Starting,
        Listening,
        Pairing,
        Receiving,
        Validating,
        Stopping,
        Completed,
        Refused,
        Failed,
        Cancelled,
        Expired,
        Disposed
    }

    internal static class BeamListenerStates
    {
        internal static bool IsEnd(BeamListenerState State) => State >= BeamListenerState.Completed && State <= BeamListenerState.Expired;

        // every allowed move and no other: no way back from Receiving to Listening, an end only after Stopping, Disposed only
        // after an end
        internal static bool Allowed(BeamListenerState From, BeamListenerState To) => (From, To) switch
        {
            (BeamListenerState.Off, BeamListenerState.Starting) => true,
            (BeamListenerState.Off, BeamListenerState.Stopping) => true,
            (BeamListenerState.Starting, BeamListenerState.Listening) => true,
            (BeamListenerState.Starting, BeamListenerState.Stopping) => true,
            (BeamListenerState.Listening, BeamListenerState.Pairing) => true,
            (BeamListenerState.Listening, BeamListenerState.Stopping) => true,
            (BeamListenerState.Pairing, BeamListenerState.Listening) => true,
            (BeamListenerState.Pairing, BeamListenerState.Receiving) => true,
            (BeamListenerState.Pairing, BeamListenerState.Stopping) => true,
            (BeamListenerState.Receiving, BeamListenerState.Validating) => true,
            (BeamListenerState.Receiving, BeamListenerState.Stopping) => true,
            (BeamListenerState.Validating, BeamListenerState.Stopping) => true,
            (BeamListenerState.Stopping, _) when IsEnd(To) => true,
            (_, BeamListenerState.Disposed) when IsEnd(From) => true,
            _ => false
        };
    }

    // What a host may show of a receiver start: its state, its own addresses and port, its time, its counts and its end. Never
    // the code (CopyShownCode gives it, while it is live), a key, a package or anything of a peer, its address included.
    internal sealed class BeamListenerStatus
    {
        internal BeamListenerState State { get; init; }
        internal BeamScope Scope { get; init; }
        // where it listens or listened: the bound endpoints, its own addresses and the port. For the two native scopes they are
        // also what a sender types. In the container scope (D188) they are the wildcards on the container's port: internal, and
        // never what a person is shown or told to type (the flow's advertised endpoint is, ER-50)
        internal IReadOnlyList<IPEndPoint> Endpoints { get; init; } = Array.Empty<IPEndPoint>();
        internal int Port { get; init; }
        // whether its port is open now
        internal bool Listens { get; init; }
        // whether an accept is outstanding (never during the second's pause after a failed proof)
        internal bool Accepting { get; init; }
        internal bool Paused { get; init; }
        // whether its code can still be shown: until the pairing or the end
        internal bool CodeLive { get; init; }
        internal DateTimeOffset? ExpiresAt { get; init; }
        internal int Connections { get; init; }
        internal int FailedProofs { get; init; }
        internal int FailedProofsLeft { get; init; }
        // the last attempt that did not pair, as a category (None before any)
        internal BeamProblem LastAttempt { get; init; }
        // the attempts refused because the sender offered no version of the protocol this Campertron speaks (the refusal "no
        // common version"; PT3's F-03): a count, so that a host can say each one once; nothing of the sender or its versions
        internal int OtherVersionAttempts { get; init; }
        // the end, once it is published
        internal BeamResult? Result { get; init; }
        // moves on at every change
        internal long Version { get; init; }
        internal bool Ended => BeamListenerStates.IsEnd(State) || State == BeamListenerState.Disposed;
        internal TimeSpan TimeLeft(DateTimeOffset Now) => ExpiresAt is DateTimeOffset At && At > Now ? At - Now : TimeSpan.Zero;
        public override string ToString() => State + (Result != null ? " (" + Result.Problem + ")" : "");
    }

    internal sealed class BeamListenerOptions
    {
        // the clock of the 10 minutes, the second's pause and every session's limits
        internal TimeProvider Time { get; init; } = TimeProvider.System;
        // the greatest package this receiver takes (the Welcome's package limit)
        internal uint PackageLimit { get; init; } = BeamProtocol.MaxPackageBytes;
        // told after every change, from any thread, never under the listener's lock; a host posts it to its own thread
        internal Action? Changed { get; init; }
        // this computer's own addresses for "Local network" (BeamActivity's check); the system's when null
        internal Func<IReadOnlyList<BeamLocalAddress>>? LocalAddresses { get; init; }
        // whether the host runs in Campertron's container (D188): a value the application hands down, never read here. Only with
        // it may the container scope be made, and with it no other scope
        internal bool InContainer { get; init; }
    }

    // One receiver start over TCP (v0.4.0's phase 21b; v0.4.0-beam.md §Listening and binding, §One transfer, one use, §Limits):
    // the library's own listener, beside any web host and never one of its addresses.
    //  - It binds only the addresses it is given (BeamBinding's: loopback by default, else the one chosen address), on one port,
    //    never a wildcard, multicast or broadcast address, with no address reuse of its own; it starts nothing by itself and is
    //    never saved, so nothing survives the process. The one exception (D188, ER-49): the container scope, which exists only
    //    when the host says it runs in a container, binds the wildcards of both families on the fixed container port and nothing
    //    else; on a native host a wildcard is refused here as before, whoever asks.
    //  - One protocol session at a time (the core's BeamReceiver on the connection's socket); every other connection is answered
    //    "busy" after a valid Hello, or closed. Every connection counts once toward the 20 of a start; a wrong proof counts once
    //    toward the 5, and no accept is made for a second after it. Either cap ends the start.
    //  - The first right proof ends listening at once: the port closes, the code is used up and the 10 minutes stop; that sender
    //    alone sends the one package, within the session's own limits, and the host's judge gives the receipt. A delivery
    //    applies nothing: the package is held in memory for the host (TakeDelivered), and cleared at any other end.
    //  - It ends at the delivery, a refusal, a failure, 10 minutes after it began listening (unless a sender paired), Stop or
    //    disposal; the end is decided once, never overwritten, and published only after every socket, connection, task and timer
    //    of the start ended. The code and the received package are cleared at every end.
    // It keeps no address of a peer and writes nothing anywhere; it has no static state.
    internal sealed class BeamListener : IDisposable, IAsyncDisposable
    {
        private readonly object Gate = new object();
        private readonly BeamStateMachine<BeamListenerState> Machine = new(BeamListenerState.Off, BeamListenerStates.Allowed);
        private readonly BeamScope Scope;
        private readonly IPAddress[] Addresses;
        private readonly int RequestedPort;
        private readonly BeamPackageJudge Judge;
        private readonly TimeProvider Time;
        private readonly uint PackageLimit;
        private readonly Action? Changed;
        private readonly BeamAttempts Attempts = new BeamAttempts();
        private readonly List<Socket> Listeners = new List<Socket>();
        private readonly List<IPEndPoint> Endpoints = new List<IPEndPoint>();
        private readonly List<Task> Running = new List<Task>();
        private readonly CancellationTokenSource Ending = new CancellationTokenSource();
        private readonly CancellationTokenSource BusyEnd = new CancellationTokenSource();
        private readonly TaskCompletionSource<BeamListenerStatus> Done = new TaskCompletionSource<BeamListenerStatus>(TaskCreationOptions.RunContinuationsAsynchronously);
        private CancellationTokenSource AcceptRound = new CancellationTokenSource();
        private TaskCompletionSource Resumed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        private int Port;
        private int Accepts;
        private bool Paused;
        private bool Closed;
        private bool Paired;
        private bool DisposeAsked;
        private bool Published;
        private char[]? Code;
        private BeamReceiver? Session;
        private ITimer? Life;
        private ITimer? Pause;
        private DateTimeOffset? ExpiresAt;
        private (BeamOutcome Outcome, BeamProblem Problem)? Decided;
        private BeamResult? Result;
        private BeamReceived? Delivered;
        private BeamProblem LastAttempt = BeamProblem.None;
        private int OtherVersionAttempts;
        private long Version;

        // Addresses: one or two (BeamBinding's); Port: 1024 to 65535, or 0 for a port the system chooses, which only the tests
        // ask for (BeamActivity, the one product caller, resolves the person's settings first). Judge: the host's judgment of an
        // authenticated package for the receipt; it must not apply anything.
        internal BeamListener(BeamScope Scope, IReadOnlyList<IPAddress> Addresses, int Port, BeamPackageJudge Judge, BeamListenerOptions? Options = null)
        {
            Options ??= new BeamListenerOptions();
            if (Addresses == null || Addresses.Count < 1 || Addresses.Count > 2)
            {
                throw new ArgumentException("A receiver listens on one or two addresses.", nameof(Addresses));
            }
            bool Container = Scope == BeamScope.Container;
            // the container's scope only in a container, and in a container no other (D188)
            if (Container != Options.InContainer)
            {
                throw new ArgumentException("A receiver's scope must fit where Campertron runs.", nameof(Scope));
            }
            foreach (IPAddress Address in Addresses)
            {
                // never a wildcard, multicast, broadcast, mapped or zoned address, whoever asks; the container's scope binds the
                // wildcards and nothing else, one of each family at most
                if (Address == null || (Container ? !BeamAddresses.IsWildcard(Address) : BeamAddresses.CheckSendAddress(Address) != BeamProblem.None))
                {
                    throw new ArgumentException("A receiver listens only on addresses of this computer.", nameof(Addresses));
                }
            }
            if (Container && (Port != BeamNetwork.ContainerPort || Addresses.Select(A => A.AddressFamily).Distinct().Count() != Addresses.Count))
            {
                throw new ArgumentException("A container's receiver listens on its fixed port, once for each family.", nameof(Port));
            }
            if (Port != 0 && !BeamNetwork.IsPort(Port))
            {
                throw new ArgumentException("A receiver's port is 1024 to 65535.", nameof(Port));
            }
            if (Options.PackageLimit < 1 || Options.PackageLimit > BeamProtocol.MaxPackageBytes)
            {
                throw new ArgumentException("A receiver's package limit is 1 to 1,048,576 bytes.", nameof(Options));
            }
            this.Scope = Scope;
            this.Addresses = Addresses.ToArray();
            RequestedPort = Port;
            this.Judge = Judge ?? throw new ArgumentNullException(nameof(Judge));
            Time = Options.Time;
            PackageLimit = Options.PackageLimit;
            Changed = Options.Changed;
        }

        // completes with the final status once the end is published
        internal Task<BeamListenerStatus> Completion => Done.Task;

        internal BeamListenerStatus Status()
        {
            lock (Gate)
            {
                return StatusLocked();
            }
        }

        // the code as it is shown (XXXX-XXXX-XXXX) while it is live, else null; the caller clears it
        internal char[]? CopyShownCode()
        {
            lock (Gate)
            {
                return Code == null ? null : BeamCode.Display(Code);
            }
        }

        // the delivered package, once, after a completed start; the caller owns and clears it (Dispose)
        internal BeamReceived? TakeDelivered()
        {
            lock (Gate)
            {
                if (Machine.State != BeamListenerState.Completed)
                {
                    return null;
                }
                BeamReceived? Taken = Delivered;
                Delivered = null;
                return Taken;
            }
        }

        // the tests' view of the start's own tasks (accepts, the session, the busy answers) that have not ended
        internal int TasksRunning
        {
            get
            {
                lock (Gate)
                {
                    return Running.Count(T => !T.IsCompleted);
                }
            }
        }

        // Starts listening, once: binds every address of the start on one port, makes the code and starts the 10 minutes. None
        // when it listens; otherwise its category, and the start has ended as Failed with nothing left bound. A second Start is
        // refused and changes nothing.
        internal BeamProblem Start()
        {
            BeamProblem Problem;
            EndActions? End = null;
            var Loops = new List<Task<Task>>();
            lock (Gate)
            {
                if (DisposeAsked)
                {
                    throw new ObjectDisposedException(nameof(BeamListener));
                }
                if (!Machine.TryMove(BeamListenerState.Starting))
                {
                    return BeamProblem.ActivityRunning;
                }
                Problem = BeamCrypto.IsSupported ? BindLocked() : BeamProblem.EncryptionUnavailable;
                if (Problem != BeamProblem.None)
                {
                    // no accept ever ran on them: closed here, and nothing stays bound
                    foreach (Socket Listener in Listeners)
                    {
                        Listener.Dispose();
                    }
                    Listeners.Clear();
                    End = DecideLocked(BeamOutcome.Failed, Problem);
                }
                else
                {
                    Code = BeamCode.Generate();
                    Machine.Move(BeamListenerState.Listening);
                    ExpiresAt = Time.GetUtcNow() + BeamProtocol.ReceiverLifetime;
                    Life = Time.CreateTimer(_ => Expire(), null, BeamProtocol.ReceiverLifetime, Timeout.InfiniteTimeSpan);
                    foreach (Socket Listener in Listeners)
                    {
                        Socket Mine = Listener;
                        Loops.Add(TrackLocked(() => AcceptLoopAsync(Mine)));
                    }
                    Version++;
                }
            }
            Carry(End);
            foreach (Task<Task> Loop in Loops)
            {
                Loop.Start(TaskScheduler.Default);
            }
            Notify();
            return Problem;
        }

        // Stops the start (Cancelled, unless it already ended): the port is released before this returns; the task completes
        // when the end is published.
        internal Task<BeamListenerStatus> StopAsync()
        {
            EndActions? End;
            lock (Gate)
            {
                End = DecideLocked(BeamOutcome.Cancelled, BeamProblem.Cancelled);
            }
            Carry(End);
            Notify();
            return Done.Task;
        }

        // stops the start as Stop does and discards a package not taken; the state ends at Disposed
        public void Dispose()
        {
            EndActions? End = null;
            BeamReceived? Discard = null;
            lock (Gate)
            {
                if (DisposeAsked)
                {
                    return;
                }
                DisposeAsked = true;
                if (Published)
                {
                    Discard = Delivered;
                    Delivered = null;
                    Machine.TryMove(BeamListenerState.Disposed);
                    Version++;
                }
                else
                {
                    // an end already decided moves to Disposed when it is published
                    End = DecideLocked(BeamOutcome.Cancelled, BeamProblem.Cancelled);
                }
            }
            Discard?.Dispose();
            Carry(End);
            Notify();
        }

        public async ValueTask DisposeAsync()
        {
            Dispose();
            await Done.Task.ConfigureAwait(false);
        }

        // ---- under the gate ----

        private BeamListenerStatus StatusLocked() => new BeamListenerStatus
        {
            State = Machine.State,
            Scope = Scope,
            Endpoints = Endpoints.ToArray(),
            Port = Port,
            Listens = !Closed && Listeners.Count > 0,
            Accepting = Accepts > 0,
            Paused = Paused,
            CodeLive = Code != null,
            ExpiresAt = ExpiresAt,
            Connections = Attempts.Connections,
            FailedProofs = Attempts.FailedProofs,
            FailedProofsLeft = Attempts.FailedProofsLeft,
            LastAttempt = LastAttempt,
            OtherVersionAttempts = OtherVersionAttempts,
            Result = Result,
            Version = Version
        };

        // binds each address on one port; "This computer only" leaves out a family whose loopback address the system lacks, the
        // container's scope a family whose wildcard the container can't bind, and nothing else: a port in use, or any other
        // failure, refuses the whole start (no fallback to another family or port)
        private BeamProblem BindLocked()
        {
            int Want = RequestedPort;
            foreach (IPAddress Address in Addresses)
            {
                Socket? Listener = null;
                try
                {
                    Listener = new Socket(Address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                    if (Address.AddressFamily == AddressFamily.InterNetworkV6)
                    {
                        // this one IPv6 address only, never IPv4 through it (the container's IPv6 wildcard too: IPv4 has its own)
                        Listener.DualMode = false;
                    }
                    Listener.Bind(new IPEndPoint(Address, Want));
                    Listener.Listen(BeamNetwork.Backlog);
                }
                catch (SocketException ex)
                {
                    Listener?.Dispose();
                    if (Scope != BeamScope.LocalNetwork && ex.SocketErrorCode is SocketError.AddressNotAvailable or SocketError.AddressFamilyNotSupported or SocketError.ProtocolFamilyNotSupported)
                    {
                        continue;
                    }
                    return BeamBinding.Problem(ex.SocketErrorCode);
                }
                var Local = (IPEndPoint)Listener.LocalEndPoint!;
                // the tests' start asks for 0: the second family takes the port the first one got
                Want = Local.Port;
                Listeners.Add(Listener);
                Endpoints.Add(Local);
            }
            if (Listeners.Count == 0)
            {
                return BeamProblem.AddressUnavailable;
            }
            Port = Want;
            return BeamProblem.None;
        }

        // a task of the start, made here and started by the caller after the gate: every one is known before it runs, so the
        // end waits for all of them
        private Task<Task> TrackLocked(Func<Task> Work)
        {
            var Run = new Task<Task>(Work);
            Running.Add(Run.Unwrap());
            return Run;
        }

        private void ClearCodeLocked()
        {
            if (Code != null)
            {
                Array.Clear(Code);
                Code = null;
            }
        }

        // listening ends (the pairing, the twentieth connection, the end): the sockets go to the caller to close after the gate
        private List<Socket> CloseListenersLocked()
        {
            Closed = true;
            var Sockets = new List<Socket>(Listeners);
            Listeners.Clear();
            return Sockets;
        }

        private sealed class EndActions
        {
            internal List<Socket> Sockets = new List<Socket>();
            internal List<ITimer> Timers = new List<ITimer>();
            internal BeamReceiver? Session;
            internal CancellationTokenSource? Round;
        }

        // the end, decided once: what was decided first stays
        private EndActions? DecideLocked(BeamOutcome Outcome, BeamProblem Problem)
        {
            if (Decided != null)
            {
                return null;
            }
            Decided = (Outcome, Problem);
            Machine.Move(BeamListenerState.Stopping);
            ClearCodeLocked();
            var End = new EndActions { Sockets = CloseListenersLocked(), Session = Session, Round = AcceptRound };
            foreach (ITimer? Timer in new[] { Life, Pause })
            {
                if (Timer != null)
                {
                    End.Timers.Add(Timer);
                }
            }
            Life = null;
            Pause = null;
            Version++;
            return End;
        }

        // ---- after the gate ----

        // listening ends; a busy answer already under way still says "busy" (it ends at the start's end at the latest)
        private void CloseListening(List<Socket> Sockets, CancellationTokenSource Round)
        {
            foreach (Socket Listener in Sockets)
            {
                Listener.Dispose();
            }
            Round.Cancel();
        }

        private void Carry(EndActions? End)
        {
            if (End == null)
            {
                return;
            }
            // the port first
            CloseListening(End.Sockets, End.Round!);
            // the busy answers end with the start
            BusyEnd.Cancel();
            foreach (ITimer Timer in End.Timers)
            {
                Timer.Dispose();
            }
            Ending.Cancel();
            Resumed.TrySetResult();
            // a session still running ends as cancelled and closes its connection
            End.Session?.Dispose();
            Finish();
        }

        // publishes the end once every task of the start ended (never from inside a wait for itself)
        private void Finish()
        {
            Task[] Tasks;
            lock (Gate)
            {
                Tasks = Running.ToArray();
            }
            if (Tasks.All(T => T.IsCompleted))
            {
                Publish();
                return;
            }
            Task.WhenAll(Tasks).ContinueWith(All =>
            {
                _ = All.Exception;
                Publish();
            }, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
        }

        private void Publish()
        {
            BeamReceived? Discard = null;
            BeamListenerStatus Final;
            lock (Gate)
            {
                if (Published)
                {
                    return;
                }
                Published = true;
                (BeamOutcome Outcome, BeamProblem Problem) = Decided!.Value;
                Result = new BeamResult(Outcome, Problem, BeamWording.ReceiverWords(Outcome, Problem));
                Machine.Move(Outcome switch
                {
                    BeamOutcome.Completed => BeamListenerState.Completed,
                    BeamOutcome.Refused => BeamListenerState.Refused,
                    BeamOutcome.Cancelled => BeamListenerState.Cancelled,
                    BeamOutcome.Expired => BeamListenerState.Expired,
                    _ => BeamListenerState.Failed
                });
                if (Outcome != BeamOutcome.Completed || DisposeAsked)
                {
                    Discard = Delivered;
                    Delivered = null;
                }
                if (DisposeAsked)
                {
                    Machine.Move(BeamListenerState.Disposed);
                }
                Version++;
                Final = StatusLocked();
            }
            Discard?.Dispose();
            Notify();
            Done.TrySetResult(Final);
        }

        private void Notify()
        {
            try
            {
                Changed?.Invoke();
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                // a host's own fault never stops the receiver
            }
        }

        private async Task AcceptLoopAsync(Socket Listener)
        {
            while (true)
            {
                Task? Wait = null;
                CancellationToken Round = default;
                lock (Gate)
                {
                    if (Decided != null || Closed)
                    {
                        return;
                    }
                    if (Paused)
                    {
                        Wait = Resumed.Task;
                    }
                    else
                    {
                        Round = AcceptRound.Token;
                        Accepts++;
                        Version++;
                    }
                }
                if (Wait != null)
                {
                    try
                    {
                        await Wait.WaitAsync(Ending.Token).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                    {
                        return;
                    }
                    continue;
                }
                Notify();
                Socket? Accepted = null;
                SocketError? Error = null;
                bool Gone = false;
                try
                {
                    Accepted = await Listener.AcceptAsync(Round).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    // a pause or the end: looked at again below
                }
                catch (ObjectDisposedException)
                {
                    // the end; anything else that closed the socket is the listener's failure (below)
                    Gone = true;
                }
                catch (SocketException ex)
                {
                    Error = ex.SocketErrorCode;
                }
                bool Over;
                lock (Gate)
                {
                    Accepts--;
                    Version++;
                    Over = Decided != null || Closed;
                }
                if (Accepted != null)
                {
                    Arrived(Accepted);
                    continue;
                }
                if (Over)
                {
                    Notify();
                    return;
                }
                if (Error is SocketError.ConnectionReset or SocketError.ConnectionAborted)
                {
                    // a connection that went away before its accept: it counts as a connection of any kind
                    Arrived(null);
                    continue;
                }
                if (Gone || (Error != null && !Round.IsCancellationRequested))
                {
                    EndActions? End;
                    lock (Gate)
                    {
                        End = DecideLocked(BeamOutcome.Failed, BeamProblem.ListenerFailed);
                    }
                    Carry(End);
                    Notify();
                    return;
                }
                Notify();
            }
        }

        // a connection of any kind (null: one that went away before its accept), counted once
        private void Arrived(Socket? Accepted)
        {
            Socket? Refuse = null;
            Task<Task>? Work = null;
            List<Socket>? Closing = null;
            CancellationTokenSource? Round = null;
            EndActions? End = null;
            lock (Gate)
            {
                if (Decided != null || Closed || Paired)
                {
                    // after the pairing, the twentieth connection or the end: never served
                    Refuse = Accepted;
                }
                else if (!Attempts.Connection())
                {
                    Refuse = Accepted;
                    End = DecideLocked(BeamOutcome.Failed, BeamProblem.TooManyAttempts);
                }
                else
                {
                    Version++;
                    if (Accepted != null)
                    {
                        Work = Session != null || Paused ? PrepareBusyLocked(Accepted) : PrepareSessionLocked(Accepted);
                    }
                    if (Attempts.Connections >= BeamProtocol.MaxConnections)
                    {
                        if (Session == null)
                        {
                            // nothing is left that could pair: the start ends now
                            End = DecideLocked(BeamOutcome.Failed, BeamProblem.TooManyAttempts);
                        }
                        else
                        {
                            // the session that runs may still pair; nothing more is accepted
                            Closing = CloseListenersLocked();
                            Round = AcceptRound;
                        }
                    }
                }
            }
            Refuse?.Dispose();
            Work?.Start(TaskScheduler.Default);
            if (Closing != null)
            {
                CloseListening(Closing, Round!);
            }
            Carry(End);
            Notify();
        }

        private Task<Task> PrepareBusyLocked(Socket Accepted)
        {
            var Connection = new BeamTcpConnection(Accepted);
            CancellationToken Token = BusyEnd.Token;
            return TrackLocked(() => BeamReceiver.RefuseBusyAsync(Connection, Time, Token));
        }

        private Task<Task> PrepareSessionLocked(Socket Accepted)
        {
            var Connection = new BeamTcpConnection(Accepted);
            BeamReceiver? Me = null;
            Me = new BeamReceiver(Connection, Code!, Validate, new BeamOptions { Time = Time, PackageLimit = PackageLimit, Paired = () => OnPaired(Me!) });
            Session = Me;
            Machine.Move(BeamListenerState.Pairing);
            BeamReceiver Run = Me;
            return TrackLocked(() => RunSessionAsync(Run));
        }

        private async Task RunSessionAsync(BeamReceiver Run)
        {
            BeamReceived Received;
            try
            {
                Received = await Run.RunAsync().ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                // a session stopped before it began
                Received = BeamWording.Receiver(BeamOutcome.Cancelled, BeamProblem.Cancelled);
            }
            finally
            {
                Run.Dispose();
            }
            SessionEnded(Run, Received);
        }

        // the first right proof: listening ends at once and the code is used up (a busy answer already under way may finish)
        private void OnPaired(BeamReceiver Run)
        {
            List<Socket> Closing;
            CancellationTokenSource Round;
            ITimer? Timer;
            lock (Gate)
            {
                if (Decided != null || Session != Run)
                {
                    return;
                }
                Paired = true;
                Machine.Move(BeamListenerState.Receiving);
                ClearCodeLocked();
                Closing = CloseListenersLocked();
                Round = AcceptRound;
                // the 10 minutes were listening's; the session's own limits bound the rest
                Timer = Life;
                Life = null;
                Version++;
            }
            CloseListening(Closing, Round);
            Timer?.Dispose();
            Notify();
        }

        // the session's judge: the package is the host's to judge for the receipt (the design's Validating); nothing is applied
        private BeamReceiptCode Validate(ReadOnlyMemory<byte> Package, ReadOnlySpan<char> PackageKeyText)
        {
            lock (Gate)
            {
                if (Decided == null && Machine.State == BeamListenerState.Receiving)
                {
                    Machine.Move(BeamListenerState.Validating);
                    Version++;
                }
            }
            Notify();
            return Judge(Package, PackageKeyText);
        }

        private void SessionEnded(BeamReceiver Run, BeamReceived Received)
        {
            bool Keep = false;
            EndActions? End = null;
            CancellationTokenSource? OldRound = null;
            lock (Gate)
            {
                if (Session == Run)
                {
                    Session = null;
                }
                if (Decided != null)
                {
                    // the end was decided first (Stop, disposal, the 10 minutes): what the session did is discarded
                }
                else if (Paired)
                {
                    // after the pairing there is no way back to listening
                    if (Received.Completed)
                    {
                        Delivered = Received;
                        Keep = true;
                        End = DecideLocked(BeamOutcome.Completed, BeamProblem.None);
                    }
                    else
                    {
                        End = DecideLocked(Received.Outcome == BeamOutcome.Refused ? BeamOutcome.Refused : BeamOutcome.Failed,
                            Received.Problem == BeamProblem.None ? BeamProblem.TransferFailed : Received.Problem);
                    }
                }
                else
                {
                    if (Received.FailedProof)
                    {
                        Attempts.FailedProof();
                        LastAttempt = BeamProblem.CodeNotAccepted;
                    }
                    else
                    {
                        LastAttempt = Received.Problem == BeamProblem.None ? BeamProblem.TransferFailed : Received.Problem;
                        if (Received.Problem == BeamProblem.NoCommonVersion)
                        {
                            OtherVersionAttempts++;
                        }
                    }
                    if (Attempts.Ended)
                    {
                        End = DecideLocked(BeamOutcome.Failed, BeamProblem.TooManyAttempts);
                    }
                    else
                    {
                        Machine.Move(BeamListenerState.Listening);
                        if (Received.FailedProof)
                        {
                            // the second's pause: no accept until it passed; an accept already waiting is called off
                            Paused = true;
                            Resumed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                            OldRound = AcceptRound;
                            AcceptRound = new CancellationTokenSource();
                            Pause = Time.CreateTimer(_ => Resume(), null, BeamProtocol.FailedProofPause, Timeout.InfiniteTimeSpan);
                        }
                    }
                }
                Version++;
            }
            if (!Keep)
            {
                Received.Dispose();
            }
            OldRound?.Cancel();
            Carry(End);
            Notify();
        }

        private void Resume()
        {
            TaskCompletionSource? Open = null;
            ITimer? Timer;
            lock (Gate)
            {
                Timer = Pause;
                Pause = null;
                if (Decided == null && Paused)
                {
                    Paused = false;
                    Open = Resumed;
                    Version++;
                }
            }
            Timer?.Dispose();
            Open?.TrySetResult();
            Notify();
        }

        // 10 minutes after listening began: the start ends, unless a sender already paired
        private void Expire()
        {
            EndActions? End;
            lock (Gate)
            {
                End = Paired ? null : DecideLocked(BeamOutcome.Expired, BeamProblem.TimedOut);
            }
            Carry(End);
            Notify();
        }
    }
}
