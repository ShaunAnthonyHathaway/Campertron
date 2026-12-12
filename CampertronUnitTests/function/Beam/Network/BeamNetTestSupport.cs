using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using CampertronLibrary.function.Transfer.Beam;
using CampertronLibrary.function.Transfer.Beam.Network;
using static CampertronUnitTests.function.Beam.BeamTesting;

namespace CampertronUnitTests.function.Beam.Network
{
    // Every address a Beam network test binds, connects to or sends to goes through here first (v0.4.0's phase 21b; the
    // design's validation plan: loopback only). A non-loopback one fails the test before any socket is made, and the namespace's
    // fixture fails the run if one was ever asked for.
    internal static class LoopbackOnly
    {
        internal static readonly ConcurrentQueue<string> Refused = new ConcurrentQueue<string>();

        internal static IPAddress Check(IPAddress Address)
        {
            bool Loopback = Address.AddressFamily == AddressFamily.InterNetwork ? Address.GetAddressBytes()[0] == 127
                : Address.AddressFamily == AddressFamily.InterNetworkV6 && Address.ScopeId == 0 && Address.Equals(IPAddress.IPv6Loopback);
            if (!Loopback)
            {
                Refused.Enqueue(Address.ToString());
                Assert.Fail("a Beam network test asked for an address that is not loopback: " + Address);
            }
            return Address;
        }

        internal static IPEndPoint Check(IPEndPoint Endpoint)
        {
            Check(Endpoint.Address);
            return Endpoint;
        }
    }

    [SetUpFixture]
    public class BeamNetworkTestsGuard
    {
        [OneTimeTearDown]
        public void NoAddressButLoopback()
        {
            Assert.That(LoopbackOnly.Refused, Is.Empty, "a Beam network test asked for an address that is not loopback");
        }
    }

    // What the network tests share: the loopback addresses, a raw client, the end of a connection, and the wait for a condition
    // of a receiver at its changes (never a sleep).
    internal static class BeamNet
    {
        internal static readonly IPAddress V4 = IPAddress.Loopback;
        internal static readonly IPAddress V6 = IPAddress.IPv6Loopback;

        // whether this computer has the IPv6 loopback address (an IPv4-only computer, or IPv6 turned off, has not)
        internal static bool HasIPv6Loopback()
        {
            if (!Socket.OSSupportsIPv6)
            {
                return false;
            }
            try
            {
                using var Probe = new Socket(AddressFamily.InterNetworkV6, SocketType.Stream, ProtocolType.Tcp) { DualMode = false };
                Probe.Bind(new IPEndPoint(IPAddress.IPv6Loopback, 0));
                return true;
            }
            catch (SocketException)
            {
                return false;
            }
        }

        internal static void RequireIPv6()
        {
            if (!HasIPv6Loopback())
            {
                Assert.Ignore("this computer has no IPv6 loopback address");
            }
        }

        // completes once the code under test has armed a limit this long from now on the clock (arming makes no change a host is
        // told of, so the test looks until it holds, within the guard): a test moves the clock past a limit only after that
        internal static async Task UntilArmed(ManualTime Time, TimeSpan In, string What)
        {
            DateTime Deadline = DateTime.UtcNow + Guard;
            while (!Time.HasTimerDueIn(In))
            {
                if (DateTime.UtcNow > Deadline)
                {
                    throw new TimeoutException("Not armed: " + What);
                }
                await Task.Yield();
            }
        }

        // a raw TCP client connected to a loopback endpoint
        internal static async Task<Socket> Connect(IPEndPoint To)
        {
            LoopbackOnly.Check(To);
            var Client = new Socket(To.AddressFamily, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            await Client.ConnectAsync(To).WaitAsync(Guard);
            return Client;
        }

        // whether a connection to a loopback endpoint is refused now (nothing listens there)
        internal static async Task<bool> Refuses(IPEndPoint To)
        {
            LoopbackOnly.Check(To);
            using var Client = new Socket(To.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
            try
            {
                await Client.ConnectAsync(To).WaitAsync(Guard);
                return false;
            }
            catch (SocketException ex) when (ex.SocketErrorCode == SocketError.ConnectionRefused)
            {
                return true;
            }
        }

        // whether a socket's error is the peer's end of the connection: its reset (a receiver that refused a message by its header
        // closes with the message's other bytes unread, and the system resets the connection) or the abort Windows may report for
        // it. Nothing else is (TD-88): a time limit, a refusal, a connection never made, an unreachable address or any other
        // error stays the failure it is.
        internal static bool IsPeersEnd(SocketException Error) => Error.SocketErrorCode is SocketError.ConnectionReset or SocketError.ConnectionAborted;

        // ends a raw client's sending after the bytes it sent (its half close), also when the peer ended the connection first
        // (TD-88, record §GS): Windows fails a shutdown after the peer's reset with that reset (10054, CI #563), and .NET on Linux
        // takes the system's answer there as done. Either way it is this side's end, no failure; true when the peer's end was
        // met. Every other error and every other exception goes on to the test.
        internal static bool EndSending(Socket Client) => EndSending(() => Client.Shutdown(SocketShutdown.Send));

        // the same around a given shutdown (the helper's own tests give it each error)
        internal static bool EndSending(Action Shutdown)
        {
            try
            {
                Shutdown();
                return false;
            }
            catch (SocketException Error) when (IsPeersEnd(Error))
            {
                return true;
            }
        }

        // reads until the peer's end (or its reset): the bytes that came first
        internal static async Task<byte[]> ReadToEnd(Socket From)
        {
            var All = new List<byte>();
            byte[] Buffer = new byte[65_536];
            while (true)
            {
                int Count;
                try
                {
                    Count = await From.ReceiveAsync(Buffer, SocketFlags.None).WaitAsync(Guard);
                }
                catch (SocketException ex) when (IsPeersEnd(ex))
                {
                    return All.ToArray();
                }
                if (Count == 0)
                {
                    return All.ToArray();
                }
                All.AddRange(Buffer.AsSpan(0, Count).ToArray());
            }
        }

        // whether a port of a loopback address can be bound now (nothing holds it)
        internal static bool CanBind(IPEndPoint At)
        {
            LoopbackOnly.Check(At);
            using var Probe = new Socket(At.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
            if (At.AddressFamily == AddressFamily.InterNetworkV6)
            {
                Probe.DualMode = false;
            }
            try
            {
                Probe.Bind(At);
                Probe.Listen(1);
                return true;
            }
            catch (SocketException)
            {
                return false;
            }
        }

        // a port no socket of this process holds, from the system (only a test's starting point: another program may take it)
        internal static int FreePort(IPAddress On)
        {
            LoopbackOnly.Check(On);
            using var Probe = new Socket(On.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
            Probe.Bind(new IPEndPoint(On, 0));
            return ((IPEndPoint)Probe.LocalEndPoint!).Port;
        }

        // A listener on its own address with the other addresses held (Release dry run #190, D155): a port free on every address
        // named, the others held by sockets of the test, bound and not listening, then the listener started on its own address with
        // that port. A connection to a held address is refused by the system, never answered by another process's listener (the
        // suites run in parallel on one loopback), and the listener's start proves it took none of them (it takes no address in use).
        // Something else on the listener's own address and port: another port, a few times.
        internal static (Rx Listener, Held Others) StartedWithTheOthersHeld(IPAddress[] Own, IPAddress[] Others, BeamScope Scope = BeamScope.ThisComputer)
        {
            for (int Attempt = 0; Attempt < 20; Attempt++)
            {
                int Port = FreePort(Own[0]);
                if (Port < BeamNetwork.LowestPort || Own.Concat(Others).Any(A => !CanBind(new IPEndPoint(A, Port))))
                {
                    continue;
                }
                Held? Others_ = Held.Hold(Port, Others);
                if (Others_ == null)
                {
                    continue;
                }
                var R = new Rx(Own, Port, Scope);
                BeamProblem Problem = R.Listener.Start();
                if (Problem == BeamProblem.None)
                {
                    return (R, Others_);
                }
                R.DisposeAsync().AsTask().GetAwaiter().GetResult();
                Others_.Dispose();
                Assert.That(Problem, Is.EqualTo(BeamProblem.PortInUse), "only a port taken by something else is tried again");
            }
            Assert.Fail("no port free on every address within 20 tries");
            return default;
        }

        // sockets of the test, bound on a port without address reuse and not listening: no other socket can bind there, and a connection
        // is refused
        internal sealed class Held : IDisposable
        {
            private readonly List<Socket> Sockets;
            private Held(List<Socket> Sockets) => this.Sockets = Sockets;
            internal int Count => Sockets.Count;

            internal static Held? Hold(int Port, IPAddress[] Addresses)
            {
                var Taken = new List<Socket>();
                foreach (IPAddress Address in Addresses)
                {
                    LoopbackOnly.Check(Address);
                    var One = new Socket(Address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                    try
                    {
                        if (Address.AddressFamily == AddressFamily.InterNetworkV6)
                        {
                            One.DualMode = false;
                        }
                        //no other socket may bind this address and port while the test holds it. Windows: exclusive use, asked before
                        //the bind. Unix: .NET's bind turns the system's SO_REUSEADDR on for TCP (measured, D155), and the system lets a
                        //second socket bind a port held by a socket that is not listening when both allow reuse; turned off after the
                        //bind, the hold is exclusive (SOL_SOCKET and SO_REUSEADDR are 1 and 2 on Linux, 0xffff and 4 on macOS)
                        if (OperatingSystem.IsWindows())
                        {
                            One.ExclusiveAddressUse = true;
                        }
                        One.Bind(new IPEndPoint(Address, Port));
                        if (OperatingSystem.IsLinux())
                        {
                            One.SetRawSocketOption(1, 2, BitConverter.GetBytes(0));
                        }
                        else if (OperatingSystem.IsMacOS())
                        {
                            One.SetRawSocketOption(0xffff, 4, BitConverter.GetBytes(0));
                        }
                        Taken.Add(One);
                    }
                    catch (SocketException)
                    {
                        One.Dispose();
                        foreach (Socket Back in Taken)
                        {
                            Back.Dispose();
                        }
                        return null;
                    }
                }
                return new Held(Taken);
            }

            public void Dispose()
            {
                foreach (Socket One in Sockets)
                {
                    One.Dispose();
                }
            }
        }

        // a port that both loopback addresses can bind now, from the system's range
        internal static int FreePortOfBoth()
        {
            for (int i = 0; i < 50; i++)
            {
                int Port = FreePort(V4);
                if (Port >= BeamNetwork.LowestPort && CanBind(new IPEndPoint(V4, Port)) && CanBind(new IPEndPoint(V6, Port)))
                {
                    return Port;
                }
            }
            Assert.Inconclusive("no port that both loopback addresses could bind");
            return 0;
        }
    }

    // A receiver start on a loopback address for a test, on a clock the test moves, with a judge that records what it saw; the
    // test waits for conditions of its status at each change.
    internal sealed class Rx : IAsyncDisposable
    {
        private readonly object SignalGate = new object();
        private TaskCompletionSource Signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        internal readonly ManualTime Time;
        internal readonly BeamListener Listener;
        internal int Judgments;
        internal byte[]? Judged;
        internal string? JudgedKeyText;
        internal BeamReceiptCode Receipt = BeamReceiptCode.Received;
        internal int Changes;

        internal Rx(IPAddress[]? Addresses = null, int Port = 0, BeamScope Scope = BeamScope.ThisComputer, uint PackageLimit = BeamProtocol.MaxPackageBytes, ManualTime? Time = null)
        {
            this.Time = Time ?? new ManualTime();
            foreach (IPAddress Address in Addresses ?? new[] { BeamNet.V4 })
            {
                LoopbackOnly.Check(Address);
            }
            Listener = new BeamListener(Scope, Addresses ?? new[] { BeamNet.V4 }, Port, Judge, new BeamListenerOptions { Time = this.Time, PackageLimit = PackageLimit, Changed = Pulse });
        }

        private BeamReceiptCode Judge(ReadOnlyMemory<byte> Package, ReadOnlySpan<char> KeyText)
        {
            Interlocked.Increment(ref Judgments);
            Judged = Package.ToArray();
            JudgedKeyText = new string(KeyText);
            return Receipt;
        }

        internal void Pulse()
        {
            TaskCompletionSource Old;
            lock (SignalGate)
            {
                Changes++;
                Old = Signal;
                Signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            }
            Old.TrySetResult();
        }

        internal Rx Started()
        {
            Assert.That(Listener.Start(), Is.EqualTo(BeamProblem.None));
            return this;
        }

        internal BeamListenerStatus Status => Listener.Status();

        internal IPEndPoint Endpoint => LoopbackOnly.Check(Listener.Status().Endpoints[0]);

        internal string Code
        {
            get
            {
                char[]? Shown = Listener.CopyShownCode();
                Assert.That(Shown, Is.Not.Null, "the code is not live");
                return new string(Shown!);
            }
        }

        // completes when the status holds a condition (looked at after every change of the receiver)
        internal async Task<BeamListenerStatus> Until(Func<BeamListenerStatus, bool> Holds, string What = "the condition")
        {
            DateTime Deadline = DateTime.UtcNow + Guard;
            while (true)
            {
                Task Wait;
                lock (SignalGate)
                {
                    Wait = Signal.Task;
                }
                BeamListenerStatus Now = Listener.Status();
                if (Holds(Now))
                {
                    return Now;
                }
                TimeSpan Left = Deadline - DateTime.UtcNow;
                if (Left <= TimeSpan.Zero)
                {
                    throw new TimeoutException("The receiver did not reach " + What + ": " + Describe(Now));
                }
                try
                {
                    await Wait.WaitAsync(Left);
                }
                catch (TimeoutException)
                {
                    throw new TimeoutException("The receiver did not reach " + What + ": " + Describe(Listener.Status()));
                }
            }
        }

        internal Task<BeamListenerStatus> UntilState(BeamListenerState State) => Until(S => S.State == State, State.ToString());

        // completes once Count of the receiver's own tasks still run, with its status read after that (TD-90, record §GY). The
        // status says the port closed as soon as the receiver decided it, under its gate; the port itself closes just after the
        // gate, on the accept loop's own path, and that loop ends only after the close. Its end makes no change a host is told
        // of, so the test looks until it holds, within the guard (as UntilArmed does)
        internal async Task<BeamListenerStatus> UntilTasksRunning(int Count, string What)
        {
            DateTime Deadline = DateTime.UtcNow + Guard;
            while (Listener.TasksRunning != Count)
            {
                if (DateTime.UtcNow > Deadline)
                {
                    throw new TimeoutException("The receiver's tasks did not come to " + Count + " (" + What + "): " + Listener.TasksRunning + " run; " + Describe(Listener.Status()));
                }
                await Task.Yield();
            }
            return Listener.Status();
        }

        internal Task<BeamListenerStatus> Ended() => Listener.Completion.WaitAsync(Guard);

        internal static string Describe(BeamListenerStatus S) =>
            $"{S.State}, listens {S.Listens}, accepting {S.Accepting}, paused {S.Paused}, connections {S.Connections}, failed proofs {S.FailedProofs}, last {S.LastAttempt}";

        public async ValueTask DisposeAsync()
        {
            Listener.Dispose();
            await Listener.Completion.WaitAsync(Guard);
        }
    }

    // A loopback relay between a sender and a receiver, for a test: it forwards each direction in pieces of a chosen size (one
    // byte at a time, or as it comes), records every byte, and may change one byte of a direction. Real TCP on both sides.
    internal sealed class Relay : IAsyncDisposable
    {
        private readonly Socket Listening;
        private readonly IPEndPoint Target;
        private Task? Run;
        private Socket? Left;
        private Socket? Right;
        internal readonly List<byte> ToReceiver = new List<byte>();
        internal readonly List<byte> ToSender = new List<byte>();
        // the most bytes forwarded in one write (1: one byte at a time)
        internal int Piece = 65_536;
        // changes the byte at an offset of a direction (true: the receiver's direction)
        internal Func<bool, long, byte, byte>? Change;

        internal Relay(IPEndPoint Target)
        {
            this.Target = LoopbackOnly.Check(Target);
            Listening = new Socket(Target.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
            Listening.Bind(new IPEndPoint(Target.Address, 0));
            Listening.Listen(1);
        }

        internal IPEndPoint Endpoint => (IPEndPoint)Listening.LocalEndPoint!;

        internal Relay Started()
        {
            Run = Task.Run(async () =>
            {
                Left = await Listening.AcceptAsync();
                Left.NoDelay = true;
                Right = await BeamNet.Connect(Target);
                await Task.WhenAll(Pump(Left, Right, true), Pump(Right, Left, false));
            });
            return this;
        }

        private async Task Pump(Socket From, Socket To, bool Forward)
        {
            byte[] Buffer = new byte[65_536];
            long Offset = 0;
            List<byte> Record = Forward ? ToReceiver : ToSender;
            try
            {
                while (true)
                {
                    int Count = await From.ReceiveAsync(Buffer, SocketFlags.None);
                    if (Count == 0)
                    {
                        break;
                    }
                    for (int i = 0; i < Count; i++)
                    {
                        lock (Record)
                        {
                            Record.Add(Buffer[i]);
                        }
                        if (Change != null)
                        {
                            Buffer[i] = Change(Forward, Offset, Buffer[i]);
                        }
                        Offset++;
                    }
                    for (int At = 0; At < Count; At += Piece)
                    {
                        await To.SendAsync(Buffer.AsMemory(At, Math.Min(Piece, Count - At)), SocketFlags.None);
                    }
                }
                To.Shutdown(SocketShutdown.Send);
            }
            catch (Exception ex) when (ex is SocketException || ex is ObjectDisposedException)
            {
                // either side went away: the other is closed below
            }
            finally
            {
                try
                {
                    To.Shutdown(SocketShutdown.Both);
                }
                catch (Exception ex) when (ex is SocketException || ex is ObjectDisposedException)
                {
                }
            }
        }

        internal byte[] Received(bool Forward)
        {
            List<byte> Record = Forward ? ToReceiver : ToSender;
            lock (Record)
            {
                return Record.ToArray();
            }
        }

        public async ValueTask DisposeAsync()
        {
            Listening.Dispose();
            if (Run != null)
            {
                try
                {
                    await Run.WaitAsync(Guard);
                }
                catch (Exception ex) when (ex is SocketException || ex is ObjectDisposedException)
                {
                }
            }
            Left?.Dispose();
            Right?.Dispose();
        }
    }

    // a send to a loopback endpoint, on a clock the test moves
    internal static class Tx
    {
        internal static BeamSend To(IPEndPoint Receiver, string Code, ManualTime Time, byte[]? Package = null)
        {
            LoopbackOnly.Check(Receiver);
            byte[] Bytes = Package ?? BeamTesting.Package(1000);
            return new BeamSend(Receiver.Address.ToString(), Receiver.Port, Code, (KeyText, Limit) => (byte[])Bytes.Clone(), new BeamSendOptions { Time = Time });
        }

        internal static Task<BeamResult> Run(BeamSend Send) => Task.Run(() => Send.RunAsync());
    }
}
