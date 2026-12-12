using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using CampertronLibrary.function.Transfer.Beam;
using CampertronLibrary.function.Transfer.Beam.Network;
using static CampertronUnitTests.function.Beam.BeamTesting;

namespace CampertronUnitTests.function.Beam.Network
{
    // A receiver start's attempts and time (v0.4.0's phase 21b; v0.4.0-beam.md §Pairing code and ceremony, §One transfer, one
    // use, §Limits): 20 connections of any kind and 5 failed proofs end it, each counted once; no accept for a second after a
    // failed proof; one session at a time, every other connection answered busy; the first right proof closes the port and uses
    // the code up; 10 minutes of listening, never a paired transfer cut by them. The clock moves only when a test says so.
    public class BeamListenerPolicyTests
    {
        internal static byte[] Frame(BeamMessageType Type, byte[] Body)
        {
            byte[] Bytes = new byte[5 + Body.Length];
            Bytes[0] = (byte)Type;
            BinaryPrimitives.WriteUInt32BigEndian(Bytes.AsSpan(1), (uint)Body.Length);
            Body.CopyTo(Bytes, 5);
            return Bytes;
        }

        internal static byte[] HelloFrame()
        {
            using var Key = BeamKeyPair.Create();
            return Frame(BeamMessageType.Hello, new BeamHello(new ushort[] { 1 }, System.Security.Cryptography.RandomNumberGenerator.GetBytes(32), Key.PublicKey).Write());
        }

        // a connection that sends some bytes and closes; returns once the receiver counted it and is listening again, its code
        // kept, having judged and delivered nothing. The receiver may refuse the bytes by their header and close before this
        // side's end: its end is then the peer's, and only that is taken (TD-88, BeamNet.EndSending)
        internal static async Task Cut(Rx R, byte[] Bytes, int Connections)
        {
            using (Socket Client = await BeamNet.Connect(R.Endpoint))
            {
                if (Bytes.Length > 0)
                {
                    await Client.SendAsync(Bytes, SocketFlags.None).WaitAsync(Guard);
                }
                BeamNet.EndSending(Client);
                await BeamNet.ReadToEnd(Client);
            }
            BeamListenerStatus S = await R.Until(S => S.Connections == Connections && S.State == BeamListenerState.Listening, "connection " + Connections + " ended");
            Assert.That(S.Listens && S.CodeLive, Is.True, "still listening, the code kept");
            Assert.That(R.Judgments, Is.EqualTo(0), "nothing judged");
            Assert.That(R.Listener.TakeDelivered(), Is.Null, "nothing delivered");
        }

        [Test]
        public async Task TwentyConnections_OfAnyKind_EndTheStart_TheTwentiethMayStillPair_AndNoTwentyFirstIsServed()
        {
            await using Rx R = new Rx().Started();
            string Code = R.Code;
            for (int i = 1; i <= 19; i++)
            {
                // a scan, a broken message, an empty connection: each one connection, none a failed proof
                await Cut(R, i % 3 == 0 ? new byte[] { 0x47, 0x45, 0x54, 0x20 } : i % 3 == 1 ? Array.Empty<byte>() : HelloFrame().Take(i).ToArray(), i);
            }
            Assert.That(R.Status.FailedProofs, Is.EqualTo(0));
            Assert.That(R.Status.Listens, Is.True);
            // the twentieth: its session runs, and the port closes behind it
            using Socket Twentieth = await BeamNet.Connect(R.Endpoint);
            BeamListenerStatus S = await R.Until(S => S.Connections == 20 && !S.Listens, "the twentieth connection");
            Assert.That(S.State, Is.EqualTo(BeamListenerState.Pairing));
            // the status says the port closed once the receiver decided it, and the port closes just after that; the accept loop
            // ends only after the close, so once the twentieth's session alone runs, the port is closed (TD-90, record §GY: a
            // twenty-first connection made between the two met the closing port, CI #576)
            S = await R.UntilTasksRunning(1, "the twentieth's session alone");
            Assert.That(S.State, Is.EqualTo(BeamListenerState.Pairing), "the one that runs is the twentieth's session");
            Assert.That(await BeamNet.Refuses(R.Endpoint), Is.True, "no twenty-first connection");
            Assert.That(R.Status.Connections, Is.EqualTo(20), "nor counted");
            // it pairs and delivers: the cap closed the port, not the transfer
            var Peer = new RawPeer();
            var Connection = new BeamTcpConnection(Twentieth);
            await Peer.HandshakeAsSender(Connection, Code.Replace("-", ""));
            await RawPeer.Write(Connection, BeamMessageType.Package, new BeamRecords(Peer.Keys!.SenderRecordKey, Peer.Sid!).Seal(BeamMessageType.Package, Package(10)));
            await RawPeer.Read(Connection);
            Assert.That((await R.Ended()).State, Is.EqualTo(BeamListenerState.Completed));
            Assert.That(R.Status.Connections, Is.EqualTo(20));
            Peer.Dispose();
        }

        [Test]
        public async Task TheTwentiethConnection_WhenItDoesNotPair_EndsTheStart_TooManyAttempts()
        {
            await using Rx R = new Rx().Started();
            for (int i = 1; i <= 19; i++)
            {
                await Cut(R, Array.Empty<byte>(), i);
            }
            using (Socket Client = await BeamNet.Connect(R.Endpoint))
            {
                await R.Until(S => S.Connections == 20, "the twentieth");
            }
            BeamListenerStatus End = await R.Ended();
            Assert.That(End.State, Is.EqualTo(BeamListenerState.Failed));
            Assert.That(End.Result!.Problem, Is.EqualTo(BeamProblem.TooManyAttempts));
            Assert.That(End.Result.Message, Is.EqualTo("The receiver was stopped after too many attempts. Start it again for a new code. Nothing was changed."));
            Assert.That(End.Connections, Is.EqualTo(20));
            Assert.That(await BeamNet.Refuses(R.Endpoint), Is.True);
            Assert.That(R.Listener.CopyShownCode(), Is.Null);
        }

        [Test]
        public async Task FiveWrongProofs_EndTheStart_EachCountedOnce_AndNoAcceptForASecondAfterEach()
        {
            await using Rx R = new Rx().Started();
            string Right = R.Code;
            // a wrong code of the right form
            string Wrong = (Right[0] == 'A' ? "B" : "A") + Right.Substring(1);
            for (int i = 1; i <= 5; i++)
            {
                BeamResult Sent = await Tx.Run(Tx.To(R.Endpoint, Wrong, new ManualTime())).WaitAsync(Guard);
                Assert.That(Sent.Outcome, Is.EqualTo(BeamOutcome.Refused));
                Assert.That(Sent.Problem, Is.EqualTo(BeamProblem.CodeNotAccepted));
                Assert.That(Sent.Message, Is.EqualTo("The pairing code was not accepted. Check the code the receiver shows, then send again."));
                if (i == 5)
                {
                    break;
                }
                BeamListenerStatus S = await R.Until(S => S.FailedProofs == i && !S.Accepting, "failed proof " + i + " and no accept");
                Assert.That(S.State, Is.EqualTo(BeamListenerState.Listening));
                Assert.That(S.Paused, Is.True);
                // one connection each, counted once (and the early connection at the second's pause)
                Assert.That(S.Connections, Is.EqualTo(i + (i > 2 ? 1 : 0)), "one connection each, counted once");
                Assert.That(S.FailedProofsLeft, Is.EqualTo(5 - i));
                Assert.That(S.LastAttempt, Is.EqualTo(BeamProblem.CodeNotAccepted));
                Assert.That(S.Listens && S.CodeLive, Is.True, "the code is kept: a mistyped code can be typed again");
                Assert.That(R.Code, Is.EqualTo(Right));
                if (i == 2)
                {
                    // a connection during the pause waits in the system's queue: not accepted, not counted, until the second passed
                    using Socket Early = await BeamNet.Connect(R.Endpoint);
                    R.Time.Advance(TimeSpan.FromMilliseconds(999));
                    Assert.That(R.Status.Paused && !R.Status.Accepting && R.Status.Connections == 2, Is.True, Rx.Describe(R.Status));
                    R.Time.Advance(TimeSpan.FromMilliseconds(1));
                    await R.Until(S => S.Connections == 3 && S.State == BeamListenerState.Pairing, "the early connection's session");
                    Early.Shutdown(SocketShutdown.Send);
                    await BeamNet.ReadToEnd(Early);
                    await R.Until(S => S.State == BeamListenerState.Listening && S.Accepting, "listening again");
                    // a broken connection is no failed proof and needs no pause
                    Assert.That(R.Status.FailedProofs, Is.EqualTo(2));
                    Assert.That(R.Status.Paused, Is.False);
                    // counted once, as one connection
                    Assert.That(R.Status.Connections, Is.EqualTo(3));
                    continue;
                }
                R.Time.Advance(TimeSpan.FromSeconds(1));
                await R.Until(S => !S.Paused && S.Accepting, "accepting again");
            }
            BeamListenerStatus End = await R.Ended();
            Assert.That(End.State, Is.EqualTo(BeamListenerState.Failed));
            Assert.That(End.Result!.Problem, Is.EqualTo(BeamProblem.TooManyAttempts));
            Assert.That(End.FailedProofs, Is.EqualTo(5));
            Assert.That(End.Connections, Is.EqualTo(6));
            Assert.That(await BeamNet.Refuses(R.Endpoint), Is.True);
            Assert.That(R.Listener.CopyShownCode(), Is.Null);
            Assert.That(R.Judgments, Is.EqualTo(0));
        }

        [Test]
        public async Task AWrongProof_ThenTheRightCode_AfterThePause_Delivers()
        {
            await using Rx R = new Rx().Started();
            string Right = R.Code;
            string Wrong = Right.Substring(0, 13) + (Right[13] == '2' ? "3" : "2");
            Assert.That((await Tx.Run(Tx.To(R.Endpoint, Wrong, new ManualTime())).WaitAsync(Guard)).Problem, Is.EqualTo(BeamProblem.CodeNotAccepted));
            await R.Until(S => S.Paused && !S.Accepting, "the pause");
            R.Time.Advance(TimeSpan.FromSeconds(1));
            // typed the way a person may type it
            BeamResult Sent = await Tx.Run(Tx.To(R.Endpoint, Right.ToLowerInvariant().Replace("-", " "), new ManualTime(), Package(500))).WaitAsync(Guard);
            Assert.That(Sent.Completed, Is.True, Sent.ToString());
            Assert.That((await R.Ended()).State, Is.EqualTo(BeamListenerState.Completed));
            Assert.That(R.Status.FailedProofs, Is.EqualTo(1));
            Assert.That(R.Status.Connections, Is.EqualTo(2));
        }

        [Test]
        public async Task ABrokenOrPartialMessage_CountsAsAConnection_NeverAsAFailedProof_AndHoldsOnlyItsOwnSlot()
        {
            await using Rx R = new Rx().Started();
            // a frame of another type
            await Cut(R, Frame(BeamMessageType.Package, new byte[20]), 1);
            Assert.That(R.Status.LastAttempt, Is.EqualTo(BeamProblem.TransferFailed));
            // a Hello's length over its greatest
            byte[] Long = HelloFrame();
            BinaryPrimitives.WriteUInt32BigEndian(Long.AsSpan(1), 200);
            await Cut(R, Long, 2);
            // a partial Hello that waits: it holds the one session until the Hello's 10 seconds
            using Socket Slow = await BeamNet.Connect(R.Endpoint);
            await Slow.SendAsync(HelloFrame().Take(60).ToArray(), SocketFlags.None).WaitAsync(Guard);
            await R.Until(S => S.Connections == 3 && S.State == BeamListenerState.Pairing, "the slow session");
            // Pairing begins when the session is made, before it waits for the Hello with its 10 seconds
            await BeamNet.UntilArmed(R.Time, BeamProtocol.HelloTimeout, "the slow session's 10 seconds");
            // meanwhile another sender is told the receiver is busy, and counted
            BeamResult Busy = await Tx.Run(Tx.To(R.Endpoint, R.Code, new ManualTime())).WaitAsync(Guard);
            Assert.That(Busy.Outcome, Is.EqualTo(BeamOutcome.Refused));
            Assert.That(Busy.Problem, Is.EqualTo(BeamProblem.ReceiverBusy));
            Assert.That(Busy.Message, Is.EqualTo("The receiver is busy. Try again."));
            await R.Until(S => S.Connections == 4, "the busy one counted");
            Assert.That(R.Status.State, Is.EqualTo(BeamListenerState.Pairing), "the busy answer started no session");
            R.Time.Advance(TimeSpan.FromSeconds(10));
            BeamListenerStatus S = await R.Until(S => S.State == BeamListenerState.Listening, "the slow session's time limit");
            Assert.That(S.LastAttempt, Is.EqualTo(BeamProblem.TimedOut));
            Assert.That(S.FailedProofs, Is.EqualTo(0));
            Assert.That(S.Paused, Is.False);
            Assert.That(S.Connections, Is.EqualTo(4));
            Assert.That(await BeamNet.ReadToEnd(Slow), Is.Empty, "the slow connection was closed with nothing said");
            // stopped, the start ends: its port released, nothing of it left running, nothing judged or delivered
            IPEndPoint At = R.Endpoint;
            Task<BeamListenerStatus> Stopping = R.Listener.StopAsync();
            Assert.That(await BeamNet.Refuses(At), Is.True, "the port is released");
            BeamListenerStatus End = await Stopping.WaitAsync(Guard);
            Assert.That(End.State, Is.EqualTo(BeamListenerState.Cancelled));
            Assert.That(End.Listens || End.Accepting || End.CodeLive, Is.False);
            Assert.That(End.Connections, Is.EqualTo(4));
            Assert.That(End.FailedProofs, Is.EqualTo(0));
            Assert.That(R.Listener.TasksRunning, Is.EqualTo(0));
            Assert.That(R.Judgments, Is.EqualTo(0));
            Assert.That(R.Listener.TakeDelivered(), Is.Null);
        }

        [Test]
        public async Task AConnectionCutAtEveryByteOfTheHandshake_CountsOnce_AndTheStartListensAgain()
        {
            // every byte of the Hello's frame, then every byte of a proof's frame after a whole Hello
            byte[] Hello = HelloFrame();
            var Cuts = new List<byte[]>();
            for (int k = 0; k <= Hello.Length; k++)
            {
                Cuts.Add(Hello.Take(k).ToArray());
            }
            for (int k = 0; k < 5 + 32; k++)
            {
                Cuts.Add(Hello.Concat(Frame(BeamMessageType.SenderProof, new byte[32]).Take(k)).ToArray());
            }
            int Done = 0;
            while (Done < Cuts.Count)
            {
                await using Rx R = new Rx().Started();
                for (int n = 1; n <= 19 && Done < Cuts.Count; n++, Done++)
                {
                    await Cut(R, Cuts[Done], n);
                    Assert.That(R.Status.FailedProofs, Is.EqualTo(0), "cut " + Done);
                    Assert.That(R.Status.Paused, Is.False);
                }
                Assert.That(R.Judgments, Is.EqualTo(0));
            }
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(100)]
        [TestCase(5 + 1000 + 16 - 1)]
        public async Task AfterThePairing_ACutPackage_EndsTheStart_NeverListensAgain(int Bytes)
        {
            await using Rx R = new Rx().Started();
            using Socket Client = await BeamNet.Connect(R.Endpoint);
            var Connection = new BeamTcpConnection(Client);
            using var Peer = new RawPeer();
            await Peer.HandshakeAsSender(Connection, R.Code.Replace("-", ""));
            await R.UntilState(BeamListenerState.Receiving);
            byte[] Record = Frame(BeamMessageType.Package, new BeamRecords(Peer.Keys!.SenderRecordKey, Peer.Sid!).Seal(BeamMessageType.Package, Package(1000)));
            await Client.SendAsync(Record.Take(Bytes).ToArray(), SocketFlags.None).WaitAsync(Guard);
            Client.Shutdown(SocketShutdown.Send);
            BeamListenerStatus End = await R.Ended();
            Assert.That(End.State, Is.EqualTo(BeamListenerState.Failed));
            Assert.That(End.Result!.Problem, Is.EqualTo(BeamProblem.TransferFailed));
            Assert.That(R.Listener.TakeDelivered(), Is.Null);
            Assert.That(R.Judgments, Is.EqualTo(0));
            Assert.That(await BeamNet.Refuses(R.Endpoint), Is.True);
        }

        [Test]
        public async Task ASecondSender_DuringThePairing_IsBusy_AndAfterIt_FindsNoReceiver()
        {
            await using Rx R = new Rx().Started();
            string Code = R.Code;
            using Socket First = await BeamNet.Connect(R.Endpoint);
            var Connection = new BeamTcpConnection(First);
            using var Peer = new RawPeer();
            // the first is in its handshake
            var HelloSent = new BeamHello(new ushort[] { 1 }, Peer.Nonce, Peer.KeyPair.PublicKey);
            Peer.Hello = HelloSent;
            await RawPeer.Write(Connection, BeamMessageType.Hello, HelloSent.Write());
            Peer.Welcome = BeamWelcome.Parse((await RawPeer.Read(Connection)).Body);
            await R.UntilState(BeamListenerState.Pairing);
            BeamResult Second = await Tx.Run(Tx.To(R.Endpoint, Code, new ManualTime())).WaitAsync(Guard);
            Assert.That(Second.Problem, Is.EqualTo(BeamProblem.ReceiverBusy));
            // the first proves the code: the port closes at that moment
            byte[] T = BeamTranscript.Build(Peer.Hello, Peer.Welcome!)!;
            Peer.Sid = BeamTranscript.SessionId(T);
            Peer.Keys = BeamSessionKeys.Derive(BeamCrypto.CodeKey(System.Text.Encoding.ASCII.GetBytes(Code.Replace("-", "")), BeamCrypto.CodeSalt(T)), Peer.KeyPair.DeriveZ(Peer.Welcome!.PublicKey)!, Peer.Sid);
            await RawPeer.Write(Connection, BeamMessageType.SenderProof, BeamCrypto.SenderProof(Peer.Keys.SenderProofKey, Peer.Sid));
            Assert.That((await RawPeer.Read(Connection)).Type, Is.EqualTo(BeamMessageType.ReceiverProof));
            await R.UntilState(BeamListenerState.Receiving);
            BeamResult Third = await Tx.Run(Tx.To(R.Endpoint, Code, new ManualTime())).WaitAsync(Guard);
            Assert.That(Third.Problem, Is.EqualTo(BeamProblem.CouldNotConnect), "nothing listens after the pairing");
            Assert.That(R.Status.Connections, Is.EqualTo(2), "the third never reached the receiver");
            // and the first one's package is the one delivered
            await RawPeer.Write(Connection, BeamMessageType.Package, new BeamRecords(Peer.Keys.SenderRecordKey, Peer.Sid).Seal(BeamMessageType.Package, Package(77)));
            await RawPeer.Read(Connection);
            Assert.That((await R.Ended()).State, Is.EqualTo(BeamListenerState.Completed));
            using BeamReceived Delivered = R.Listener.TakeDelivered()!;
            Assert.That(Delivered.Package, Is.EqualTo(Package(77)));
        }

        [Test]
        public async Task SimultaneousConnections_RunOneSession_ServeAtMostTwenty_AndEndTheStart()
        {
            await using Rx R = new Rx().Started();
            int Welcomes = 0, Busy = 0;
            byte[] Hello = HelloFrame();
            async Task One()
            {
                Socket Client;
                try
                {
                    Client = await BeamNet.Connect(R.Endpoint);
                }
                catch (SocketException)
                {
                    // refused once the port closed: never served
                    return;
                }
                using (Client)
                {
                    try
                    {
                        await Client.SendAsync(Hello, SocketFlags.None);
                    }
                    catch (SocketException)
                    {
                        return;
                    }
                    byte[] Answer = await BeamNet.ReadToEnd(Client);
                    if (Answer.Length >= 1 && Answer[0] == (byte)BeamMessageType.Welcome)
                    {
                        Interlocked.Increment(ref Welcomes);
                    }
                    else if (Answer.SequenceEqual(new byte[] { 7, 0, 0, 0, 1, 2 }))
                    {
                        Interlocked.Increment(ref Busy);
                    }
                }
            }
            // the session's peer holds its connection until the test lets it go: the one session runs throughout
            using Socket Holder = await BeamNet.Connect(R.Endpoint);
            await Holder.SendAsync(Hello, SocketFlags.None).WaitAsync(Guard);
            await R.UntilState(BeamListenerState.Pairing);
            // thirty at once, then more at once until the cap closed the port: a system that refuses what its full backlog can't
            // hold (rather than letting the connection try again) still reaches the cap, never beyond it
            await Task.WhenAll(Enumerable.Range(0, 30).Select(_ => Task.Run(One))).WaitAsync(Guard);
            for (int Wave = 0; Wave < 20 && R.Status.Listens; Wave++)
            {
                await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => Task.Run(One))).WaitAsync(Guard);
            }
            BeamListenerStatus S = await R.Until(S => S.Connections == 20 && !S.Listens, "the cap");
            Assert.That(S.State, Is.EqualTo(BeamListenerState.Pairing), "still one session");
            Assert.That(Welcomes, Is.EqualTo(0), "no second session answered a Hello");
            Assert.That(Busy, Is.LessThanOrEqualTo(19));
            Holder.Shutdown(SocketShutdown.Send);
            await BeamNet.ReadToEnd(Holder);
            BeamListenerStatus End = await R.Ended();
            Assert.That(End.Result!.Problem, Is.EqualTo(BeamProblem.TooManyAttempts));
            Assert.That(End.Connections, Is.EqualTo(20));
            Assert.That(R.Listener.TasksRunning, Is.EqualTo(0));
        }

        [Test]
        public async Task TenMinutes_EndAListeningStart_NotOneMillisecondEarlier()
        {
            await using Rx R = new Rx().Started();
            IPEndPoint At = R.Endpoint;
            R.Time.Advance(TimeSpan.FromMinutes(10) - TimeSpan.FromMilliseconds(1));
            Assert.That(R.Status.State, Is.EqualTo(BeamListenerState.Listening));
            Assert.That(R.Status.TimeLeft(R.Time.GetUtcNow()), Is.EqualTo(TimeSpan.FromMilliseconds(1)));
            R.Time.Advance(TimeSpan.FromMilliseconds(1));
            BeamListenerStatus End = await R.Ended();
            Assert.That(End.State, Is.EqualTo(BeamListenerState.Expired));
            Assert.That(End.Result!.Problem, Is.EqualTo(BeamProblem.TimedOut));
            Assert.That(End.Result.Message, Is.EqualTo("The receiver stopped by itself after 10 minutes without a sender. Start it again for a new pairing code. Nothing was changed."));
            Assert.That(await BeamNet.Refuses(At), Is.True);
            Assert.That(R.Listener.CopyShownCode(), Is.Null);
            Assert.That(R.Time.ActiveTimers, Is.EqualTo(0));
        }

        [Test]
        public async Task TenMinutes_EndAHandshakeInProgress_TheSenderGetsNothingMore()
        {
            await using Rx R = new Rx().Started();
            R.Time.Advance(TimeSpan.FromMinutes(10) - TimeSpan.FromSeconds(5));
            using Socket Client = await BeamNet.Connect(R.Endpoint);
            var Connection = new BeamTcpConnection(Client);
            using var Peer = new RawPeer();
            await RawPeer.Write(Connection, BeamMessageType.Hello, new BeamHello(new ushort[] { 1 }, Peer.Nonce, Peer.KeyPair.PublicKey).Write());
            Assert.That((await RawPeer.Read(Connection)).Type, Is.EqualTo(BeamMessageType.Welcome));
            await R.UntilState(BeamListenerState.Pairing);
            R.Time.Advance(TimeSpan.FromSeconds(5));
            BeamListenerStatus End = await R.Ended();
            Assert.That(End.State, Is.EqualTo(BeamListenerState.Expired));
            Assert.That(await BeamNet.ReadToEnd(Client), Is.Empty, "closed, with nothing more said");
            Assert.That(R.Listener.TasksRunning, Is.EqualTo(0));
        }

        [Test]
        public async Task TenMinutes_NeverCutAPairedTransfer_WhichEndsByItsOwnLimits()
        {
            await using Rx R = new Rx().Started();
            R.Time.Advance(TimeSpan.FromMinutes(10) - TimeSpan.FromSeconds(5));
            using Socket Client = await BeamNet.Connect(R.Endpoint);
            var Connection = new BeamTcpConnection(Client);
            using var Peer = new RawPeer();
            await Peer.HandshakeAsSender(Connection, R.Code.Replace("-", ""));
            await R.UntilState(BeamListenerState.Receiving);
            Assert.That(R.Status.ExpiresAt, Is.Not.Null);
            R.Time.Advance(TimeSpan.FromSeconds(10));
            Assert.That(R.Status.State, Is.EqualTo(BeamListenerState.Receiving), "the 10 minutes were listening's");
            await RawPeer.Write(Connection, BeamMessageType.Package, new BeamRecords(Peer.Keys!.SenderRecordKey, Peer.Sid!).Seal(BeamMessageType.Package, Package(64)));
            (BeamMessageType Type, _) = await RawPeer.Read(Connection);
            Assert.That(Type, Is.EqualTo(BeamMessageType.Receipt));
            Assert.That((await R.Ended()).State, Is.EqualTo(BeamListenerState.Completed));

            // and a paired sender that sends nothing ends at the package's own limit (60 seconds, 15 without a byte), as Failed
            await using Rx Quiet = new Rx().Started();
            using Socket Q = await BeamNet.Connect(Quiet.Endpoint);
            using var QPeer = new RawPeer();
            await QPeer.HandshakeAsSender(new BeamTcpConnection(Q), Quiet.Code.Replace("-", ""));
            await Quiet.UntilState(BeamListenerState.Receiving);
            // Receiving begins at the right proof, before the session waits for the package with its 60 seconds
            await BeamNet.UntilArmed(Quiet.Time, BeamProtocol.PackageTimeout, "the package's 60 seconds");
            Quiet.Time.Advance(TimeSpan.FromSeconds(60));
            BeamListenerStatus End = await Quiet.Ended();
            Assert.That(End.State, Is.EqualTo(BeamListenerState.Failed));
            Assert.That(End.Result!.Problem, Is.EqualTo(BeamProblem.TimedOut));
        }
    }
}
