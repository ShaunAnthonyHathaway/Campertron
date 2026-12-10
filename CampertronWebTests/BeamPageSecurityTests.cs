using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using CampertronLibrary.function.Transfer.Beam.Flow;
using CampertronWeb.Pages;
using static CampertronWebTests.TransferPageTests;
using SystemHost = CampertronWebTests.SystemPageTests.SystemHost;

namespace CampertronWebTests
{
    // A clock whose time and timers the test moves (a receiver's 10 minutes, its second's pause, a received package's 15 minutes),
    // as the desktop GUI's Beam tests have it
    internal sealed class BeamTestClock : TimeProvider
    {
        private readonly object Gate = new object();
        private readonly List<Timer_> Timers = new List<Timer_>();
        private DateTimeOffset Now = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow()
        {
            lock (Gate)
            {
                return Now;
            }
        }

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => GetUtcNow().Ticks;

        public override ITimer CreateTimer(TimerCallback Callback, object? State, TimeSpan DueTime, TimeSpan Period)
        {
            var Timer = new Timer_(this, Callback, State);
            Timer.Change(DueTime, Period);
            return Timer;
        }

        internal void Advance(TimeSpan By)
        {
            List<Timer_> Due;
            lock (Gate)
            {
                Now += By;
                Due = Timers.Where(T => T.Due <= Now).ToList();
                foreach (Timer_ Timer in Due)
                {
                    Timers.Remove(Timer);
                }
            }
            foreach (Timer_ Timer in Due)
            {
                Timer.Fire();
            }
        }

        private sealed class Timer_ : ITimer
        {
            private readonly BeamTestClock Clock;
            private readonly TimerCallback Callback;
            private readonly object? State;
            private TimeSpan Period = Timeout.InfiniteTimeSpan;
            internal DateTimeOffset Due;

            internal Timer_(BeamTestClock Clock, TimerCallback Callback, object? State)
            {
                this.Clock = Clock;
                this.Callback = Callback;
                this.State = State;
            }

            public bool Change(TimeSpan DueTime, TimeSpan Period)
            {
                lock (Clock.Gate)
                {
                    Clock.Timers.Remove(this);
                    this.Period = Period;
                    if (DueTime != Timeout.InfiniteTimeSpan)
                    {
                        Due = Clock.Now + DueTime;
                        Clock.Timers.Add(this);
                    }
                }
                return true;
            }

            internal void Fire()
            {
                Callback(State);
                if (Period != Timeout.InfiniteTimeSpan && Period > TimeSpan.Zero)
                {
                    Change(Period, Period);
                }
            }

            public void Dispose()
            {
                lock (Clock.Gate)
                {
                    Clock.Timers.Remove(this);
                }
            }

            public ValueTask DisposeAsync()
            {
                Dispose();
                return ValueTask.CompletedTask;
            }
        }
    }

    // Beam's web adapter and the web UI's protection (D154; ER-38): every Beam action needs the sign-in, the form's token, the
    // browser's own Origin and an allowed Host, the step's token, the page's own rate limit and, for a receiver's start and a send, the
    // key derivations' too; one session owns its receiver or send and its code; a sign-out stops it; the code is never in an address, a
    // title, a live region, the script's answer or a console line; and no address of the web host reaches Beam, whatever a request says.
    public partial class BeamPageTests
    {
        private static readonly string[] Actions = { "beamsend", "beamdestination", "beamtarget", "beamsendnow", "beamcancel", "beamreceive", "beamstart", "beamstop", "beamspell" };

        [Test]
        public async Task EveryBeamAction_NeedsTheSignIn_TheFormsToken_TheOrigin_AndAnAllowedHost_ElseNothingStarts()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            int Port = FreePort();
            using Browser Visitor = S.Host.Browser();
            foreach (string Action in Actions)
            {
                WebPage Anonymous = await Visitor.Post(Address + "?handler=" + Action, ("state", "x"), ("port", Port.ToString()), ("address", "127.0.0.1"), ("code", "AAAA-BBBB-CCCC"));
                Assert.That((Anonymous.Status, Anonymous.Location?.StartsWith("/signin", StringComparison.Ordinal)), Is.EqualTo((HttpStatusCode.Redirect, true)), Action + ": the sign-in first");
            }
            WebPage Start = await Owner.Get(Address);
            string State = StateOf(Start, "beamreceive");
            string Token = Owner.Token!;
            Owner.Token = null;
            Assert.That((await Owner.Post(Address + "?handler=beamreceive", ("state", State))).Status, Is.EqualTo(HttpStatusCode.BadRequest), "no form token");
            Owner.Token = Token;
            Owner.Origin = "http://evil.example";
            Assert.That((await Owner.Post(Address + "?handler=beamreceive", ("state", State))).Status, Is.EqualTo(HttpStatusCode.Forbidden), "another site's Origin");
            Owner.Origin = S.Host.Root.GetLeftPart(UriPartial.Authority);
            Owner.Headers["Host"] = "evil.example";
            Assert.That((await Owner.Post(Address + "?handler=beamreceive", ("state", State))).Status, Is.EqualTo(HttpStatusCode.BadRequest), "a Host that is not this computer's");
            Owner.Headers.Remove("Host");
            Assert.That(S.Host.Service<WebBeam>().Made, Is.False, "nothing of Beam was made");
            Assert.That((await Owner.Get(Address)).Xml().Descendants("form").Any(F => (string?)F.Attribute("action") == Address + "?handler=beamstart"), Is.False, "the step did not move");

            //a page that is out of date (an old step's token) starts nothing
            WebPage Setup = await Act(Owner, "beamreceive");
            string Old = StateOf(Setup, "beamstart");
            await Act(Owner, "cancel");
            await ActWith(Owner, "beamreceive", null);
            WebPage Refused = await ActWith(Owner, "beamstart", Old, ("port", Port.ToString()), ("scope", "this"));
            Assert.That(Notice(Refused), Does.Contain(WebTransferWording.Stale));
            Assert.That(Free(Port), Is.True, "an old page's Start starts nothing");
        }

        [Test]
        public async Task AnAddressThatNamesItsHandlerTwice_IsRefused_BeforeTheSignIn_AndRunsNothing()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            int Port = FreePort();
            WebPage Setup = await Act(Owner, "beamreceive");
            foreach (string Query in new[] { "?handler=beamstart&handler=beamstop", "?handler=beamstop&handler=beamstart", "?handler=beamstart&HANDLER=beamstart", "?handler=beam-start" })
            {
                WebPage Answer = await Owner.Post(Address + Query, ("state", StateOf(Setup, "beamstart")), ("port", Port.ToString()), ("scope", "this"));
                Assert.That(Answer.Status, Is.EqualTo(HttpStatusCode.BadRequest), Query);
            }
            Assert.That(Free(Port), Is.True, "nothing listens");
            Assert.That(FormOf(await Owner.Get(Address), "beamstart"), Is.Not.Null, "the step is as it was");
        }

        // the page's own limit counts every Beam POST; a receiver's start and a send count with the key derivations as well (five a
        // minute from a client), whatever their step's token, so starting again and again can't keep the computer deriving keys
        [TestCase("beamstart")]
        [TestCase("beamsendnow")]
        public async Task AStartOrASend_CountsWithTheKeyDerivations_AndTheSixthInAMinuteIsRefused(string Handler)
        {
            var (S, Owner) = await Scene(More: Settings =>
            {
                Settings.PassphraseChecksPerClient = CampertronWebHost.PassphraseChecksPerClient;
                Settings.TransferActionsPerClient = CampertronWebHost.TransferActionsPerClient;
            });
            await using SystemHost _ = S;
            using Browser __ = Owner;
            await Owner.Get(Address);
            for (int i = 0; i < CampertronWebHost.PassphraseChecksPerClient; i++)
            {
                WebPage Counted = await Owner.Post(Address + "?handler=" + Handler, ("state", "stale"));
                Assert.That(Counted.Status, Is.EqualTo(HttpStatusCode.Redirect), "counted, and refused by its step (" + i + ")");
            }
            WebPage Limited = await Owner.Post(Address + "?handler=" + Handler, ("state", "stale"));
            Assert.That(Limited.Status, Is.EqualTo(HttpStatusCode.TooManyRequests));
            Assert.That((await Owner.Post(Address + "?handler=beamreceive", ("state", "stale"))).Status, Is.EqualTo(HttpStatusCode.Redirect), "another Beam action still within the page's own limit");
            Assert.That(S.Host.Service<WebBeam>().Made, Is.False);
        }

        // one session owns its receiver: another signed-in session sees only that Beam is on, never the code, can't stop or observe it,
        // and its own Export, Import and Beam wait in Beam's words
        [Test]
        public async Task AnotherSession_SeesOnlyThatBeamIsOn_AndCanNeitherSeeTheCodeNorStopOrObserveTheReceiver()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            using Browser Other = await S.Host.SignedIn();
            int Port = FreePort();
            WebPage Listening = await Listen(Owner, Port);
            string Code = CodeOf(Listening);
            string Key = (string)Listening.Xml().Descendants().Single(E => (string?)E.Attribute("id") == "live").Attribute("data-key")!;

            WebPage Seen = await Other.Get(Address);
            Assert.That(Seen.Body, Does.Not.Contain(Code).And.Not.Contain(Key), "nothing of the owner's receiver");
            Assert.That(Said(Seen, "beam-elsewhere"), Is.EqualTo(WebTransferWording.BeamElsewhereNote));
            Assert.That(Said(await Other.Get("/settings/system"), "transfer-beam-elsewhere"), Is.EqualTo(WebTransferWording.BeamElsewhereNote));
            Assert.That(Notice(await Act(Other, "beamreceive")), Does.Contain(WebTransferWording.BeamElsewhere));
            Assert.That(Notice(await Act(Other, "beamsend")), Does.Contain(WebTransferWording.BeamElsewhere));
            WebPage Choices = await Act(Other, "export");
            await Act(Other, "choose", Checked(Choices, "choose").Append(("action", "continue")).ToArray());
            await Download(Other, true, null, null);
            Assert.That(Notice(await Other.Get(Address)), Does.Contain(WebTransferWording.BeamElsewhere), "an export step waits too");
            await Act(Other, "cancel");
            //the owner's key and the owner's state are worth nothing to another session
            WebPage Stop = await Other.Post(Address + "?handler=beamstop", ("state", StateOf(Listening, "beamstop")));
            Assert.That(Stop.Status, Is.EqualTo(HttpStatusCode.Redirect));
            Assert.That(Notice(await Other.Get(Address)), Does.Contain(WebTransferWording.Stale));
            WebPage Observed = await Other.Get(Address + "?handler=progress&key=" + Uri.EscapeDataString(Key));
            Assert.That(JsonDocument.Parse(Observed.Body).RootElement.GetProperty("state").GetString(), Is.EqualTo("replaced"));
            Assert.That(Free(Port), Is.False, "the owner's receiver goes on");
            Assert.That(CodeOf(await Owner.Get(Address)), Is.EqualTo(Code), "and its page still shows its code");
        }

        // a sign-out ends the session: its receiver stops (the port closes) and nothing of it is left for a new session
        [Test]
        public async Task SignOut_StopsTheSessionsReceiver_AndANewSessionFindsNothingOfIt()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            int Port = FreePort();
            await Listen(Owner, Port);
            Assert.That(Free(Port), Is.False);
            WebPage Out = await Owner.Post("/signout");
            Assert.That(Out.Location, Is.EqualTo("/signin?notice=signed-out"));
            Assert.That(Free(Port), Is.True, "the port closed with the session");
            using Browser Again = await S.Host.SignedIn();
            WebPage Page = await Again.Get(Address);
            Assert.That(FormOf(Page, "beamreceive"), Is.Not.Null, "the start");
            Assert.That(Page.Xml().Descendants().Any(E => (string?)E.Attribute("id") == "beam-elsewhere"), Is.False, "nothing on");
        }

        // the page's script only looks: its answer and its page for the script never renew the session (WebLive.IsObservation), so a
        // receiver's page left open ends with the session's idle time like any other, and the session's end stops the receiver
        [Test]
        public async Task ThePagesScript_NeverRenewsTheSession_AndTheSessionsIdleEndStopsTheReceiver()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            int Port = FreePort();
            WebPage Listening = await Listen(Owner, Port);
            string Key = (string)Listening.Xml().Descendants().Single(E => (string?)E.Attribute("id") == "live").Attribute("data-key")!;
            S.Host.Now += WebSessions.IdleTimeout - TimeSpan.FromMinutes(1);
            for (int i = 0; i < 3; i++)
            {
                Assert.That((await Owner.Get(Address + "?handler=progress&key=" + Uri.EscapeDataString(Key))).Status, Is.EqualTo(HttpStatusCode.OK));
                Assert.That((await Owner.Get(Address + "?handler=view")).Status, Is.EqualTo(HttpStatusCode.OK));
            }
            S.Host.Now += TimeSpan.FromMinutes(2);
            WebPage Ended = await Owner.Get(Address);
            Assert.That(Ended.Location, Does.StartWith("/signin"), "the session ended at its idle time, the script's requests notwithstanding");
            Assert.That(Free(Port), Is.True, "and its receiver with it");
        }

        // a delivery the owner never looked at, then a sign-out: what arrived is discarded with the session
        [Test]
        public async Task SignOut_AfterADelivery_DiscardsWhatArrived()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            string Peer = PeerFolder();
            try
            {
                int Port = FreePort();
                string Code = CodeOf(await Listen(Owner, Port));
                Assert.That((await PeerSend(Peer, Port, Code)).Delivered, Is.True);
                await Owner.Post("/signout");
                using Browser Again = await S.Host.SignedIn();
                WebPage Page = await Again.Get(Address);
                Assert.That(FormOf(Page, "select"), Is.Null, "nothing to import");
                Assert.That(FormOf(Page, "beamreceive"), Is.Not.Null);
            }
            finally
            {
                Directory.Delete(Peer, true);
            }
        }

        // the code is on the owner's page only, while it is live: never in an address, the title, a live region or a status, the
        // script's answer, a redirect or a console line; after Spell the pairing code it is read character by character where the
        // focus goes, never in a live region; once the receiver ended it is on no page
        [Test]
        public async Task TheCode_IsNeverInAnAddressTheTitleALiveRegionOrTheScriptsAnswer_AndSpellIsItsOneWayToBeHeard()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            int Port = FreePort();
            WebPage Setup = await Act(Owner, "beamreceive");
            WebPage Posted = await Owner.Post(Address + "?handler=beamstart", ("state", StateOf(Setup, "beamstart")), ("port", Port.ToString()), ("scope", "this"));
            Assert.That(Posted.Location, Is.EqualTo(Address), "the redirect names no state");
            WebPage Listening = await Owner.Get(Address);
            string Code = CodeOf(Listening);
            XDocument Page = Listening.Xml();
            XElement Shown = Page.Descendants().Single(E => (string?)E.Attribute("id") == "beam-code");
            Assert.That((string?)Shown.Attribute("aria-hidden"), Is.EqualTo("true"), "kept out of the accessibility tree");
            Assert.That(Page.Descendants("title").Single().Value, Does.Not.Contain(Code));
            Assert.That(Page.Descendants().Where(E => E.Attribute("aria-live") != null || (string?)E.Attribute("role") is "status" or "alert" || (string?)E.Attribute("id") == "status")
                .Select(E => E.Value), Has.None.Contains(Code), "never in a live region or a status");
            Assert.That(Page.Descendants().Where(E => E != Shown).SelectMany(E => E.Attributes()).Where(A => A.Value.Contains(Code, StringComparison.Ordinal)).Select(A => A.Parent!.Attribute("id")?.Value + "/" + A.Name),
                Is.EqualTo(new[] { "beam-copy-code/data-copy-text" }), "only the Copy button's text to copy holds it");
            string Key = (string)Page.Descendants().Single(E => (string?)E.Attribute("id") == "live").Attribute("data-key")!;
            WebPage Progress = await Owner.Get(Address + "?handler=progress&key=" + Uri.EscapeDataString(Key));
            Assert.That(Progress.Body, Does.Not.Contain(Code).And.Not.Contain(Code.Replace("-", "")));
            JsonElement Answer = JsonDocument.Parse(Progress.Body).RootElement;
            Assert.That(Answer.GetProperty("state").GetString(), Is.EqualTo("listening"));
            Assert.That(Answer.GetProperty("fields").GetProperty("beam-time-left").GetString(), Is.EqualTo(BeamFlowWording.TimeLeft(TimeSpan.FromMinutes(10))));

            WebPage Spelled = await Act(Owner, "beamspell");
            XElement Spelling = Spelled.Xml().Descendants().Single(E => (string?)E.Attribute("id") == "beam-code-spelled");
            Assert.That(Spelling.Value, Is.EqualTo(BeamFlowWording.SpelledLabel + ": " + BeamFlowWording.Spelled(Code)));
            Assert.That(((string?)Spelling.Attribute("tabindex"), (string?)Spelling.Attribute("autofocus"), Spelling.Attribute("aria-live"), Spelling.Attribute("role")),
                Is.EqualTo(("-1", "autofocus", (XAttribute?)null, (XAttribute?)null)), "where the focus goes, never a live region");
            Assert.That(Focused(Spelled), Is.EqualTo("beam-code-spelled"));

            WebPage Stopped = await Act(Owner, "beamstop");
            Assert.That(Stopped.Body, Does.Not.Contain(Code).And.Not.Contain(BeamFlowWording.Spelled(Code)), "gone once the receiver ended");
            Assert.That(Said(Stopped, "status"), Is.EqualTo("Info: Stopped. Nothing was changed."));
            Assert.That(Free(Port), Is.True);
            WebPage Ended = await Owner.Get(Address + "?handler=progress&key=" + Uri.EscapeDataString(Key));
            Assert.That(JsonDocument.Parse(Ended.Body).RootElement.GetProperty("state").GetString(), Is.EqualTo("replaced"), "its end was taken; the key names nothing now");
            Assert.That(string.Join("\n", S.Host.Lines.Concat(S.Host.Warnings).Concat(S.Host.Errors)), Does.Not.Contain(Code));
        }

        // Beam is a socket of its own beside the web host: the web host answers a Beam Hello as a malformed HTTP request and makes
        // nothing of Beam; the receiver's port answers no HTTP; forwarded headers, the Host and the Origin never choose where it listens
        [Test]
        public async Task NoAddressOfTheWebHost_ReachesBeam_AndNoRequestsHeaderChoosesWhereItListens()
        {
            var (S, Owner) = await Scene(WebYaml: "passwordProtection: true\ntrustedProxies:\n  - 127.0.0.1/32\n");
            await using SystemHost _ = S;
            using Browser __ = Owner;
            //a Beam Hello (the protocol's mark) sent to the web host's port: HTTP's refusal, nothing of Beam made
            byte[] Hello = new byte[] { 1, 0, 0, 0, 114 }.Concat(System.Text.Encoding.ASCII.GetBytes("CAMPERTRON-BEAM")).Concat(new byte[115]).ToArray();
            using (var Client = new TcpClient())
            {
                await Client.ConnectAsync(IPAddress.Loopback, S.Host.Port);
                NetworkStream Stream = Client.GetStream();
                await Stream.WriteAsync(Hello);
                var Buffer = new byte[256];
                int Read = await Stream.ReadAsync(Buffer).AsTask().WaitAsync(Long);
                Assert.That(System.Text.Encoding.ASCII.GetString(Buffer, 0, Read), Does.StartWith("HTTP/1.1 400"));
            }
            Assert.That(S.Host.Service<WebBeam>().Made, Is.False);

            //a start through the trusted proxy that names another client address: this computer only, as chosen
            int Port = FreePort();
            Owner.Headers["X-Forwarded-For"] = "192.0.2.77";
            await Listen(Owner, Port);
            Assert.That(CanBind(IPAddress.Loopback, Port) || CanBind(IPAddress.IPv6Loopback, Port), Is.False, "both loopback addresses, as This computer only has it");
            //the receiver's port is Beam's: an HTTP request there gets no HTTP answer
            using (var Client = new TcpClient())
            {
                await Client.ConnectAsync(IPAddress.Loopback, Port);
                NetworkStream Stream = Client.GetStream();
                await Stream.WriteAsync(System.Text.Encoding.ASCII.GetBytes("GET / HTTP/1.1\r\nHost: 127.0.0.1\r\n\r\n"));
                var Buffer = new byte[64];
                int Read;
                try
                {
                    Read = await Stream.ReadAsync(Buffer).AsTask().WaitAsync(Long);
                }
                catch (IOException)
                {
                    Read = 0;
                }
                Assert.That(System.Text.Encoding.ASCII.GetString(Buffer, 0, Read), Does.Not.StartWith("HTTP/"), "Beam is not HTTP");
            }
            await Act(Owner, "beamstop");
            Owner.Headers.Remove("X-Forwarded-For");
        }

        // the web host's addresses are its pages and the four it maps itself (the stylesheet and icon, the favicon, the live script and
        // the health answer): none for Beam, so nothing reaches Beam through the web UI's port or a reverse proxy in front of it
        [Test]
        public async Task TheWebHost_MapsNoAddressForBeam_ItsAddressesAreItsPagesAndItsFourOwn()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            var Sources = (IEnumerable<Microsoft.AspNetCore.Routing.EndpointDataSource>)S.Host.App.Services.GetService(typeof(IEnumerable<Microsoft.AspNetCore.Routing.EndpointDataSource>))!;
            List<Microsoft.AspNetCore.Routing.RouteEndpoint> Endpoints = Sources.SelectMany(D => D.Endpoints).OfType<Microsoft.AspNetCore.Routing.RouteEndpoint>().ToList();
            List<string> Mapped = Endpoints.Where(E => E.Metadata.GetMetadata<Microsoft.AspNetCore.Mvc.RazorPages.CompiledPageActionDescriptor>() == null && E.Metadata.GetMetadata<Microsoft.AspNetCore.Mvc.RazorPages.PageActionDescriptor>() == null)
                .Select(E => E.RoutePattern.RawText!.TrimStart('/')).Distinct().OrderBy(R => R, StringComparer.Ordinal).ToList();
            Assert.That(Mapped, Is.EqualTo(new[] { "assets/live.js", "assets/{name}", "favicon.ico", "healthz" }), "the host's own addresses, none for Beam");
            Assert.That(Endpoints.Select(E => E.RoutePattern.RawText ?? string.Empty).Concat(Endpoints.Select(E => E.DisplayName ?? string.Empty)).Where(T => T.Contains("beam", StringComparison.OrdinalIgnoreCase)), Is.Empty);
        }

        // Local network listens only on the one address of this computer's own list the page showed, by its exact text: an address
        // the list does not hold, a wildcard or another family is refused at its field, and one the list holds but this computer has
        // not now is the flow's refusal; nothing falls back to another address, and nothing listens
        [Test]
        public async Task LocalNetwork_ListensOnlyOnTheOneListedAddressChosen_AndNeverFallsBack()
        {
            var Listed = new List<(IPAddress, string)> { (IPAddress.Parse("192.0.2.10"), "test0") };
            var (S, Owner) = await Scene(Addresses: Listed);
            await using SystemHost _ = S;
            using Browser __ = Owner;
            int Port = FreePort();
            WebPage Setup = await Act(Owner, "beamreceive");
            XElement Select = Setup.Xml().Descendants("select").Single(E => (string?)E.Attribute("id") == "beam-receive-address");
            Assert.That(Select.Elements("option").Select(O => ((string?)O.Attribute("value"), O.Value)), Is.EqualTo(new[] { ("", WebTransferWording.NoAddressChosen), ("192.0.2.10", "192.0.2.10 (test0)") }));
            Assert.That(Select.Elements("option").Any(O => O.Attribute("selected") != null), Is.False, "no address until one is chosen");
            foreach (string Wanted in new[] { "", "0.0.0.0", "::", "127.0.0.1", "192.0.2.11", "::ffff:192.0.2.10" })
            {
                WebPage Refused = await Act(Owner, "beamstart", ("scope", "network"), ("address", Wanted), ("port", Port.ToString()));
                Assert.That(Said(Refused, "beam-receive-address-error"), Is.EqualTo("Error: " + WebTransferWording.ReceiveAddressNone), Wanted);
                Assert.That((string?)Refused.Xml().Descendants("select").Single().Attribute("aria-invalid"), Is.EqualTo("true"));
                Assert.That(Focused(Refused), Is.EqualTo("beam-receive-address"));
            }
            WebPage NotHere = await Act(Owner, "beamstart", ("scope", "network"), ("address", "192.0.2.10"), ("port", Port.ToString()));
            Assert.That(Said(NotHere, "beam-receive-port-error"), Does.StartWith("Error: That address"), "the flow's own refusal");
            Assert.That(Free(Port), Is.True, "no other address or family taken instead");
            //no address at all: Local network can't be started, This computer only still can
            var (S2, Owner2) = await Scene(Addresses: new List<(IPAddress, string)>());
            await using SystemHost ___ = S2;
            using Browser ____ = Owner2;
            WebPage Empty = await Act(Owner2, "beamreceive");
            Assert.That(Said(Empty, "no-local-address"), Is.EqualTo(BeamFlowWording.NoLocalAddress));
            WebPage None = await Act(Owner2, "beamstart", ("scope", "network"), ("port", Port.ToString()));
            Assert.That(Said(None, "beam-receive-address-error"), Is.EqualTo("Error: " + BeamFlowWording.NoLocalAddress));
            Assert.That(Free(Port), Is.True);
        }

        // what a page sends in its fields is judged by the shared rules and said at its field, never repeated in a message; the code
        // is never written back
        [Test]
        public async Task TheFields_AreJudgedByTheSharedRules_SaidAtTheirFields_AndTheCodeIsNeverWrittenBack()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            WebPage Choices = await Act(Owner, "beamsend");
            WebPage Target = await BeamPageTests.Destination(Owner, await Act(Owner, "choose", Checked(Choices, "choose").Append(("action", "continue")).ToArray()), TransferModel.DestinationAnotherComputer);
            foreach ((string Address_, string Port, string Field, string Words) in new[]
            {
                ("campground.example", "8791", "beam-address", BeamFlowRules.CheckSendAddress("campground.example")!),
                ("0.0.0.0", "8791", "beam-address", BeamFlowRules.CheckSendAddress("0.0.0.0")!),
                ("http://127.0.0.1/", "8791", "beam-address", BeamFlowRules.CheckSendAddress("http://127.0.0.1/")!),
                ("127.0.0.1", "80", "beam-port", BeamFlowRules.CheckPort("80", true, out int _)!),
                ("127.0.0.1", "8791x", "beam-port", BeamFlowRules.CheckPort("8791x", true, out int _)!)
            })
            {
                WebPage Refused = await Act(Owner, "beamtarget", ("address", Address_), ("port", Port));
                Assert.That(Said(Refused, Field + "-error"), Is.EqualTo("Error: " + Words), Address_ + " " + Port);
                Assert.That(Focused(Refused), Is.EqualTo(Field));
                XElement Input = Refused.Xml().Descendants("input").Single(I => (string?)I.Attribute("id") == Field);
                Assert.That(((string?)Input.Attribute("aria-invalid"), (string?)Input.Attribute("aria-describedby")), Is.EqualTo(("true", Field == "beam-address" ? "beam-address-help beam-address-error" : "beam-port-help beam-port-error")));
                Assert.That(Notice(Refused), Is.Null, "said at its field");
            }
            WebPage Review = await Act(Owner, "beamtarget", ("address", "127.0.0.1"), ("port", "8791"));
            WebPage WrongCode = await Act(Owner, "beamsendnow", ("code", "ILO0-1111-ABCD"), ("confirm", TransferModel.ConfirmValue));
            Assert.That(Said(WrongCode, "beam-code-error"), Is.EqualTo("Error: " + BeamFlowRules.CheckCode("ILO0-1111-ABCD")));
            Assert.That(WrongCode.Body, Does.Not.Contain("ILO0"), "never written back");
            Assert.That(Focused(WrongCode), Is.EqualTo("beam-code"));
            Assert.That(S.Host.Service<WebBeam>().Made, Is.False, "refused before any socket");
        }
    }
}
