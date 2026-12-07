using System.Net;
using System.Net.Sockets;
using Avalonia.Headless.NUnit;
using Campertron;
using Campertron.ViewModels;
using Campertron.Views;
using CampertronLibrary.function.RecDotOrg.api;
using CampertronLibrary.function.Transfer.Beam.Flow;
using static CampertronGUITests.GuiTestHelpers;

namespace CampertronGUITests
{
    // v0.6.0's PR 1 (Parity Sync), finding PS-05: the automatic restart after a refresh of the campground data (D62) and Beam
    // (D151), in the real window on the headless platform, with this class's own Beam fixture (loopback only) and the
    // refresh tests' faked refresh and restart (CampgroundDataTests' TestRefresh: nothing is downloaded, no process starts,
    // and "Campertron ends" is a counter). The audit read the code as: the restart is withheld only for unsaved changes in
    // Settings or Searches, never for Beam, and the close it ends in is the application's own, which Beam's close question
    // never sees. These tests pin that as what happens, state by state, and what of Beam is lost by it. Characterization:
    // a later pull request of v0.6.0 decides what the restart owes Beam; these tests change with it.
    public partial class BeamCardTests
    {
        public enum BeamAtTheRestart
        {
            // nothing of Beam (AutomaticRestartTests pins the restart itself)
            None,
            // a receiver listens: its port open, its code on the screen
            Listening,
            // a send waits for its receiver's answer
            Sending,
            // settings arrived and wait for this person's preview and yes; nothing of them is saved
            ReceivedNotApplied,
        }

        private (MainWindow Window, MainWindowViewModel ViewModel, TransferViewModel Card, TestRefresh Refresh) OpenWithARefresh()
        {
            var Refresh = new TestRefresh();
            var (Window, ViewModel) = ShowWindow(Refresh: Refresh.Seams(), Transfer: new TransferSeams { NewBeam = NewBeam });
            ShowSettingsTab(Window, MainWindow.SystemSettingsTabIndex);
            Settle(Window);
            TransferViewModel Card = ViewModel.SystemSettings.Transfer!;
            Card.CopyText = Text => { Copied.Add(Text); return Task.FromResult(true); };
            return (Window, ViewModel, Card, Refresh);
        }

        // Refresh campground data…, Start refresh, and the refresh ends as one that installed new data
        private static void RefreshInstalls(MainWindow Window, CampgroundDataViewModel Data, TestRefresh Refresh)
        {
            Press(Window, Data.RefreshCommand);
            Press(Window, Data.StartCommand);
            Assert.That(Refresh.WaitForCall(), Is.True, "the refresh ran");
            Refresh.Finish(new RidbRefreshResult(RidbRefreshOutcome.Refreshed, RidbRefreshStage.Completed, true, DateTime.UtcNow, TimeSpan.FromSeconds(1), RidbRefreshResult.NoProblems,
                null, null, false));
            WaitUntil(() => !Data.IsRunning, () => "the refresh did not end");
            Settle(Window);
        }

        // PS-05, characterization. Whatever Beam is doing, a refresh can be started (only an import's apply holds it back),
        // and when it has installed its data the automatic restart goes on exactly as without Beam: the handoff is made and
        // Campertron ends. Beam is neither asked about nor stopped before that: its close question is for a person's close
        // only (HoldsClose(false) is never held), and the application's end is not one. So the end takes Beam with it,
        // unasked: a listening receiver's port closes and its code is gone; a send in flight is cut; settings that arrived
        // and were not yet applied are dropped (they were in memory only) and nothing of them is saved
        [AvaloniaTest]
        public void TheAutomaticRestartAfterARefresh_IsNotWithheldForBeam_AsksNothing_AndItsEndTakesBeamWithIt(
            [Values(BeamAtTheRestart.None, BeamAtTheRestart.Listening, BeamAtTheRestart.Sending, BeamAtTheRestart.ReceivedNotApplied)] BeamAtTheRestart State)
        {
            var (Window, ViewModel, Card, Refresh) = OpenWithARefresh();
            CampgroundDataViewModel Data = ViewModel.SystemSettings.CampgroundData!;
            Dictionary<string, string> Before = Saved(Folders.Config);
            using var Silent = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            using var Tx = new BeamApplication();
            BeamSendFlow? Send = null;
            int Port = 0;
            try
            {
                switch (State)
                {
                    case BeamAtTheRestart.Listening:
                        (Port, _) = Listen(Window, Card);
                        break;
                    case BeamAtTheRestart.Sending:
                        Silent.Bind(new IPEndPoint(IPAddress.Loopback, 0));
                        Silent.Listen();
                        Press(Window, Card.SendBeamCommand);
                        Press(Window, Card.ContinueToReceiverCommand);
                        Card.BeamAddress = "127.0.0.1";
                        Card.BeamPort = ((IPEndPoint)Silent.LocalEndPoint!).Port.ToString(System.Globalization.CultureInfo.InvariantCulture);
                        Card.PairingCode = "ABCD-EFGH-JKMN";
                        Press(Window, Card.AskToSendCommand);
                        Press(Window, Card.SendNowCommand);
                        Assert.That(Card.IsBeamSending, Is.True);
                        break;
                    case BeamAtTheRestart.ReceivedNotApplied:
                        (int At, string Code) = Listen(Window, Card);
                        (Send, _) = BeamSendFlow.Start(Tx, Sender, Default(Sender), "127.0.0.1", At, Code);
                        WaitUntil(() => Card.IsImportChoices, () => "settings arrived: " + Card);
                        Assert.That(Card.CameByBeam, Is.True);
                        break;
                }
                bool BeamIsOn = State != BeamAtTheRestart.None;
                Assert.That(Card.BeamHoldsClose, Is.EqualTo(BeamIsOn), "what a person's close would be asked about");
                Assert.That(Saved(Folders.Config), Is.EqualTo(Before), "nothing of Beam is saved before a yes");

                // the refresh is offered and runs, whatever Beam does
                RefreshInstalls(Window, Data, Refresh);
                CampgroundDataTests.WaitForRestart(Data);
                Settle(Window);

                Assert.That(Refresh.Handoffs.Count, Is.EqualTo(1), "the restart was not withheld: its handoff was made");
                Assert.That(Data.LastRestart!.Succeeded, Is.True);
                Assert.That(Refresh.Exits, Is.EqualTo(1), "and Campertron ends");
                Assert.That(Data.NeedsManualRestart, Is.False);
                Assert.That((ViewModel.IsConfirmingBeamClose, ViewModel.IsAskingAboutClose), Is.EqualTo((false, false)), "Beam's close question was not asked");
                Assert.That(Card.BeamHoldsClose, Is.EqualTo(BeamIsOn), "nothing stopped Beam before the end either: it is as it was");
                Assert.That(ViewModel.HoldsClose(false), Is.False, "the application's own end is never held, by Beam or anything");
                Assert.That(ViewModel.IsConfirmingBeamClose, Is.False);
                if (State == BeamAtTheRestart.Listening)
                {
                    Assert.That(Card.IsBeamListening, Is.True, "still listening when Campertron ends");
                    Assert.That(BeamPorts.CanBind(IPAddress.Loopback, Port), Is.False);
                }
                if (State == BeamAtTheRestart.Sending)
                {
                    Assert.That(Card.IsBeamSending, Is.True, "still sending when Campertron ends");
                }
                if (State == BeamAtTheRestart.ReceivedNotApplied)
                {
                    Assert.That((Card.IsImportChoices, Card.CameByBeam), Is.EqualTo((true, true)), "what arrived still waits when Campertron ends");
                }

                // the end itself, as the application's shutdown closes the window: a close that is not the person's
                Window.Close();
                Assert.That(Window.IsVisible, Is.False, "closed without a question");
                WaitUntil(() => !Apps.Any(A => A.Busy), () => "the window's end stops Beam");
                if (State == BeamAtTheRestart.Listening)
                {
                    WaitUntil(() => BeamPorts.CanBind(IPAddress.Loopback, Port), () => "the receiver's port closed with the window");
                }
                Assert.That(Saved(Folders.Config), Is.EqualTo(Before), "nothing was applied: settings that had arrived are gone with the process");
            }
            finally
            {
                Send?.Dispose();
            }
        }

        // PS-05, characterization: the one thing that withholds the automatic restart is an unsaved change in Settings or
        // Searches (AutomaticRestartTests.UnsavedChangesInAnyEditor_PreventTheAutomaticRestart), and it does so with Beam on
        // as without it: the receiver goes on listening, and the window says why it did not restart
        [AvaloniaTest]
        public void AnUnsavedSettingsChange_WithholdsTheAutomaticRestart_AndAListeningReceiverStaysOn()
        {
            var (Window, ViewModel, Card, Refresh) = OpenWithARefresh();
            CampgroundDataViewModel Data = ViewModel.SystemSettings.CampgroundData!;
            (int Port, _) = Listen(Window, Card);
            ViewModel.Settings!.General.RefreshInterval.Text = "12";
            Settle(Window);
            Assert.That(ViewModel.Settings.HasUnsavedChanges, Is.True);

            RefreshInstalls(Window, Data, Refresh);
            Settle(Window);

            Assert.That((Refresh.Handoffs.Count, Refresh.Exits), Is.EqualTo((0, 0)), "no handoff, no end");
            Assert.That((Data.IsRestarting, Data.NeedsManualRestart), Is.EqualTo((false, true)));
            Assert.That(Data.StatusText, Does.StartWith(CampgroundDataViewModel.UnsavedChangesText));
            Assert.That(Card.IsBeamListening, Is.True, "the receiver stays on");
            Assert.That(BeamPorts.CanBind(IPAddress.Loopback, Port), Is.False);
            Assert.That(ViewModel.HoldsClose(true), Is.True, "and a person's close still asks about it");
            ViewModel.StopBeamAndClose();
            WaitUntil(() => !Apps.Any(A => A.Busy), () => "the receiver stopped");
        }
    }
}
