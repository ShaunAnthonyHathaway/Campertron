using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;

namespace CampertronLibrary.function.Transfer.Beam.Network
{
    // A send's states (v0.4.0-beam.md §Sender lifecycle, from the connection on; the selection and the package's choices are
    // the adapters'): Connecting is the TCP connection; Exchanging the core's session (its own steps: BeamSenderState); one end.
    internal enum BeamSendState
    {
        Created,
        Connecting,
        Exchanging,
        Completed,
        Refused,
        Failed,
        Cancelled,
        Expired,
        Disposed
    }

    internal static class BeamSendStates
    {
        internal static bool IsEnd(BeamSendState State) => State >= BeamSendState.Completed && State <= BeamSendState.Expired;

        internal static bool Allowed(BeamSendState From, BeamSendState To) => (From, To) switch
        {
            (BeamSendState.Created, BeamSendState.Connecting) => true,
            (BeamSendState.Created, BeamSendState.Disposed) => true,
            (BeamSendState.Connecting, BeamSendState.Exchanging) => true,
            (BeamSendState.Connecting, _) when IsEnd(To) && To != BeamSendState.Completed => true,
            (BeamSendState.Exchanging, _) when IsEnd(To) => true,
            (_, BeamSendState.Disposed) when IsEnd(From) => true,
            _ => false
        };
    }

    internal sealed class BeamSendStatus
    {
        internal BeamSendState State { get; init; }
        // the core session's own step while Exchanging
        internal BeamSenderState? Step { get; init; }
        internal BeamResult? Result { get; init; }
        internal bool Ended => BeamSendStates.IsEnd(State) || State == BeamSendState.Disposed;
        public override string ToString() => State + (Result != null ? " (" + Result.Problem + ")" : "");
    }

    internal sealed class BeamSendOptions
    {
        // the clock of the connection's 10 seconds, the 2 minutes and every step's limits
        internal TimeProvider Time { get; init; } = TimeProvider.System;
        // told after every change, from any thread; a host posts it to its own thread
        internal Action? Changed { get; init; }
        // the whole send's limit from the connection's start: the design's 2 minutes. Only a test shortens it (on loopback no
        // step of the core waits long enough to reach it); nothing can lengthen it.
        internal TimeSpan TotalLimit { get; init; } = BeamProtocol.SenderTotalTimeout;
    }

    // One send over TCP (v0.4.0's phase 21b; v0.4.0-beam.md §Sender lifecycle, §Error model): to one IP address and port the
    // person typed, with the code the person typed, once.
    //  - Before any socket: the address (an IP address, never a name: nothing is resolved), the port, the code and the
    //    encryption are checked; each refusal says so and connects nowhere.
    //  - One TCP connection to that one address, within 10 seconds; no other address, port or family is tried, and nothing is
    //    retried, before or after any step of the protocol. Every failure to connect is one category.
    //  - The core's sender session on it (the package is built only after the receiver proved itself), all within 2 minutes from
    //    the connection's start; the connection is closed at every end, and the code is cleared as soon as the session holds it.
    // It returns the core's sanitized result and nothing of the receiver.
    internal sealed class BeamSend : IDisposable
    {
        private readonly object Gate = new object();
        private readonly BeamStateMachine<BeamSendState> Machine = new(BeamSendState.Created, BeamSendStates.Allowed);
        private readonly string AddressText;
        private readonly int Port;
        private readonly BeamPackageBuilder Build;
        private readonly TimeProvider Time;
        private readonly Action? Changed;
        private readonly TimeSpan TotalLimit;
        private readonly CancellationTokenSource Stop = new CancellationTokenSource();
        private char[]? Code;
        private BeamSender? Session;
        private BeamResult? Result;
        private bool DisposeAsked;

        internal BeamSend(string AddressText, int Port, ReadOnlySpan<char> EnteredCode, BeamPackageBuilder Build, BeamSendOptions? Options = null)
        {
            Options ??= new BeamSendOptions();
            this.AddressText = AddressText ?? "";
            this.Port = Port;
            this.Build = Build ?? throw new ArgumentNullException(nameof(Build));
            Code = EnteredCode.Length <= BeamCode.MaxEnteredLength ? EnteredCode.ToArray() : Array.Empty<char>();
            Time = Options.Time;
            Changed = Options.Changed;
            if (Options.TotalLimit <= TimeSpan.Zero || Options.TotalLimit > BeamProtocol.SenderTotalTimeout)
            {
                throw new ArgumentException("A send ends within 2 minutes.", nameof(Options));
            }
            TotalLimit = Options.TotalLimit;
        }

        internal BeamSendStatus Status()
        {
            lock (Gate)
            {
                return new BeamSendStatus { State = Machine.State, Step = Machine.State == BeamSendState.Exchanging ? Session?.State : null, Result = Result };
            }
        }

        // the send, once: its result, never an exception
        internal async Task<BeamResult> RunAsync(CancellationToken Cancel = default)
        {
            lock (Gate)
            {
                if (DisposeAsked)
                {
                    throw new ObjectDisposedException(nameof(BeamSend));
                }
                if (!Machine.TryMove(BeamSendState.Connecting))
                {
                    throw new InvalidOperationException("A Beam send runs once.");
                }
            }
            Notify();
            BeamResult Ended;
            try
            {
                Ended = await SendAsync(Cancel).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                Ended = BeamWording.Sender(BeamOutcome.Failed, BeamProblem.TransferFailed);
            }
            finally
            {
                ClearCode();
            }
            lock (Gate)
            {
                Result = Ended;
                Machine.Move(Ended.Outcome switch
                {
                    BeamOutcome.Completed => BeamSendState.Completed,
                    BeamOutcome.Refused => BeamSendState.Refused,
                    BeamOutcome.Cancelled => BeamSendState.Cancelled,
                    BeamOutcome.Expired => BeamSendState.Expired,
                    _ => BeamSendState.Failed
                });
                if (DisposeAsked)
                {
                    Machine.Move(BeamSendState.Disposed);
                }
            }
            Notify();
            return Ended;
        }

        // stops a send in progress (it ends as cancelled and closes its connection), or clears one that never ran
        public void Dispose()
        {
            lock (Gate)
            {
                if (DisposeAsked)
                {
                    return;
                }
                DisposeAsked = true;
                if (Machine.State == BeamSendState.Created || BeamSendStates.IsEnd(Machine.State))
                {
                    Machine.TryMove(BeamSendState.Disposed);
                }
            }
            Stop.Cancel();
            if (Status().State == BeamSendState.Disposed)
            {
                ClearCode();
            }
            Notify();
        }

        private async Task<BeamResult> SendAsync(CancellationToken Cancel)
        {
            // before any socket: nothing here connects anywhere
            if (!BeamAddresses.TryParse(AddressText, out IPAddress? Address) || BeamAddresses.CheckSendAddress(Address!) != BeamProblem.None)
            {
                return BeamWording.Sender(BeamOutcome.Refused, BeamProblem.AddressInvalid);
            }
            if (!BeamNetwork.IsPort(Port))
            {
                return BeamWording.Sender(BeamOutcome.Refused, BeamProblem.PortInvalid);
            }
            char[] Entered;
            lock (Gate)
            {
                Entered = Code ?? Array.Empty<char>();
            }
            byte[]? Normalized = BeamCode.Normalize(Entered);
            if (Normalized == null)
            {
                return BeamWording.Sender(BeamOutcome.Refused, BeamProblem.CodeInvalid);
            }
            CryptographicOperations.ZeroMemory(Normalized);
            if (!BeamCrypto.IsSupported)
            {
                return BeamWording.Sender(BeamOutcome.Refused, BeamProblem.EncryptionUnavailable);
            }

            using var Whole = new CancellationTokenSource(TotalLimit, Time);
            using var Send = CancellationTokenSource.CreateLinkedTokenSource(Cancel, Stop.Token, Whole.Token);
            Socket Connection = new Socket(Address!.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
            try
            {
                if (Address.AddressFamily == AddressFamily.InterNetworkV6)
                {
                    Connection.DualMode = false;
                }
                using (var ConnectEnd = new CancellationTokenSource(BeamNetwork.ConnectTimeout, Time))
                using (var Connect = CancellationTokenSource.CreateLinkedTokenSource(Send.Token, ConnectEnd.Token))
                {
                    try
                    {
                        await Connection.ConnectAsync(new IPEndPoint(Address, Port), Connect.Token).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (ex is OperationCanceledException || ex is SocketException || ex is ObjectDisposedException)
                    {
                        // the person's or the host's stop; otherwise one category for every cause (no answer, refused, the 10
                        // seconds, no route), so the sentence says nothing about what is at that address
                        return Cancel.IsCancellationRequested || Stop.IsCancellationRequested
                            ? BeamWording.Sender(BeamOutcome.Cancelled, BeamProblem.Cancelled)
                            : BeamWording.Sender(BeamOutcome.Failed, BeamProblem.CouldNotConnect);
                    }
                }
                BeamSender Sender;
                lock (Gate)
                {
                    Sender = new BeamSender(new BeamTcpConnection(Connection), Code ?? Array.Empty<char>(), Build, new BeamOptions { Time = Time });
                    Session = Sender;
                    Machine.Move(BeamSendState.Exchanging);
                }
                // the session holds the code's bytes now
                ClearCode();
                Notify();
                BeamResult Exchanged;
                try
                {
                    Exchanged = await Sender.RunAsync(Send.Token).ConfigureAwait(false);
                }
                finally
                {
                    Sender.Dispose();
                }
                // the 2 minutes ended it (not the person or the host)
                if (Exchanged.Outcome == BeamOutcome.Cancelled && !Cancel.IsCancellationRequested && !Stop.IsCancellationRequested)
                {
                    return BeamWording.Sender(BeamOutcome.Expired, BeamProblem.TimedOut);
                }
                return Exchanged;
            }
            finally
            {
                Connection.Dispose();
            }
        }

        private void ClearCode()
        {
            lock (Gate)
            {
                if (Code != null)
                {
                    Array.Clear(Code);
                    Code = null;
                }
            }
        }

        private void Notify()
        {
            try
            {
                Changed?.Invoke();
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                // a host's own fault never stops the send
            }
        }
    }
}
