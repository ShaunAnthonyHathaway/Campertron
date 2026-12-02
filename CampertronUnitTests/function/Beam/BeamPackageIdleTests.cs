using System.Buffers.Binary;
using CampertronLibrary.function.Transfer.Beam;
using static CampertronUnitTests.function.Beam.BeamTesting;

namespace CampertronUnitTests.function.Beam
{
    // The package's record at the receiver (PT3's F-02; v0.4.0-beam.md §Limits: "60 seconds in all, 15 without a byte"): after a
    // right pairing, every read of the record, from its first byte (the 5-byte header's first) to its last, must bring a byte
    // within 15 seconds; a byte that comes starts the 15 seconds again but never moves the 60, so a sender that drips bytes is
    // still cut at 60. Before PT3's correction the header was read under the 60 seconds alone: a stall inside it lasted 60.
    // Deterministic: a clock the test moves (ManualTime), an in-memory connection and a raw sender that paired rightly; the
    // receiver's own limits only. Synthetic bytes; nothing is applied or written.
    public class BeamPackageIdleTests
    {
        private static readonly TimeSpan Idle = TimeSpan.FromSeconds(15);
        private static readonly TimeSpan Whole = TimeSpan.FromSeconds(60);

        private sealed class Scene : IDisposable
        {
            internal readonly ManualTime Time = new ManualTime();
            internal readonly BeamLink Link = new BeamLink();
            internal readonly RawPeer Raw = new RawPeer();
            internal readonly CancellationTokenSource Cancel = new CancellationTokenSource();
            internal int Judgments;
            internal BeamReceiver Receiver = null!;
            internal Task<BeamReceived> Run = null!;
            internal byte[] Frame = Array.Empty<byte>();

            // a receiver that paired with the raw sender; the package's step has begun when this returns (its reader waits)
            internal static async Task<Scene> Paired(int BodyLength = 500)
            {
                var S = new Scene();
                S.Receiver = new BeamReceiver(S.Link.Receiver, BeamVectors.Code, (B, T) => { Interlocked.Increment(ref S.Judgments); return BeamReceiptCode.Received; }, new BeamOptions { Time = S.Time });
                S.Run = S.Receiver.RunAsync(S.Cancel.Token);
                await S.Raw.HandshakeAsSender(S.Link.Sender);
                byte[] Record = BeamCrypto.Seal(S.Raw.Keys!.SenderRecordKey, 0, BeamMessageType.Package, S.Raw.Sid!, Package(BodyLength));
                S.Frame = new byte[BeamProtocol.FrameHeaderBytes + Record.Length];
                S.Frame[0] = (byte)BeamMessageType.Package;
                BinaryPrimitives.WriteUInt32BigEndian(S.Frame.AsSpan(1), (uint)Record.Length);
                Record.CopyTo(S.Frame, BeamProtocol.FrameHeaderBytes);
                await S.Starved();
                Assert.That(S.Receiver.State, Is.EqualTo(BeamReceiverState.ReceiverProofSent), "the package's step");
                Assert.That(S.Time.HasTimerDueIn(Whole), Is.True, "the record's 60 seconds in all are armed");
                Assert.That(S.Time.HasTimerDueIn(Idle), Is.True, "and its 15 seconds without a byte, before its first byte");
                return S;
            }

            internal Task Starved() => Link.Until(() => Link.ToReceiver.Starved).WaitAsync(Guard);

            // the frame's bytes From to To (exclusive), as one write, then until the receiver waits again
            internal async Task Send(int From, int To)
            {
                await Link.Sender.WriteAsync(Frame.AsMemory(From, To - From), default).AsTask().WaitAsync(Guard);
                await Starved();
            }

            // the clock moves By; the receiver has not ended
            internal void Still(TimeSpan By, string Why)
            {
                Time.Advance(By);
                Assert.That(Run.IsCompleted, Is.False, Why);
            }

            internal async Task<BeamReceived> Ended(BeamOutcome Expected, string Why)
            {
                BeamReceived Got = await Run.WaitAsync(Guard);
                Assert.That(Got.Outcome, Is.EqualTo(Expected), Why);
                Assert.That(Got.Package, Is.Null, "nothing arrived");
                Assert.That(Judgments, Is.Zero, "nothing was judged");
                Assert.That(Time.ActiveTimers, Is.Zero, "no time limit left running");
                Assert.That(Link.Receiver.Closes, Is.GreaterThanOrEqualTo(1), "the connection was closed");
                Assert.That(BeamStates.IsEnd(Receiver.State), Is.True);
                return Got;
            }

            public void Dispose()
            {
                Receiver?.Dispose();
                Raw.Dispose();
                Cancel.Dispose();
            }
        }

        // 0: no byte of the header; 1 to 4: a stall after that byte of the header; 5: the whole header and no byte of the body;
        // 205: the header and 200 bytes of the body. Each is cut 15 seconds after its last byte, not one tick before
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(205)]
        public async Task AStallAnywhereInThePackagesRecord_IsCut15SecondsAfterItsLastByte(int Sent)
        {
            using Scene S = await Scene.Paired();
            if (Sent > 0)
            {
                S.Still(TimeSpan.FromSeconds(7), "bytes came before the 15 seconds");
                await S.Send(0, Sent);
                Assert.That(S.Time.HasTimerDueIn(Idle), Is.True, "a byte started the 15 seconds again");
            }
            S.Still(Idle - TimeSpan.FromTicks(1), "less than 15 seconds without a byte");
            S.Time.Advance(TimeSpan.FromTicks(1));
            BeamReceived Got = await S.Ended(BeamOutcome.Expired, "15 seconds without a byte");
            Assert.That(Got.Problem, Is.EqualTo(BeamProblem.TimedOut));
        }

        // a byte every 14 seconds keeps the record alive past 15 seconds (each byte is progress), but never past its 60 in all:
        // four of the header's bytes dripped at 14, 28, 42 and 56 seconds, then nothing: cut at 60, not at 56 + 15
        [Test]
        public async Task ABytePerFourteenSeconds_KeepsTheRecordGoing_ButNeverPastItsSixtySeconds()
        {
            using Scene S = await Scene.Paired();
            for (int Byte = 0; Byte < 4; Byte++)
            {
                S.Still(TimeSpan.FromSeconds(14), "byte " + Byte + " came within 15 seconds of the last");
                await S.Send(Byte, Byte + 1);
                Assert.That(S.Time.HasTimerDueIn(Idle), Is.True, "byte " + (Byte + 1) + " started the 15 seconds again");
            }
            S.Still(TimeSpan.FromSeconds(4) - TimeSpan.FromTicks(1), "56 seconds of drips and almost 4 more: within the 60");
            S.Time.Advance(TimeSpan.FromTicks(1));
            await S.Ended(BeamOutcome.Expired, "60 seconds in all, however the bytes came");
        }

        // the same in the body: the header and then a byte of the body every 14 seconds: cut at 60 in all
        [Test]
        public async Task ABodyDrippedAByteAtATime_IsCutAtSixtySecondsInAll()
        {
            using Scene S = await Scene.Paired();
            await S.Send(0, BeamProtocol.FrameHeaderBytes);
            int At = BeamProtocol.FrameHeaderBytes;
            for (int Drip = 0; Drip < 4; Drip++)
            {
                S.Still(TimeSpan.FromSeconds(14), "drip " + Drip);
                await S.Send(At, At + 1);
                At++;
            }
            S.Still(TimeSpan.FromSeconds(4) - TimeSpan.FromTicks(1), "within the 60");
            S.Time.Advance(TimeSpan.FromTicks(1));
            await S.Ended(BeamOutcome.Expired, "60 seconds in all");
        }

        // the 60 seconds are the whole record's, the header's and the body's together: a header that ends late (its bytes at 14, 28,
        // 42 seconds, the rest at 45) leaves the body only what is left of the 60, however its bytes come
        [Test]
        public async Task AHeaderThatEndsLate_LeavesTheBodyOnlyTheRestOfTheSixtySeconds()
        {
            using Scene S = await Scene.Paired();
            for (int Byte = 0; Byte < 3; Byte++)
            {
                S.Still(TimeSpan.FromSeconds(14), "header byte " + Byte);
                await S.Send(Byte, Byte + 1);
            }
            S.Still(TimeSpan.FromSeconds(3), "45 seconds");
            await S.Send(3, BeamProtocol.FrameHeaderBytes + 1);
            S.Still(TimeSpan.FromSeconds(14), "a body byte at 59 seconds");
            await S.Send(BeamProtocol.FrameHeaderBytes + 1, BeamProtocol.FrameHeaderBytes + 2);
            S.Still(TimeSpan.FromSeconds(1) - TimeSpan.FromTicks(1), "within the 60");
            S.Time.Advance(TimeSpan.FromTicks(1));
            await S.Ended(BeamOutcome.Expired, "60 seconds in all, the body's own included");
        }

        // the whole record in time: delivered, judged once; no limit left running
        [Test]
        public async Task TheWholeRecord_WithinItsLimits_IsDelivered_AndNoLimitIsLeft()
        {
            using Scene S = await Scene.Paired();
            S.Still(TimeSpan.FromSeconds(14), "the first byte within 15 seconds");
            await S.Send(0, 3);
            S.Still(TimeSpan.FromSeconds(14), "the next within 15");
            await S.Link.Sender.WriteAsync(S.Frame.AsMemory(3), default).AsTask().WaitAsync(Guard);
            (BeamMessageType Type, byte[] _) = await RawPeer.Read(S.Link.Sender);
            Assert.That(Type, Is.EqualTo(BeamMessageType.Receipt));
            BeamReceived Got = await S.Run.WaitAsync(Guard);
            Assert.That(Got.Outcome, Is.EqualTo(BeamOutcome.Completed));
            Assert.That(S.Judgments, Is.EqualTo(1));
            Assert.That(S.Time.ActiveTimers, Is.Zero);
            Got.Dispose();
        }

        // a stop asked during a stall inside the header ends the receiver as stopped at once, with no limit left
        [TestCase(0)]
        [TestCase(2)]
        [TestCase(5)]
        public async Task AStopDuringAStallInTheHeader_EndsItAsStopped_NothingLeft(int Sent)
        {
            using Scene S = await Scene.Paired();
            if (Sent > 0)
            {
                await S.Send(0, Sent);
            }
            S.Still(TimeSpan.FromSeconds(5), "within its limits");
            S.Cancel.Cancel();
            await S.Ended(BeamOutcome.Cancelled, "the stop");
        }

        // a header that declares more than the receiver's limit is refused from the header alone, at once (no clock moved), and the
        // body it declares is never allocated: a gigabyte declared, far less allocated by the whole run
        [Test]
        public async Task AHeaderOverTheLimit_IsRefusedAtOnce_AndItsBodyIsNeverAllocated()
        {
            using Scene S = await Scene.Paired();
            byte[] Header = new byte[BeamProtocol.FrameHeaderBytes];
            Header[0] = (byte)BeamMessageType.Package;
            BinaryPrimitives.WriteUInt32BigEndian(Header.AsSpan(1), 1u << 30);
            long Before = GC.GetTotalAllocatedBytes(true);
            await S.Link.Sender.WriteAsync(Header, default).AsTask().WaitAsync(Guard);
            BeamReceived Got = await S.Ended(BeamOutcome.Failed, "over the limit");
            long Allocated = GC.GetTotalAllocatedBytes(true) - Before;
            Assert.That(Got.Problem, Is.EqualTo(BeamProblem.TransferFailed));
            Assert.That(Allocated, Is.LessThan(256L << 20), "nothing of the declared gigabyte was allocated");
        }
    }
}
