using Campertron.ViewModels;
using CampertronLibrary.function.Transfer.Beam;
using CampertronLibrary.function.Transfer.Beam.Flow;
using BF = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording;

namespace CampertronGUITests
{
    // PT3's F-06 (business-rules-gui §46): the desktop receiver's status, look by look, in an order the test sets, with no clock,
    // socket or wait. Each look is a receiver's view as the card's RefreshReceiver takes it (its attempts against what was said,
    // the state the look before saw, the person's Stop), and the status is the card's own decision (TransferViewModel's
    // ListenStatusAfter). A sender of another version is an event: said with the status the receiver is in after it ("Waiting for
    // a sender." and the core's sentence, the web UI's words), in one change, kept until something else happens; never in place of
    // the waiting status, never after Stop or at an end, and never in the way of a later state. A wrong code is said alone, as
    // before. The real card over a real receiver is BeamCardVersionTests'.
    public class BeamListenStatusTests
    {
        private static readonly string Waiting = BF.ReceiveState(BeamReceiveState.Listening);
        private static readonly string Connecting = BF.ReceiveState(BeamReceiveState.Pairing);
        private static readonly string Notice = BF.OtherVersionTried;

        // the card's looks at one receiver: the status its start shows, then each look's (only a change is announced)
        private sealed class Looks
        {
            internal string? Status = Waiting;
            internal bool CancelAsked;
            internal readonly List<string?> Changes = new List<string?>();
            private BeamReceiveState? Last;
            private int FailedSaid;
            private int OtherSaid;

            internal string? Look(BeamReceiveState State, int Failed = 0, int Other = 0)
            {
                var View = new BeamReceiveView
                {
                    State = State,
                    FailedAttempts = Failed,
                    AttemptsLeft = BeamProtocol.MaxFailedProofs - Failed,
                    OtherVersionAttempts = Other,
                    Words = BF.ReceiveState(State),
                    CodeLive = State is BeamReceiveState.Listening or BeamReceiveState.Pairing,
                    TimeLeft = TimeSpan.FromMinutes(8)
                };
                bool NewFailure = Failed > FailedSaid;
                bool NewOther = Other > OtherSaid;
                FailedSaid = Math.Max(FailedSaid, Failed);
                OtherSaid = Math.Max(OtherSaid, Other);
                string? Next = TransferViewModel.ListenStatusAfter(Status, View, Last, NewFailure, NewOther, CancelAsked);
                if (Next != Status)
                {
                    Changes.Add(Next);
                }
                Status = Next;
                Last = State;
                return Status;
            }
        }

        [Test]
        public void ASenderOfAnotherVersion_SeenConnectingThenGone_IsSaidWithWaiting_InOneChange_AndStays()
        {
            var L = new Looks();
            Assert.That(L.Look(BeamReceiveState.Listening), Is.EqualTo(Waiting));
            Assert.That(L.Look(BeamReceiveState.Pairing), Is.EqualTo(Connecting));
            Assert.That(L.Look(BeamReceiveState.Listening, Other: 1), Is.EqualTo(Waiting + " " + Notice), "both: the receiver waits, and the attempt changed nothing");
            for (int Second = 0; Second < 10; Second++)
            {
                Assert.That(L.Look(BeamReceiveState.Listening, Other: 1), Is.EqualTo(Waiting + " " + Notice), "kept, look after look");
            }
            Assert.That(L.Changes, Is.EqualTo(new[] { Connecting, Waiting + " " + Notice }), "one change for the event, none after it");
        }

        [Test]
        public void ASenderOfAnotherVersion_NeverSeenConnecting_IsSaidWithWaiting_InOneChange()
        {
            var L = new Looks();
            L.Look(BeamReceiveState.Listening);
            Assert.That(L.Look(BeamReceiveState.Listening, Other: 1), Is.EqualTo(Waiting + " " + Notice));
            Assert.That(L.Look(BeamReceiveState.Listening, Other: 1), Is.EqualTo(Waiting + " " + Notice));
            Assert.That(L.Changes, Is.EqualTo(new[] { Waiting + " " + Notice }));
        }

        [Test]
        public void ASenderOfAnotherVersion_WithTheNextSenderAlreadyConnecting_IsSaidWithConnecting_AndEveryLaterStateFollows()
        {
            var L = new Looks();
            L.Look(BeamReceiveState.Listening);
            Assert.That(L.Look(BeamReceiveState.Pairing, Other: 1), Is.EqualTo(Connecting + " " + Notice), "the state the receiver is in, and the event");
            Assert.That(L.Look(BeamReceiveState.Listening, Other: 1), Is.EqualTo(Waiting + " " + Notice), "that sender left: waiting, the event kept");
            Assert.That(L.Look(BeamReceiveState.Pairing, Other: 1), Is.EqualTo(Connecting), "the next sender: the notice never holds a later state back");
            Assert.That(L.Look(BeamReceiveState.Receiving, Other: 1), Is.EqualTo(BF.ReceiveState(BeamReceiveState.Receiving)));
            Assert.That(L.Look(BeamReceiveState.Checking, Other: 1), Is.EqualTo(BF.ReceiveState(BeamReceiveState.Checking)));
        }

        [Test]
        public void AWrongCode_IsSaidAlone_AsBefore_AndAfterAnotherVersion_TheCountIsKept()
        {
            var L = new Looks();
            L.Look(BeamReceiveState.Listening);
            L.Look(BeamReceiveState.Pairing);
            Assert.That(L.Look(BeamReceiveState.Listening, Failed: 1), Is.EqualTo(BF.AttemptFailed(4)), "a wrong code, as before");
            Assert.That(L.Look(BeamReceiveState.Pairing, Failed: 1), Is.EqualTo(Connecting));
            Assert.That(L.Look(BeamReceiveState.Listening, Failed: 1, Other: 1), Is.EqualTo(Waiting + " " + BF.AttemptFailed(4) + " " + Notice), "the count kept");
            Assert.That(L.Look(BeamReceiveState.Listening, Failed: 2, Other: 1), Is.EqualTo(BF.AttemptFailed(3)), "the next wrong code, as before, counted on");
        }

        [Test]
        public void AWrongCodeAndAnotherVersion_InOneLook_AreSaidWithWaiting()
        {
            var L = new Looks();
            L.Look(BeamReceiveState.Listening);
            Assert.That(L.Look(BeamReceiveState.Listening, Failed: 1, Other: 1), Is.EqualTo(Waiting + " " + BF.AttemptFailed(4) + " " + Notice));
        }

        [Test]
        [TestCase("Listening")]
        [TestCase("Pairing")]
        [TestCase("Stopping")]
        public void AfterStop_NoLookSaysWaiting(string Seen)
        {
            BeamReceiveState State = Enum.Parse<BeamReceiveState>(Seen);
            var L = new Looks();
            L.Look(BeamReceiveState.Listening);
            L.Look(BeamReceiveState.Pairing);
            L.Status = BF.StoppingReceiver;
            L.CancelAsked = true;
            Assert.That(L.Look(State, Other: 1), Does.Not.Contain(Waiting), "a sender of another version, after Stop");
            Assert.That(L.Look(BeamReceiveState.Listening, Other: 1), Does.Not.Contain(Waiting), "a sender that left, after Stop");
            Assert.That(L.Look(BeamReceiveState.Stopping, Other: 1), Does.Not.Contain(Waiting));
        }

        [Test]
        [TestCase("Arrived")]
        [TestCase("Refused")]
        [TestCase("Failed")]
        [TestCase("Stopped")]
        [TestCase("Expired")]
        // an end and a new attempt seen in one look: the attempt is never said with waiting (the card's ReceiverEnded then puts the
        // result in place of the status; the real card's ends are BeamCardVersionTests')
        public void AtAnEnd_ANewAttemptIsNeverSaidWithWaiting(string Ended)
        {
            BeamReceiveState End = Enum.Parse<BeamReceiveState>(Ended);
            var L = new Looks();
            L.Look(BeamReceiveState.Listening);
            L.Look(BeamReceiveState.Pairing);
            Assert.That(L.Look(End, Other: 1), Does.Not.Contain(Waiting), "the end and a sender of another version in one look");
            var M = new Looks();
            M.Look(BeamReceiveState.Listening, Other: 1);
            Assert.That(M.Look(End, Failed: 1, Other: 1), Does.Not.Contain(Waiting), "the end, after one");
        }
    }
}
