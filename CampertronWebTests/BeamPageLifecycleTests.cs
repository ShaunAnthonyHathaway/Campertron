using System.Net;
using System.Net.Sockets;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using CampertronLibrary.function.Transfer.Beam.Flow;
using CampertronLibrary.function.Transfer.Flow;
using CampertronWeb.Pages;
using static CampertronWebTests.TransferPageTests;
using SystemHost = CampertronWebTests.SystemPageTests.SystemHost;

namespace CampertronWebTests
{
    // Beam's lifecycle in the web UI (D154; v0.4.0-beam.md §Receiver lifecycle, §Sender lifecycle): the web UI owns the receiver and
    // the send, not a request, so a reload, a closed tab or a browser that goes away changes nothing of them; Stop, the receiver's 10
    // minutes, too many attempts, one package, a port in use, Cancel of a send; what arrived is used once and discarded after 15 minutes
    // unused; the import's own stale preview, rollback, manual recovery and cleanup warning; an unsaved editor; web mode's stop.
    public partial class BeamPageTests
    {
        // a reload or another tab of the same session shows the same receiver and code; the receiver goes on meanwhile
        [Test]
        public async Task AReloadOrAnotherTab_ShowsTheSameReceiver_AndAClosedTabStopsNothing()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            int Port = FreePort();
            string Code = CodeOf(await Listen(Owner, Port));
            Assert.That(CodeOf(await Owner.Get(Address)), Is.EqualTo(Code), "a reload");
            using (var Tab = new Browser(S.Host.Root))
            {
                foreach (Cookie One in Owner.Cookies.GetCookies(S.Host.Root))
                {
                    Tab.Cookies.Add(S.Host.Root, new Cookie(One.Name, One.Value));
                }
                Assert.That(CodeOf(await Tab.Get(Address)), Is.EqualTo(Code), "another tab of the session");
            }
            Assert.That(Free(Port), Is.False, "a closed tab stops nothing");
            WebPage Stopped = await Act(Owner, "beamstop");
            Assert.That(Said(Stopped, "status"), Is.EqualTo("Info: Stopped. Nothing was changed."));
            Assert.That(Focused(Stopped), Is.EqualTo("status"));
            Assert.That(FormOf(Stopped, "cancel")?.Descendants("button").Single().Value, Is.EqualTo(WebTransferWording.DoneLabel));
            Assert.That(Free(Port), Is.True, "Stop closed the port");
            WebPage Done = await Act(Owner, "cancel");
            Assert.That(FormOf(Done, "beamreceive"), Is.Not.Null, "a stable start again");
        }

        // the receiver's 10 minutes end it by themselves (its time left said, the last minute too); a wrong code uses one of five
        // attempts (the count said), and the right one still pairs after the second's pause
        [Test]
        public async Task TheTenMinutes_EndTheReceiver_AndAWrongCodeUsesAnAttempt_ThatThePageCounts()
        {
            var Clock = new BeamTestClock();
            var (S, Owner) = await Scene(Time: Clock);
            await using SystemHost _ = S;
            using Browser __ = Owner;
            string Peer = PeerFolder(false);
            try
            {
                int Port = FreePort();
                WebPage Listening = await Listen(Owner, Port);
                string Code = CodeOf(Listening);
                Assert.That(Said(Listening, "beam-time-left"), Is.EqualTo(BeamFlowWording.TimeLeft(TimeSpan.FromMinutes(10))));
                string Wrong = Code.Substring(0, 13) + (Code[13] == 'A' ? "B" : "A");
                using var App = new BeamApplication(Clock);
                (BeamSendFlow? Flow, string? _) = BeamSendFlow.Start(App, Peer, new TransferExportChoices(TransferExport.Offer(Peer)).Selection(), "127.0.0.1", Port, Wrong);
                BeamSendOutcome Refused = await Flow!.Completion.WaitAsync(Long);
                Flow.Dispose();
                Assert.That(Refused.Words[0], Is.EqualTo("The pairing code was not accepted. Check the code the receiver shows, then send again."));
                //the receiver counts the attempt when the failed exchange's end is processed, after its refusal reached the sender (CI run
                //458): the page shows the count once the receiver published it, so the test waits for that, bounded
                WebPage Counted = await PageUntil(Owner, P => Said(P, "status")?.Contains(BeamFlowWording.AttemptFailed(4), StringComparison.Ordinal) == true);
                Assert.That(Said(Counted, "status"), Does.Contain(BeamFlowWording.AttemptFailed(4)), "the attempt counted, in words");
                Assert.That(CodeOf(Counted), Is.EqualTo(Code), "the same code goes on");
                Clock.Advance(TimeSpan.FromMinutes(9) + TimeSpan.FromSeconds(1));
                WebPage LastMinute = await Owner.Get(Address);
                Assert.That(Said(LastMinute, "status"), Does.EndWith(BeamFlowWording.TimeLeft(TimeSpan.FromSeconds(59))), "the last minute is said in the status");
                Clock.Advance(TimeSpan.FromMinutes(1));
                WebPage Ended = await Settled(Owner, S);
                Assert.That(Said(Ended, "status"), Is.EqualTo("Info: The receiver stopped by itself after 10 minutes without a sender. Start it again for a new pairing code. Nothing was changed."));
                Assert.That(Ended.Body, Does.Not.Contain(Code));
                Assert.That(Free(Port), Is.True);
            }
            finally
            {
                Directory.Delete(Peer, true);
            }
        }

        // one transfer: after a delivery the port is closed and a second sender finds no receiver; a port in use refuses the start at
        // its field and nothing listens; an alternate port works as the recommended one does
        [Test]
        public async Task OnePackageOnly_ASecondSenderFindsNoReceiver_AndAPortInUseIsSaidAtItsField()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            string Peer = PeerFolder(false);
            try
            {
                int Port = FreePort();
                using (var Taken = new TcpListener(IPAddress.Loopback, Port))
                {
                    Taken.Start();
                    WebPage InUse = await Listen(Owner, Port);
                    Assert.That(Said(InUse, "beam-receive-port-error"), Is.EqualTo("Error: That port is already in use on this computer. Choose another port."));
                    Assert.That(Focused(InUse), Is.EqualTo("beam-receive-port"));
                    Assert.That(InUse.Xml().Descendants("input").Single(I => (string?)I.Attribute("id") == "beam-receive-port").Attribute("value")?.Value, Is.EqualTo(Port.ToString()));
                    Assert.That(CanBind(IPAddress.IPv6Loopback, Port), Is.True, "no other family taken instead");
                }
                int Other = FreePort();
                string Code = CodeOf(await Listen(Owner, Other));
                Assert.That((await PeerSend(Peer, Other, Code)).Delivered, Is.True, "an alternate port");
                Assert.That(Free(Other), Is.True, "closed at the pairing");
                BeamSendOutcome Second = await PeerSend(Peer, Other, Code);
                Assert.That(Second.Step, Is.EqualTo(BeamSendStep.Failed));
                Assert.That(Second.Words[0], Does.StartWith("Could not connect to the receiver."), "one sentence for a receiver that is gone");
                WebPage Arrived = await Settled(Owner, S);
                Assert.That(FormOf(Arrived, "select"), Is.Not.Null, "the one package, in the import's steps");
            }
            finally
            {
                Directory.Delete(Peer, true);
            }
        }

        // a send to no receiver says one sentence (never a socket's text); Stop the send during its wait ends it at once; a wrong code is
        // refused by the receiver, which goes on listening; a browser that goes away does not stop a send
        [Test]
        public async Task ASend_FailsInOneSentence_StopsAtOnce_AndGoesOnWhenTheBrowserGoesAway()
        {
            var (S, Owner) = await Scene(Files: false);
            await using SystemHost _ = S;
            using Browser __ = Owner;
            int Nobody = FreePort();
            await SendToReview(Owner, "127.0.0.1", Nobody);
            await SendNow(Owner, "AAAA-BBBB-CCCC");
            WebPage Failed = await Settled(Owner, S);
            Assert.That(Said(Failed, "status"), Is.EqualTo("Error: Could not connect to the receiver. Check the address and the port, that the receiver is on, and that a firewall on the receiver's computer allows the port."));
            Assert.That(Failed.Body, Does.Not.Contain("refused").And.Not.Contain("Socket").And.Not.Contain("Exception"));
            await Act(Owner, "cancel");

            //a receiver that accepts and never answers: the send waits for its Welcome, and Stop the send ends it
            int Silent = FreePort();
            using (var Mute = new TcpListener(IPAddress.Loopback, Silent))
            {
                Mute.Start();
                await SendToReview(Owner, "127.0.0.1", Silent);
                WebPage Sending = await SendNow(Owner, "AAAA-BBBB-CCCC");
                Assert.That(FormOf(Sending, "beamcancel"), Is.Not.Null, Sending.Body);
                Assert.That(Sending.Xml().Descendants().Any(E => (string?)E.Attribute("id") == "live"), Is.True, "a live page while it runs");
                var Clock = System.Diagnostics.Stopwatch.StartNew();
                WebPage Stopped = await Act(Owner, "beamcancel");
                Assert.That(Clock.Elapsed, Is.LessThan(TimeSpan.FromSeconds(10)));
                Assert.That(Said(Stopped, "status"), Is.EqualTo("Error: The send was stopped."));
                Assert.That(S.Host.Service<WebBeam>().Busy, Is.False);
            }
            await Act(Owner, "cancel");

            //a wrong code: refused, and the receiver goes on with its attempts
            int Port = FreePort();
            using (PeerReceiver Peer = PeerReceiver.Start(Port))
            {
                string Wrong = Peer.Code.Substring(0, 13) + (Peer.Code[13] == 'A' ? "B" : "A");
                await SendToReview(Owner, "127.0.0.1", Port);
                await SendNow(Owner, Wrong);
                WebPage Refused = await Settled(Owner, S);
                Assert.That(Said(Refused, "status"), Is.EqualTo("Error: The pairing code was not accepted. Check the code the receiver shows, then send again."));
                //the receiver's count follows its refusal (CI run 458's finding): waited for, bounded
                var Counting = System.Diagnostics.Stopwatch.StartNew();
                while (Peer.Flow.View().FailedAttempts == 0 && Counting.Elapsed < Long)
                {
                    await Task.Delay(25);
                }
                Assert.That(Peer.Flow.View().FailedAttempts, Is.EqualTo(1));
                Assert.That(Peer.Flow.View().Ended, Is.False, "the receiver goes on");
                await Act(Owner, "cancel");

                //the browser goes away right after Send now: the send is the web UI's and completes
                await SendToReview(Owner, "127.0.0.1", Port);
                WebPage Review = await Owner.Get(Address);
                await Owner.Post(Address + "?handler=beamsendnow", ("state", StateOf(Review, "beamsendnow")), ("code", Peer.Code), ("confirm", TransferModel.ConfirmValue));
                Owner.Dispose();
                Assert.That(await Peer.Arrived(), Is.Not.Null, "delivered whatever the browser did");
            }
        }

        // what arrived is the import's: its preview applied once (a second apply of the same preview is out of date), discarded after
        // 15 minutes unused with Beam's own words, and never used once discarded
        [Test]
        public async Task WhatArrived_IsAppliedOnce_AndDiscardedAfterFifteenMinutesUnused()
        {
            var Clock = new BeamTestClock();
            var (S, Owner) = await Scene(Time: Clock);
            await using SystemHost _ = S;
            using Browser __ = Owner;
            string Peer = PeerFolder(false);
            try
            {
                int Port = FreePort();
                string Code = CodeOf(await Listen(Owner, Port));
                using (var App = new BeamApplication(Clock))
                {
                    (BeamSendFlow? Flow, string? _) = BeamSendFlow.Start(App, Peer, new TransferExportChoices(TransferExport.Offer(Peer)).Selection(), "127.0.0.1", Port, Code);
                    Assert.That((await Flow!.Completion.WaitAsync(Long)).Delivered, Is.True);
                    Flow.Dispose();
                }
                WebPage Arrived = await Settled(Owner, S);
                WebPage Preview = await Act(Owner, "select", Checked(Arrived, "select").Append(("action", "show")).ToArray());
                string Old = StateOf(Preview, "apply");
                WebPage Applied = await Act(Owner, "apply", ("confirm", TransferModel.ConfirmValue));
                Assert.That(Said(Applied, "result"), Is.EqualTo("Info: " + TransferImportWording.Applied));
                Dictionary<string, string> After = Contents(S.Folder);
                WebPage Again = await ActWith(Owner, "apply", Old, ("confirm", TransferModel.ConfirmValue));
                Assert.That(Notice(Again), Does.Contain(WebTransferWording.Stale), "a preview is applied at most once");
                Assert.That(Contents(S.Folder), Is.EqualTo(After));
                await Act(Owner, "cancel");

                //a second delivery, then 15 minutes without use: discarded, with Beam's words, and nothing written
                Code = CodeOf(await Listen(Owner, Port));
                using (var App = new BeamApplication(Clock))
                {
                    (BeamSendFlow? Flow, string? _) = BeamSendFlow.Start(App, Peer, new TransferExportChoices(TransferExport.Offer(Peer)).Selection(), "127.0.0.1", Port, Code);
                    Assert.That((await Flow!.Completion.WaitAsync(Long)).Delivered, Is.True);
                    Flow.Dispose();
                }
                WebPage Waiting = await Settled(Owner, S);
                Assert.That(FormOf(Waiting, "select"), Is.Not.Null);
                Clock.Advance(BeamReceivedPackage.UnusedLimit);
                WebPage Expired = await Owner.Get(Address);
                Assert.That(Notice(Expired), Is.EqualTo("Warning: " + BeamFlowWording.PackageExpired));
                Assert.That(FormOf(Expired, "select"), Is.Null);
                Assert.That(FormOf(Expired, "beamreceive"), Is.Not.Null, "the start again");
                Assert.That(Contents(S.Folder), Is.EqualTo(After), "nothing written");
            }
            finally
            {
                Directory.Delete(Peer, true);
            }
        }

        // the import's own apply for what arrived: a failure rolls back, one that can't put everything back is a manual recovery, at the
        // receiver only; an unsaved editor refuses the apply and the send; the sender learns none of it
        [Test]
        public async Task TheApplyOfWhatArrived_RollsBack_OrAsksForAManualRecovery_AtTheReceiverOnly()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            string Peer = PeerFolder(false);
            try
            {
                int Port = FreePort();
                Dictionary<string, string> Before = Contents(S.Folder);
                string Code = CodeOf(await Listen(Owner, Port));
                BeamSendOutcome Sent = await PeerSend(Peer, Port, Code);
                Assert.That(Sent.Words, Is.EqualTo(new[] { "The receiver has the settings. They are applied only if the person at the receiver confirms them there." }), "delivery only, whatever follows");
                await Settled(Owner, S);
                TransferApply.Step = (Name, Path_) =>
                {
                    if (Name == "commit")
                    {
                        throw new IOException("injected at " + Name + " " + S.Folder);
                    }
                };
                WebPage RolledBack = await PreviewAndApply(Owner);
                Assert.That(Said(RolledBack, "result"), Does.StartWith("Error: The import failed, and nothing was changed"));
                Assert.That(FormOf(RolledBack, "again"), Is.Null);
                Assert.That(Contents(S.Folder), Is.EqualTo(Before), "every file as before");
                Assert.That(RolledBack.Body, Does.Not.Contain("injected").And.Not.Contain(S.Folder));
                await Act(Owner, "cancel");

                int Seen = 0;
                TransferApply.Step = (Name, Path_) =>
                {
                    if (Name == "commit" || (Name == "rollback:General.yaml" && ++Seen == 1))
                    {
                        throw new IOException("injected at " + Name);
                    }
                };
                Code = CodeOf(await Listen(Owner, Port));
                Assert.That((await PeerSend(Peer, Port, Code)).Delivered, Is.True);
                await Settled(Owner, S);
                WebPage Recovery = await PreviewAndApply(Owner);
                Assert.That(Said(Recovery, "manual-recovery"), Is.EqualTo(TransferFlowWording.ManualRecovery));
                Assert.That(Said(Recovery, "result"), Does.Contain("Error: The import failed, and not everything could be put back."));
                TransferApply.Step = (Name, Path_) => { };
                await Act(Owner, "cancel");

                //an unsaved change in a settings form of this session: the apply is the core's refusal, the send is refused too
                File.WriteAllText(S.In("General.yaml"), GeneralText);
                Code = CodeOf(await Listen(Owner, Port));
                Assert.That((await PeerSend(Peer, Port, Code)).Delivered, Is.True);
                WebPage Arrived = await Settled(Owner, S);
                await Owner.Post("/settings/general", SettingsForm.Fields(await Owner.Get("/settings/general"), "check", ("f.refreshRidbDataDayInterval", "21")).ToArray());
                WebPage Preview = await Act(Owner, "select", Checked(await Owner.Get(Address), "select").Append(("action", "show")).ToArray());
                WebPage Blocked = await Act(Owner, "apply", ("confirm", TransferModel.ConfirmValue));
                Assert.That(Said(Blocked, "result"), Does.StartWith("Error:"), Blocked.Body);
                Assert.That(FormOf(Blocked, "again"), Is.Not.Null, "a refused apply wrote nothing: the preview may be shown again");
                Assert.That(File.ReadAllText(S.In("General.yaml")), Is.EqualTo(GeneralText), "nothing written");
                await Act(Owner, "cancel");
                Assert.That(Notice(await Act(Owner, "beamsend")), Does.Contain(BeamFlowWording.SendUnsaved));
            }
            finally
            {
                Directory.Delete(Peer, true);
            }
        }

        // web mode's stop: a listening receiver is stopped first (its port closed), and nothing of Beam is left
        [Test]
        public async Task WebModesStop_StopsTheReceiverFirst_AndLeavesNoListener()
        {
            var (S, Owner) = await Scene();
            int Port = FreePort();
            try
            {
                await Listen(Owner, Port);
                Assert.That(Free(Port), Is.False);
                var Clock = System.Diagnostics.Stopwatch.StartNew();
                await Task.Run(() => S.Host.App.StopAsync()).WaitAsync(TimeSpan.FromSeconds(30));
                Assert.That(Clock.Elapsed, Is.LessThan(TimeSpan.FromSeconds(15)), "never waited for beyond its own end");
                Assert.That(Free(Port), Is.True, "the port closed");
                Assert.That(S.Host.Service<WebBeam>().Busy, Is.False);
                Assert.That(S.Host.Service<WebTransfer>().IsBeaming, Is.False, "the transfer step given back");
            }
            finally
            {
                Owner.Dispose();
                await S.DisposeAsync();
            }
        }

        // web mode's stop during the apply of what arrived waits for the apply (it ends applied, never abandoned), and so does a browser
        // that goes away during it
        [Test]
        public async Task WebModesStop_AndABrowserThatGoesAway_DuringTheApplyOfWhatArrived_WaitForIt()
        {
            var (S, Owner) = await Scene();
            string Peer = PeerFolder(false);
            try
            {
                int Port = FreePort();
                string Code = CodeOf(await Listen(Owner, Port));
                Assert.That((await PeerSend(Peer, Port, Code)).Delivered, Is.True);
                WebPage Arrived = await Settled(Owner, S);
                WebPage Preview = await Act(Owner, "select", Checked(Arrived, "select").Append(("action", "show")).ToArray());
                using var Held = new ManualResetEventSlim(false);
                using var Reached = new ManualResetEventSlim(false);
                TransferApply.Step = (Name, Path_) =>
                {
                    if (Name == "commit")
                    {
                        Reached.Set();
                        Held.Wait(TimeSpan.FromSeconds(30));
                    }
                };
                using var Gone = new CancellationTokenSource();
                var Request = new HttpRequestMessage(HttpMethod.Post, Address + "?handler=apply")
                {
                    Content = new FormUrlEncodedContent(new[] { KeyValuePair.Create("state", StateOf(Preview, "apply")), KeyValuePair.Create("confirm", TransferModel.ConfirmValue), KeyValuePair.Create("__RequestVerificationToken", Owner.Token!) })
                };
                Task<HttpResponseMessage> Applying = Owner.SendCancellable(Request, Gone.Token);
                Assert.That(Reached.Wait(Long), Is.True, "the apply holds the lock");
                Gone.Cancel();
                //web mode's stop runs its stopping callbacks on the thread that asks for it, as a signal's does
                Task Stopping = Task.Run(() => S.Host.App.StopAsync());
                await Task.Delay(TimeSpan.FromSeconds(6.5));
                Assert.That(Stopping.IsCompleted, Is.False, "web mode's stop waits for the apply (beyond Kestrel's own five seconds)");
                Held.Set();
                await Stopping.WaitAsync(Long);
                Assert.That(File.ReadAllText(S.In("Beamed.yaml")), Is.EqualTo(PeerSearch), "applied, never abandoned");
                try
                {
                    await Applying;
                }
                catch (OperationCanceledException)
                {
                }
            }
            finally
            {
                TransferApply.Step = (Name, Path_) => { };
                Owner.Dispose();
                await S.DisposeAsync();
                Directory.Delete(Peer, true);
            }
        }
    }
}
