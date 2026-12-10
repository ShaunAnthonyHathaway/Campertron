using System.Net;
using System.Net.Sockets;
using CampertronLibrary.function.Transfer.Beam;
using CampertronLibrary.function.Transfer.Beam.Network;
using static CampertronUnitTests.function.Beam.BeamTesting;

namespace CampertronUnitTests.function.Beam.Network
{
    // The sender's connection (v0.4.0's phase 21b; v0.4.0-beam.md §Sender lifecycle, §Error model): one IP address the person
    // typed, never a name; one TCP connection within 10 seconds, no other address and no retry; one category for every failure to
    // connect; the core's session within 2 minutes; the connection closed at every end. A test's raw receiver stands in for a
    // receiver that misbehaves. Loopback only.
    public class BeamSendTests
    {
        private static byte[] Build(ReadOnlySpan<char> KeyText, int Limit) => Package(100);

        // a raw listening socket on 127.0.0.1 that a test drives
        private static Socket RawReceiver()
        {
            var Listening = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            Listening.Bind(new IPEndPoint(BeamNet.V4, 0));
            Listening.Listen(1);
            return Listening;
        }

        private static int PortOf(Socket Listening) => ((IPEndPoint)Listening.LocalEndPoint!).Port;

        // the send is waiting in its connection, with both of its timers made; a send that ended first fails the test (the
        // connection's start makes no change a host is told of, so the test looks until it holds, within the guard)
        private static async Task Until(Func<bool> Holds, Func<bool> Ended)
        {
            DateTime Deadline = DateTime.UtcNow + Guard;
            while (!Holds())
            {
                Assert.That(Ended(), Is.False, "the connection ended by itself");
                Assert.That(DateTime.UtcNow, Is.LessThan(Deadline), "the send never waited in its connection");
                await Task.Yield();
            }
        }

        // nothing connected to it (an attempt would be waiting in its queue)
        private static bool NothingArrived(Socket Listening) => !Listening.Poll(0, SelectMode.SelectRead);

        [TestCase("localhost")]
        [TestCase("127.1")]
        [TestCase("0x7f.0.0.1")]
        [TestCase("2130706433")]
        [TestCase("[::1]")]
        [TestCase("0.0.0.0")]
        [TestCase("::")]
        [TestCase("255.255.255.255")]
        [TestCase("224.0.0.251")]
        [TestCase("fe80::1%1")]
        [TestCase("::ffff:127.0.0.1")]
        [TestCase("")]
        public async Task AnAddressThatIsNotOneIPAddress_IsRefused_AndNothingConnectsAnywhere(string Address)
        {
            using Socket Listening = RawReceiver();
            var Send = new BeamSend(Address, PortOf(Listening), "ABCD-EFGH-JKMN", Build, new BeamSendOptions { Time = new ManualTime() });
            BeamResult Result = await Send.RunAsync().WaitAsync(Guard);
            Assert.That(Result.Outcome, Is.EqualTo(BeamOutcome.Refused));
            Assert.That(Result.Problem, Is.EqualTo(BeamProblem.AddressInvalid));
            Assert.That(Result.Message, Is.EqualTo("That is not an address to send to. Type the IP address the receiver shows."));
            Assert.That(NothingArrived(Listening), Is.True, "no name was resolved and no connection made");
            Assert.That(Send.Status().State, Is.EqualTo(BeamSendState.Refused));
        }

        [TestCase(0)]
        [TestCase(80)]
        [TestCase(1023)]
        [TestCase(65536)]
        public async Task APortOutsideTheRange_IsRefused_BeforeAnySocket(int Port)
        {
            BeamResult Result = await new BeamSend("127.0.0.1", Port, "ABCD-EFGH-JKMN", Build).RunAsync().WaitAsync(Guard);
            Assert.That(Result.Problem, Is.EqualTo(BeamProblem.PortInvalid));
            Assert.That(Result.Outcome, Is.EqualTo(BeamOutcome.Refused));
        }

        [TestCase("")]
        [TestCase("ABCD-EFGH-JKM")]
        [TestCase("ABCD-EFGH-JKMNP")]
        [TestCase("ABCD-EFGH-JKM0")]
        [TestCase("ABCD-EFGH-JKMO")]
        [TestCase("ABCD-EFGH-JKMI")]
        [TestCase("ABCD-EFGH-JKM1")]
        public async Task ATextThatIsNotACode_IsRefused_BeforeItConnects_SoItUsesNoAttempt(string Code)
        {
            using Socket Listening = RawReceiver();
            BeamResult Result = await new BeamSend("127.0.0.1", PortOf(Listening), Code, Build).RunAsync().WaitAsync(Guard);
            Assert.That(Result.Problem, Is.EqualTo(BeamProblem.CodeInvalid));
            Assert.That(NothingArrived(Listening), Is.True);
            // an over-long text is not even kept
            Result = await new BeamSend("127.0.0.1", PortOf(Listening), new string('A', 65), Build).RunAsync().WaitAsync(Guard);
            Assert.That(Result.Problem, Is.EqualTo(BeamProblem.CodeInvalid));
        }

        [Test]
        public async Task NoReceiver_IsOneSentence_ForEveryCause_AndNoOtherAddressOrFamilyIsTried()
        {
            // a closed port
            int Closed = BeamNet.FreePort(BeamNet.V4);
            BeamResult Result = await new BeamSend("127.0.0.1", Closed, "ABCD-EFGH-JKMN", Build).RunAsync().WaitAsync(Guard);
            Assert.That(Result.Outcome, Is.EqualTo(BeamOutcome.Failed));
            Assert.That(Result.Problem, Is.EqualTo(BeamProblem.CouldNotConnect));
            Assert.That(Result.Message, Is.EqualTo("Could not connect to the receiver. Check the address and the port, that the receiver is on, and that a firewall on the receiver's computer allows the port."));
            // a receiver on ::1 only is never reached through 127.0.0.1 on its port
            if (BeamNet.HasIPv6Loopback())
            {
                await using Rx R = new Rx(new[] { BeamNet.V6 }).Started();
                if (BeamNet.CanBind(new IPEndPoint(BeamNet.V4, R.Status.Port)))
                {
                    BeamResult Other = await new BeamSend("127.0.0.1", R.Status.Port, R.Code, Build).RunAsync().WaitAsync(Guard);
                    Assert.That(Other.Problem, Is.EqualTo(BeamProblem.CouldNotConnect));
                    Assert.That(R.Status.Connections, Is.EqualTo(0));
                }
            }
        }

        // a listening socket whose queue is full and which never accepts: a connection to it waits (Linux drops the SYN of a full
        // queue; other systems may refuse it at once)
        private static (Socket Listening, Socket Filler) FullQueue()
        {
            var Listening = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            Listening.Bind(new IPEndPoint(BeamNet.V4, 0));
            Listening.Listen(0);
            var Filler = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            Filler.Connect((IPEndPoint)Listening.LocalEndPoint!);
            return (Listening, Filler);
        }

        [Test]
        public async Task AConnectionThatDoesNotAnswer_EndsAfterTenSeconds_AsTheSameSentence()
        {
            if (!OperatingSystem.IsLinux())
            {
                Assert.Ignore("only Linux is known to leave a connection to a full queue waiting");
            }
            (Socket Listening, Socket Filler) = FullQueue();
            using (Listening)
            using (Filler)
            {
                var Time = new ManualTime();
                var Send = new BeamSend("127.0.0.1", PortOf(Listening), "ABCD-EFGH-JKMN", Build, new BeamSendOptions { Time = Time });
                Task<BeamResult> Run = Task.Run(() => Send.RunAsync());
                // the connection's 10 seconds and the send's 2 minutes are both waiting
                await Until(() => Send.Status().State == BeamSendState.Connecting && Time.ActiveTimers >= 2, () => Run.IsCompleted);
                Time.Advance(TimeSpan.FromSeconds(10) - TimeSpan.FromMilliseconds(1));
                Assert.That(Send.Status().State, Is.EqualTo(BeamSendState.Connecting));
                Time.Advance(TimeSpan.FromMilliseconds(1));
                BeamResult Result = await Run.WaitAsync(Guard);
                Assert.That(Result.Problem, Is.EqualTo(BeamProblem.CouldNotConnect));
                Assert.That(Time.ActiveTimers, Is.EqualTo(0), "no timer is left");
            }
        }

        [Test]
        public async Task ACancellation_WhileItConnects_OrExchanges_EndsItAsCancelled_AndClosesTheConnection()
        {
            if (OperatingSystem.IsLinux())
            {
                (Socket Listening, Socket Filler) = FullQueue();
                using (Listening)
                using (Filler)
                {
                    var Time = new ManualTime();
                    using var Cancel = new CancellationTokenSource();
                    var Send = new BeamSend("127.0.0.1", PortOf(Listening), "ABCD-EFGH-JKMN", Build, new BeamSendOptions { Time = Time });
                    Task<BeamResult> Run = Task.Run(() => Send.RunAsync(Cancel.Token));
                    await Until(() => Send.Status().State == BeamSendState.Connecting && Time.ActiveTimers >= 2, () => Run.IsCompleted);
                    Cancel.Cancel();
                    BeamResult Result = await Run.WaitAsync(Guard);
                    Assert.That(Result.Outcome, Is.EqualTo(BeamOutcome.Cancelled));
                    Assert.That(Result.Message, Is.EqualTo("The send was stopped."));
                }
            }
            // while it waits for the Welcome: by the token, and by disposal
            foreach (bool ByDisposal in new[] { false, true })
            {
                using Socket Listening = RawReceiver();
                using var Cancel = new CancellationTokenSource();
                var Send = new BeamSend("127.0.0.1", PortOf(Listening), "ABCD-EFGH-JKMN", Build, new BeamSendOptions { Time = new ManualTime() });
                Task<BeamResult> Run = Task.Run(() => Send.RunAsync(Cancel.Token));
                using Socket Accepted = await Listening.AcceptAsync().WaitAsync(Guard);
                var Connection = new BeamTcpConnection(Accepted);
                Assert.That((await RawPeer.Read(Connection)).Type, Is.EqualTo(BeamMessageType.Hello));
                if (ByDisposal)
                {
                    Send.Dispose();
                }
                else
                {
                    Cancel.Cancel();
                }
                BeamResult Result = await Run.WaitAsync(Guard);
                Assert.That(Result.Outcome, Is.EqualTo(BeamOutcome.Cancelled));
                Assert.That(await BeamNet.ReadToEnd(Accepted), Is.Empty, "the connection was closed");
                Assert.That(Send.Status().State, Is.EqualTo(ByDisposal ? BeamSendState.Disposed : BeamSendState.Cancelled));
                Assert.That(NothingArrived(Listening), Is.True, "no second connection");
            }
        }

        // the receiver goes away at each point of the exchange: the send never completes, never connects again, and closes
        [TestCase("accept", "TransferFailed")]
        [TestCase("hello", "TransferFailed")]
        [TestCase("welcome", "TransferFailed")]
        [TestCase("proof", "TransferFailed")]
        [TestCase("busy", "ReceiverBusy")]
        [TestCase("version", "NoCommonVersion")]
        [TestCase("refused", "CodeNotAccepted")]
        [TestCase("receiversproof", "TransferFailed")]
        [TestCase("package", "TransferFailed")]
        [TestCase("garbage", "TransferFailed")]
        public async Task AReceiverThatGoesAwayOrRefuses_AtAnyStep_EndsTheSend_WithNoRetry(string When, string Problem)
        {
            using Socket Listening = RawReceiver();
            string Code = "ABCD-EFGH-JKMN";
            int Builds = 0;
            var Send = new BeamSend("127.0.0.1", PortOf(Listening), Code, (K, L) => { Interlocked.Increment(ref Builds); return Package(100); }, new BeamSendOptions { Time = new ManualTime() });
            Task<BeamResult> Run = Task.Run(() => Send.RunAsync());
            using Socket Accepted = await Listening.AcceptAsync().WaitAsync(Guard);
            var Connection = new BeamTcpConnection(Accepted);
            using var Peer = new RawPeer();
            switch (When)
            {
                case "accept":
                    break;
                case "hello":
                    await RawPeer.Read(Connection);
                    break;
                case "welcome":
                    await RawPeer.Read(Connection);
                    await RawPeer.Write(Connection, BeamMessageType.Welcome, new BeamWelcome(1, Peer.Nonce, Peer.KeyPair.PublicKey, 1000).Write());
                    break;
                case "proof":
                    await RawPeer.Read(Connection);
                    await RawPeer.Write(Connection, BeamMessageType.Welcome, new BeamWelcome(1, Peer.Nonce, Peer.KeyPair.PublicKey, 1000).Write());
                    await RawPeer.Read(Connection);
                    break;
                case "busy":
                case "version":
                    await RawPeer.Read(Connection);
                    await RawPeer.Write(Connection, BeamMessageType.Refusal, new[] { When == "busy" ? (byte)BeamRefusalCode.Busy : (byte)BeamRefusalCode.NoCommonVersion });
                    break;
                case "refused":
                    await RawPeer.Read(Connection);
                    await RawPeer.Write(Connection, BeamMessageType.Welcome, new BeamWelcome(1, Peer.Nonce, Peer.KeyPair.PublicKey, 1000).Write());
                    await RawPeer.Read(Connection);
                    await RawPeer.Write(Connection, BeamMessageType.Refusal, new[] { (byte)BeamRefusalCode.PairingFailed });
                    break;
                case "receiversproof":
                    await Peer.HandshakeAsReceiver(Connection, Code.Replace("-", ""), 1000);
                    break;
                case "package":
                    await Peer.HandshakeAsReceiver(Connection, Code.Replace("-", ""), 1000);
                    await RawPeer.Read(Connection);
                    break;
                case "garbage":
                    await RawPeer.Read(Connection);
                    await Accepted.SendAsync(new byte[] { 2, 0, 0, 0, 3, 1, 2, 3 }, SocketFlags.None);
                    break;
            }
            // the sender may have refused the garbage by its header and closed first, the rest unread: its end is then the peer's
            // (TD-88, the same order as CI #563's)
            BeamNet.EndSending(Accepted);
            BeamResult Result = await Run.WaitAsync(Guard);
            Assert.That(Result.Completed, Is.False);
            Assert.That(Result.Problem, Is.EqualTo(Enum.Parse<BeamProblem>(Problem)), When);
            Assert.That(Builds, Is.EqualTo(When is "receiversproof" or "package" ? 1 : 0), "a package only after the receiver's proof");
            // the sender closed its connection, and no second one came
            await BeamNet.ReadToEnd(Accepted);
            Assert.That(NothingArrived(Listening), Is.True, "no retry");
        }

        [Test]
        public async Task TheWholeSendsLimit_CountsFromTheConnection_AndEndsItAsTimedOut_NotAsTheCancellationItUses()
        {
            // the design's 2 minutes, and no host can make them longer
            Assert.That(new BeamSendOptions().TotalLimit, Is.EqualTo(TimeSpan.FromMinutes(2)));
            Assert.Throws<ArgumentException>(() => new BeamSend("127.0.0.1", 1024, "ABCD-EFGH-JKMN", Build, new BeamSendOptions { TotalLimit = TimeSpan.FromMinutes(2) + TimeSpan.FromTicks(1) }));
            Assert.Throws<ArgumentException>(() => new BeamSend("127.0.0.1", 1024, "ABCD-EFGH-JKMN", Build, new BeamSendOptions { TotalLimit = TimeSpan.Zero }));
            // on loopback no step waits long enough to reach 2 minutes (the system takes a whole package at once), so the test
            // shortens the limit below a step's 30 seconds to see the send's own limit end it
            using Socket Listening = RawReceiver();
            var Time = new ManualTime();
            var Send = new BeamSend("127.0.0.1", PortOf(Listening), "ABCD-EFGH-JKMN", Build, new BeamSendOptions { Time = Time, TotalLimit = TimeSpan.FromSeconds(20) });
            Task<BeamResult> Run = Task.Run(() => Send.RunAsync());
            using Socket Accepted = await Listening.AcceptAsync().WaitAsync(Guard);
            Assert.That((await RawPeer.Read(new BeamTcpConnection(Accepted))).Type, Is.EqualTo(BeamMessageType.Hello));
            Time.Advance(TimeSpan.FromSeconds(19));
            Assert.That(Run.IsCompleted, Is.False);
            Time.Advance(TimeSpan.FromSeconds(1));
            BeamResult Result = await Run.WaitAsync(Guard);
            Assert.That(Result.Outcome, Is.EqualTo(BeamOutcome.Expired));
            Assert.That(Result.Problem, Is.EqualTo(BeamProblem.TimedOut));
            Assert.That(await BeamNet.ReadToEnd(Accepted), Is.Empty);
            Assert.That(NothingArrived(Listening), Is.True);
        }

        [Test]
        public async Task ASend_RunsOnce_AndADisposedOneNever()
        {
            var Send = new BeamSend("127.0.0.1", 1024, "ABCD-EFGH-JKM", Build);
            Assert.That((await Send.RunAsync().WaitAsync(Guard)).Problem, Is.EqualTo(BeamProblem.CodeInvalid));
            Assert.ThrowsAsync<InvalidOperationException>(() => Send.RunAsync());
            Send.Dispose();
            Assert.That(Send.Status().State, Is.EqualTo(BeamSendState.Disposed));
            Assert.That(Send.Status().Result!.Problem, Is.EqualTo(BeamProblem.CodeInvalid), "its end stays");
            var Never = new BeamSend("127.0.0.1", 1024, "ABCD-EFGH-JKMN", Build);
            Never.Dispose();
            Assert.ThrowsAsync<ObjectDisposedException>(() => Never.RunAsync());
            Assert.That(Never.Status().State, Is.EqualTo(BeamSendState.Disposed));
        }
    }
}
