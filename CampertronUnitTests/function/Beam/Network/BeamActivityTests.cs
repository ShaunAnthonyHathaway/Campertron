using System.Net;
using CampertronLibrary.function.Transfer.Beam;
using CampertronLibrary.function.Transfer.Beam.Network;
using static CampertronUnitTests.function.Beam.BeamTesting;

namespace CampertronUnitTests.function.Beam.Network
{
    // An application's one Beam activity (v0.4.0's phase 21b; v0.4.0-beam.md §Roles, §Concurrency and coordination): one
    // receiver or one send at a time, never both, never two; refused while the last has not ended, Stopping included; free again
    // once it ended; two owners kept apart only by the address and port. Loopback only.
    public class BeamActivityTests
    {
        private static BeamReceiptCode Received(ReadOnlyMemory<byte> P, ReadOnlySpan<char> K) => BeamReceiptCode.Received;
        private static byte[] Build(ReadOnlySpan<char> K, int L) => Package(10);

        [Test]
        public async Task OneReceiverAtATime_NoSendBesideIt_AndAStopFreesItForANewStartOnTheSamePort()
        {
            int Port = BeamNet.FreePortOfBoth();
            var Time = new ManualTime();
            using var Activity = new BeamActivity();
            Assert.That(Activity.Busy, Is.False);
            (BeamListener? First, BeamProblem Problem) = Activity.StartReceiver(new BeamReceiverSettings { Port = Port }, Received, new BeamListenerOptions { Time = Time });
            Assert.That(Problem, Is.EqualTo(BeamProblem.None));
            Assert.That(Activity.Busy, Is.True);
            Assert.That(Activity.CurrentReceiver, Is.SameAs(First));
            (BeamListener? Second, BeamProblem Again) = Activity.StartReceiver(new BeamReceiverSettings { Port = Port + 1 }, Received);
            Assert.That(Second, Is.Null);
            Assert.That(Again, Is.EqualTo(BeamProblem.ActivityRunning));
            (BeamSend? Send, Task<BeamResult>? Run, BeamProblem SendProblem) = Activity.StartSend("127.0.0.1", Port, "ABCD-EFGH-JKMN", Build);
            Assert.That(Send == null && Run == null, Is.True);
            Assert.That(SendProblem, Is.EqualTo(BeamProblem.ActivityRunning));
            Assert.That(BeamWording.SenderWords(BeamOutcome.Refused, BeamProblem.ActivityRunning), Is.EqualTo("Settings are already being sent or received here. Wait for that to end, or stop it first."));
            // stopped and ended: a new start at once, on the same port, with a new code
            string Code = new string(First!.CopyShownCode()!);
            await First.StopAsync().WaitAsync(Guard);
            Assert.That(Activity.Busy, Is.False);
            (BeamListener? Next, BeamProblem NextProblem) = Activity.StartReceiver(new BeamReceiverSettings { Port = Port }, Received, new BeamListenerOptions { Time = Time });
            Assert.That(NextProblem, Is.EqualTo(BeamProblem.None));
            Assert.That(new string(Next!.CopyShownCode()!), Is.Not.EqualTo(Code));
            Assert.That(First.Status().State, Is.EqualTo(BeamListenerState.Disposed), "the ended one was discarded");
        }

        [Test]
        public async Task AFailedStart_LeavesTheActivityFree_AndAValidStartFollows()
        {
            await using Rx Holder = new Rx().Started();
            using var Activity = new BeamActivity();
            // the ports both loopback addresses need: the IPv4 one is held
            (BeamListener? Failed, BeamProblem Problem) = Activity.StartReceiver(new BeamReceiverSettings { Port = Holder.Status.Port }, Received);
            Assert.That(Problem, Is.EqualTo(BeamProblem.PortInUse));
            Assert.That((await Failed!.Completion.WaitAsync(Guard)).State, Is.EqualTo(BeamListenerState.Failed));
            Assert.That(Activity.Busy, Is.False);
            int Port = BeamNet.FreePortOfBoth();
            (BeamListener? Started, BeamProblem Ok) = Activity.StartReceiver(new BeamReceiverSettings { Port = Port }, Received);
            Assert.That(Ok, Is.EqualTo(BeamProblem.None));
            Assert.That(Started!.Status().Listens, Is.True);
        }

        [Test]
        public async Task TwoOwners_OnOnePort_TheSecondIsRefusedByTheSystem()
        {
            int Port = BeamNet.FreePortOfBoth();
            using var One = new BeamActivity();
            using var Two = new BeamActivity();
            Assert.That(One.StartReceiver(new BeamReceiverSettings { Port = Port }, Received).Problem, Is.EqualTo(BeamProblem.None));
            (BeamListener? L, BeamProblem Problem) = Two.StartReceiver(new BeamReceiverSettings { Port = Port }, Received);
            Assert.That(Problem, Is.EqualTo(BeamProblem.PortInUse));
            await L!.Completion.WaitAsync(Guard);
            Assert.That(One.CurrentReceiver!.Status().Listens, Is.True);
        }

        [Test]
        public async Task TwoCallersAtOnce_StartOneReceiver()
        {
            using var Activity = new BeamActivity();
            int Port = BeamNet.FreePortOfBoth();
            using var Gate = new Barrier(8);
            var Results = await Task.WhenAll(Enumerable.Range(0, 8).Select(i => Task.Run(() =>
            {
                Gate.SignalAndWait();
                return Activity.StartReceiver(new BeamReceiverSettings { Port = Port }, Received);
            }))).WaitAsync(Guard);
            Assert.That(Results.Count(R => R.Problem == BeamProblem.None), Is.EqualTo(1));
            Assert.That(Results.Count(R => R.Problem == BeamProblem.ActivityRunning && R.Listener == null), Is.EqualTo(7));
        }

        [Test]
        public async Task ASend_IsTheOneActivityUntilItEnds_ThenAReceiverMayStart()
        {
            using var Activity = new BeamActivity();
            int Closed = BeamNet.FreePort(BeamNet.V4);
            (BeamSend? Send, Task<BeamResult>? Run, BeamProblem Problem) = Activity.StartSend("127.0.0.1", Closed, "ABCD-EFGH-JKMN", Build);
            Assert.That(Problem, Is.EqualTo(BeamProblem.None));
            Assert.That((await Run!.WaitAsync(Guard)).Problem, Is.EqualTo(BeamProblem.CouldNotConnect));
            Assert.That(Activity.Busy, Is.False);
            Assert.That(Activity.StartReceiver(new BeamReceiverSettings { Port = BeamNet.FreePortOfBoth() }, Received).Problem, Is.EqualTo(BeamProblem.None));
            Assert.That(Activity.CurrentSend, Is.Null);
        }

        [Test]
        public async Task TheApplicationsEnd_StopsTheReceiver_AndNothingStartsAfterIt()
        {
            var Activity = new BeamActivity();
            int Port = BeamNet.FreePortOfBoth();
            (BeamListener? L, _) = Activity.StartReceiver(new BeamReceiverSettings { Port = Port }, Received);
            Activity.Dispose();
            Assert.That(await BeamNet.Refuses(new IPEndPoint(BeamNet.V4, Port)), Is.True, "released at once");
            Assert.That((await L!.Completion.WaitAsync(Guard)).State, Is.EqualTo(BeamListenerState.Disposed));
            Assert.Throws<ObjectDisposedException>(() => Activity.StartReceiver(new BeamReceiverSettings(), Received));
            Assert.Throws<ObjectDisposedException>(() => Activity.StartSend("127.0.0.1", 1024, "ABCD-EFGH-JKMN", Build));
            Activity.Dispose();
        }
    }
}
