using System.Security.Cryptography;
using CampertronLibrary.function.Transfer.Beam;

namespace CampertronUnitTests.function.Beam
{
    // One direction of the tests' in-memory connection: an ordered, bounded queue of bytes that the tests can read a byte at a
    // time, hold back, cut at any byte and change at any byte. A validation mechanism, not a network: nothing here is a socket.
    internal sealed class BeamPipe
    {
        private readonly BeamLink Link;
        private readonly Queue<byte> Data = new Queue<byte>();
        private bool Ended;
        private bool ReaderGone;
        private long Offset;

        internal BeamPipe(BeamLink Link)
        {
            this.Link = Link;
        }

        // the greatest number of bytes waiting to be read (a writer waits while it is reached)
        internal int Capacity = 4096;
        // the greatest number of bytes one read returns
        internal int MaxRead = int.MaxValue;
        // while true no read returns
        internal bool Blocked;
        // the stream ends before the byte at this offset (what follows is never delivered)
        internal long? CutAt;
        // what is delivered in place of the byte at an offset (nothing: dropped; two: duplicated; another: corrupted; more: appended)
        internal Func<long, byte, byte[]>? Change;
        // no byte from this offset of the delivered stream on is read until the test lets it (null: nothing held)
        internal long? HoldAt;
        private long ReadOffset;
        // every byte written, as written
        internal readonly List<byte> Written = new List<byte>();
        internal int MostBuffered { get; private set; }
        internal bool ReaderWaiting { get; private set; }
        internal bool WriterWaiting { get; private set; }
        // a test's stop of a read between its look at the cancellation and its turn at the gate (TD-67, phase 23c): a reader
        // the link's last change woke is there for a moment while ReaderWaiting still says that it waits
        internal Action? BetweenCancelCheckAndGate;
        // TD-80 (Release dry run #206): a test's stop of a read just after its look at BetweenCancelCheckAndGate, to hold a reader
        // that the link's last change woke where that look is already behind it while ReaderWaiting still says that it waits
        internal Action? AfterHookLook;
        // TD-80: called under the link's gate each time the reader takes its wait for the link's next change, so that a test sees
        // a reader that took its wait again: a change made before that was spent, and only a change after it wakes the reader
        internal Action? WaitTaken;
        // TD-80: the wait the reader took last; while it is the link's current change the reader waits for the next one, and any
        // change wakes it (ReaderWaiting alone does not say so: it stays true while a woken reader is on its way back to its wait)
        private Task? ReaderTook;
        // read under the link's gate
        internal bool ReaderAwaitsTheNextChange => ReaderWaiting && ReaderTook == Link.Changed;
        // a reader waits for bytes that are not coming by themselves (read under the link's gate)
        internal bool Starved => ReaderWaiting && (Blocked || Readable == 0) && !(Ended && Data.Count == 0 && !Blocked);
        // the bytes a read may take now
        private int Readable => HoldAt is long Hold ? (int)Math.Max(0, Math.Min(Data.Count, Hold - ReadOffset)) : Data.Count;
        internal int Unread
        {
            get
            {
                lock (Link.Gate)
                {
                    return Data.Count;
                }
            }
        }

        internal void Release()
        {
            lock (Link.Gate)
            {
                HoldAt = null;
                Link.Pulse();
            }
        }

        internal void SetBlocked(bool Value)
        {
            lock (Link.Gate)
            {
                Blocked = Value;
                Link.Pulse();
            }
        }

        internal async ValueTask<int> ReadAsync(Memory<byte> Buffer, CancellationToken Cancel)
        {
            while (true)
            {
                if (Cancel.IsCancellationRequested)
                {
                    // every way out leaves the pipe saying that nobody waits
                    lock (Link.Gate)
                    {
                        ReaderWaiting = false;
                        Link.Pulse();
                    }
                    Cancel.ThrowIfCancellationRequested();
                }
                BetweenCancelCheckAndGate?.Invoke();
                AfterHookLook?.Invoke();
                Task Wait;
                lock (Link.Gate)
                {
                    // TD-67 (phase 23c): the cancellation is looked at again here, where the read decides. A reader that the
                    // link's last change woke had looked before it was asked for; without this look it could read the end of
                    // the stream that the other side's close made afterwards, and a cancelled read ended as a broken one
                    if (Cancel.IsCancellationRequested)
                    {
                        ReaderWaiting = false;
                        Link.Pulse();
                        throw new OperationCanceledException(Cancel);
                    }
                    if (!Blocked && Readable > 0)
                    {
                        int Count = Math.Min(Math.Min(Buffer.Length, Readable), MaxRead);
                        ReadOffset += Count;
                        for (int i = 0; i < Count; i++)
                        {
                            Buffer.Span[i] = Data.Dequeue();
                        }
                        ReaderWaiting = false;
                        Link.Pulse();
                        return Count;
                    }
                    if (!Blocked && Ended && Data.Count == 0)
                    {
                        ReaderWaiting = false;
                        Link.Pulse();
                        return 0;
                    }
                    // the pulse first, and only for a change: the wait is for the link's next change after it
                    if (!ReaderWaiting)
                    {
                        ReaderWaiting = true;
                        Link.Pulse();
                    }
                    Wait = Link.Changed;
                    ReaderTook = Wait;
                    WaitTaken?.Invoke();
                }
                try
                {
                    await Wait.WaitAsync(Cancel).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    lock (Link.Gate)
                    {
                        ReaderWaiting = false;
                        Link.Pulse();
                    }
                    throw;
                }
            }
        }

        internal async ValueTask WriteAsync(ReadOnlyMemory<byte> Bytes, CancellationToken Cancel)
        {
            int At = 0;
            while (At < Bytes.Length)
            {
                if (Cancel.IsCancellationRequested)
                {
                    lock (Link.Gate)
                    {
                        WriterWaiting = false;
                        Link.Pulse();
                    }
                    Cancel.ThrowIfCancellationRequested();
                }
                Task? Wait = null;
                lock (Link.Gate)
                {
                    int Before = At;
                    bool Waited = WriterWaiting;
                    if (ReaderGone)
                    {
                        WriterWaiting = false;
                        throw new IOException("The in-memory connection's reader is gone.");
                    }
                    while (At < Bytes.Length && Data.Count < Capacity && !Ended)
                    {
                        byte Value = Bytes.Span[At++];
                        long Here = Offset++;
                        Written.Add(Value);
                        if (CutAt == Here)
                        {
                            Ended = true;
                            break;
                        }
                        foreach (byte Delivered in Change?.Invoke(Here, Value) ?? new[] { Value })
                        {
                            Data.Enqueue(Delivered);
                        }
                        MostBuffered = Math.Max(MostBuffered, Data.Count);
                    }
                    if (Ended)
                    {
                        // a cut stream takes the rest and delivers none of it
                        for (; At < Bytes.Length; At++)
                        {
                            Written.Add(Bytes.Span[At]);
                            Offset++;
                        }
                    }
                    WriterWaiting = At < Bytes.Length;
                    // the pulse first, and only for a change; the wait is for the link's next change after it
                    if (At != Before || WriterWaiting != Waited || Ended)
                    {
                        Link.Pulse();
                    }
                    if (WriterWaiting)
                    {
                        Wait = Link.Changed;
                    }
                }
                if (Wait != null)
                {
                    try
                    {
                        await Wait.WaitAsync(Cancel).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                    {
                        lock (Link.Gate)
                        {
                            WriterWaiting = false;
                            Link.Pulse();
                        }
                        throw;
                    }
                }
            }
        }

        // the writer closed: the reader reads the end after the bytes already written
        internal void End()
        {
            lock (Link.Gate)
            {
                Ended = true;
                Link.Pulse();
            }
        }

        // the reader closed: a writer's next write fails instead of waiting for ever
        internal void DropReader()
        {
            lock (Link.Gate)
            {
                ReaderGone = true;
                Data.Clear();
                Link.Pulse();
            }
        }
    }

    internal sealed class BeamMemoryConnection : BeamConnection
    {
        private readonly BeamPipe Incoming;
        private readonly BeamPipe Outgoing;
        internal int Closes;

        internal BeamMemoryConnection(BeamPipe Incoming, BeamPipe Outgoing)
        {
            this.Incoming = Incoming;
            this.Outgoing = Outgoing;
        }

        internal override ValueTask<int> ReadAsync(Memory<byte> Buffer, CancellationToken Cancel) => Incoming.ReadAsync(Buffer, Cancel);
        internal override ValueTask WriteAsync(ReadOnlyMemory<byte> Bytes, CancellationToken Cancel) => Outgoing.WriteAsync(Bytes, Cancel);

        internal override void Close()
        {
            Interlocked.Increment(ref Closes);
            Outgoing.End();
            Incoming.DropReader();
        }
    }

    // The two directions of one in-memory connection and its two ends.
    internal sealed class BeamLink
    {
        internal readonly object Gate = new object();
        private TaskCompletionSource Signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        internal BeamLink()
        {
            ToReceiver = new BeamPipe(this);
            ToSender = new BeamPipe(this);
            Sender = new BeamMemoryConnection(ToSender, ToReceiver);
            Receiver = new BeamMemoryConnection(ToReceiver, ToSender);
        }

        internal BeamPipe ToReceiver { get; }
        internal BeamPipe ToSender { get; }
        internal BeamMemoryConnection Sender { get; }
        internal BeamMemoryConnection Receiver { get; }

        // completes at the link's next change (taken and replaced under the gate)
        internal Task Changed => Signal.Task;

        internal void Pulse()
        {
            TaskCompletionSource Old = Signal;
            Signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Old.TrySetResult();
        }

        // completes when a condition of the link holds (checked at every change)
        internal async Task Until(Func<bool> Holds)
        {
            while (true)
            {
                Task Wait;
                lock (Gate)
                {
                    if (Holds())
                    {
                        return;
                    }
                    Wait = Signal.Task;
                }
                await Wait.ConfigureAwait(false);
            }
        }

        // every end that still runs waits for bytes that are not coming: nothing more can happen but a time limit or a
        // cancellation (read under the gate)
        internal bool Stalled(bool SenderDone, bool ReceiverDone) =>
            !(SenderDone && ReceiverDone) && (SenderDone || ToSender.Starved) && (ReceiverDone || ToReceiver.Starved);
    }

    // A clock the tests move: every time limit of a session is its timer, so a limit passes when a test says so and never by
    // waiting.
    internal sealed class ManualTime : TimeProvider
    {
        private readonly object Gate = new object();
        private readonly List<ManualTimer> Timers = new List<ManualTimer>();
        private DateTimeOffset Now = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow()
        {
            lock (Gate)
            {
                return Now;
            }
        }

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => GetUtcNow().Ticks;

        internal int ActiveTimers
        {
            get
            {
                lock (Gate)
                {
                    return Timers.Count;
                }
            }
        }

        // whether a timer is due exactly this long from now: a limit the code under test has armed (so a test moves the
        // clock past a limit only once it exists)
        internal bool HasTimerDueIn(TimeSpan In)
        {
            lock (Gate)
            {
                return Timers.Any(T => T.Due == Now + In);
            }
        }

        public override ITimer CreateTimer(TimerCallback Callback, object? State, TimeSpan DueTime, TimeSpan Period)
        {
            var Timer = new ManualTimer(this, Callback, State);
            Timer.Change(DueTime, Period);
            return Timer;
        }

        internal void Advance(TimeSpan By)
        {
            List<ManualTimer> Due;
            lock (Gate)
            {
                Now += By;
                Due = Timers.Where(T => T.Due <= Now).ToList();
                foreach (ManualTimer Timer in Due)
                {
                    Timers.Remove(Timer);
                }
            }
            foreach (ManualTimer Timer in Due)
            {
                Timer.Fire();
            }
        }

        private sealed class ManualTimer : ITimer
        {
            private readonly ManualTime Clock;
            private readonly TimerCallback Callback;
            private readonly object? State;
            internal DateTimeOffset Due;

            internal ManualTimer(ManualTime Clock, TimerCallback Callback, object? State)
            {
                this.Clock = Clock;
                this.Callback = Callback;
                this.State = State;
            }

            internal void Fire() => Callback(State);

            public bool Change(TimeSpan DueTime, TimeSpan Period)
            {
                lock (Clock.Gate)
                {
                    Clock.Timers.Remove(this);
                    if (DueTime != Timeout.InfiniteTimeSpan)
                    {
                        Due = Clock.Now + DueTime;
                        Clock.Timers.Add(this);
                    }
                }
                return true;
            }

            public void Dispose()
            {
                lock (Clock.Gate)
                {
                    Clock.Timers.Remove(this);
                }
            }

            public ValueTask DisposeAsync()
            {
                Dispose();
                return ValueTask.CompletedTask;
            }
        }
    }

    // What the Beam tests share: the vectors' fixed inputs as session options, a pair of sessions over a link, and the run of a
    // pair to its end without ever waiting for real time.
    internal static class BeamTesting
    {
        // a guard against a hung test only: no test's result depends on it
        internal static readonly TimeSpan Guard = TimeSpan.FromSeconds(int.TryParse(Environment.GetEnvironmentVariable("BEAM_TEST_GUARD_SECONDS"), out int Seconds) ? Seconds : 120);

        internal static ECParameters Key(byte[] PrivateKey, byte[] PublicKey) => new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            D = PrivateKey,
            Q = new ECPoint { X = PublicKey.AsSpan(1, 32).ToArray(), Y = PublicKey.AsSpan(33, 32).ToArray() }
        };

        internal static BeamOptions SenderVector(TimeProvider? Time = null) => new BeamOptions
        {
            Time = Time ?? TimeProvider.System,
            Deterministic = new BeamDeterministic(BeamVectors.SenderNonce, Key(BeamVectors.SenderPrivateKey, BeamVectors.SenderPublicKey))
        };

        internal static BeamOptions ReceiverVector(TimeProvider? Time = null) => new BeamOptions
        {
            Time = Time ?? TimeProvider.System,
            Deterministic = new BeamDeterministic(BeamVectors.ReceiverNonce, Key(BeamVectors.ReceiverPrivateKey, BeamVectors.ReceiverPublicKey))
        };

        // a synthetic package of a length: never a settings package
        internal static byte[] Package(int Length)
        {
            byte[] Bytes = new byte[Length];
            for (int i = 0; i < Length; i++)
            {
                Bytes[i] = (byte)(i * 31 + 7);
            }
            return Bytes;
        }

        internal sealed class Pair
        {
            internal BeamLink Link = new BeamLink();
            internal ManualTime Time = new ManualTime();
            internal string SenderCode = BeamVectors.Code;
            internal string ReceiverCode = BeamVectors.Code;
            internal byte[]? PackageBytes = BeamVectors.Package;
            internal BeamReceiptCode Receipt = BeamReceiptCode.Received;
            internal BeamOptions? SenderOptions;
            internal BeamOptions? ReceiverOptions;
            internal int Builds;
            internal int Judgments;
            internal string? SenderKeyText;
            internal string? ReceiverKeyText;
            internal BeamSender? Sender;
            internal BeamReceiver? Receiver;
            internal Task<BeamResult>? SenderRun;
            internal Task<BeamReceived>? ReceiverRun;

            internal void Start(CancellationToken SenderCancel = default, CancellationToken ReceiverCancel = default)
            {
                Sender = new BeamSender(Link.Sender, SenderCode, (Text, Limit) =>
                {
                    Builds++;
                    SenderKeyText = new string(Text);
                    return PackageBytes == null ? null : (byte[])PackageBytes.Clone();
                }, SenderOptions ?? new BeamOptions { Time = Time });
                Receiver = new BeamReceiver(Link.Receiver, ReceiverCode, (Bytes, Text) =>
                {
                    Judgments++;
                    ReceiverKeyText = new string(Text);
                    return Receipt;
                }, ReceiverOptions ?? new BeamOptions { Time = Time });
                // each on a thread of the pool, so that a session's own work (its derivations) never runs on the test's thread
                BeamSender S = Sender;
                BeamReceiver R = Receiver;
                SenderRun = Task.Run(() => S.RunAsync(SenderCancel));
                ReceiverRun = Task.Run(() => R.RunAsync(ReceiverCancel));
                // a session's end is a change of the link too: whoever waits for a condition of it looks again
                foreach (Task Run in new Task[] { SenderRun, ReceiverRun })
                {
                    Run.ContinueWith(_ =>
                    {
                        lock (Link.Gate)
                        {
                            Link.Pulse();
                        }
                    }, TaskScheduler.Default);
                }
            }

            // runs both to their end: whenever both wait for bytes that are not coming, the clock moves past a time limit
            internal async Task<(BeamResult Sender, BeamReceived Receiver)> Finish()
            {
                Task Both = Task.WhenAll(SenderRun!, ReceiverRun!);
                DateTime Until = DateTime.UtcNow + Guard;
                while (!Both.IsCompleted)
                {
                    Task Stalled = Link.Until(() => Link.Stalled(SenderRun!.IsCompleted, ReceiverRun!.IsCompleted));
                    TimeSpan Left = Until - DateTime.UtcNow;
                    bool TimedOut = Left <= TimeSpan.Zero;
                    if (!TimedOut)
                    {
                        try
                        {
                            await Task.WhenAny(Both, Stalled).WaitAsync(Left).ConfigureAwait(false);
                        }
                        catch (TimeoutException)
                        {
                            TimedOut = true;
                        }
                    }
                    if (TimedOut)
                    {
                        // a hung pair: say where each side is (states only, never a value)
                        throw new TimeoutException($"The pair did not end: sender {Sender!.State} ({SenderRun!.Status}), receiver {Receiver!.State} ({ReceiverRun!.Status}); "
                            + $"to receiver: reader waiting {Link.ToReceiver.ReaderWaiting}, writer waiting {Link.ToReceiver.WriterWaiting}, unread {Link.ToReceiver.Unread}; "
                            + $"to sender: reader waiting {Link.ToSender.ReaderWaiting}, writer waiting {Link.ToSender.WriterWaiting}, unread {Link.ToSender.Unread}; timers {Time.ActiveTimers}.");
                    }
                    if (!Both.IsCompleted && Stalled.IsCompleted)
                    {
                        Time.Advance(TimeSpan.FromSeconds(16));
                        await Task.Yield();
                    }
                }
                return (await SenderRun!.ConfigureAwait(false), await ReceiverRun!.ConfigureAwait(false));
            }

            internal async Task<(BeamResult Sender, BeamReceived Receiver)> Run()
            {
                Start();
                return await Finish().ConfigureAwait(false);
            }
        }

        // A sender or a receiver the test drives message by message with the product's own pieces, to say what a real one never
        // would. The handshake up to the proofs; the keys and the session's identity for what follows.
        internal sealed class RawPeer : IDisposable
        {
            internal BeamKeyPair KeyPair = BeamKeyPair.Create();
            internal byte[] Nonce = RandomNumberGenerator.GetBytes(32);
            internal BeamSessionKeys? Keys;
            internal byte[]? Sid;
            internal BeamHello? Hello;
            internal BeamWelcome? Welcome;
            internal byte[]? SenderProof;

            internal static async Task<(BeamMessageType Type, byte[] Body)> Read(BeamConnection Connection)
            {
                (BeamMessageType Type, uint Length) Header = (await BeamFrames.ReadHeaderAsync(Connection, default).WaitAsync(Guard))!.Value;
                byte[] Body = new byte[Header.Length];
                Assert.That(await BeamFrames.ReadExactAsync(Connection, Body, default).WaitAsync(Guard), Is.True);
                return (Header.Type, Body);
            }

            internal static Task Write(BeamConnection Connection, BeamMessageType Type, byte[] Body) => BeamFrames.WriteAsync(Connection, Type, Body, default).WaitAsync(Guard);

            private void Derive(byte[] Peer, string Code)
            {
                byte[] T = BeamTranscript.Build(Hello!, Welcome!)!;
                Sid = BeamTranscript.SessionId(T);
                Keys = BeamSessionKeys.Derive(BeamCrypto.CodeKey(System.Text.Encoding.ASCII.GetBytes(Code), BeamCrypto.CodeSalt(T)), KeyPair.DeriveZ(Peer)!, Sid);
            }

            // as a sender: the Hello, the Welcome, its proof, the receiver's proof
            internal async Task HandshakeAsSender(BeamConnection Connection, string Code = BeamVectors.Code)
            {
                Hello = new BeamHello(new ushort[] { 1 }, Nonce, KeyPair.PublicKey);
                await Write(Connection, BeamMessageType.Hello, Hello.Write());
                Welcome = BeamWelcome.Parse((await Read(Connection)).Body)!;
                Derive(Welcome.PublicKey, Code);
                SenderProof = BeamCrypto.SenderProof(Keys!.SenderProofKey, Sid!);
                await Write(Connection, BeamMessageType.SenderProof, SenderProof);
                (BeamMessageType Type, byte[] Body) = await Read(Connection);
                Assert.That(Type, Is.EqualTo(BeamMessageType.ReceiverProof));
                Assert.That(BeamCrypto.SameProof(Body, BeamCrypto.ReceiverProof(Keys.ReceiverProofKey, Sid!, SenderProof)), Is.True);
            }

            // as a receiver: the Hello, its Welcome, the sender's proof, its own
            internal async Task HandshakeAsReceiver(BeamConnection Connection, string Code = BeamVectors.Code, uint Limit = BeamProtocol.MaxPackageBytes)
            {
                Hello = BeamHello.Parse((await Read(Connection)).Body)!;
                Welcome = new BeamWelcome(1, Nonce, KeyPair.PublicKey, Limit);
                await Write(Connection, BeamMessageType.Welcome, Welcome.Write());
                Derive(Hello.PublicKey, Code);
                SenderProof = (await Read(Connection)).Body;
                Assert.That(BeamCrypto.SameProof(SenderProof, BeamCrypto.SenderProof(Keys!.SenderProofKey, Sid!)), Is.True);
                await Write(Connection, BeamMessageType.ReceiverProof, BeamCrypto.ReceiverProof(Keys.ReceiverProofKey, Sid!, SenderProof));
            }

            public void Dispose()
            {
                KeyPair.Dispose();
                Keys?.Dispose();
            }
        }

        // the repository's root, for the tests that read the sources
        internal static string RepositoryRoot()
        {
            for (DirectoryInfo? Folder = new DirectoryInfo(TestContext.CurrentContext.TestDirectory); Folder != null; Folder = Folder.Parent)
            {
                if (File.Exists(Path.Join(Folder.FullName, "Campertron.sln")))
                {
                    return Folder.FullName;
                }
            }
            throw new InvalidOperationException("The repository's root was not found.");
        }

        internal static IEnumerable<string> ProductSources() =>
            Directory.EnumerateFiles(Path.Join(RepositoryRoot(), "CampertronLibrary", "function", "Transfer", "Beam"), "*.cs", SearchOption.AllDirectories);

        // the protocol core's own files (phase 21a), at the folder's top: no socket in any of them
        internal static IEnumerable<string> CoreSources() =>
            Directory.EnumerateFiles(Path.Join(RepositoryRoot(), "CampertronLibrary", "function", "Transfer", "Beam"), "*.cs", SearchOption.TopDirectoryOnly);

        // the network's files (phase 21b): the only ones of Beam that name a socket
        internal static IEnumerable<string> NetworkSources() =>
            Directory.EnumerateFiles(Path.Join(RepositoryRoot(), "CampertronLibrary", "function", "Transfer", "Beam", "Network"), "*.cs", SearchOption.AllDirectories);
    }
}
