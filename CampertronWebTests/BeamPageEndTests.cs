using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Xml.Linq;
using CampertronLibrary.function.Transfer.Beam;
using CampertronLibrary.function.Transfer.Beam.Flow;
using CampertronWeb.Pages;
using static CampertronWebTests.TransferPageTests;
using SystemHost = CampertronWebTests.SystemPageTests.SystemHost;

namespace CampertronWebTests
{
    // Where a Beam activity's end falls beside its owner's page (TD-97)
    public enum EndAt
    {
        // the end is recorded before the page is asked for
        BeforeThePage,
        // the page looked, the activity was on, and it ends before the page is written
        AsThePageIsWritten,
        // the same, for the page the web UI's script takes ("?handler=view")
        AsTheScriptsPageIsWritten,
        // the flow shows its end, and its Completion does not say so yet
        ShownByTheFlowOnly,
        // the page was written while the activity was on, and it ends then
        AfterThePage
    }

    public enum SendEnds
    {
        Delivered,
        Refused,
        Broken,
        Stopped,
        TimedOut
    }

    public enum ReceiveEnds
    {
        Arrived,
        Stopped,
        TimedOut
    }

    // The end of a Beam activity, held where a test wants it, never by time: a page's look runs the test's step on its own thread before
    // the page is written (WebHostSettings.Diagnostics), and the web UI learns of a flow's end when the test lets it
    // (WebHostSettings.BeamCompletion), which holds no thread, neither the flow's nor a request's. Every wait of a test is bounded and
    // one that runs out fails it; a hold never lets go by itself, which would hide a test's mistake: Release does, and Dispose.
    internal sealed class BeamEndGate : IDisposable
    {
        private readonly ManualResetEventSlim Recorded_ = new(false);
        private readonly ManualResetEventSlim Shown_ = new(false);
        private TaskCompletionSource Let = Open();
        private Action? AtTheLook;
        private int Looks_;

        // how often a page looked at an activity that was on
        internal int Looks => Volatile.Read(ref Looks_);

        internal void Join(WebHostSettings Settings)
        {
            Action<WebDiagnosticPoint, int>? Own = Settings.Diagnostics;
            Settings.BeamCompletion = Held;
            Settings.Diagnostics = (Point, Detail) =>
            {
                Own?.Invoke(Point, Detail);
                switch (Point)
                {
                    case WebDiagnosticPoint.BeamActivityStarted:
                        Recorded_.Reset();
                        Shown_.Reset();
                        break;
                    case WebDiagnosticPoint.BeamSeenOn:
                        Interlocked.Increment(ref Looks_);
                        Interlocked.Exchange(ref AtTheLook, null)?.Invoke();
                        break;
                    case WebDiagnosticPoint.BeamActivityEnded:
                        Recorded_.Set();
                        break;
                }
            };
        }

        // the flow's completion, and then the test's: the flow has shown its end, and the web UI does not know that it is complete
        private async Task Held(Task Flow)
        {
            await Task.WhenAny(Flow);
            TaskCompletionSource Until = Volatile.Read(ref Let);
            Shown_.Set();
            await Until.Task;
        }

        private static TaskCompletionSource Closed() => new(TaskCreationOptions.RunContinuationsAsynchronously);
        private static TaskCompletionSource Open()
        {
            TaskCompletionSource Now = Closed();
            Now.SetResult();
            return Now;
        }

        // the next look that finds an activity on runs Then before its page is written, once
        internal void OnTheNextLook(Action Then) => Volatile.Write(ref AtTheLook, Then);
        // a flow's end stays the flow's until Release; asked for again while it holds, it is the same hold, which an end may be waiting on
        internal void HoldTheCompletion()
        {
            if (Volatile.Read(ref Let).Task.IsCompleted)
            {
                Volatile.Write(ref Let, Closed());
            }
        }
        internal void Release() => Volatile.Read(ref Let).TrySetResult();
        // a test that fails lets go of what it holds before its web UI stops
        public void Dispose() => Release();
        // the web UI recorded the activity's end
        internal void Recorded() => Expect(Recorded_, "the activity's end, recorded");
        // the flow shows its end
        internal void Shown() => Expect(Shown_, "the flow's end, shown");

        private static void Expect(ManualResetEventSlim Event, string What)
        {
            if (!Event.Wait(BeamPageTests.Long))
            {
                throw new TimeoutException("not in time: " + What);
            }
        }
    }

    // A receiver's address for a send: it accepts the connection and answers nothing until the test lets the send through to the real
    // receiver or breaks it, so the send is on for as long as the test needs
    internal sealed class BeamCrossing : IDisposable
    {
        private readonly TcpListener Listener = new TcpListener(IPAddress.Loopback, 0);
        private readonly Task<Socket> Accepted;
        private Socket? Onward;

        internal BeamCrossing()
        {
            Listener.Start();
            Accepted = Listener.AcceptSocketAsync();
        }

        internal int Port => ((IPEndPoint)Listener.LocalEndpoint).Port;

        internal void Through(int PeerPort)
        {
            Socket Sender = Connected();
            Onward = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            Onward.Connect(IPAddress.Loopback, PeerPort);
            _ = Copy(Sender, Onward);
            _ = Copy(Onward, Sender);
        }

        internal void Break() => Connected().Close();

        // the send connected and spoke: its first bytes wait here, unread (Through still carries them on). Its connection is then made,
        // so a time limit that runs out from now on ends its exchange, never its connect (Release dry run #264, §IC)
        internal void Spoken()
        {
            Socket Sender = Connected();
            if (!Sender.Poll(BeamPageTests.Long, SelectMode.SelectRead) || Sender.Available == 0)
            {
                throw new TimeoutException("the send did not speak");
            }
        }

        private Socket Connected() => Accepted.Wait(BeamPageTests.Long) ? Accepted.Result : throw new TimeoutException("the send did not connect");

        private static async Task Copy(Socket From, Socket To)
        {
            var Buffer = new byte[8192];
            try
            {
                int Got;
                while ((Got = await From.ReceiveAsync(Buffer.AsMemory())) > 0)
                {
                    await To.SendAsync(Buffer.AsMemory(0, Got));
                }
                To.Shutdown(SocketShutdown.Send);
            }
            catch (Exception ex) when (ex is SocketException or ObjectDisposedException)
            {
                //one side ended the connection
            }
        }

        public void Dispose()
        {
            Listener.Stop();
            Onward?.Dispose();
            if (Accepted.IsCompletedSuccessfully)
            {
                Accepted.Result.Dispose();
            }
        }
    }

    // The end of a Beam activity at its owner's page (TD-97; ER-43, ER-50; business-rules-settings §51): wherever the end falls beside
    // the page's look, the page shows the activity with what its script follows, or shows its end; and from any such page the script's
    // own two questions lead to that end, in its own words, with nothing pressed. Never a page that waits for something that is over,
    // never a success that was none. Deterministic: each end is held at its place (BeamEndGate), nothing sleeps.
    public partial class BeamPageTests
    {
        private static readonly string Delivered = "Info: " + BeamWording.SenderWords(BeamOutcome.Completed, BeamProblem.None);

        private static string WordsOf(SendEnds End) => End switch
        {
            SendEnds.Delivered => Delivered,
            SendEnds.Refused => "Error: " + BeamWording.SenderWords(BeamOutcome.Refused, BeamProblem.CodeNotAccepted),
            SendEnds.Broken => "Error: " + BeamWording.SenderWords(BeamOutcome.Failed, BeamProblem.TransferFailed),
            SendEnds.Stopped => "Error: " + BeamWording.SenderWords(BeamOutcome.Cancelled, BeamProblem.Cancelled),
            _ => "Error: " + BeamWording.SenderWords(BeamOutcome.Expired, BeamProblem.TimedOut)
        };

        private static string WordsOf(ReceiveEnds End) => "Info: " + End switch
        {
            ReceiveEnds.Arrived => BeamWording.ReceiverWords(BeamOutcome.Completed, BeamProblem.None),
            ReceiveEnds.Stopped => BeamWording.ReceiverWords(BeamOutcome.Cancelled, BeamProblem.Cancelled),
            _ => BeamWording.ReceiverWords(BeamOutcome.Expired, BeamProblem.TimedOut)
        };

        // the page is a step of a send or a receiver that goes on
        private static bool GoesOn(WebPage Page) => FormOf(Page, "beamstop") != null || FormOf(Page, "beamcancel") != null;

        private static XElement? LiveOf(WebPage Page) => Page.Xml().Descendants().SingleOrDefault(E => (string?)E.Attribute("id") == "live");
        private static string LiveAttribute(WebPage Page, string Name) => (string)LiveOf(Page)!.Attribute(Name)!;

        // What the web UI's script does with a page (Assets/live.js), without its clock: while the page names an operation it asks for
        // its state, shows nothing older than the page, and takes the page itself when the operation ended or looks different. The
        // page it ends at. A page of a step that goes on and names nothing to follow is TD-97's: it would stay like that
        private static async Task<WebPage> Follow(Browser Owner, WebPage Page, string Where)
        {
            for (int Step = 0; GoesOn(Page); Step++)
            {
                Assert.That(LiveOf(Page), Is.Not.Null, Where + ": the page shows a step that goes on and has nothing to follow: " + Said(Page, "status"));
                Assert.That(Step, Is.LessThan(3), Where + ": the page's script never reaches the end: " + Said(Page, "status"));
                string Key = LiveAttribute(Page, "data-key");
                JsonElement Answer = await Progress(Owner, Key);
                Assert.That(Answer.GetProperty("seq").GetInt64(), Is.GreaterThan(long.Parse(LiveAttribute(Page, "data-seq"))), Where + ": an answer newer than the page");
                Assert.That(Answer.GetProperty("state").GetString(), Is.EqualTo("ended"), Where + ": the end, which is recorded");
                Assert.That(Answer.GetProperty("key").GetString(), Is.EqualTo(Key));
                Assert.That(Answer.GetProperty("rank").GetInt32(), Is.GreaterThan(int.Parse(LiveAttribute(Page, "data-rank"))), Where + ": the end outranks every state of the page");
                Page = await Owner.Get(Address + "?handler=view");
            }
            return Page;
        }

        // A page that was written while the end fell: it shows the activity as it was at its look, with what its script follows
        private static void ShowsOn(WebPage Page, string Key, string Where)
        {
            Assert.That(GoesOn(Page), Is.True, Where + ": the activity was on when the page looked: " + Page.Body);
            Assert.That(LiveOf(Page), Is.Not.Null, Where + ": the page has what its script follows: " + Said(Page, "status"));
            Assert.That(LiveAttribute(Page, "data-key"), Is.EqualTo(Key), Where);
        }

        // The activity (its page Going, with its key) ended by Cause at the place At; the page the owner's script is then at
        private static async Task<WebPage> EndedAt(EndAt At, BeamEndGate Gate, Browser Owner, WebPage Going, Action Cause)
        {
            string Key = LiveAttribute(Going, "data-key");
            string Where = At.ToString();
            WebPage Page = Going;
            switch (At)
            {
                case EndAt.BeforeThePage:
                    Cause();
                    Gate.Recorded();
                    Page = await Owner.Get(Address);
                    Assert.That(GoesOn(Page), Is.False, Where + ": the end at once: " + Said(Page, "status"));
                    break;
                case EndAt.AsThePageIsWritten:
                case EndAt.AsTheScriptsPageIsWritten:
                    int Looks = Gate.Looks;
                    Gate.OnTheNextLook(() =>
                    {
                        Cause();
                        Gate.Recorded();
                    });
                    Page = await Owner.Get(At == EndAt.AsThePageIsWritten ? Address : Address + "?handler=view");
                    Assert.That(Gate.Looks, Is.EqualTo(Looks + 1), Where + ": the page looked once, and the end fell right after");
                    ShowsOn(Page, Key, Where);
                    break;
                case EndAt.ShownByTheFlowOnly:
                    Gate.HoldTheCompletion();
                    try
                    {
                        Cause();
                        Gate.Shown();
                        Page = await Owner.Get(Address);
                        ShowsOn(Page, Key, Where);
                        JsonElement Before = await Progress(Owner, Key);
                        Assert.That(Before.GetProperty("state").GetString(), Is.Not.EqualTo("replaced"), Where + ": still this activity's");
                        Assert.That(Before.GetProperty("state").GetString(), Is.Not.EqualTo("ended"), Where + ": the end is not the page's to take yet");
                        Page = await Owner.Get(Address + "?handler=view");
                        ShowsOn(Page, Key, Where + ", the script's page");
                    }
                    finally
                    {
                        Gate.Release();
                    }
                    Gate.Recorded();
                    break;
                default:
                    Cause();
                    Gate.Recorded();
                    break;
            }
            return await Follow(Owner, Page, Where);
        }

        // after the end: looking again, by the page or its script, shows the same end and takes nothing; the activity's key names
        // nothing that goes on; the web UI's one transfer step is free
        private static async Task StaysEnded(SystemHost S, Browser Owner, WebPage End, string Key)
        {
            string Words = Said(End, "status")!;
            for (int I = 0; I < 3; I++)
            {
                WebPage Again = await Owner.Get(I == 1 ? Address + "?handler=view" : Address);
                Assert.That((GoesOn(Again), Said(Again, "status")), Is.EqualTo((false, Words)), "looked at again: " + I);
                JsonElement Late = await Progress(Owner, Key);
                Assert.That(Late.GetProperty("state").GetString(), Is.EqualTo("replaced"), "a question that comes late is told nothing of a state that is over");
                Assert.That(Late.TryGetProperty("fields", out JsonElement _), Is.False);
            }
            Assert.That(S.Host.Service<WebBeam>().Busy, Is.False);
            Assert.That(S.Host.Service<WebTransfer>().Probe().Held, Is.Null, "the transfer step given back");
        }

        // a send on its page, waiting at the crossing for the test
        private static async Task<WebPage> SendWaiting(Browser Owner, BeamCrossing Crossing, string Code)
        {
            await SendToReview(Owner, "127.0.0.1", Crossing.Port);
            WebPage Going = await SendNow(Owner, Code);
            Assert.That(GoesOn(Going), Is.True, Going.Body);
            Assert.That(LiveOf(Going), Is.Not.Null, "a live page while it goes on");
            return Going;
        }

        // the owner's Stop of the activity, whose end comes after the Stop's own bounded wait: the wait is over before the test lets the
        // end be recorded. The page's POST, without the page that follows
        private static async Task StopAsked(Browser Owner, string Handler)
        {
            WebPage Page = await Owner.Get(Address);
            WebPage Posted = await Owner.Post(Address + "?handler=" + Handler, ("state", StateOf(Page, Handler)));
            Assert.That(Posted.Status, Is.EqualTo(HttpStatusCode.Redirect), Posted.Body);
        }

        [Test]
        public async Task ASendsEnd_WhereverItFalls_IsReachedByItsPageItself_InItsOwnWords([Values] SendEnds End, [Values] EndAt At)
        {
            var Gate = new BeamEndGate();
            var Clock = new BeamTestClock();
            var (S, Owner) = await Scene(Files: false, Time: Clock, More: Settings =>
            {
                Gate.Join(Settings);
                Settings.BeamStopWait = End == SendEnds.Stopped ? TimeSpan.FromMilliseconds(50) : Settings.BeamStopWait;
            });
            await using SystemHost _ = S;
            using Browser __ = Owner;
            using BeamEndGate ___ = Gate;
            int Port = FreePort();
            using PeerReceiver Peer = PeerReceiver.Start(Port);
            using var Crossing = new BeamCrossing();
            string Wrong = Peer.Code.Substring(0, 13) + (Peer.Code[13] == 'A' ? "B" : "A");
            WebPage Going = await SendWaiting(Owner, Crossing, End == SendEnds.Refused ? Wrong : Peer.Code);
            string Key = LiveAttribute(Going, "data-key");
            Action Cause = () => Crossing.Through(Port);
            switch (End)
            {
                case SendEnds.Broken:
                    Cause = Crossing.Break;
                    break;
                case SendEnds.TimedOut:
                    //its two minutes run out once it is past its connect, whose own end would be another one
                    Crossing.Spoken();
                    Cause = () => Clock.Advance(TimeSpan.FromMinutes(2) + TimeSpan.FromSeconds(1));
                    break;
                case SendEnds.Stopped:
                    //Cancel pressed, its own bounded wait over, and the end still on its way
                    Gate.HoldTheCompletion();
                    await StopAsked(Owner, "beamcancel");
                    WebPage Stopping = await Owner.Get(Address);
                    Assert.That((Said(Stopping, "status"), LiveOf(Stopping) != null), Is.EqualTo((BeamFlowWording.StoppingSend, true)), "the page while the stop goes on");
                    Cause = Gate.Release;
                    if (At == EndAt.ShownByTheFlowOnly)
                    {
                        Cause = () => { };
                    }
                    break;
            }
            WebPage Ended = await EndedAt(At, Gate, Owner, Going, Cause);
            Assert.That(Said(Ended, "status"), Is.EqualTo(WordsOf(End)), At.ToString());
            Assert.That(Said(Ended, "after"), End == SendEnds.Delivered ? Is.EqualTo(BeamFlowWording.DeliveryOnly) : Is.Null);
            Assert.That(Focused(Ended), Is.EqualTo("status"), "the end takes the focus");
            Assert.That(Ended.Body.Contains(WebTransferWording.SendResultHeading, StringComparison.Ordinal), Is.True);
            await StaysEnded(S, Owner, Ended, Key);
            Assert.That((await Peer_(Peer, End == SendEnds.Delivered)) != null, Is.EqualTo(End == SendEnds.Delivered), "what the receiver has agrees with what the page says");
        }

        // what arrived at the peer when a send was delivered; nothing is waited for otherwise (its receiver goes on)
        private static async Task<object?> Peer_(PeerReceiver Peer, bool Delivered) => Delivered ? await Peer.Arrived() : Peer.Flow.TakePackage();

        [Test]
        public async Task AReceiversEnd_WhereverItFalls_IsReachedByItsPageItself_InItsOwnWords([Values] ReceiveEnds End, [Values] EndAt At)
        {
            var Gate = new BeamEndGate();
            var Clock = new BeamTestClock();
            var (S, Owner) = await Scene(Time: Clock, More: Settings =>
            {
                Gate.Join(Settings);
                Settings.BeamStopWait = End == ReceiveEnds.Stopped ? TimeSpan.FromMilliseconds(50) : Settings.BeamStopWait;
            });
            await using SystemHost _ = S;
            using Browser __ = Owner;
            using BeamEndGate ___ = Gate;
            string Folder = PeerFolder(false);
            Task<BeamSendOutcome>? Sent = null;
            try
            {
                int Port = FreePort();
                WebPage Going = await Listen(Owner, Port);
                string Code = CodeOf(Going);
                string Key = LiveAttribute(Going, "data-key");
                Action Cause = () => Sent = Task.Run(() => PeerSend(Folder, Port, Code));
                switch (End)
                {
                    case ReceiveEnds.TimedOut:
                        Cause = () => Clock.Advance(TimeSpan.FromMinutes(10) + TimeSpan.FromSeconds(1));
                        break;
                    case ReceiveEnds.Stopped:
                        Gate.HoldTheCompletion();
                        await StopAsked(Owner, "beamstop");
                        WebPage Stopping = await Owner.Get(Address);
                        Assert.That((Said(Stopping, "status"), LiveOf(Stopping) != null), Is.EqualTo((BeamFlowWording.StoppingReceiver, true)), "the page while the stop goes on");
                        Cause = At == EndAt.ShownByTheFlowOnly ? () => { } : Gate.Release;
                        break;
                }
                WebPage Ended = await EndedAt(At, Gate, Owner, Going, Cause);
                Assert.That(Said(Ended, "status"), End == ReceiveEnds.Arrived ? Does.StartWith(WordsOf(End)) : Is.EqualTo(WordsOf(End)), At.ToString());
                Assert.That(FormOf(Ended, "select") != null, Is.EqualTo(End == ReceiveEnds.Arrived), "the import's choices only for what arrived");
                Assert.That(Ended.Body, Does.Not.Contain(Code), "the code is over");
                Assert.That(Free(Port), Is.True, "the port closed");
                if (End == ReceiveEnds.Arrived)
                {
                    Assert.That((await Sent!).Delivered, Is.True);
                    Assert.That(File.ReadAllText(S.In("General.yaml")), Is.EqualTo(GeneralText), "nothing applied");
                }
                else
                {
                    await StaysEnded(S, Owner, Ended, Key);
                }
            }
            finally
            {
                Directory.Delete(Folder, true);
            }
        }

        // one send right after the other: Cancel on the first's page, pressed after that send had ended, says its delivery and never a
        // stop; the second's page never shows the first's end, and the first's key, asked late, names nothing of the second
        [Test]
        public async Task TwoSends_OneRightAfterTheOther_EachReachItsOwnEnd_AndALatePageOfTheFirstSeesNothingOfTheSecondsState()
        {
            var Gate = new BeamEndGate();
            var (S, Owner) = await Scene(Files: false, More: Gate.Join);
            await using SystemHost _ = S;
            using Browser __ = Owner;
            using BeamEndGate ___ = Gate;
            int Port = FreePort();
            using PeerReceiver Peer = PeerReceiver.Start(Port);
            using var First = new BeamCrossing();
            WebPage Going = await SendWaiting(Owner, First, Peer.Code);
            string FirstKey = LiveAttribute(Going, "data-key");
            Gate.OnTheNextLook(() =>
            {
                First.Through(Port);
                Gate.Recorded();
            });
            WebPage Written = await Owner.Get(Address);
            ShowsOn(Written, FirstKey, "the first send's page");
            await Owner.Post(Address + "?handler=beamcancel", ("state", StateOf(Written, "beamcancel")));
            WebPage Told = await Owner.Get(Address);
            Assert.That(Said(Told, "status"), Is.EqualTo(Delivered), "Cancel after the end: the delivery, not a stop");
            Assert.That(await Peer.Arrived(), Is.Not.Null);
            await Act(Owner, "cancel");

            using var Second = new BeamCrossing();
            WebPage Next = await SendWaiting(Owner, Second, "AAAA-BBBB-CCCC");
            string SecondKey = LiveAttribute(Next, "data-key");
            Assert.That(SecondKey, Is.Not.EqualTo(FirstKey));
            Assert.That(Next.Body, Does.Not.Contain(Delivered).And.Not.Contain(FirstKey), "nothing of the first send");
            JsonElement Late = await Progress(Owner, FirstKey);
            Assert.That((Late.GetProperty("state").GetString(), Late.TryGetProperty("fields", out JsonElement _), Late.TryGetProperty("key", out JsonElement _)), Is.EqualTo(("replaced", false, false)));
            WebPage Ended = await EndedAt(EndAt.AsThePageIsWritten, Gate, Owner, Next, Second.Break);
            Assert.That(Said(Ended, "status"), Is.EqualTo(WordsOf(SendEnds.Broken)), "the second send's own end");
            await StaysEnded(S, Owner, Ended, SecondKey);
        }

        // while an end falls, and until its owner's page took it, it is the owner's alone: another session, and a browser that is not
        // signed in, are told nothing of it and take nothing of it, whatever key or form state they send
        [TestCase(EndAt.AsThePageIsWritten)]
        [TestCase(EndAt.ShownByTheFlowOnly)]
        public async Task AnEnd_IsItsOwnersAlone_WhileItFalls_AndUntilItIsTaken(EndAt At)
        {
            var Gate = new BeamEndGate();
            var (S, Owner) = await Scene(More: Gate.Join);
            await using SystemHost _ = S;
            using Browser __ = Owner;
            using BeamEndGate ___ = Gate;
            using Browser Other = await S.Host.SignedIn();
            using Browser Stranger = S.Host.Browser();
            string Folder = PeerFolder(false);
            try
            {
                int Port = FreePort();
                WebPage Going = await Listen(Owner, Port);
                string Code = CodeOf(Going);
                string Key = LiveAttribute(Going, "data-key");
                Task<BeamSendOutcome>? Sent = null;
                void Cause() => Sent = Task.Run(() => PeerSend(Folder, Port, Code));
                if (At == EndAt.ShownByTheFlowOnly)
                {
                    Gate.HoldTheCompletion();
                    Cause();
                    Gate.Shown();
                }
                else
                {
                    Gate.OnTheNextLook(() =>
                    {
                        Cause();
                        Gate.Recorded();
                    });
                }
                WebPage Written = await Owner.Get(Address);
                ShowsOn(Written, Key, At.ToString());

                foreach (string Question in new[] { "", "?handler=view", "?handler=progress&key=" + Uri.EscapeDataString(Key) })
                {
                    WebPage Seen = await Other.Get(Address + Question);
                    Assert.That(Seen.Status, Is.EqualTo(HttpStatusCode.OK));
                    Assert.That(Seen.Body, Does.Not.Contain(Key).And.Not.Contain(Code).And.Not.Contain(WordsOf(ReceiveEnds.Arrived)), "another session: " + Question);
                    if (Question.Contains("progress", StringComparison.Ordinal))
                    {
                        Assert.That(JsonDocument.Parse(Seen.Body).RootElement.GetProperty("state").GetString(), Is.EqualTo("replaced"));
                    }
                    else
                    {
                        Assert.That((GoesOn(Seen), LiveOf(Seen) != null, FormOf(Seen, "select") != null), Is.EqualTo((false, false, false)));
                        Assert.That(Said(Seen, "beam-elsewhere"), Is.EqualTo(At == EndAt.ShownByTheFlowOnly ? WebTransferWording.BeamElsewhereNote : null), "only that Beam is on, while it is");
                    }
                    WebPage Refused = await Stranger.Get(Address + Question);
                    Assert.That((Refused.Status, Refused.Location?.StartsWith("/signin", StringComparison.Ordinal)), Is.EqualTo((HttpStatusCode.Redirect, true)), "not signed in: " + Question);
                    Assert.That(Refused.Body, Does.Not.Contain(Key));
                }
                await Other.Post(Address + "?handler=beamstop", ("state", StateOf(Written, "beamstop")));
                Assert.That(Notice(await Other.Get(Address)), Does.Contain(WebTransferWording.Stale), "the owner's form state is worth nothing to another session");

                if (At == EndAt.ShownByTheFlowOnly)
                {
                    Gate.Release();
                    Gate.Recorded();
                }
                Assert.That(S.Host.Service<WebBeam>().Probe().EndsUntaken, Is.EqualTo(1), "nobody took the end");
                WebPage Ended = await Follow(Owner, Written, At.ToString());
                Assert.That(FormOf(Ended, "select"), Is.Not.Null, "the owner's page has what arrived");
                Assert.That(S.Host.Service<WebBeam>().Probe().EndsUntaken, Is.Zero, "taken once");
                Assert.That((await Sent!).Delivered, Is.True);
            }
            finally
            {
                Directory.Delete(Folder, true);
            }
        }

        // the session's end as its page is written: the receiver stops and the session's steps are over, so the page shows no step that
        // goes on, no code and nothing to follow; the next question goes to the sign-in, and a new session finds nothing
        [Test]
        public async Task ASignOut_AsThePageIsWritten_LeavesNothingToTake()
        {
            var Gate = new BeamEndGate();
            var (S, Owner) = await Scene(More: Gate.Join);
            await using SystemHost _ = S;
            using Browser __ = Owner;
            using BeamEndGate ___ = Gate;
            int Port = FreePort();
            WebPage Going = await Listen(Owner, Port);
            string Key = LiveAttribute(Going, "data-key"), Code = CodeOf(Going);
            using var Tab = new Browser(S.Host.Root);
            foreach (Cookie One in Owner.Cookies.GetCookies(S.Host.Root))
            {
                Tab.Cookies.Add(S.Host.Root, new Cookie(One.Name, One.Value));
            }
            await Tab.Get(Address);
            string? Out = null;
            Gate.OnTheNextLook(() =>
            {
                Out = Tab.Post("/signout").WaitAsync(Long).GetAwaiter().GetResult().Location;
                Gate.Recorded();
            });
            WebPage Written = await Owner.Get(Address);
            Assert.That((GoesOn(Written), LiveOf(Written) != null, Written.Body.Contains(Code, StringComparison.Ordinal)), Is.EqualTo((false, false, false)), "the page that was being written");
            Assert.That(Out, Is.EqualTo("/signin?notice=signed-out"), "signed out while the page was being written");
            Assert.That(Free(Port), Is.True, "the receiver stopped with its session");
            WebPage Asked = await Owner.Get(Address + "?handler=progress&key=" + Uri.EscapeDataString(Key));
            Assert.That(Asked.Location, Does.StartWith("/signin"), "what the script says as signed out");
            Assert.That(S.Host.Service<WebBeam>().Probe().EndsUntaken, Is.Zero, "an end of a session that is over is kept for nobody");
            using Browser Again = await S.Host.SignedIn();
            Assert.That(FormOf(await Again.Get(Address), "beamreceive"), Is.Not.Null);
        }
    }
}
