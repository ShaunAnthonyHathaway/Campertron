using System.Net;
using System.Net.Sockets;
using CampertronLibrary.function.Transfer.Beam;
using CampertronLibrary.function.Transfer.Beam.Network;
using static CampertronUnitTests.function.Beam.BeamTesting;
using static CampertronUnitTests.function.Beam.Network.BeamListenerPolicyTests;

namespace CampertronUnitTests.function.Beam.Network
{
    // Whole beams on loopback (v0.4.0's phase 21b; v0.4.0-beam.md §One transfer, one use, §The package in a session): the
    // production sender and listener with the core's sessions between them, synthetic packages only. A delivery hands the
    // package to the host and applies nothing; the receipt is the sender's only answer.
    public class BeamLoopbackTests
    {
        // a canary text in every package of these tests: it must never be in a sentence, a status or an exception
        private static readonly byte[] Canary = System.Text.Encoding.ASCII.GetBytes("CANARY-PACKAGE-TEXT-7f3a");

        private static byte[] CanaryPackage(int Length)
        {
            byte[] Bytes = Package(Length);
            Canary.CopyTo(Bytes, 0);
            return Bytes;
        }

        [Test]
        public async Task TheRightCode_DeliversTheOnePackage_OverIPv4_AndTheReceiptMatchesIt()
        {
            await using Rx R = new Rx().Started();
            string Code = R.Code;
            byte[] Sent = CanaryPackage(4096);
            BeamResult Result = await Tx.Run(Tx.To(R.Endpoint, Code, new ManualTime(), Sent)).WaitAsync(Guard);
            Assert.That(Result.Completed, Is.True, Result.ToString());
            Assert.That(Result.Message, Is.EqualTo("The receiver has the settings. They are applied only if the person at the receiver confirms them there."));
            BeamListenerStatus End = await R.Ended();
            Assert.That(End.State, Is.EqualTo(BeamListenerState.Completed));
            Assert.That(End.Result!.Message, Is.EqualTo("The settings arrived. Nothing is changed until you look at them and confirm."));
            // a stop after the delivery changes nothing
            Assert.That((await R.Listener.StopAsync().WaitAsync(Guard)).State, Is.EqualTo(BeamListenerState.Completed));
            Assert.That(R.Judgments, Is.EqualTo(1));
            Assert.That(R.Judged, Is.EqualTo(Sent));
            Assert.That(R.JudgedKeyText, Does.Match("^[0-9a-f]{64}$"), "the package key for the host's judge, for one call");
            using (BeamReceived Delivered = R.Listener.TakeDelivered()!)
            {
                Assert.That(Delivered.Package, Is.EqualTo(Sent));
            }
            Assert.That(R.Listener.TakeDelivered(), Is.Null, "taken once");
            // the code is used up and the port closed; nothing is left running
            Assert.That(R.Listener.CopyShownCode(), Is.Null);
            Assert.That(await BeamNet.Refuses(R.Endpoint), Is.True);
            Assert.That(R.Listener.TasksRunning, Is.EqualTo(0));
            Assert.That(End.Connections, Is.EqualTo(1));
            // the same code at a new start of the same port is no code there: every start makes its own
            await using Rx Next = new Rx(Port: End.Port).Started();
            Assert.That(Next.Code, Is.Not.EqualTo(Code));
            BeamResult Again = await Tx.Run(Tx.To(Next.Endpoint, Code, new ManualTime())).WaitAsync(Guard);
            Assert.That(Again.Problem, Is.EqualTo(BeamProblem.CodeNotAccepted));
        }

        [Test]
        public async Task TwoSendersAtOnce_OneDelivers_TheOtherIsTurnedAway_AndOnePackageIsJudged()
        {
            await using Rx R = new Rx().Started();
            string Code = R.Code;
            BeamResult[] Results = await Task.WhenAll(Tx.Run(Tx.To(R.Endpoint, Code, new ManualTime(), Package(111))), Tx.Run(Tx.To(R.Endpoint, Code, new ManualTime(), Package(222)))).WaitAsync(Guard);
            Assert.That(Results.Count(X => X.Completed), Is.EqualTo(1), string.Join(", ", Results.Select(X => X.ToString())));
            BeamResult Other = Results.Single(X => !X.Completed);
            // busy during the first's handshake; no receiver after its pairing; or its busy answer ended by the start's end
            Assert.That(Other.Problem, Is.AnyOf(BeamProblem.ReceiverBusy, BeamProblem.CouldNotConnect, BeamProblem.TransferFailed));
            BeamListenerStatus End = await R.Ended();
            Assert.That(End.State, Is.EqualTo(BeamListenerState.Completed));
            Assert.That(End.Connections, Is.InRange(1, 2));
            Assert.That(End.FailedProofs, Is.EqualTo(0));
            Assert.That(R.Judgments, Is.EqualTo(1));
            using BeamReceived Delivered = R.Listener.TakeDelivered()!;
            Assert.That(Delivered.Package, Is.EqualTo(Package(111)).Or.EqualTo(Package(222)));
        }

        [Test]
        public async Task OverIPv6Loopback_TheSameBeam()
        {
            BeamNet.RequireIPv6();
            await using Rx R = new Rx(new[] { BeamNet.V6 }).Started();
            Assert.That(R.Endpoint.Address, Is.EqualTo(IPAddress.IPv6Loopback));
            BeamResult Result = await Tx.Run(Tx.To(R.Endpoint, R.Code, new ManualTime(), Package(300))).WaitAsync(Guard);
            Assert.That(Result.Completed, Is.True, Result.ToString());
            Assert.That((await R.Ended()).State, Is.EqualTo(BeamListenerState.Completed));
        }

        [Test]
        public async Task TheGreatestPackage_IsDelivered_AndALowerLimitIsTheSendersLimit()
        {
            await using (Rx R = new Rx().Started())
            {
                byte[] Greatest = CanaryPackage(BeamProtocol.MaxPackageBytes);
                BeamResult Result = await Tx.Run(Tx.To(R.Endpoint, R.Code, new ManualTime(), Greatest)).WaitAsync(Guard);
                Assert.That(Result.Completed, Is.True, Result.ToString());
                using BeamReceived Delivered = (await R.Ended()).State == BeamListenerState.Completed ? R.Listener.TakeDelivered()! : null!;
                Assert.That(Delivered.Package!.Length, Is.EqualTo(1_048_576));
                Assert.That(Delivered.Package, Is.EqualTo(Greatest));
            }
            // a receiver that takes less: one byte more is never sent; after the pairing the receiver can't go back
            await using (Rx Small = new Rx(PackageLimit: 1000).Started())
            {
                BeamResult Result = await Tx.Run(Tx.To(Small.Endpoint, Small.Code, new ManualTime(), Package(1001))).WaitAsync(Guard);
                Assert.That(Result.Problem, Is.EqualTo(BeamProblem.PackageTooLarge));
                BeamListenerStatus End = await Small.Ended();
                Assert.That(End.State, Is.EqualTo(BeamListenerState.Failed));
                Assert.That(Small.Judgments, Is.EqualTo(0));
            }
        }

        [Test]
        public async Task ADeclaredLengthOverTheLimit_IsRefusedBeforeItIsRead_NothingLargeIsAllocated()
        {
            await using Rx R = new Rx().Started();
            using Socket Client = await BeamNet.Connect(R.Endpoint);
            var Connection = new BeamTcpConnection(Client);
            using var Peer = new RawPeer();
            await Peer.HandshakeAsSender(Connection, R.Code.Replace("-", ""));
            await R.UntilState(BeamListenerState.Receiving);
            long Before = GC.GetTotalAllocatedBytes(true);
            // the greatest length a header can say, and not one byte of its body
            await Client.SendAsync(new byte[] { 5, 0xff, 0xff, 0xff, 0xff }, SocketFlags.None).WaitAsync(Guard);
            BeamListenerStatus End = await R.Ended();
            long Allocated = GC.GetTotalAllocatedBytes(true) - Before;
            Assert.That(End.State, Is.EqualTo(BeamListenerState.Failed));
            Assert.That(End.Result!.Problem, Is.EqualTo(BeamProblem.TransferFailed));
            Assert.That(Allocated, Is.LessThan(16L * 1024 * 1024), "refused from its header, before any body");
            Assert.That(await BeamNet.ReadToEnd(Client), Is.Empty);
        }

        [TestCase(0)]
        [TestCase(16)]
        public async Task AnEmptyPackage_IsRefused(int Declared)
        {
            await using Rx R = new Rx().Started();
            using Socket Client = await BeamNet.Connect(R.Endpoint);
            var Connection = new BeamTcpConnection(Client);
            using var Peer = new RawPeer();
            await Peer.HandshakeAsSender(Connection, R.Code.Replace("-", ""));
            await Client.SendAsync(Frame(BeamMessageType.Package, new byte[Declared]), SocketFlags.None).WaitAsync(Guard);
            Assert.That((await R.Ended()).State, Is.EqualTo(BeamListenerState.Failed));
            Assert.That(R.Judgments, Is.EqualTo(0));
            // and the production sender never sends one
            await using Rx Other = new Rx().Started();
            BeamResult Result = await Tx.Run(Tx.To(Other.Endpoint, Other.Code, new ManualTime(), Array.Empty<byte>())).WaitAsync(Guard);
            Assert.That(Result.Completed, Is.False);
            Assert.That(Other.Judgments, Is.EqualTo(0));
        }

        [Test]
        public async Task ASecondPackage_IsNeverRead_TheFirstIsTheOneDelivered()
        {
            await using Rx R = new Rx().Started();
            using Socket Client = await BeamNet.Connect(R.Endpoint);
            var Connection = new BeamTcpConnection(Client);
            using var Peer = new RawPeer();
            await Peer.HandshakeAsSender(Connection, R.Code.Replace("-", ""));
            var Records = new BeamRecords(Peer.Keys!.SenderRecordKey, Peer.Sid!);
            byte[] First = Frame(BeamMessageType.Package, Records.Seal(BeamMessageType.Package, Package(50)));
            byte[] Second = Frame(BeamMessageType.Package, new BeamRecords(Peer.Keys.SenderRecordKey, Peer.Sid!).Seal(BeamMessageType.Package, Package(60)));
            // both at once: the receiver reads exactly one message
            await Client.SendAsync(First.Concat(Second).ToArray(), SocketFlags.None).WaitAsync(Guard);
            Assert.That((await R.Ended()).State, Is.EqualTo(BeamListenerState.Completed));
            Assert.That(R.Judgments, Is.EqualTo(1));
            using BeamReceived Delivered = R.Listener.TakeDelivered()!;
            Assert.That(Delivered.Package, Is.EqualTo(Package(50)));
        }

        [TestCase("PackageRefused")]
        [TestCase("PackageNewer")]
        public async Task APackageTheHostRefuses_IsRefusedOnBothSides_AndNothingIsKept(string Refusal)
        {
            await using Rx R = new Rx().Started();
            R.Receipt = Enum.Parse<BeamReceiptCode>(Refusal);
            BeamResult Result = await Tx.Run(Tx.To(R.Endpoint, R.Code, new ManualTime(), CanaryPackage(100))).WaitAsync(Guard);
            Assert.That(Result.Outcome, Is.EqualTo(BeamOutcome.Refused));
            Assert.That(Result.Problem, Is.EqualTo(Enum.Parse<BeamProblem>(Refusal)));
            BeamListenerStatus End = await R.Ended();
            Assert.That(End.State, Is.EqualTo(BeamListenerState.Refused));
            Assert.That(End.Result!.Problem, Is.EqualTo(Enum.Parse<BeamProblem>(Refusal)));
            Assert.That(R.Listener.TakeDelivered(), Is.Null);
        }

        [Test]
        public async Task OneByteAtATime_OrAllAtOnce_ThroughARelay_TheSameBeam()
        {
            foreach (int Piece in new[] { 1, 65_536 })
            {
                await using Rx R = new Rx().Started();
                await using Relay Relay = new Relay(R.Endpoint) { Piece = Piece }.Started();
                byte[] Sent = Package(2000);
                BeamResult Result = await Tx.Run(Tx.To(Relay.Endpoint, R.Code, new ManualTime(), Sent)).WaitAsync(Guard);
                Assert.That(Result.Completed, Is.True, Piece + ": " + Result);
                using BeamReceived Delivered = (await R.Ended()).State == BeamListenerState.Completed ? R.Listener.TakeDelivered()! : null!;
                Assert.That(Delivered.Package, Is.EqualTo(Sent));
                // the frames on the wire: the Hello, the proof and the package's record to the receiver; the Welcome, the
                // receiver's proof and the receipt back
                byte[] Forward = Relay.Received(true);
                Assert.That(Forward.Length, Is.EqualTo(121 + 37 + 5 + 2000 + 16));
                Assert.That(new[] { Forward[0], Forward[121], Forward[158] }, Is.EqualTo(new byte[] { 1, 3, 5 }));
                byte[] Back = Relay.Received(false);
                Assert.That(Back.Length, Is.EqualTo(108 + 37 + 54));
                Assert.That(new[] { Back[0], Back[108], Back[145] }, Is.EqualTo(new byte[] { 2, 4, 6 }));
                // the package's text is never on the wire in the clear
                Assert.That(Contains(Forward, Sent.Take(32).ToArray()), Is.False);
            }
        }

        [Test]
        public async Task AByteChangedOnTheWire_NeverDeliversAnything_AndAChangedProofIsOneFailedProof()
        {
            // the Hello's key, the sender's proof, the package's record; then the Welcome's nonce (another transcript: the proof
            // fails), the Welcome's key (no point on the curve: the sender refuses the Welcome itself) and the receiver's proof
            foreach ((bool Forward, long At, bool FailedProof) in new[] { (true, 120L, false), (true, 121 + 10L, true), (true, 158 + 20L, false), (false, 20L, true), (false, 50L, false), (false, 108 + 10L, false) })
            {
                await using Rx R = new Rx().Started();
                await using Relay Relay = new Relay(R.Endpoint) { Change = (F, O, B) => F == Forward && O == At ? (byte)(B ^ 0x40) : B }.Started();
                BeamResult Result = await Tx.Run(Tx.To(Relay.Endpoint, R.Code, new ManualTime(), CanaryPackage(500))).WaitAsync(Guard);
                string Where = (Forward ? "to the receiver " : "to the sender ") + At;
                Assert.That(Result.Completed, Is.False, Where);
                if (FailedProof)
                {
                    Assert.That(Result.Problem, Is.EqualTo(BeamProblem.CodeNotAccepted), Where);
                    BeamListenerStatus S = await R.Until(S => S.FailedProofs == 1, "one failed proof");
                    Assert.That(S.State, Is.EqualTo(BeamListenerState.Listening), Where);
                }
                else if (Forward && At > 158)
                {
                    // the package's record after the pairing: the start fails and delivers nothing
                    Assert.That((await R.Ended()).State, Is.EqualTo(BeamListenerState.Failed), Where);
                }
                else
                {
                    await R.Until(S => S.Ended || (S.State == BeamListenerState.Listening && S.Connections == 1), "the attempt's end");
                }
                Assert.That(R.Judgments, Is.EqualTo(0), Where);
                Assert.That(R.Listener.TakeDelivered(), Is.Null, Where);
            }
        }

        [Test]
        public async Task NoSentence_StatusOrException_HoldsTheCode_TheKeyOrThePackage()
        {
            var Texts = new List<string>();
            await using (Rx R = new Rx().Started())
            {
                string Code = R.Code;
                string Wrong = (Code[0] == 'A' ? "B" : "A") + Code.Substring(1);
                Texts.Add((await Tx.Run(Tx.To(R.Endpoint, Wrong, new ManualTime())).WaitAsync(Guard)).Message);
                Texts.Add(Rx.Describe(R.Status));
                Texts.Add(R.Status.ToString());
                // the pause begins when the receiver's session has ended, a moment after the sender's answer
                await R.Until(S => S.FailedProofs == 1 && S.Paused, "the pause after the wrong proof");
                R.Time.Advance(TimeSpan.FromSeconds(1));
                await R.Until(S => !S.Paused, "the pause's end");
                BeamResult Done = await Tx.Run(Tx.To(R.Endpoint, Code, new ManualTime(), CanaryPackage(200))).WaitAsync(Guard);
                Texts.Add(Done.Message);
                Texts.Add(Done.ToString());
                BeamListenerStatus End = await R.Ended();
                Texts.Add(End.Result!.Message);
                Texts.Add(End.ToString());
                foreach (string Text in Texts)
                {
                    Assert.That(Text, Does.Not.Contain(Code).And.Not.Contain(Code.Replace("-", "")).And.Not.Contain(Wrong.Replace("-", "")));
                    Assert.That(Text, Does.Not.Contain("CANARY"));
                    Assert.That(Text, Does.Not.Contain(R.JudgedKeyText!));
                    Assert.That(Text, Does.Not.Contain("127.0.0.1").And.Not.Contain(":" + End.Port));
                }
            }
        }

        private static bool Contains(byte[] Haystack, byte[] Needle)
        {
            for (int i = 0; i + Needle.Length <= Haystack.Length; i++)
            {
                if (Haystack.AsSpan(i, Needle.Length).SequenceEqual(Needle))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
