using System.Net;
using System.Net.Sockets;
using CampertronLibrary.function.Interactive;
using CampertronLibrary.function.Interactive.Transfer;
using CampertronLibrary.function.Transfer.Beam.Flow;
using CampertronUnitTests.function.Beam;
using CampertronUnitTests.function.Beam.Network;
using BF = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording;
using W = CampertronLibrary.function.Interactive.Transfer.InteractiveTransferWording;

namespace CampertronUnitTests.function.Interactive
{
    // PT3's F-01 (business-rules §43; ER-45): the console's receiver and send read the keys as they are typed and hold the stop's
    // registration (SIGTERM and SIGHUP, InteractiveCampgroundRefresh.RegisterStopSignals) from before their first line until they
    // have ended, so that no moment of their screen, "Press Esc or Ctrl+C to stop …" included, is one where a signal ends the
    // console without stopping them first. A signal is sent at six moments: before the first line, while the screen is written,
    // right after the last character of the line that says how to stop, before the first wait, during the first wait and once
    // the receiver listens (the send: once it connected). A signal at a moment without a registration is what the real console's
    // default does (D142: the terminal restored, then the process ends by the signal, its stop never said and its listener
    // dropped with the process), so here it is counted and fails the test. SIGTERM and SIGHUP are one registration and one path
    // here; the real console's two signals are ConsoleStartProcessTests' (a pseudo-terminal)
    public partial class InteractiveBeamTests
    {
        public enum Moment
        {
            BeforeTheFirstLine,
            WhileTheScreenIsWritten,
            AfterTheStopLinesLastCharacter,
            BeforeTheFirstWait,
            DuringTheFirstWait,
            OnceActive
        }

        // the signals that came while no registration held, by the moment they came
        private readonly List<string> Unregistered = new();

        // a signal now: what the registration does, or counted when there is none (the real console would end by it)
        private void Signal(MenuTerminal Terminal, Moment At, string Name)
        {
            Action? Ask = Volatile.Read(ref AskToStop);
            if (Volatile.Read(ref Registered) > 0 && Terminal.KeysAsTyped && Ask != null)
            {
                Ask();
            }
            else
            {
                lock (Unregistered)
                {
                    Unregistered.Add(Name + " " + At);
                }
            }
        }

        // the moments of a screen: Writing and Wrote tell each line; the first wait's moment is a signal from another thread a
        // tenth of a second after the stop line, while the console waits a whole second and has not yet looked at a key
        private void SignalAt(MenuTerminal Terminal, Moment At, string Name, string FirstLine, string ScreenLine, string StopLine, Func<string, bool>? BeforeWait, Func<bool> Active)
        {
            bool Sent = false;
            void Once()
            {
                if (!Sent)
                {
                    Sent = true;
                    Signal(Terminal, At, Name);
                }
            }
            switch (At)
            {
                case Moment.BeforeTheFirstLine:
                    Terminal.Writing = (Kind, Text) => { if (Text == FirstLine) Once(); };
                    break;
                case Moment.WhileTheScreenIsWritten:
                    Terminal.Wrote = (Kind, Text) => { if (Text == ScreenLine) Once(); };
                    break;
                case Moment.AfterTheStopLinesLastCharacter:
                    Terminal.Wrote = (Kind, Text) => { if (Text == StopLine) Once(); };
                    break;
                case Moment.BeforeTheFirstWait:
                    // the receiver: nothing runs between its stop line and its first wait, so this is that line's end; the send: the
                    // line of its first step, which comes after its stop line and before its first wait
                    Func<string, bool> Last = BeforeWait ?? (Text => Text == StopLine);
                    Terminal.Wrote = (Kind, Text) => { if (Last(Text)) Once(); };
                    break;
                case Moment.DuringTheFirstWait:
                    Func<string, bool> Waits = BeforeWait ?? (Text => Text == StopLine);
                    Terminal.Wrote = (Kind, Text) =>
                    {
                        if (Waits(Text) && !Sent)
                        {
                            Sent = true;
                            Task.Run(async () =>
                            {
                                await Task.Delay(100);
                                Assert.That(Volatile.Read(ref Terminal.Polls), Is.Zero, "the console waits in its first wait");
                                Signal(Terminal, At, Name);
                            });
                        }
                    };
                    break;
                default:
                    Terminal.Wrote = (Kind, Text) =>
                    {
                        if (Text == StopLine && !Sent)
                        {
                            Sent = true;
                            Task.Run(async () =>
                            {
                                Assert.That(await Until(Active), Is.True, "active");
                                Signal(Terminal, At, Name);
                            });
                        }
                    };
                    break;
            }
        }

        private static async Task<bool> Until(Func<bool> Holds)
        {
            DateTime Deadline = DateTime.UtcNow + BeamTesting.Guard;
            while (!Holds())
            {
                if (DateTime.UtcNow > Deadline)
                {
                    return false;
                }
                await Task.Delay(5);
            }
            return true;
        }

        private static IEnumerable<TestCaseData> Moments() => Enum.GetValues<Moment>().SelectMany(At => new[] { "SIGTERM", "SIGHUP" }.Select(Name => new TestCaseData(At, Name)));

        [TestCaseSource(nameof(Moments))]
        public async Task TheReceiver_AtEveryMomentOfItsScreen_IsStoppedFirstByASignal_ItsPortFreed_AndTheConsoleEnds(Moment At, string Name)
        {
            int Port = Free();
            Dictionary<string, string> Before = Snapshot(Receiver);
            InteractiveTransfer.Seams = Seams(Poll: At == Moment.DuringTheFirstWait ? TimeSpan.FromSeconds(1) : null);
            var Receiving = new MenuTerminal(Script(IntoReceive, new object[] { P(BF.ThisComputerOnly), L(Port), Yes }));
            SignalAt(Receiving, At, Name, W.ReceiverHeading, BF.ReceiverOn, W.StopReceiverHow, null,
                () => !BeamNet.CanBind(new IPEndPoint(IPAddress.Loopback, Port)) && Apps.Single().Busy);

            Assert.That(await Console_(Receiving, Receiver).WaitAsync(BeamTesting.Guard), Is.Zero, "the console's own end, not the signal's");
            Assert.That(Unregistered, Is.Empty, "a signal came at a moment the receiver did not hold its stop");
            Assert.That(Receiving.Texts, Does.Contain(W.StopReceiverHow).And.Contain(W.ReceiverAskedToStop).And.Contain("Info: Stopped. Nothing was changed."));
            Assert.That(Receiving.Texts.Count(T => T == W.ReceiverAskedToStop), Is.EqualTo(1));
            Assert.That(Receiving.Texts.Last(), Is.EqualTo(InteractiveWording.AskedToStop), "then the console ends as at any signal");
            Assert.That(Receiving.KeysAsTyped, Is.False, "the terminal's keys are the console's again");
            Assert.That(Volatile.Read(ref Registered), Is.Zero, "the registration was given back");
            Assert.That(BeamNet.CanBind(new IPEndPoint(IPAddress.Loopback, Port)) && BeamNet.CanBind(new IPEndPoint(IPAddress.IPv6Loopback, Port)), Is.True, "no listener is left");
            Assert.That(Apps.Single().Busy, Is.False);
            Assert.That(Snapshot(Receiver), Is.EqualTo(Before));
        }

        [TestCaseSource(nameof(Moments))]
        public async Task TheSend_AtEveryMomentOfItsScreen_IsStoppedFirstByASignal_ItsConnectionClosed_AndTheConsoleEnds(Moment At, string Name)
        {
            // a receiver that accepts and never answers: the send stays in its first steps until it is stopped
            using var Silent = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            Silent.Bind(new IPEndPoint(IPAddress.Loopback, 0));
            Silent.Listen();
            int Port = ((IPEndPoint)Silent.LocalEndPoint!).Port;
            Task<Socket> Accepted = Silent.AcceptAsync();
            InteractiveTransfer.Seams = Seams(Poll: At == Moment.DuringTheFirstWait ? TimeSpan.FromSeconds(1) : null);
            var Sending = new MenuTerminal(Script(IntoSend, new object[] { P(W.ContinueSend), L("127.0.0.1"), L(Port), L("QFE6-QP3J-8WF9"), Yes }));
            // the line of its first step: the step the flow has reached when the console first looks, Connecting's or, once the
            // loopback connection was already made (a slower machine: CI #465, Release dry run #192), a later one's
            var Steps = new[] { BeamSendStep.Connecting, BeamSendStep.Pairing, BeamSendStep.Proving, BeamSendStep.Preparing, BeamSendStep.Sending, BeamSendStep.Waiting }.Select(BF.SendStep).ToHashSet();
            bool FirstStep(string Text) => Steps.Contains(Text);
            SignalAt(Sending, At, Name, W.StopSendHow, W.StopSendHow, W.StopSendHow, FirstStep, () => Accepted.IsCompletedSuccessfully);
            if (At == Moment.WhileTheScreenIsWritten)
            {
                // the send's screen: its stop line, then its steps; while it is written is between the two
                Sending.Wrote = null;
                bool Sent = false;
                Sending.Writing = (Kind, Text) =>
                {
                    if (FirstStep(Text) && !Sent)
                    {
                        Sent = true;
                        Signal(Sending, At, Name);
                    }
                };
            }

            Assert.That(await Console_(Sending, Sender).WaitAsync(BeamTesting.Guard), Is.Zero, "the console's own end, not the signal's");
            Assert.That(Unregistered, Is.Empty, "a signal came at a moment the send did not hold its stop");
            Assert.That(Sending.Texts, Does.Contain(W.StopSendHow).And.Contain(W.SendAskedToStop));
            Assert.That(Sending.Texts.Count(T => T == W.SendAskedToStop), Is.EqualTo(1));
            Assert.That(Sending.Texts.Any(T => T.EndsWith("The send was stopped.", StringComparison.Ordinal)), Is.True, string.Join("\n", Sending.Texts));
            Assert.That(Sending.Texts, Does.Not.Contain(BF.DeliveryOnly + "x"));
            Assert.That(Sending.Texts.Last(), Is.EqualTo(InteractiveWording.AskedToStop));
            Assert.That(Sending.KeysAsTyped, Is.False);
            Assert.That(Volatile.Read(ref Registered), Is.Zero);
            Assert.That(Apps.Single().Busy, Is.False);
            if (Accepted.IsCompletedSuccessfully)
            {
                // the send's connection was closed: the silent receiver reads its end
                using Socket Peer = Accepted.Result;
                byte[] Buffer = new byte[4096];
                var Ends = Task.Run(() =>
                {
                    while (Peer.Receive(Buffer) > 0)
                    {
                    }
                });
                Assert.That(Ends.Wait(BeamTesting.Guard), Is.True, "the send's connection was closed");
            }
        }
    }
}
