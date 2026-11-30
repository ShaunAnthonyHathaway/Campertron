using CampertronLibrary.function.Transfer.Beam;
using static CampertronUnitTests.function.Beam.BeamTesting;

namespace CampertronUnitTests.function.Beam
{
    // The protocol over a connection that misbehaves (v0.4.0's phase 21a; v0.4.0-beam.md §Transport): bytes one at a time, all at
    // once, cut at every byte, dropped, repeated, changed, appended, held back in either direction, and never more buffered than
    // the connection allows. The in-memory connection is a validation mechanism only: no socket, no address, no port.
    public class BeamTransportTests
    {
        private static Pair Vector()
        {
            var P = new Pair();
            P.SenderOptions = SenderVector(P.Time);
            P.ReceiverOptions = ReceiverVector(P.Time);
            return P;
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(7)]
        [TestCase(64)]
        public async Task ReadsOfAnyLength_GiveTheSameExchange_ByteForByte(int MostARead)
        {
            Pair P = Vector();
            P.Link.ToReceiver.MaxRead = MostARead;
            P.Link.ToSender.MaxRead = MostARead;
            (BeamResult Sent, BeamReceived Got) = await P.Run();
            Assert.That(Sent.Completed && Got.Completed, Is.True);
            Assert.That(P.Link.ToReceiver.Written, Is.EqualTo(BeamVectors.ToReceiver));
            Assert.That(P.Link.ToSender.Written, Is.EqualTo(BeamVectors.ToSender));
            Assert.That(Got.Package, Is.EqualTo(BeamVectors.Package));
        }

        [Test]
        public async Task AReceiverAlone_AnswersTheVectorsSender_AndASenderAloneTheVectorsReceiver_AllBytesAtOnce()
        {
            // everything the vector's sender ever sends, written before the receiver reads a byte
            var Link = new BeamLink();
            Link.ToReceiver.Capacity = 65_536;
            await Link.Sender.WriteAsync(BeamVectors.ToReceiver, default);
            var Receiver = new BeamReceiver(Link.Receiver, BeamVectors.Code, (B, T) => BeamReceiptCode.Received, ReceiverVector());
            BeamReceived Got = await Receiver.RunAsync().WaitAsync(Guard);
            Assert.That(Got.Completed, Is.True);
            Assert.That(Got.Package, Is.EqualTo(BeamVectors.Package));
            Assert.That(Link.ToSender.Written, Is.EqualTo(BeamVectors.ToSender));

            // and the other way: a sender against the receiver's recorded bytes
            Link = new BeamLink();
            Link.ToSender.Capacity = 65_536;
            await Link.Receiver.WriteAsync(BeamVectors.ToSender, default);
            var Sender = new BeamSender(Link.Sender, BeamVectors.EnteredCode, (T, L) => BeamVectors.Package, SenderVector());
            BeamResult Sent = await Sender.RunAsync().WaitAsync(Guard);
            Assert.That(Sent.Completed, Is.True);
            Assert.That(Link.ToReceiver.Written, Is.EqualTo(BeamVectors.ToReceiver));

            // a recorded exchange replayed to a receiver with its own new nonce and key fails its proof: one failed attempt
            Link = new BeamLink();
            Link.ToReceiver.Capacity = 65_536;
            await Link.Sender.WriteAsync(BeamVectors.ToReceiver, default);
            Receiver = new BeamReceiver(Link.Receiver, BeamVectors.Code, (B, T) => BeamReceiptCode.Received);
            Got = await Receiver.RunAsync().WaitAsync(Guard);
            Assert.That(Got.Outcome, Is.EqualTo(BeamOutcome.Refused));
            Assert.That(Got.FailedProof, Is.True);
            Assert.That(Got.Package, Is.Null);
        }

        [Test]
        public async Task TheStreamEndingAtAnyByte_InEitherDirection_NeverCompletesASender_AndDeliversOnlyAnAuthenticatedPackage()
        {
            var Cuts = new List<(bool ToReceiver, int At)>();
            Cuts.AddRange(Enumerable.Range(0, BeamVectors.ToReceiver.Length).Select(At => (true, At)));
            Cuts.AddRange(Enumerable.Range(0, BeamVectors.ToSender.Length).Select(At => (false, At)));
            var Problems = new System.Collections.Concurrent.ConcurrentBag<string>();
            await Parallel.ForEachAsync(Cuts, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(2, Environment.ProcessorCount) }, async (Cut, _) =>
            {
                Pair P = Vector();
                (Cut.ToReceiver ? P.Link.ToReceiver : P.Link.ToSender).CutAt = Cut.At;
                (BeamResult Sent, BeamReceived Got) = await P.Run();
                string Where = (Cut.ToReceiver ? "to the receiver at " : "to the sender at ") + Cut.At;
                if (Sent.Completed)
                {
                    Problems.Add("the sender completed: " + Where);
                }
                // a receiver completes only once it has the whole package: a cut of its own receipt on the way to the sender
                bool MayComplete = !Cut.ToReceiver && Cut.At >= BeamSessionTests.ReceiptAt;
                if (Got.Completed != MayComplete)
                {
                    Problems.Add("the receiver's completion: " + Where);
                }
                if (!Got.Completed && (Got.Package != null || P.Judgments != 0))
                {
                    Problems.Add("a package was released: " + Where);
                }
                if (P.Time.ActiveTimers != 0 || !BeamStates.IsEnd(P.Sender!.State) || !BeamStates.IsEnd(P.Receiver!.State))
                {
                    Problems.Add("something was left running: " + Where);
                }
            });
            Assert.That(Problems, Is.Empty);
            Assert.That(Cuts, Has.Count.EqualTo(BeamVectors.ToReceiver.Length + BeamVectors.ToSender.Length));
        }

        // the first, a middle and the last byte of each of the six messages
        private static IEnumerable<(bool ToReceiver, int At, bool LastMessage)> Places()
        {
            (bool ToReceiver, int Start, int Length, bool Last)[] Messages =
            {
                (true, BeamSessionTests.HelloAt, 121, false), (true, BeamSessionTests.SenderProofAt, 37, false), (true, BeamSessionTests.PackageAt, BeamVectors.ToReceiver.Length - BeamSessionTests.PackageAt, true),
                (false, BeamSessionTests.WelcomeAt, 108, false), (false, BeamSessionTests.ReceiverProofAt, 37, false), (false, BeamSessionTests.ReceiptAt, 54, true)
            };
            foreach ((bool ToReceiver, int Start, int Length, bool Last) in Messages)
            {
                yield return (ToReceiver, Start, Last);
                yield return (ToReceiver, Start + Length / 2, Last);
                yield return (ToReceiver, Start + Length - 1, Last);
            }
        }

        [TestCase("dropped")]
        [TestCase("repeated")]
        [TestCase("changed")]
        [TestCase("followed by another")]
        public async Task AByte_DroppedRepeatedChangedOrFollowedByAnother_AnywhereInAMessage_NeverCompletesTheSender(string How)
        {
            foreach ((bool ToReceiver, int At, bool LastMessage) in Places())
            {
                Pair P = Vector();
                BeamPipe Pipe = ToReceiver ? P.Link.ToReceiver : P.Link.ToSender;
                int LastByte = (ToReceiver ? BeamVectors.ToReceiver.Length : BeamVectors.ToSender.Length) - 1;
                Pipe.Change = (Offset, Value) => Offset != At ? new[] { Value } : How switch
                {
                    "dropped" => Array.Empty<byte>(),
                    "repeated" => new[] { Value, Value },
                    "changed" => new[] { (byte)(Value ^ 0x40) },
                    _ => new[] { Value, (byte)0x5A }
                };
                (BeamResult Sent, BeamReceived Got) = await P.Run();
                string Where = How + (ToReceiver ? " to the receiver at " : " to the sender at ") + At;
                // a byte after the very last byte of a direction comes after its last message: it is never read
                bool AfterTheEnd = At == LastByte && (How == "repeated" || How == "followed by another");
                if (AfterTheEnd)
                {
                    Assert.That(Sent.Completed && Got.Completed, Is.True, Where);
                    Assert.That(Pipe.Unread, Is.LessThanOrEqualTo(1), Where);
                }
                else
                {
                    Assert.That(Sent.Completed, Is.False, Where);
                    // the receiver keeps its authenticated package only when nothing but its receipt was disturbed: a change of
                    // the receipt, or a byte put in after its proof's last byte (which the sender reads as the receipt's start)
                    bool OnlyTheReceipt = !ToReceiver && (LastMessage || (At == BeamSessionTests.ReceiptAt - 1 && (How == "repeated" || How == "followed by another")));
                    Assert.That(Got.Completed, Is.EqualTo(OnlyTheReceipt), Where);
                    if (!Got.Completed)
                    {
                        Assert.That(P.Judgments, Is.EqualTo(0), Where);
                    }
                }
                Assert.That(P.Time.ActiveTimers, Is.EqualTo(0), Where);
                Assert.That(BeamStates.IsEnd(P.Sender!.State) && BeamStates.IsEnd(P.Receiver!.State), Is.True, Where);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task ADirectionThatDeliversNothing_EndsBothSidesByTheirTimeLimits_NoDeadlock(bool ToReceiver)
        {
            var P = new Pair();
            (ToReceiver ? P.Link.ToReceiver : P.Link.ToSender).SetBlocked(true);
            (BeamResult Sent, BeamReceived Got) = await P.Run();
            Assert.That(Sent.Completed || Got.Completed, Is.False);
            Assert.That(new[] { Sent.Outcome, Got.Outcome }, Has.Some.EqualTo(BeamOutcome.Expired));
            Assert.That(new[] { Sent.Outcome, Got.Outcome }, Is.All.EqualTo(BeamOutcome.Expired).Or.EqualTo(BeamOutcome.Failed));
            Assert.That(P.Time.ActiveTimers, Is.EqualTo(0));
            Assert.That(P.Builds + P.Judgments, Is.EqualTo(0));
        }

        [Test]
        public async Task AConnectionThatBuffersLittle_StillCarriesAPackage_AndNeverHoldsMoreThanItAllows()
        {
            var P = new Pair { PackageBytes = Package(40_000) };
            P.Link.ToReceiver.Capacity = 61;
            P.Link.ToSender.Capacity = 17;
            P.Link.ToReceiver.MaxRead = 13;
            (BeamResult Sent, BeamReceived Got) = await P.Run();
            Assert.That(Sent.Completed && Got.Completed, Is.True);
            Assert.That(Got.Package, Is.EqualTo(Package(40_000)));
            Assert.That(P.Link.ToReceiver.MostBuffered, Is.LessThanOrEqualTo(61));
            Assert.That(P.Link.ToSender.MostBuffered, Is.LessThanOrEqualTo(17));
            Assert.That(P.Link.ToReceiver.Unread + P.Link.ToSender.Unread, Is.EqualTo(0));
        }

        [Test]
        public async Task TheFrameReader_FillsExactly_StopsAtTheEnd_AndRefusesAReadThatReturnsTooMuch()
        {
            var Link = new BeamLink();
            Link.ToReceiver.MaxRead = 2;
            await Link.Sender.WriteAsync(new byte[] { 5, 0, 0, 1, 2, 9, 8, 7 }, default);
            (BeamMessageType Type, uint Length)? Header = await BeamFrames.ReadHeaderAsync(Link.Receiver, default);
            Assert.That(Header!.Value.Type, Is.EqualTo(BeamMessageType.Package));
            Assert.That(Header.Value.Length, Is.EqualTo(258u), "a 4-byte big-endian length");
            byte[] Three = new byte[3];
            Assert.That(await BeamFrames.ReadExactAsync(Link.Receiver, Three, default), Is.True);
            Assert.That(Three, Is.EqualTo(new byte[] { 9, 8, 7 }));
            Link.Sender.Close();
            Assert.That(await BeamFrames.ReadExactAsync(Link.Receiver, new byte[1], default), Is.False, "the end of the peer's bytes");
            Assert.That(await BeamFrames.ReadHeaderAsync(Link.Receiver, default), Is.Null);
            // a frame is its type, its length and its body
            var Other = new BeamLink();
            await BeamFrames.WriteAsync(Other.Sender, BeamMessageType.Refusal, new byte[] { 3 }, default);
            Assert.That(Other.ToReceiver.Written, Is.EqualTo(new byte[] { 7, 0, 0, 0, 1, 3 }));
            // a connection that claims more bytes than the buffer holds is not believed
            Assert.That(await BeamFrames.ReadExactAsync(new Lying(), new byte[4], default), Is.False);
            // a cancelled read ends as cancelled
            using var Cancel = new CancellationTokenSource();
            Task<bool> Waiting = BeamFrames.ReadExactAsync(new BeamLink().Receiver, new byte[1], Cancel.Token);
            Cancel.Cancel();
            Assert.ThrowsAsync(Is.InstanceOf<OperationCanceledException>(), async () => await Waiting.WaitAsync(Guard));
        }

        private sealed class Lying : BeamConnection
        {
            internal override ValueTask<int> ReadAsync(Memory<byte> Buffer, CancellationToken Cancel) => ValueTask.FromResult(Buffer.Length + 1);
            internal override ValueTask WriteAsync(ReadOnlyMemory<byte> Bytes, CancellationToken Cancel) => ValueTask.CompletedTask;
            internal override void Close()
            {
            }
        }
    }
}
