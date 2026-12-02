using System.Security.Cryptography;

namespace CampertronLibrary.function.Transfer.Beam
{
    // the sender's protocol steps (the design's sender lifecycle: Pairing is HelloSent and WelcomeReceived, Authenticating
    // SenderProofSent and ReceiverProofVerified, Sending PackageSent, the receipt's wait ReceiptVerified)
    internal enum BeamSenderState
    {
        Created,
        Starting,
        HelloSent,
        WelcomeReceived,
        SenderProofSent,
        ReceiverProofVerified,
        PackageSent,
        ReceiptVerified,
        Completed,
        Refused,
        Failed,
        Cancelled,
        Expired,
        Disposed
    }

    // the receiver's protocol steps for one connection (the design's Pairing, Receiving and Validating)
    internal enum BeamReceiverState
    {
        Created,
        Starting,
        HelloReceived,
        WelcomeSent,
        SenderProofVerified,
        ReceiverProofSent,
        PackageReceived,
        ReceiptSent,
        Completed,
        Refused,
        Failed,
        Cancelled,
        Expired,
        Disposed
    }

    // The allowed steps of both state machines: each state leads only to the next step, to an end (refused, failed, cancelled,
    // expired) or to disposal; an end leads only to disposal, and disposal to nothing. No state is entered twice.
    internal static class BeamStates
    {
        internal static bool IsEnd(BeamSenderState State) => State >= BeamSenderState.Completed && State <= BeamSenderState.Expired;
        internal static bool IsEnd(BeamReceiverState State) => State >= BeamReceiverState.Completed && State <= BeamReceiverState.Expired;

        internal static bool Allowed(BeamSenderState From, BeamSenderState To)
        {
            if (From == BeamSenderState.Disposed || From == To)
            {
                return false;
            }
            if (To == BeamSenderState.Disposed)
            {
                return true;
            }
            if (IsEnd(From) || From == BeamSenderState.Created)
            {
                return From == BeamSenderState.Created && To == BeamSenderState.Starting;
            }
            if (To == BeamSenderState.Completed)
            {
                return From == BeamSenderState.ReceiptVerified;
            }
            // from a step: the next step, or an end that is not completion
            return IsEnd(To) || (int)To == (int)From + 1;
        }

        internal static bool Allowed(BeamReceiverState From, BeamReceiverState To)
        {
            if (From == BeamReceiverState.Disposed || From == To)
            {
                return false;
            }
            if (To == BeamReceiverState.Disposed)
            {
                return true;
            }
            if (IsEnd(From) || From == BeamReceiverState.Created)
            {
                return From == BeamReceiverState.Created && To == BeamReceiverState.Starting;
            }
            if (To == BeamReceiverState.Completed)
            {
                return From == BeamReceiverState.ReceiptSent;
            }
            return IsEnd(To) || (int)To == (int)From + 1;
        }
    }

    // a state and its checked moves; a move that is not allowed changes nothing
    internal sealed class BeamStateMachine<TState> where TState : struct, Enum
    {
        private readonly Func<TState, TState, bool> Allowed;
        private readonly object Gate = new object();
        private TState Current;

        internal BeamStateMachine(TState First, Func<TState, TState, bool> Allowed)
        {
            Current = First;
            this.Allowed = Allowed;
        }

        internal TState State
        {
            get
            {
                lock (Gate)
                {
                    return Current;
                }
            }
        }

        internal bool TryMove(TState To)
        {
            lock (Gate)
            {
                if (!Allowed(Current, To))
                {
                    return false;
                }
                Current = To;
                return true;
            }
        }

        internal void Move(TState To)
        {
            if (!TryMove(To))
            {
                throw new InvalidOperationException("A Beam session can't go from " + State + " to " + To + ".");
            }
        }
    }

    // Fixed inputs for the known-answer vectors of the tests: a nonce and a key pair in place of the new random ones. Nothing in
    // production makes one (BeamBoundaryTests): a session without one uses the cryptographic generator for both.
    internal sealed class BeamDeterministic
    {
        internal BeamDeterministic(byte[] Nonce, ECParameters Key)
        {
            this.Nonce = Nonce;
            this.Key = Key;
        }

        internal byte[] Nonce { get; }
        internal ECParameters Key { get; }
    }

    // what a session is started with besides its connection and code
    internal sealed class BeamOptions
    {
        // the clock of the time limits
        internal TimeProvider Time { get; init; } = TimeProvider.System;
        // the sender: the versions it offers, strictly ascending
        internal ushort[] Versions { get; init; } = new[] { BeamProtocol.Version };
        // the receiver: its greatest package length
        internal uint PackageLimit { get; init; } = BeamProtocol.MaxPackageBytes;
        // the tests' fixed nonce and key pair; null in production
        internal BeamDeterministic? Deterministic { get; init; }
        // the receiver: told once, at the moment the sender's proof was right (phase 21b's listener closes then and its code is
        // used up, v0.4.0-beam.md §One transfer, one use); never for a wrong proof. It must not block or throw.
        internal Action? Paired { get; init; }
    }

    // the sender's package for this session: called once, after the receiver proved itself, with the session's package key as
    // 64 lower-case hexadecimal digits (the envelope's passphrase when a secret was chosen; cleared after the call) and the
    // receiver's package limit. Null when no package can be made.
    internal delegate byte[]? BeamPackageBuilder(ReadOnlySpan<char> PackageKeyText, int PackageLimit);

    // the receiver's judgment of an authenticated package, for the receipt: called once, with the package and the session's
    // package key text. It must not apply anything: a delivery applies nothing.
    internal delegate BeamReceiptCode BeamPackageJudge(ReadOnlyMemory<byte> Package, ReadOnlySpan<char> PackageKeyText);

    // a session's end, thrown by a step and turned into the result by the session's run; it holds a category only
    internal sealed class BeamEnd : Exception
    {
        internal BeamEnd(BeamOutcome Outcome, BeamProblem Problem, bool FailedProof = false) : base(Problem.ToString())
        {
            this.Outcome = Outcome;
            this.Problem = Problem;
            this.FailedProof = FailedProof;
        }

        internal BeamOutcome Outcome { get; }
        internal BeamProblem Problem { get; }
        internal bool FailedProof { get; }
    }

    // What both sessions share: the connection, the clock, the secrets and their clearing, the bounded reads.
    internal abstract class BeamSession : IDisposable
    {
        protected readonly BeamConnection Connection;
        protected readonly BeamOptions Options;
        protected readonly CancellationTokenSource Stop = new CancellationTokenSource();
        private readonly object Gate = new object();
        private bool Running;
        private bool Cleared;
        private bool DisposeAsked;

        protected byte[]? Code;
        protected BeamKeyPair? KeyPair;
        protected BeamSessionKeys? Keys;
        protected byte[]? SessionId;

        protected BeamSession(BeamConnection Connection, BeamOptions? Options)
        {
            this.Connection = Connection ?? throw new ArgumentNullException(nameof(Connection));
            this.Options = Options ?? new BeamOptions();
        }

        protected TimeProvider Time => Options.Time;

        // a new nonce and key pair for this session: the cryptographic generator's, but for the tests' vectors
        protected byte[] NewNonce() => Options.Deterministic != null ? (byte[])Options.Deterministic.Nonce.Clone() : RandomNumberGenerator.GetBytes(BeamProtocol.NonceBytes);
        protected BeamKeyPair NewKeyPair() => Options.Deterministic != null ? BeamKeyPair.FromParameters(Options.Deterministic.Key) : BeamKeyPair.Create();

        // T, sid, the code salt, the code key, z and the five keys, from the first two messages; the intermediate secrets are
        // cleared here. False when the peer's key can't be used.
        protected bool DeriveKeys(BeamHello Hello, BeamWelcome Welcome, byte[] PeerPublicKey)
        {
            byte[]? T = BeamTranscript.Build(Hello, Welcome);
            if (T == null || Code == null || KeyPair == null)
            {
                return false;
            }
            SessionId = BeamTranscript.SessionId(T);
            byte[] CodeKey = BeamCrypto.CodeKey(Code, BeamCrypto.CodeSalt(T));
            byte[]? Z = KeyPair.DeriveZ(PeerPublicKey);
            try
            {
                if (Z == null)
                {
                    return false;
                }
                Keys = BeamSessionKeys.Derive(CodeKey, Z, SessionId);
                return true;
            }
            finally
            {
                CryptographicOperations.ZeroMemory(CodeKey);
                if (Z != null)
                {
                    CryptographicOperations.ZeroMemory(Z);
                }
            }
        }

        // one message within a time limit: the header first, then Accepts decides from the type and the declared length, before
        // anything of the body is allocated or read. A wrong type or length, or the peer's end, is one failure. With Idle (the
        // package's 15 seconds), every read of the message, from its first byte (the header's) to its last, must bring a byte
        // within Idle; a byte that comes starts Idle again but never moves Limit, so a peer that drips bytes is still cut at Limit
        protected async Task<(BeamMessageType Type, byte[] Body)> ReadMessageAsync(Func<BeamMessageType, uint, bool> Accepts, TimeSpan Limit, CancellationToken Session, TimeSpan? Idle = null)
        {
            using var StepEnd = new CancellationTokenSource(Limit, Time);
            using var Both = CancellationTokenSource.CreateLinkedTokenSource(Session, StepEnd.Token);
            (BeamMessageType Type, uint Length)? Header = await BeamFrames.ReadHeaderAsync(Connection, Both.Token, Time, Idle).ConfigureAwait(false);
            if (Header == null || !Accepts(Header.Value.Type, Header.Value.Length))
            {
                throw new BeamEnd(BeamOutcome.Failed, BeamProblem.TransferFailed);
            }
            byte[] Body = new byte[(int)Header.Value.Length];
            if (!await BeamFrames.ReadExactAsync(Connection, Body, Both.Token, Time, Idle).ConfigureAwait(false))
            {
                CryptographicOperations.ZeroMemory(Body);
                throw new BeamEnd(BeamOutcome.Failed, BeamProblem.TransferFailed);
            }
            return (Header.Value.Type, Body);
        }

        protected async Task WriteMessageAsync(BeamMessageType Type, byte[] Body, TimeSpan Limit, CancellationToken Session)
        {
            using var StepEnd = new CancellationTokenSource(Limit, Time);
            using var Both = CancellationTokenSource.CreateLinkedTokenSource(Session, StepEnd.Token);
            await BeamFrames.WriteAsync(Connection, Type, Body, Both.Token).ConfigureAwait(false);
        }

        // the package key's text for one call, cleared afterwards
        protected T WithPackageKeyText<T>(Func<char[], T> Use)
        {
            char[] Text = new char[2 * BeamProtocol.KeyBytes];
            try
            {
                Keys!.PackageKeyText(Text);
                return Use(Text);
            }
            finally
            {
                Array.Clear(Text);
            }
        }

        // a run begins: once only
        protected void Begin()
        {
            lock (Gate)
            {
                if (Running || Cleared)
                {
                    throw new InvalidOperationException("A Beam session runs once.");
                }
                Running = true;
            }
        }

        // a run ended: the secrets are cleared and the connection closed; true when disposal was asked meanwhile
        protected bool End()
        {
            lock (Gate)
            {
                Running = false;
                Clear();
                return DisposeAsked;
            }
        }

        private void Clear()
        {
            if (Cleared)
            {
                return;
            }
            Cleared = true;
            if (Code != null)
            {
                CryptographicOperations.ZeroMemory(Code);
                Code = null;
            }
            Keys?.Dispose();
            Keys = null;
            KeyPair?.Dispose();
            KeyPair = null;
            if (SessionId != null)
            {
                CryptographicOperations.ZeroMemory(SessionId);
                SessionId = null;
            }
            try
            {
                Connection.Close();
            }
            catch (Exception ex) when (ex is IOException || ex is ObjectDisposedException)
            {
                // a connection that is already gone needs no closing
            }
        }

        // whether a cancellation was the caller's or the session's own stop (else a time limit's)
        protected bool Stopped(CancellationToken Caller) => Caller.IsCancellationRequested || Stop.IsCancellationRequested;

        protected abstract void MarkDisposed();

        // stops a run in progress (it ends as cancelled and clears its secrets), or clears a session that is not running
        public void Dispose()
        {
            bool Now;
            lock (Gate)
            {
                DisposeAsked = true;
                Now = !Running;
                if (Now)
                {
                    Clear();
                }
            }
            try
            {
                Stop.Cancel();
            }
            catch (ObjectDisposedException)
            {
                // a second disposal
            }
            if (Now)
            {
                MarkDisposed();
            }
        }
    }

    // The sender's side of one Beam session (v0.4.0's phase 21a; v0.4.0-beam.md §Protocol messages, §Sender lifecycle): Hello;
    // the Welcome; its proof first; the receiver's proof; one package; one receipt. It sends nothing that depends on the code
    // before the Welcome, and no package before the receiver's proof was right. All it learns is its result.
    internal sealed class BeamSender : BeamSession
    {
        private readonly BeamStateMachine<BeamSenderState> Machine = new(BeamSenderState.Created, BeamStates.Allowed);
        private readonly BeamPackageBuilder Build;

        internal BeamSender(BeamConnection Connection, ReadOnlySpan<char> EnteredCode, BeamPackageBuilder Build, BeamOptions? Options = null) : base(Connection, Options)
        {
            this.Build = Build ?? throw new ArgumentNullException(nameof(Build));
            Code = BeamCode.Normalize(EnteredCode);
        }

        internal BeamSenderState State => Machine.State;
        // the tests' check of a move that is not a step
        internal bool TryMove(BeamSenderState To) => Machine.TryMove(To);

        internal async Task<BeamResult> RunAsync(CancellationToken Cancel = default)
        {
            Begin();
            Machine.Move(BeamSenderState.Starting);
            BeamResult Result;
            try
            {
                using var Whole = new CancellationTokenSource(BeamProtocol.SenderTotalTimeout, Time);
                using var Session = CancellationTokenSource.CreateLinkedTokenSource(Cancel, Whole.Token, Stop.Token);
                Result = await ExchangeAsync(Session.Token).ConfigureAwait(false);
            }
            catch (BeamEnd Ended)
            {
                Result = BeamWording.Sender(Ended.Outcome, Ended.Problem);
            }
            catch (OperationCanceledException)
            {
                Result = Stopped(Cancel) ? BeamWording.Sender(BeamOutcome.Cancelled, BeamProblem.Cancelled) : BeamWording.Sender(BeamOutcome.Expired, BeamProblem.TimedOut);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                // a broken connection or anything unexpected: one category, never the exception's message
                Result = BeamWording.Sender(BeamOutcome.Failed, BeamProblem.TransferFailed);
            }
            bool Dispose_ = End();
            Machine.Move(Result.Outcome switch
            {
                BeamOutcome.Completed => BeamSenderState.Completed,
                BeamOutcome.Refused => BeamSenderState.Refused,
                BeamOutcome.Cancelled => BeamSenderState.Cancelled,
                BeamOutcome.Expired => BeamSenderState.Expired,
                _ => BeamSenderState.Failed
            });
            if (Dispose_)
            {
                MarkDisposed();
            }
            return Result;
        }

        protected override void MarkDisposed() => Machine.TryMove(BeamSenderState.Disposed);

        private async Task<BeamResult> ExchangeAsync(CancellationToken Session)
        {
            if (Code == null)
            {
                throw new BeamEnd(BeamOutcome.Refused, BeamProblem.CodeInvalid);
            }
            if (!BeamCrypto.IsSupported)
            {
                throw new BeamEnd(BeamOutcome.Refused, BeamProblem.EncryptionUnavailable);
            }
            // 1: the Hello
            KeyPair = NewKeyPair();
            var Hello = new BeamHello(Options.Versions, NewNonce(), KeyPair.PublicKey);
            await WriteMessageAsync(BeamMessageType.Hello, Hello.Write(), BeamProtocol.SenderAnswerTimeout, Session).ConfigureAwait(false);
            Machine.Move(BeamSenderState.HelloSent);

            // 2: the Welcome, or a refusal
            (BeamMessageType Type, byte[] Body) = await ReadMessageAsync(
                (T, L) => (T == BeamMessageType.Welcome && L == BeamProtocol.WelcomeBytes) || (T == BeamMessageType.Refusal && L == BeamProtocol.RefusalBytes),
                BeamProtocol.SenderAnswerTimeout, Session).ConfigureAwait(false);
            if (Type == BeamMessageType.Refusal)
            {
                throw Body[0] switch
                {
                    (byte)BeamRefusalCode.NoCommonVersion => new BeamEnd(BeamOutcome.Refused, BeamProblem.NoCommonVersion),
                    (byte)BeamRefusalCode.Busy => new BeamEnd(BeamOutcome.Refused, BeamProblem.ReceiverBusy),
                    _ => new BeamEnd(BeamOutcome.Failed, BeamProblem.TransferFailed)
                };
            }
            BeamWelcome? Welcome = BeamWelcome.Parse(Body);
            if (Welcome == null || Array.IndexOf(Hello.Versions, Welcome.Version) < 0 || Welcome.Version != BeamProtocol.Version || !DeriveKeys(Hello, Welcome, Welcome.PublicKey))
            {
                throw new BeamEnd(BeamOutcome.Failed, BeamProblem.TransferFailed);
            }
            Machine.Move(BeamSenderState.WelcomeReceived);

            // 3: the sender proves first
            byte[] Proof = BeamCrypto.SenderProof(Keys!.SenderProofKey, SessionId!);
            await WriteMessageAsync(BeamMessageType.SenderProof, Proof, BeamProtocol.SenderAnswerTimeout, Session).ConfigureAwait(false);
            Machine.Move(BeamSenderState.SenderProofSent);

            // 4: the receiver's proof, or its refusal of the sender's
            (Type, Body) = await ReadMessageAsync(
                (T, L) => (T == BeamMessageType.ReceiverProof && L == BeamProtocol.ProofBytes) || (T == BeamMessageType.Refusal && L == BeamProtocol.RefusalBytes),
                BeamProtocol.SenderAnswerTimeout, Session).ConfigureAwait(false);
            if (Type == BeamMessageType.Refusal)
            {
                throw Body[0] == (byte)BeamRefusalCode.PairingFailed
                    ? new BeamEnd(BeamOutcome.Refused, BeamProblem.CodeNotAccepted)
                    : new BeamEnd(BeamOutcome.Failed, BeamProblem.TransferFailed);
            }
            byte[] Expected = BeamCrypto.ReceiverProof(Keys.ReceiverProofKey, SessionId!, Proof);
            bool Proved = BeamCrypto.SameProof(Expected, Body);
            CryptographicOperations.ZeroMemory(Expected);
            CryptographicOperations.ZeroMemory(Proof);
            if (!Proved)
            {
                throw new BeamEnd(BeamOutcome.Failed, BeamProblem.ReceiverNotVerified);
            }
            Machine.Move(BeamSenderState.ReceiverProofVerified);

            // 5: the one package, made only now, because its key is this session's
            int Limit = (int)Welcome.PackageLimit;
            byte[]? Package = WithPackageKeyText(Text => Build(Text, Limit));
            if (Package == null)
            {
                throw new BeamEnd(BeamOutcome.Failed, BeamProblem.PackageNotBuilt);
            }
            byte[] PackageHash;
            try
            {
                if (Package.Length < 1 || Package.Length > Limit)
                {
                    throw new BeamEnd(BeamOutcome.Failed, BeamProblem.PackageTooLarge);
                }
                PackageHash = SHA256.HashData(Package);
                byte[] Record = new BeamRecords(Keys.SenderRecordKey, SessionId!).Seal(BeamMessageType.Package, Package);
                await WriteMessageAsync(BeamMessageType.Package, Record, BeamProtocol.PackageTimeout, Session).ConfigureAwait(false);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(Package);
            }
            Machine.Move(BeamSenderState.PackageSent);

            // 6: the one receipt, accepted only for the package that was sent
            (_, Body) = await ReadMessageAsync((T, L) => T == BeamMessageType.Receipt && L == BeamProtocol.ReceiptBytes, BeamProtocol.SenderAnswerTimeout, Session).ConfigureAwait(false);
            byte[]? Receipt = new BeamRecords(Keys.ReceiverRecordKey, SessionId!).Open(BeamMessageType.Receipt, Body);
            if (Receipt == null || Receipt.Length != BeamProtocol.ReceiptPlainBytes || !CryptographicOperations.FixedTimeEquals(Receipt.AsSpan(1), PackageHash))
            {
                throw new BeamEnd(BeamOutcome.Failed, BeamProblem.TransferFailed);
            }
            Machine.Move(BeamSenderState.ReceiptVerified);
            return Receipt[0] switch
            {
                (byte)BeamReceiptCode.Received => BeamWording.Sender(BeamOutcome.Completed, BeamProblem.None),
                (byte)BeamReceiptCode.PackageRefused => BeamWording.Sender(BeamOutcome.Refused, BeamProblem.PackageRefused),
                (byte)BeamReceiptCode.PackageNewer => BeamWording.Sender(BeamOutcome.Refused, BeamProblem.PackageNewer),
                (byte)BeamReceiptCode.ReceiverStopped => BeamWording.Sender(BeamOutcome.Refused, BeamProblem.ReceiverStopped),
                _ => throw new BeamEnd(BeamOutcome.Failed, BeamProblem.TransferFailed)
            };
        }
    }

    // The receiver's side of one connection (v0.4.0's phase 21a; v0.4.0-beam.md §Protocol messages, §Receiver lifecycle): the
    // Hello; its Welcome; the sender's proof, checked after the full derivation and in fixed time; its own proof; one package,
    // released only after its tag was checked; one receipt. It sends nothing that depends on the code before a right proof, and
    // a delivery applies nothing: the package is handed to the caller, in memory.
    internal sealed class BeamReceiver : BeamSession
    {
        private readonly BeamStateMachine<BeamReceiverState> Machine = new(BeamReceiverState.Created, BeamStates.Allowed);
        private readonly BeamPackageJudge Judge;

        // Code: the receiver's own code, 12 characters of the alphabet (BeamCode.Generate's)
        internal BeamReceiver(BeamConnection Connection, ReadOnlySpan<char> Code, BeamPackageJudge Judge, BeamOptions? Options = null) : base(Connection, Options)
        {
            this.Judge = Judge ?? throw new ArgumentNullException(nameof(Judge));
            this.Code = BeamCode.Normalize(Code) ?? throw new ArgumentException("A receiver's code has 12 characters of the alphabet.");
            if (this.Options.PackageLimit < 1 || this.Options.PackageLimit > BeamProtocol.MaxPackageBytes)
            {
                throw new ArgumentException("A receiver's package limit is 1 to 1,048,576 bytes.");
            }
        }

        internal BeamReceiverState State => Machine.State;
        internal bool TryMove(BeamReceiverState To) => Machine.TryMove(To);

        internal async Task<BeamReceived> RunAsync(CancellationToken Cancel = default)
        {
            Begin();
            Machine.Move(BeamReceiverState.Starting);
            BeamReceived Result;
            try
            {
                using var Session = CancellationTokenSource.CreateLinkedTokenSource(Cancel, Stop.Token);
                Result = await ExchangeAsync(Session.Token).ConfigureAwait(false);
            }
            catch (BeamEnd Ended)
            {
                Result = BeamWording.Receiver(Ended.Outcome, Ended.Problem, FailedProof: Ended.FailedProof);
            }
            catch (OperationCanceledException)
            {
                Result = Stopped(Cancel) ? BeamWording.Receiver(BeamOutcome.Cancelled, BeamProblem.Cancelled) : BeamWording.Receiver(BeamOutcome.Expired, BeamProblem.TimedOut);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                Result = BeamWording.Receiver(BeamOutcome.Failed, BeamProblem.TransferFailed);
            }
            bool Dispose_ = End();
            Machine.Move(Result.Outcome switch
            {
                BeamOutcome.Completed => BeamReceiverState.Completed,
                BeamOutcome.Refused => BeamReceiverState.Refused,
                BeamOutcome.Cancelled => BeamReceiverState.Cancelled,
                BeamOutcome.Expired => BeamReceiverState.Expired,
                _ => BeamReceiverState.Failed
            });
            if (Dispose_)
            {
                MarkDisposed();
            }
            return Result;
        }

        protected override void MarkDisposed() => Machine.TryMove(BeamReceiverState.Disposed);

        // A connection that arrives while another is in its handshake or transfer (v0.4.0-beam.md §One transfer, one use):
        // refused at once, in place of the Welcome, with the busy refusal, and only after a valid Hello (nothing is said before
        // one). No key pair, nonce or derivation; within the Hello's time limit; the connection is closed in every case. True
        // when the refusal was sent.
        internal static async Task<bool> RefuseBusyAsync(BeamConnection Connection, TimeProvider Time, CancellationToken Cancel)
        {
            try
            {
                using var StepEnd = new CancellationTokenSource(BeamProtocol.HelloTimeout, Time);
                using var Both = CancellationTokenSource.CreateLinkedTokenSource(Cancel, StepEnd.Token);
                (BeamMessageType Type, uint Length)? Header = await BeamFrames.ReadHeaderAsync(Connection, Both.Token).ConfigureAwait(false);
                if (Header == null || Header.Value.Type != BeamMessageType.Hello || Header.Value.Length < BeamProtocol.HelloFixedBytes + 2 || Header.Value.Length > BeamProtocol.MaxHelloBytes)
                {
                    return false;
                }
                byte[] Body = new byte[(int)Header.Value.Length];
                if (!await BeamFrames.ReadExactAsync(Connection, Body, Both.Token).ConfigureAwait(false) || BeamHello.Parse(Body) == null)
                {
                    return false;
                }
                await BeamFrames.WriteAsync(Connection, BeamMessageType.Refusal, new[] { (byte)BeamRefusalCode.Busy }, Both.Token).ConfigureAwait(false);
                return true;
            }
            catch (Exception ex) when (ex is OperationCanceledException || ex is IOException || ex is ObjectDisposedException)
            {
                return false;
            }
            finally
            {
                try
                {
                    Connection.Close();
                }
                catch (Exception ex) when (ex is IOException || ex is ObjectDisposedException)
                {
                    // a connection that is already gone needs no closing
                }
            }
        }

        private async Task<BeamReceived> ExchangeAsync(CancellationToken Session)
        {
            if (!BeamCrypto.IsSupported)
            {
                throw new BeamEnd(BeamOutcome.Refused, BeamProblem.EncryptionUnavailable);
            }
            // 1: the Hello; nothing is said before a valid one
            (_, byte[] Body) = await ReadMessageAsync(
                (T, L) => T == BeamMessageType.Hello && L >= BeamProtocol.HelloFixedBytes + 2 && L <= BeamProtocol.MaxHelloBytes,
                BeamProtocol.HelloTimeout, Session).ConfigureAwait(false);
            BeamHello? Hello = BeamHello.Parse(Body);
            if (Hello == null)
            {
                throw new BeamEnd(BeamOutcome.Failed, BeamProblem.TransferFailed);
            }
            Machine.Move(BeamReceiverState.HelloReceived);
            if (Array.IndexOf(Hello.Versions, BeamProtocol.Version) < 0)
            {
                await WriteMessageAsync(BeamMessageType.Refusal, new[] { (byte)BeamRefusalCode.NoCommonVersion }, BeamProtocol.HelloTimeout, Session).ConfigureAwait(false);
                throw new BeamEnd(BeamOutcome.Refused, BeamProblem.NoCommonVersion);
            }

            // 2: the Welcome, with a new nonce and key pair; its fields are fixed from here on
            KeyPair = NewKeyPair();
            var Welcome = new BeamWelcome(BeamProtocol.Version, NewNonce(), KeyPair.PublicKey, Options.PackageLimit);
            if (Hello.PublicKey.AsSpan().SequenceEqual(KeyPair.PublicKey))
            {
                throw new BeamEnd(BeamOutcome.Failed, BeamProblem.TransferFailed);
            }
            await WriteMessageAsync(BeamMessageType.Welcome, Welcome.Write(), BeamProtocol.HelloTimeout, Session).ConfigureAwait(false);
            Machine.Move(BeamReceiverState.WelcomeSent);

            // 3: the sender's proof: the whole derivation, then a comparison in fixed time, then one answer
            (_, Body) = await ReadMessageAsync((T, L) => T == BeamMessageType.SenderProof && L == BeamProtocol.ProofBytes, BeamProtocol.SenderProofTimeout, Session).ConfigureAwait(false);
            if (!DeriveKeys(Hello, Welcome, Hello.PublicKey))
            {
                throw new BeamEnd(BeamOutcome.Failed, BeamProblem.TransferFailed);
            }
            byte[] Expected = BeamCrypto.SenderProof(Keys!.SenderProofKey, SessionId!);
            bool Proved = BeamCrypto.SameProof(Expected, Body);
            CryptographicOperations.ZeroMemory(Expected);
            if (!Proved)
            {
                await WriteMessageAsync(BeamMessageType.Refusal, new[] { (byte)BeamRefusalCode.PairingFailed }, BeamProtocol.HelloTimeout, Session).ConfigureAwait(false);
                throw new BeamEnd(BeamOutcome.Refused, BeamProblem.CodeNotAccepted, FailedProof: true);
            }
            Machine.Move(BeamReceiverState.SenderProofVerified);
            Options.Paired?.Invoke();

            // 4: only then the receiver's proof, over the sender's
            byte[] Proof = BeamCrypto.ReceiverProof(Keys.ReceiverProofKey, SessionId!, Body);
            await WriteMessageAsync(BeamMessageType.ReceiverProof, Proof, BeamProtocol.HelloTimeout, Session).ConfigureAwait(false);
            CryptographicOperations.ZeroMemory(Proof);
            Machine.Move(BeamReceiverState.ReceiverProofSent);

            // 5: the one package: its declared length checked first, its plaintext released only after its tag
            uint Limit = Options.PackageLimit;
            (_, Body) = await ReadMessageAsync(
                (T, L) => T == BeamMessageType.Package && L >= 1 + BeamProtocol.TagBytes && L <= Limit + BeamProtocol.TagBytes,
                BeamProtocol.PackageTimeout, Session, BeamProtocol.PackageIdleTimeout).ConfigureAwait(false);
            byte[]? Package = new BeamRecords(Keys.SenderRecordKey, SessionId!).Open(BeamMessageType.Package, Body);
            if (Package == null)
            {
                throw new BeamEnd(BeamOutcome.Failed, BeamProblem.TransferFailed);
            }
            Machine.Move(BeamReceiverState.PackageReceived);

            // 6: the one receipt, only now: the caller's judgment of the package and the hash of the bytes received
            try
            {
                BeamReceiptCode Code_ = WithPackageKeyText(Text => Judge(Package, Text));
                if (!Enum.IsDefined(Code_))
                {
                    Code_ = BeamReceiptCode.PackageRefused;
                }
                byte[] Receipt = new byte[BeamProtocol.ReceiptPlainBytes];
                Receipt[0] = (byte)Code_;
                SHA256.HashData(Package, Receipt.AsSpan(1));
                byte[] Record = new BeamRecords(Keys.ReceiverRecordKey, SessionId!).Seal(BeamMessageType.Receipt, Receipt);
                await WriteMessageAsync(BeamMessageType.Receipt, Record, BeamProtocol.HelloTimeout, Session).ConfigureAwait(false);
                Machine.Move(BeamReceiverState.ReceiptSent);
                if (Code_ == BeamReceiptCode.Received)
                {
                    byte[] Delivered = Package;
                    Package = null;
                    return BeamWording.Receiver(BeamOutcome.Completed, BeamProblem.None, Delivered);
                }
                return BeamWording.Receiver(BeamOutcome.Refused, Code_ switch
                {
                    BeamReceiptCode.PackageNewer => BeamProblem.PackageNewer,
                    BeamReceiptCode.ReceiverStopped => BeamProblem.ReceiverStopped,
                    _ => BeamProblem.PackageRefused
                });
            }
            finally
            {
                if (Package != null)
                {
                    CryptographicOperations.ZeroMemory(Package);
                }
            }
        }
    }
}
