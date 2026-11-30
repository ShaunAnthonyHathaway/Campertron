using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using CampertronLibrary.function.Transfer.Beam.Network;
using V = CampertronLibrary.function.Transfer.Beam.SelfTest.BeamSelfTestVectors;

namespace CampertronLibrary.function.Transfer.Beam.SelfTest
{
    // Beam's release self-test (Beam's native validation, TD-73; CampertronConsole --beam-selftest): whether a release target's
    // own build runs Beam protocol 1 as the design and the tests require, on that platform's cryptography and sockets.
    //  - The known-answer checks give the production functions (the transcript, the code key, the key agreement, the key
    //    schedule, the proofs, the records) the independent calculation's fixed inputs (BeamSelfTestVectors) and compare their
    //    answers; no session ever runs with a fixed input.
    //  - The exchanges run the production sessions with the cryptographic generator's nonces, key pairs and codes: once in
    //    memory, once with a byte changed, then over TCP through the production listener and send on 127.0.0.1 and, where the
    //    computer has it, ::1 (else "unavailable", never a failure and never another address): one synthetic package of the
    //    greatest length, a wrong code refused, a receiver stopped in a handshake.
    //  - Every listener binds an explicit loopback address on a port the system chooses (the private self-test's own, never a
    //    person's port rule), and every one, with every send, is checked closed, released and without a task at the end.
    // It takes no input, reads and writes no file, settings, environment value or console, resolves no name and reaches no
    // other computer. Its lines are fixed facts: the runtime, each check's name with ok, failed or unavailable, the result.
    internal static class BeamSelfTest
    {
        internal enum Outcome
        {
            Ok,
            Failed,
            Unavailable
        }

        internal sealed record Check(string Name, Outcome Result);

        // what a TCP check saw of its listener, for the tests (never printed)
        internal sealed record TcpEvidence(string Name, AddressFamily Family, bool Loopback, int Port, int Connections, BeamListenerState End, int TasksLeft);

        // the checks, in their fixed order; only tcp-ipv6-exchange may be unavailable
        internal static readonly string[] Names =
        {
            "protocol-constants", "hello-welcome-vector", "transcript-vector", "session-id-vector", "code-salt-vector", "code-key-vector",
            "public-key-validation", "key-agreement-vector", "hkdf-rfc5869", "key-schedule-vector", "sender-proof-vector", "receiver-proof-vector",
            "sender-record-vector", "receiver-record-vector", "receipt-vector", "record-tamper-refused", "memory-exchange", "memory-tamper-refused",
            "tcp-ipv4-exchange", "tcp-ipv6-exchange", "tcp-wrong-code-refused", "tcp-stop-cleanup", "ports-released", "no-task-left", "output-free-of-secrets"
        };

        internal const string MayBeUnavailable = "tcp-ipv6-exchange";

        internal sealed class Report
        {
            internal Report(string Runtime, IReadOnlyList<Check> Checks, IReadOnlyList<TcpEvidence> Tcp)
            {
                this.Runtime = Runtime;
                this.Checks = Checks;
                this.Tcp = Tcp;
            }

            internal string Runtime { get; }
            internal IReadOnlyList<Check> Checks { get; }
            internal IReadOnlyList<TcpEvidence> Tcp { get; }

            // every check of the fixed list, in its order, ok (IPv6 loopback ok or unavailable)
            internal bool Passed => Checks.Count == Names.Length && Checks.Select(C => C.Name).SequenceEqual(Names)
                && Checks.All(C => C.Result == Outcome.Ok || (C.Result == Outcome.Unavailable && C.Name == MayBeUnavailable));

            internal IEnumerable<string> Lines =>
                new[] { "beam-selftest runtime=" + Runtime }
                .Concat(Checks.Select(C => "beam-selftest " + C.Name + "=" + Word(C.Result)))
                .Append("beam-selftest result=" + (Passed ? "ok" : "failed"));
        }

        internal static string Word(Outcome Result) => Result switch { Outcome.Ok => "ok", Outcome.Unavailable => "unavailable", _ => "failed" };

        // the tests' seam (never set by the command): a shorter time for each check; a check the test makes fail without running
        // it; and a check given a wrong answer, which must then fail by itself: a known answer's expected bytes changed, or the
        // fault a refusal check makes (the changed byte, the wrong code, the stop) left out, so its comparison is shown to work
        internal sealed class Options
        {
            internal TimeSpan StepLimit { get; init; } = TimeSpan.FromSeconds(90);
            internal string? Break { get; init; }
            internal string? WrongAnswer { get; init; }
        }

        // the run's own cleanup at its end, whatever the checks did: every listener's end waited for this long at most
        private static readonly TimeSpan CleanupLimit = TimeSpan.FromSeconds(30);

        // a stopped receiver's connection is closed at once: the stop and the client's end of the connection within this
        private static readonly TimeSpan StopBound = TimeSpan.FromSeconds(5);

        internal static Report Run(Options? Options = null) => RunAsync(Options ?? new Options()).GetAwaiter().GetResult();

        private sealed class Run_
        {
            internal readonly Options Options;
            internal readonly List<Check> Checks = new List<Check>();
            internal readonly List<TcpEvidence> Tcp = new List<TcpEvidence>();
            internal readonly List<BeamListener> Listeners = new List<BeamListener>();
            internal readonly List<BeamSend> Sends = new List<BeamSend>();
            // every send's run, which the cleanup waits for (a disposed send ends a moment later)
            internal readonly List<Task> Runs = new List<Task>();
            internal readonly List<IPEndPoint> Bound = new List<IPEndPoint>();
            // every code and key text the run met, for the output's check (cleared at the end)
            internal readonly List<char[]> Secrets = new List<char[]>();

            // the check that runs now (the checks run one after another)
            private string Current = "";

            internal Run_(Options Options) => this.Options = Options;

            internal async Task Add(string Name, Func<CancellationToken, Task<Outcome>> Test)
            {
                Outcome Result;
                Current = Name;
                using var Limit = new CancellationTokenSource(Options.StepLimit);
                try
                {
                    Result = Options.Break == Name ? Outcome.Failed : await Test(Limit.Token).WaitAsync(Options.StepLimit).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    Result = Outcome.Failed;
                }
                finally
                {
                    // whatever of the check still runs (a check past its time) is called off now
                    Limit.Cancel();
                }
                Checks.Add(new Check(Name, Result));
            }

            // a known answer as the check compares it: the published bytes, or for the tests' wrong answer a copy with one bit changed
            internal byte[] Expected(byte[] Value)
            {
                if (Options.WrongAnswer != Current)
                {
                    return Value;
                }
                byte[] Wrong = (byte[])Value.Clone();
                Wrong[^1] ^= 0x01;
                return Wrong;
            }

            // whether a refusal check makes its fault (always, but for the tests' wrong answer)
            internal bool Faulted => Options.WrongAnswer != Current;

            internal void Secret(ReadOnlySpan<char> Text)
            {
                lock (Secrets)
                {
                    Secrets.Add(Text.ToArray());
                }
            }
        }

        private static async Task<Report> RunAsync(Options Options)
        {
            string Runtime = RuntimeInformation.RuntimeIdentifier + " " + RuntimeInformation.ProcessArchitecture;
            var R = new Run_(Options);
            try
            {
                await R.Add("protocol-constants", _ => Task.FromResult(Is(Constants())));
                await R.Add("hello-welcome-vector", _ => Task.FromResult(Is(HelloAndWelcome(R))));
                await R.Add("transcript-vector", _ => Task.FromResult(Is(Same(Transcript(), R.Expected(V.Transcript)))));
                await R.Add("session-id-vector", _ => Task.FromResult(Is(Same(BeamTranscript.SessionId(Transcript()), R.Expected(V.SessionId)))));
                await R.Add("code-salt-vector", _ => Task.FromResult(Is(Same(BeamCrypto.CodeSalt(Transcript()), R.Expected(V.CodeSalt)))));
                await R.Add("code-key-vector", _ => Task.FromResult(Is(CodeKey(R))));
                await R.Add("public-key-validation", _ => Task.FromResult(Is(PublicKeys())));
                await R.Add("key-agreement-vector", _ => Task.FromResult(Is(KeyAgreement(R))));
                await R.Add("hkdf-rfc5869", _ => Task.FromResult(Is(Hkdf(R))));
                await R.Add("key-schedule-vector", _ => Task.FromResult(Is(KeySchedule(R))));
                await R.Add("sender-proof-vector", _ => Task.FromResult(Is(SenderProof(R))));
                await R.Add("receiver-proof-vector", _ => Task.FromResult(Is(ReceiverProof(R))));
                await R.Add("sender-record-vector", _ => Task.FromResult(Is(Record(R, true))));
                await R.Add("receiver-record-vector", _ => Task.FromResult(Is(Record(R, false))));
                await R.Add("receipt-vector", _ => Task.FromResult(Is(Same(SHA256.HashData(V.Package), R.Expected(V.PackageHash)) && V.Receipt[0] == (byte)BeamReceiptCode.Received
                    && Same(V.Receipt.AsSpan(1).ToArray(), V.PackageHash))));
                await R.Add("record-tamper-refused", _ => Task.FromResult(Is(RecordTamper(R))));
                await R.Add("memory-exchange", T => MemoryExchange(R, false, T));
                await R.Add("memory-tamper-refused", T => MemoryExchange(R, true, T));
                await R.Add("tcp-ipv4-exchange", T => TcpExchange(R, "tcp-ipv4-exchange", IPAddress.Loopback, BeamProtocol.MaxPackageBytes, T));
                await R.Add("tcp-ipv6-exchange", T => TcpExchange(R, "tcp-ipv6-exchange", IPAddress.IPv6Loopback, 65_536, T));
                await R.Add("tcp-wrong-code-refused", T => TcpWrongCode(R, T));
                await R.Add("tcp-stop-cleanup", T => TcpStop(R, T));
            }
            finally
            {
                // whatever happened: every listener and send this run made is stopped, and waited for within the step limit
                await Close(R).ConfigureAwait(false);
            }
            await R.Add("ports-released", _ => Task.FromResult(Is(R.Bound.Count > 0 && R.Bound.All(Free))));
            await R.Add("no-task-left", _ => Task.FromResult(Is(R.Listeners.Count > 0 && R.Listeners.All(L => L.TasksRunning == 0 && L.Status().Ended)
                && R.Sends.Count > 0 && R.Sends.All(S => S.Status().Ended))));
            await R.Add("output-free-of-secrets", _ => Task.FromResult(Is(FreeOfSecrets(R, Runtime))));
            lock (R.Secrets)
            {
                foreach (char[] Secret in R.Secrets)
                {
                    Array.Clear(Secret);
                }
                R.Secrets.Clear();
            }
            return new Report(Runtime, R.Checks, R.Tcp);
        }

        private static Outcome Is(bool Passed) => Passed ? Outcome.Ok : Outcome.Failed;

        private static bool Same(ReadOnlySpan<byte> Left, ReadOnlySpan<byte> Right) => Left.SequenceEqual(Right);

        // ---- the known answers ----

        private static bool Constants() =>
            BeamProtocol.Version == 1 && BeamProtocol.FrameHeaderBytes == 5 && BeamProtocol.MaxHelloBytes == 130 && BeamProtocol.WelcomeBytes == 103
            && BeamProtocol.ReceiptBytes == 49 && BeamProtocol.TagBytes == 16 && BeamProtocol.MaxPackageBytes == 1_048_576
            && BeamProtocol.CodeKeyIterations == 600_000 && BeamProtocol.MaxFailedProofs == 5 && BeamProtocol.MaxConnections == 20
            && BeamProtocol.ReceiverLifetime == TimeSpan.FromMinutes(10) && BeamProtocol.TranscriptLabel.SequenceEqual("Campertron Beam 1 transcript"u8)
            && BeamProtocol.Mark.SequenceEqual("CAMPERTRON-BEAM\0"u8) && BeamCode.Alphabet.Length == 30 && BeamCode.Length == 12
            && BeamNetwork.RecommendedPort == 8791 && BeamNetwork.LowestPort == 1024 && BeamCrypto.IsSupported;

        private static BeamHello Hello() => new BeamHello(new ushort[] { BeamProtocol.Version }, V.SenderNonce, V.SenderPublicKey);
        private static BeamWelcome Welcome() => new BeamWelcome(BeamProtocol.Version, V.ReceiverNonce, V.ReceiverPublicKey, V.PackageLimit);
        private static byte[] Transcript() => BeamTranscript.Build(Hello(), Welcome()) ?? Array.Empty<byte>();

        private static bool HelloAndWelcome(Run_ R)
        {
            byte[] HelloBytes = Hello().Write();
            byte[] WelcomeBytes = Welcome().Write();
            BeamHello? ReadHello = BeamHello.Parse(HelloBytes);
            BeamWelcome? ReadWelcome = BeamWelcome.Parse(WelcomeBytes);
            return Same(HelloBytes, R.Expected(V.Hello)) && Same(WelcomeBytes, R.Expected(V.Welcome)) && ReadHello != null && ReadWelcome != null
                && Same(ReadHello.Nonce, V.SenderNonce) && Same(ReadWelcome.PublicKey, V.ReceiverPublicKey) && ReadWelcome.PackageLimit == V.PackageLimit;
        }

        private static bool CodeKey(Run_ R)
        {
            byte[]? Code = BeamCode.Normalize(V.EnteredCode);
            if (Code == null)
            {
                return false;
            }
            try
            {
                byte[] Key = BeamCrypto.CodeKey(Code, BeamCrypto.CodeSalt(Transcript()));
                return Same(Code, Encoding.ASCII.GetBytes(V.Code)) && Same(Key, R.Expected(V.CodeKey));
            }
            finally
            {
                CryptographicOperations.ZeroMemory(Code);
            }
        }

        private static bool PublicKeys()
        {
            byte[] OffCurve = V.SenderPublicKey;
            OffCurve[^1] ^= 0x01;
            byte[] Compressed = new byte[33];
            Compressed[0] = (byte)(0x02 | (V.SenderPublicKey[^1] & 1));
            V.SenderPublicKey.AsSpan(1, 32).CopyTo(Compressed.AsSpan(1));
            byte[] Hybrid = V.SenderPublicKey;
            Hybrid[0] = 0x06;
            using BeamKeyPair Fresh = BeamKeyPair.Create();
            byte[] BadHello = Hello().Write();
            BadHello[^1] ^= 0x01;
            return BeamPoint.IsCanonical(V.SenderPublicKey) && BeamPoint.IsCanonical(V.ReceiverPublicKey) && BeamPoint.IsCanonical(V.SmallXPoint)
                && !BeamPoint.IsCanonical(V.SmallXPointAliased) && !BeamPoint.IsCanonical(OffCurve) && !BeamPoint.IsCanonical(Compressed)
                && !BeamPoint.IsCanonical(Hybrid) && !BeamPoint.IsCanonical(V.SenderPublicKey.AsSpan(0, 64)) && BeamPoint.IsCanonical(Fresh.PublicKey)
                && BeamHello.Parse(BadHello) == null;
        }

        private static ECParameters Parameters(byte[] Private, byte[] Public) => new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            D = Private,
            Q = new ECPoint { X = Public.AsSpan(1, 32).ToArray(), Y = Public.AsSpan(33, 32).ToArray() }
        };

        // the key agreement of the vectors' fixed key pairs, outside any session (production sessions make their own: Create)
        private static bool KeyAgreement(Run_ R)
        {
            using BeamKeyPair Sender = BeamKeyPair.FromParameters(Parameters(V.SenderPrivateKey, V.SenderPublicKey));
            using BeamKeyPair Receiver = BeamKeyPair.FromParameters(Parameters(V.ReceiverPrivateKey, V.ReceiverPublicKey));
            byte[]? FromSender = Sender.DeriveZ(V.ReceiverPublicKey);
            byte[]? FromReceiver = Receiver.DeriveZ(V.SenderPublicKey);
            using BeamKeyPair A = BeamKeyPair.Create();
            using BeamKeyPair B = BeamKeyPair.Create();
            byte[]? Ab = A.DeriveZ(B.PublicKey);
            byte[]? Ba = B.DeriveZ(A.PublicKey);
            return Same(Sender.PublicKey, V.SenderPublicKey) && FromSender != null && FromReceiver != null && Same(FromSender, R.Expected(V.Z)) && Same(FromReceiver, R.Expected(V.Z))
                && Sender.DeriveZ(Sender.PublicKey) == null && Ab != null && Ba != null && Same(Ab, Ba) && !Same(Ab, V.Z);
        }

        // RFC 5869's first test case, through the HKDF the key schedule uses
        private static bool Hkdf(Run_ R)
        {
            byte[] Ikm = Enumerable.Repeat((byte)0x0b, 22).ToArray();
            byte[] Salt = Convert.FromHexString("000102030405060708090a0b0c");
            byte[] Info = Convert.FromHexString("f0f1f2f3f4f5f6f7f8f9");
            byte[] Prk = HKDF.Extract(HashAlgorithmName.SHA256, Ikm, Salt);
            byte[] Okm = HKDF.Expand(HashAlgorithmName.SHA256, Prk, 42, Info);
            return Same(Prk, R.Expected(Convert.FromHexString("077709362c2e32df0ddc3f0dc47bba6390b6c73bb50f9c3122ec844ad7c2b3e5")))
                && Same(Okm, R.Expected(Convert.FromHexString("3cb25f25faacd57a90434f64d0362f2a2d2d0a90cf1a5a4c5db02d56ecc4c5bf34007208d5b887185865")));
        }

        private static BeamSessionKeys Keys() => BeamSessionKeys.Derive(V.CodeKey, V.Z, V.SessionId);

        private static bool KeySchedule(Run_ R)
        {
            using BeamSessionKeys K = Keys();
            char[] Text = new char[2 * BeamProtocol.KeyBytes];
            try
            {
                K.PackageKeyText(Text);
                return Same(K.SenderProofKey, R.Expected(V.SenderProofKey)) && Same(K.ReceiverProofKey, R.Expected(V.ReceiverProofKey))
                    && Same(K.SenderRecordKey, R.Expected(V.SenderRecordKey)) && Same(K.ReceiverRecordKey, R.Expected(V.ReceiverRecordKey)) && Same(K.PackageKey, R.Expected(V.PackageKey))
                    && new string(Text) == Convert.ToHexString(V.PackageKey).ToLowerInvariant();
            }
            finally
            {
                Array.Clear(Text);
            }
        }

        private static bool SenderProof(Run_ R)
        {
            using BeamSessionKeys K = Keys();
            byte[] Proof = BeamCrypto.SenderProof(K.SenderProofKey, V.SessionId);
            byte[] Other = (byte[])Proof.Clone();
            Other[0] ^= 0x01;
            return Same(Proof, R.Expected(V.SenderProof)) && BeamCrypto.SameProof(Proof, R.Expected(V.SenderProof)) && !BeamCrypto.SameProof(Other, V.SenderProof);
        }

        private static bool ReceiverProof(Run_ R)
        {
            using BeamSessionKeys K = Keys();
            return Same(BeamCrypto.ReceiverProof(K.ReceiverProofKey, V.SessionId, V.SenderProof), R.Expected(V.ReceiverProof))
                && !Same(BeamCrypto.ReceiverProof(K.SenderProofKey, V.SessionId, V.SenderProof), V.ReceiverProof);
        }

        private static bool Record(Run_ R, bool SendersRecord)
        {
            using BeamSessionKeys K = Keys();
            byte[] Key = SendersRecord ? K.SenderRecordKey : K.ReceiverRecordKey;
            BeamMessageType Type = SendersRecord ? BeamMessageType.Package : BeamMessageType.Receipt;
            byte[] Plain = SendersRecord ? V.Package : V.Receipt;
            byte[] Expected = R.Expected(SendersRecord ? V.PackageRecord : V.ReceiptRecord);
            byte[] Sealed = new BeamRecords(Key, V.SessionId).Seal(Type, Plain);
            byte[]? Opened = new BeamRecords(Key, V.SessionId).Open(Type, Expected);
            return Same(Sealed, Expected) && Opened != null && Same(Opened, Plain);
        }

        // a record changed in its ciphertext or tag, or opened as another type, session or direction, is refused (for the tests'
        // wrong answer nothing is changed, so the check must fail)
        private static bool RecordTamper(Run_ R)
        {
            using BeamSessionKeys K = Keys();
            byte Change = R.Faulted ? (byte)0x01 : (byte)0x00;
            byte[] Body = V.PackageRecord;
            byte[] Ciphertext = (byte[])Body.Clone();
            Ciphertext[0] ^= Change;
            byte[] Tag = (byte[])Body.Clone();
            Tag[^1] ^= Change;
            byte[] OtherSession = V.SessionId;
            OtherSession[0] ^= Change;
            BeamMessageType OtherType = R.Faulted ? BeamMessageType.Receipt : BeamMessageType.Package;
            byte[] OtherDirection = R.Faulted ? K.ReceiverRecordKey : K.SenderRecordKey;
            return new BeamRecords(K.SenderRecordKey, V.SessionId).Open(BeamMessageType.Package, Ciphertext) == null
                && new BeamRecords(K.SenderRecordKey, V.SessionId).Open(BeamMessageType.Package, Tag) == null
                && new BeamRecords(K.SenderRecordKey, V.SessionId).Open(OtherType, Body) == null
                && new BeamRecords(K.SenderRecordKey, OtherSession).Open(BeamMessageType.Package, Body) == null
                && new BeamRecords(OtherDirection, V.SessionId).Open(BeamMessageType.Package, Body) == null;
        }

        // ---- the exchanges: production sessions, production listener and send, random keys and codes ----

        // a synthetic package of a length: a fixed pattern, never a settings package
        internal static byte[] Synthetic(int Length)
        {
            byte[] Bytes = new byte[Length];
            for (int i = 0; i < Length; i++)
            {
                Bytes[i] = (byte)(i * 131 + 17);
            }
            return Bytes;
        }

        // the sender's frames: the Hello's (121 bytes) and its proof's (37), so the package's record begins at 158
        private const long TamperAt = 158 + BeamProtocol.FrameHeaderBytes + 10;

        // one exchange in memory; with Tamper a byte of the package's record changed on the way (for the tests' wrong answer not
        // changed, so the check must fail)
        private static async Task<Outcome> MemoryExchange(Run_ R, bool Tamper, CancellationToken Cancel)
        {
            char[] Code = BeamCode.Generate();
            R.Secret(Code);
            byte[] Package = Synthetic(4096);
            int Judgments = 0;
            byte[]? Judged = null;
            var Link = new BeamSelfTestLink(Tamper && R.Faulted ? TamperAt : null);
            using var Sender = new BeamSender(Link.Sender, Code, (Text, Limit) => { R.Secret(Text); return (byte[])Package.Clone(); });
            using var Receiver = new BeamReceiver(Link.Receiver, Code, (Bytes, Text) => { Interlocked.Increment(ref Judgments); Judged = Bytes.ToArray(); return BeamReceiptCode.Received; });
            Array.Clear(Code);
            Task<BeamResult> Sent = Task.Run(() => Sender.RunAsync(Cancel));
            Task<BeamReceived> Got = Task.Run(() => Receiver.RunAsync(Cancel));
            BeamResult SenderEnd = await Sent.ConfigureAwait(false);
            using BeamReceived ReceiverEnd = await Got.ConfigureAwait(false);
            if (!Tamper)
            {
                return Is(SenderEnd.Completed && ReceiverEnd.Completed && ReceiverEnd.Package != null && Same(ReceiverEnd.Package, Package)
                    && Judgments == 1 && Judged != null && Same(Judged, Package));
            }
            // a changed byte of the package's record: nothing is delivered, and neither side completes
            return Is(!SenderEnd.Completed && !ReceiverEnd.Completed && ReceiverEnd.Problem == BeamProblem.TransferFailed && ReceiverEnd.Package == null && Judgments == 0);
        }

        private sealed class Watch
        {
            private readonly object Gate = new object();
            private TaskCompletionSource Signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            internal BeamListener? Listener;
            internal int Judgments;
            internal byte[]? Judged;

            internal void Pulse()
            {
                TaskCompletionSource Old;
                lock (Gate)
                {
                    Old = Signal;
                    Signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                }
                Old.TrySetResult();
            }

            // completes when the listener's status holds a condition, looked at after each of its changes
            internal async Task Until(Func<BeamListenerStatus, bool> Holds, CancellationToken Cancel)
            {
                while (true)
                {
                    Task Wait;
                    lock (Gate)
                    {
                        Wait = Signal.Task;
                    }
                    BeamListenerStatus Now = Listener!.Status();
                    if (Holds(Now))
                    {
                        return;
                    }
                    if (Now.Ended)
                    {
                        throw new InvalidOperationException("The listener ended before the state the check waits for.");
                    }
                    await Wait.WaitAsync(Cancel).ConfigureAwait(false);
                }
            }

            internal BeamReceiptCode Judge(ReadOnlyMemory<byte> Package, ReadOnlySpan<char> KeyText)
            {
                Interlocked.Increment(ref Judgments);
                Judged = Package.ToArray();
                return BeamReceiptCode.Received;
            }
        }

        // a listener of the self-test: one explicit loopback address, a port the system chooses; null where the computer has no
        // such loopback address (the start's own answer)
        private static (BeamListener? Listener, Watch Watch, bool Unavailable) Listen(Run_ R, IPAddress Loopback)
        {
            // never a wildcard or another address of this computer: a loopback address only
            if (!IPAddress.IsLoopback(Loopback) || Loopback.AddressFamily is not (AddressFamily.InterNetwork or AddressFamily.InterNetworkV6))
            {
                throw new InvalidOperationException("The self-test listens on loopback only.");
            }
            var W = new Watch();
            var Listener = new BeamListener(BeamScope.ThisComputer, new[] { Loopback }, 0, W.Judge, new BeamListenerOptions { Changed = W.Pulse });
            W.Listener = Listener;
            lock (R.Listeners)
            {
                R.Listeners.Add(Listener);
            }
            BeamProblem Started = Listener.Start();
            if (Started == BeamProblem.AddressUnavailable)
            {
                return (null, W, true);
            }
            if (Started != BeamProblem.None)
            {
                return (null, W, false);
            }
            BeamListenerStatus S = Listener.Status();
            // only the asked loopback address, on a port of its own
            if (S.Endpoints.Count != 1 || !S.Endpoints[0].Address.Equals(Loopback) || S.Port < 1)
            {
                return (null, W, false);
            }
            lock (R.Bound)
            {
                R.Bound.Add(S.Endpoints[0]);
            }
            return (Listener, W, false);
        }

        private static BeamSend Send(Run_ R, IPEndPoint To, char[] Code, byte[] Package)
        {
            if (!IPAddress.IsLoopback(To.Address))
            {
                throw new InvalidOperationException("The self-test sends to loopback only.");
            }
            var S = new BeamSend(To.Address.ToString(), To.Port, Code, (Text, Limit) => { R.Secret(Text); return (byte[])Package.Clone(); });
            lock (R.Sends)
            {
                R.Sends.Add(S);
            }
            return S;
        }

        // a send's run, recorded for the cleanup
        private static Task<BeamResult> Started(Run_ R, BeamSend S, CancellationToken Cancel)
        {
            Task<BeamResult> Run = S.RunAsync(Cancel);
            lock (R.Runs)
            {
                R.Runs.Add(Run);
            }
            return Run;
        }

        private static async Task<Outcome> TcpExchange(Run_ R, string Name, IPAddress Loopback, int Length, CancellationToken Cancel)
        {
            (BeamListener? Listener, Watch W, bool Unavailable) = Listen(R, Loopback);
            if (Unavailable)
            {
                return Outcome.Unavailable;
            }
            if (Listener == null)
            {
                return Outcome.Failed;
            }
            char[]? Code = Listener.CopyShownCode();
            if (Code == null)
            {
                return Outcome.Failed;
            }
            R.Secret(Code);
            IPEndPoint At = Listener.Status().Endpoints[0];
            byte[] Package = Synthetic(Length);
            BeamSend S = Send(R, At, Code, Package);
            Array.Clear(Code);
            BeamResult Sent = await Started(R, S, Cancel).ConfigureAwait(false);
            BeamListenerStatus End = await Listener.Completion.WaitAsync(Cancel).ConfigureAwait(false);
            using BeamReceived? Delivered = Listener.TakeDelivered();
            bool Freed = Free(At);
            lock (R.Tcp)
            {
                R.Tcp.Add(new TcpEvidence(Name, Loopback.AddressFamily, IPAddress.IsLoopback(At.Address), At.Port, End.Connections, End.State, Listener.TasksRunning));
            }
            return Is(Sent.Completed && End.State == BeamListenerState.Completed && End.Connections == 1 && End.FailedProofs == 0 && Delivered?.Package != null
                && Same(Delivered.Package, Package) && W.Judgments == 1 && Listener.TasksRunning == 0 && Listener.CopyShownCode() == null && Freed);
        }

        private static async Task<Outcome> TcpWrongCode(Run_ R, CancellationToken Cancel)
        {
            (BeamListener? Listener, Watch W, _) = Listen(R, IPAddress.Loopback);
            if (Listener == null)
            {
                return Outcome.Failed;
            }
            char[]? Code = Listener.CopyShownCode();
            if (Code == null)
            {
                return Outcome.Failed;
            }
            R.Secret(Code);
            // another code of the right form: the first character changed for another of the alphabet (for the tests' wrong answer
            // the right code, so the check must fail)
            if (R.Faulted)
            {
                Code[0] = Code[0] == BeamCode.Alphabet[0] ? BeamCode.Alphabet[1] : BeamCode.Alphabet[0];
            }
            R.Secret(Code);
            IPEndPoint At = Listener.Status().Endpoints[0];
            BeamSend S = Send(R, At, Code, Synthetic(100));
            Array.Clear(Code);
            BeamResult Sent = await Started(R, S, Cancel).ConfigureAwait(false);
            // the receiver counts the failed proof and pauses for a second, keeping its code
            await W.Until(St => St.FailedProofs == 1 && St.State == BeamListenerState.Listening, Cancel).ConfigureAwait(false);
            bool KeptCode = Listener.CopyShownCode() is char[] Kept && Clear(Kept);
            BeamListenerStatus End = await Listener.StopAsync().WaitAsync(Cancel).ConfigureAwait(false);
            lock (R.Tcp)
            {
                R.Tcp.Add(new TcpEvidence("tcp-wrong-code-refused", AddressFamily.InterNetwork, true, At.Port, End.Connections, End.State, Listener.TasksRunning));
            }
            return Is(Sent.Outcome == BeamOutcome.Refused && Sent.Problem == BeamProblem.CodeNotAccepted && KeptCode && End.State == BeamListenerState.Cancelled
                && End.FailedProofs == 1 && W.Judgments == 0 && Listener.TasksRunning == 0 && Free(At));
        }

        private static bool Clear(char[] Text)
        {
            Array.Clear(Text);
            return true;
        }

        // a receiver stopped while a connection is in its handshake: the connection closed, nothing left, the port free
        private static async Task<Outcome> TcpStop(Run_ R, CancellationToken Cancel)
        {
            (BeamListener? Listener, Watch W, _) = Listen(R, IPAddress.Loopback);
            if (Listener == null)
            {
                return Outcome.Failed;
            }
            IPEndPoint At = Listener.Status().Endpoints[0];
            using var Client = new Socket(At.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
            await Client.ConnectAsync(At, Cancel).ConfigureAwait(false);
            // the start of a Hello's frame, and no more
            await Client.SendAsync(new byte[] { (byte)BeamMessageType.Hello, 0, 0, 0, 116, 0x43, 0x41 }, SocketFlags.None, Cancel).ConfigureAwait(false);
            await W.Until(St => St.State == BeamListenerState.Pairing, Cancel).ConfigureAwait(false);
            // the stop returns and the connection's end reaches the client (no more bytes) at once: within StopBound of the stop's
            // request, never by the handshake's own time limit (for the tests' wrong answer no stop, so the check must fail)
            using var Prompt = CancellationTokenSource.CreateLinkedTokenSource(Cancel);
            Prompt.CancelAfter(StopBound);
            BeamListenerStatus End = R.Faulted ? await Listener.StopAsync().WaitAsync(Prompt.Token).ConfigureAwait(false) : Listener.Status();
            byte[] Buffer = new byte[16];
            int Read;
            try
            {
                Read = await Client.ReceiveAsync(Buffer, SocketFlags.None, Prompt.Token).ConfigureAwait(false);
            }
            catch (SocketException) when (!Prompt.IsCancellationRequested)
            {
                // a reset is an end too; a read past the bound is not
                Read = 0;
            }
            lock (R.Tcp)
            {
                R.Tcp.Add(new TcpEvidence("tcp-stop-cleanup", AddressFamily.InterNetwork, true, At.Port, End.Connections, End.State, Listener.TasksRunning));
            }
            return Is(End.State == BeamListenerState.Cancelled && End.Result?.Problem == BeamProblem.Cancelled && End.Connections == 1 && Read == 0
                && Listener.TasksRunning == 0 && Listener.CopyShownCode() == null && Free(At));
        }

        // whether a loopback endpoint can be bound again now (nothing holds it)
        private static bool Free(IPEndPoint At)
        {
            if (!IPAddress.IsLoopback(At.Address))
            {
                return false;
            }
            try
            {
                using var Probe = new Socket(At.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                if (At.AddressFamily == AddressFamily.InterNetworkV6)
                {
                    Probe.DualMode = false;
                }
                Probe.Bind(At);
                Probe.Listen(1);
                return true;
            }
            catch (SocketException)
            {
                return false;
            }
        }

        private static async Task Close(Run_ R)
        {
            BeamListener[] Listeners;
            BeamSend[] Sends;
            lock (R.Listeners)
            {
                Listeners = R.Listeners.ToArray();
            }
            lock (R.Sends)
            {
                Sends = R.Sends.ToArray();
            }
            Task[] Runs;
            lock (R.Runs)
            {
                Runs = R.Runs.ToArray();
            }
            foreach (BeamSend S in Sends)
            {
                S.Dispose();
            }
            try
            {
                // a send's run never throws once it started; it ends as cancelled at the latest
                await Task.WhenAll(Runs).WaitAsync(CleanupLimit).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                // left to the no-task-left check, which fails
            }
            foreach (BeamListener L in Listeners)
            {
                L.Dispose();
                try
                {
                    await L.Completion.WaitAsync(CleanupLimit).ConfigureAwait(false);
                }
                catch (TimeoutException)
                {
                    // left to the no-task-left check, which fails
                }
            }
        }

        // none of the codes or key texts this run met is in the lines it prints
        private static bool FreeOfSecrets(Run_ R, string Runtime)
        {
            string Printed = string.Join("\n", new Report(Runtime, R.Checks, R.Tcp).Lines);
            lock (R.Secrets)
            {
                return R.Secrets.Count > 0 && R.Secrets.All(S =>
                {
                    string Text = new string(S);
                    return Text.Length > 0 && !Printed.Contains(Text, StringComparison.OrdinalIgnoreCase) && !Printed.Contains(Text.Replace("-", ""), StringComparison.OrdinalIgnoreCase);
                });
            }
        }
    }
}
