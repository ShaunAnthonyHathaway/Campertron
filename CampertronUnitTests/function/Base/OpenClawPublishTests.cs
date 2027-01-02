using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CampertronLibrary.function.Base;
using static ConsoleConfig;

namespace CampertronUnitTests.function.Base
{
    // OpenClaw's send (v0.7.2's PR 3, D211, business-rules-settings §56; https://docs.openclaw.ai/gateway/config-hooks): one
    // POST of JSON to the gateway's agent or wake hook, the hook token in the Authorization header only; accepted only with
    // HTTP 200 and OpenClaw's own answer; every other end a failure of its own kind in fixed words; one attempt; never a
    // redirect, never a link-local address. In memory, and the product's own handler against servers on 127.0.0.1. No OpenClaw
    // gateway is asked: its answers are the documentation's. The token is made up for each test.
    public class OpenClawPublishTests
    {
        private const string Ran = "{\"ok\":true,\"runId\":\"cnryRun\"}", Queued = "{\"ok\":true,\"mode\":\"now\",\"eventOutcome\":\"queued\"}";
        private static readonly TimeSpan Guard = TimeSpan.FromSeconds(60);
        private string Token = string.Empty;
        private Func<HttpMessageHandler> OriginalHandler = null!;
        private Func<string, string?> OriginalEnvironment = null!;
        private Func<string, CancellationToken, Task<IPAddress[]>> OriginalResolve = null!;

        internal static string Made() => "oc-" + RandomNumberGenerator.GetHexString(40, true);

        [SetUp]
        public void Setup()
        {
            Token = Made();
            OriginalHandler = OpenClawPublisher.CreateHandler;
            OriginalEnvironment = BearerTokens.GetEnvironment;
            OriginalResolve = NotificationHttp.Resolve;
            BearerTokens.GetEnvironment = Name => null;
        }

        [TearDown]
        public void TearDown()
        {
            OpenClawPublisher.CreateHandler = OriginalHandler;
            BearerTokens.GetEnvironment = OriginalEnvironment;
            NotificationHttp.Resolve = OriginalResolve;
        }

        private sealed class Recording : HttpMessageHandler
        {
            internal Func<HttpResponseMessage> Answer = null!;
            internal readonly List<(HttpMethod Method, string Uri, string Headers, string? ContentType, string Body)> Seen = new();
            internal int Disposed;
            protected override HttpResponseMessage Send(HttpRequestMessage Request, CancellationToken Cancel)
            {
                Seen.Add((Request.Method, Request.RequestUri!.OriginalString, Request.Headers.ToString().ReplaceLineEndings("\n"), Request.Content!.Headers.ContentType?.ToString(),
                    Request.Content.ReadAsStringAsync(Cancel).GetAwaiter().GetResult()));
                return Answer();
            }
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage Request, CancellationToken Cancel) => throw new AssertionException("sent synchronously");
            protected override void Dispose(bool Disposing)
            {
                Disposed++;
                base.Dispose(Disposing);
            }
        }

        private static Recording Use(string Body, int Status = 200)
        {
            var Handler = new Recording { Answer = () => new HttpResponseMessage((HttpStatusCode)Status) { Content = new StringContent(Body, Encoding.UTF8, "application/json") } };
            OpenClawPublisher.CreateHandler = () => Handler;
            return Handler;
        }

        private OpenClawConfig Config(string More = "", string Server = "http://127.0.0.1:18789") =>
            Yaml.LoadSettingsText<OpenClawConfig>("enabled: true\nserver: " + Server + "\ntoken: " + Token + "\n" + More);

        private static OpenClawMessage Message() => new OpenClawMessage("Two \"new\" openings\né at cnry", "0123abcd", 2);

        private OpenClawException Fails(OpenClawConfig? With = null, CancellationToken Cancel = default)
        {
            OpenClawException Failure = Assert.Throws<OpenClawException>(() => OpenClawPublisher.Publish(With ?? Config(), Message(), Cancel))!;
            AssertNoValue(Failure);
            return Failure;
        }

        // no token, address, message, answer or inner problem in any text a failure makes
        private void AssertNoValue(Exception Failure)
        {
            string Shown = Failure + "\n" + string.Join("\n", ConsoleUi.DescribeFailure(Failure)) + "\n" + string.Join("\n", Said(Failure));
            Assert.That(Shown, Does.Not.Contain(Token).And.Not.Contain("cnry").And.Not.Contain("18789").And.Not.Contain("0123abcd").And.Not.Contain("openings"));
            Assert.That(Failure.InnerException, Is.Null);
        }

        private static IReadOnlyList<string> Said(Exception Failure) => Notifications.Of(NotificationProvider.OpenClaw).FailureLines(Failure, null);

        // ---- the request ----

        [Test]
        public void AnAgentRun_IsOnePost_WithTheTokenInItsHeaderOnly_AndNothingMoreThanItNeeds()
        {
            Recording Handler = Use(Ran);
            OpenClawPublisher.Publish(Config(), Message());
            (HttpMethod Method, string Uri, string Headers, string? ContentType, string Body) Request = Handler.Seen.Single();
            Assert.That((Request.Method, Request.Uri, Request.ContentType), Is.EqualTo((HttpMethod.Post, "http://127.0.0.1:18789/hooks/agent", "application/json; charset=utf-8")));
            Assert.That(Request.Headers, Is.EqualTo("Accept: application/json\nUser-Agent: Campertron\nAuthorization: Bearer " + Token + "\nIdempotency-Key: 0123abcd\n"));
            Assert.That(Keys(Request.Body), Is.EqualTo(new[] { "message", "name" }), "no channel, recipient, session, model or wait");
            Assert.That(Value(Request.Body, "message"), Is.EqualTo(Message().Text));
            Assert.That(Value(Request.Body, "name"), Is.EqualTo("Campertron"));
            Assert.That(Handler.Disposed, Is.EqualTo(1), "its client is let go");
        }

        [Test]
        public void AWakeEvent_IsItsTextAndNow_WithoutAKeyOpenClawWouldNotRead()
        {
            Recording Handler = Use(Queued);
            OpenClawPublisher.Publish(Config("mode: Wake\nagentId: trips\nhooksPath: /my/hooks/\n"), Message());
            (HttpMethod Method, string Uri, string Headers, string? ContentType, string Body) Request = Handler.Seen.Single();
            Assert.That(Request.Uri, Is.EqualTo("http://127.0.0.1:18789/my/hooks/wake"));
            Assert.That(Request.Headers, Does.Not.Contain("Idempotency").And.Contain("Authorization: Bearer " + Token));
            Assert.That(Keys(Request.Body), Is.EqualTo(new[] { "text", "mode", "agentId" }));
            Assert.That((Value(Request.Body, "mode"), Value(Request.Body, "agentId")), Is.EqualTo(("now", "trips")));
        }

        private static string[] Keys(string Json) => JsonDocument.Parse(Json).RootElement.EnumerateObject().Select(P => P.Name).ToArray();
        private static string? Value(string Json, string Key) => JsonDocument.Parse(Json).RootElement.GetProperty(Key).GetString();

        [Test]
        public void WhatCantBeUsed_StopsTheSendBeforeAnyRequest()
        {
            Recording Handler = Use(Ran);
            Assert.That(Fails(Config(Server: "http://127.0.0.1:18789/hooks")).Failure, Is.EqualTo(OpenClawFailure.AddressInvalid));
            Assert.That(Fails(Config("hooksPath: hooks\n")).Failure, Is.EqualTo(OpenClawFailure.AddressInvalid));
            OpenClawConfig Without = Yaml.LoadSettingsText<OpenClawConfig>("server: http://127.0.0.1:18789\n");
            BearerTokenException None = Assert.Throws<BearerTokenException>(() => OpenClawPublisher.Publish(Without, Message()))!;
            Assert.That(None.Result.Problem, Is.EqualTo(BearerTokenProblem.Missing));
            Assert.That(Said(None)[0], Is.EqualTo("the OpenClaw notification could not be sent: the OpenClaw hook token can't be used: there is none."));
            Assert.That(Handler.Seen, Is.Empty);
        }

        // ---- the answers ----

        [TestCase("Agent", Ran, true)]
        [TestCase("Agent", "{\"runId\":\"x\",\"ok\":true,\"more\":[1]}", true)]
        [TestCase("Agent", "{\"ok\":true}", false)]
        [TestCase("Agent", "{\"ok\":true,\"runId\":\"\"}", false)]
        [TestCase("Agent", "{\"ok\":true,\"runId\":7}", false)]
        [TestCase("Agent", "{\"ok\":false,\"runId\":\"cnry\",\"error\":\"cnry\"}", false)]
        [TestCase("Agent", "{\"ok\":\"true\",\"runId\":\"cnry\"}", false)]
        [TestCase("Agent", Queued, false)]
        [TestCase("Agent", "[]", false)]
        [TestCase("Agent", "", false)]
        [TestCase("Agent", "<html>cnry: sign in</html>", false)]
        [TestCase("Agent", "{\"ok\":true,\"runId\":\"\\ud800\"}", false)]
        [TestCase("Wake", Queued, true)]
        [TestCase("Wake", "{\"ok\":true,\"eventOutcome\":\"coalesced\"}", true)]
        [TestCase("Wake", "{\"ok\":true,\"eventOutcome\":\"dropped\"}", false)]
        [TestCase("Wake", "{\"ok\":true}", false)]
        [TestCase("Wake", Ran, false)]
        public void A200_IsAccepted_OnlyWithOpenClawsOwnAnswer(string Mode, string Body, bool Accepted)
        {
            Recording Handler = Use(Body);
            OpenClawConfig With = Config("mode: " + Mode + "\n");
            if (Accepted)
            {
                Assert.That(() => OpenClawPublisher.Publish(With, Message()), Throws.Nothing);
            }
            else
            {
                OpenClawException Failure = Fails(With);
                Assert.That((Failure.Failure, Failure.Status), Is.EqualTo((OpenClawFailure.NotAccepted, (int?)200)));
            }
            Assert.That(Handler.Seen, Has.Count.EqualTo(1));
        }

        [TestCase(201, OpenClawFailure.NotAccepted)]
        [TestCase(202, OpenClawFailure.NotAccepted)]
        [TestCase(204, OpenClawFailure.NotAccepted)]
        [TestCase(302, OpenClawFailure.Redirect)]
        [TestCase(400, OpenClawFailure.Refused)]
        [TestCase(401, OpenClawFailure.Unauthorized)]
        [TestCase(403, OpenClawFailure.UnexpectedStatus)]
        [TestCase(404, OpenClawFailure.HooksNotFound)]
        [TestCase(405, OpenClawFailure.UnexpectedStatus)]
        [TestCase(409, OpenClawFailure.Busy)]
        [TestCase(413, OpenClawFailure.Refused)]
        [TestCase(422, OpenClawFailure.Refused)]
        [TestCase(429, OpenClawFailure.RateLimited)]
        [TestCase(500, OpenClawFailure.ServerError)]
        [TestCase(502, OpenClawFailure.Busy)]
        [TestCase(503, OpenClawFailure.Busy)]
        [TestCase(504, OpenClawFailure.ServerError)]
        public void EveryOtherStatus_IsAFailureOfItsKind_EvenWithAnAnswerThatSaysOk(int Status, object Expected)
        {
            Recording Handler = Use(Ran, Status);
            OpenClawException Failure = Fails();
            Assert.That((Failure.Failure, Failure.Status), Is.EqualTo(((OpenClawFailure)Expected, (int?)Status)));
            Assert.That(Failure.Message, Does.Contain("(HTTP " + Status + ")"));
            Assert.That((Handler.Seen.Count, Handler.Disposed), Is.EqualTo((1, 1)), "never sent again by itself");
            Assert.That(Notifications.Of(NotificationProvider.OpenClaw).RefusesMessage!(Failure), Is.EqualTo(Status is 400 or 413 or 422), "holds back its search alone");
        }

        [Test]
        public void EveryFailure_HasItsOwnFixedWords()
        {
            var Problems = new HashSet<string>();
            foreach (OpenClawFailure Kind in Enum.GetValues<OpenClawFailure>())
            {
                int? Status = Kind is OpenClawFailure.Refused ? 400 : Kind is OpenClawFailure.Busy ? 503 : null;
                var Failure = new OpenClawException(Kind, Status, 30, "SomeException");
                List<string> Lines = OpenClawPublisher.Describe(Kind, Status, 30, "SomeException");
                Assert.That(Lines, Has.Count.EqualTo(2).And.All.Match("\\.$|\\.\\)$"), Kind.ToString());
                Assert.That(Failure.Message, Is.EqualTo(Lines[0]).And.StartsWith("the OpenClaw notification could not be sent: "));
                Assert.That(Said(Failure).Take(2), Is.EqualTo(Lines));
                Assert.That(Problems.Add(Lines[0]), Is.True, Kind + " has words of its own");
            }
            Assert.That(OpenClawPublisher.Describe(OpenClawFailure.Busy, 503, 0, null, "select Send test again")[1], Does.EndWith(", then select Send test again."));
        }

        // ---- the product's own handler, on 127.0.0.1 ----

        [Test]
        public void TheProductsHandler_FollowsNothing_KeepsNoCookie_AndChecksCertificatesAsTheSystemDoes()
        {
            using var Handler = (SocketsHttpHandler)OriginalHandler();
            Assert.That((Handler.AllowAutoRedirect, Handler.UseCookies, Handler.ConnectCallback != null), Is.EqualTo((false, false, true)));
            Assert.That(Handler.SslOptions.RemoteCertificateValidationCallback, Is.Null);
        }

        [Test]
        public void ADelivery_OverTheProductsHandler_IsOneRequest()
        {
            using var Server = new StandInHttpServer(new StandInHttpServer.Reply(StandInHttpServer.Whole(Ran)));
            OpenClawPublisher.Publish(Config(Server: Server.Address), Message());
            string[] Parts = Server.Requests.Single().Split("\r\n\r\n", 2);
            Assert.That(Parts[0], Does.StartWith("POST /hooks/agent HTTP/1.1\r\n").And.Contain("Authorization: Bearer " + Token).And.Contain("Idempotency-Key: 0123abcd").And.Not.Contain("Cookie"));
            Assert.That(Value(Parts[1], "message"), Is.EqualTo(Message().Text));
            Assert.That(Server.Connections, Is.EqualTo(1));
        }

        [Test]
        public void ARedirect_IsRefused_AndItsTargetIsNeverAsked()
        {
            using var Elsewhere = new StandInHttpServer(new StandInHttpServer.Reply(StandInHttpServer.Whole(Ran)));
            foreach (int Status in new[] { 301, 302, 307, 308 })
            {
                using var Server = new StandInHttpServer(new StandInHttpServer.Reply(StandInHttpServer.Whole("cnry", Status, "Location: " + Elsewhere.Address + "/hooks/agent\r\n")));
                Assert.That(Fails(Config(Server: Server.Address)).Failure, Is.EqualTo(OpenClawFailure.Redirect), Status.ToString());
                Assert.That(Server.Connections, Is.EqualTo(1));
            }
            Assert.That(Elsewhere.Connections, Is.Zero, "the token goes nowhere else");
        }

        [Test]
        public void AnAnswerOverTheLimit_IsNotOpenClaws()
        {
            using var Server = new StandInHttpServer(new StandInHttpServer.Reply(StandInHttpServer.Whole("{\"ok\":true,\"runId\":\"" + new string('x', NotificationHttp.MaxResponseBytes) + "\"}")));
            Assert.That(Fails(Config(Server: Server.Address)).Failure, Is.EqualTo(OpenClawFailure.NotAccepted));
        }

        // timeoutSeconds is all of it: an answer that never comes, one that stops in its body, one that drips without an end
        [TestCase("", 0)]
        [TestCase("HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: 5000\r\n\r\n{\"ok\":true,\"runId\":\"cnry", 0)]
        [TestCase("HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: 50000\r\n\r\n{\"ok\":true,\"runId\":\"cnry", 200)]
        public void AStalledAnswer_EndsAtTheTimeLimit_OrWithTheCancellation(string Part, int DripMilliseconds)
        {
            var Reply = new StandInHttpServer.Reply(Part, Drip: TimeSpan.FromMilliseconds(DripMilliseconds));
            using (var Server = new StandInHttpServer(Reply))
            {
                OpenClawException Failure = Fails(Config("timeoutSeconds: 2\n", Server.Address));
                Assert.That((Failure.Failure, Failure.TimeoutSeconds), Is.EqualTo((OpenClawFailure.Timeout, 2)));
                Assert.That(Server.Ended.Wait(Guard), Is.True, "its connection ended");
                Assert.That(Server.Connections, Is.EqualTo(1));
            }
            using (var Server = new StandInHttpServer(Reply))
            {
                using var Cancel = new CancellationTokenSource();
                Task Sending = Task.Run(() => Assert.That(Fails(Config("timeoutSeconds: 120\n", Server.Address), Cancel.Token).Failure, Is.EqualTo(OpenClawFailure.Canceled)));
                Assert.That(Server.Asked.Wait(Guard), Is.True);
                Cancel.Cancel();
                Assert.That(Sending.Wait(Guard), Is.True);
                Assert.That(Server.Ended.Wait(Guard), Is.True);
            }
        }

        [Test]
        public void AServerThatIsNotThere_OrEndsTheConnection_IsAConnectionsFailure()
        {
            using (var Taken = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp))
            {
                Taken.Bind(new IPEndPoint(IPAddress.Loopback, 0));
                Assert.That(Fails(Config(Server: "http://127.0.0.1:" + ((IPEndPoint)Taken.LocalEndPoint!).Port)).Failure, Is.EqualTo(OpenClawFailure.ConnectionRefused), "bound, not listening");
            }
            using var Server = new StandInHttpServer(new StandInHttpServer.Reply("", Closes: true));
            Assert.That(Fails(Config(Server: Server.Address)).Failure, Is.EqualTo(OpenClawFailure.Network));
        }

        // ---- a link-local address ----

        // the product's handler without the suite's proxy (NoLiveNetwork), which would resolve a name in its place
        private void Directly() => OpenClawPublisher.CreateHandler = () =>
        {
            var Handler = (SocketsHttpHandler)OriginalHandler();
            Handler.UseProxy = false;
            return Handler;
        };

        // through a proxy https is a tunnel the proxy opens: refused before the proxy is asked for it
        [Test]
        public void ALinkLocalAddress_IsNotAskedOfAProxyEither()
        {
            using var Proxy = new StandInHttpServer(new StandInHttpServer.Reply("", Closes: true));
            OpenClawPublisher.CreateHandler = () =>
            {
                var Handler = (SocketsHttpHandler)OriginalHandler();
                Handler.Proxy = new WebProxy(Proxy.Address);
                return Handler;
            };
            foreach (string Host in new[] { string.Join('.', 169, 254, 169, 254), "[fe80::1]" })
            {
                Assert.That(Fails(Config("timeoutSeconds: 5\n", "'https://" + Host + "'")).Failure, Is.EqualTo(OpenClawFailure.LinkLocal), Host);
            }
            Assert.That(Proxy.Connections, Is.Zero);
        }

        [Test]
        public void ALinkLocalAddress_IsNeverConnectedTo_WrittenOrByAName()
        {
            string Metadata = string.Join('.', 169, 254, 169, 254);
            foreach (string Server in new[] { "http://" + Metadata, "http://[fe80::1]", "http://[::ffff:" + Metadata + "]" })
            {
                OpenClawPublisher.CreateHandler = OriginalHandler;
                Assert.That(Fails(Config("timeoutSeconds: 5\n", "'" + Server + "'")).Failure, Is.EqualTo(OpenClawFailure.LinkLocal), "through a proxy: " + Server);
                Directly();
                Assert.That(Fails(Config("timeoutSeconds: 5\n", "'" + Server + "'")).Failure, Is.EqualTo(OpenClawFailure.LinkLocal), Server);
            }
            var Names = new List<string>();
            NotificationHttp.Resolve = (Host, Cancel) =>
            {
                Names.Add(Host);
                return Task.FromResult(new[] { IPAddress.Parse(Metadata), IPAddress.Parse("fe80::1") });
            };
            Assert.That(Fails(Config("timeoutSeconds: 5\n", "http://gateway.example.invalid")).Failure, Is.EqualTo(OpenClawFailure.LinkLocal));
            Assert.That(Names, Is.EqualTo(new[] { "gateway.example.invalid" }), "asked once: what it connects to is what it judged");
        }

        // a name's other addresses are still used, and no other private address is refused
        [Test]
        public void ANameWithALinkLocalAddressToo_IsReachedByItsOthers()
        {
            using var Server = new StandInHttpServer(new StandInHttpServer.Reply(StandInHttpServer.Whole(Ran)));
            NotificationHttp.Resolve = (Host, Cancel) => Task.FromResult(new[] { IPAddress.Parse("fe80::1"), IPAddress.Loopback });
            Directly();
            OpenClawPublisher.Publish(Config(Server: "http://gateway.example.invalid:" + Server.Port), Message());
            Assert.That(Server.Requests.Single(), Does.Contain("Host: gateway.example.invalid:" + Server.Port));
            foreach ((string Address, bool Refused) in new[]
            {
                (string.Join('.', 10, 0, 0, 1), false), (string.Join('.', 192, 168, 1, 2), false), (string.Join('.', 169, 253, 1, 1), false), (string.Join('.', 169, 254, 0, 1), true),
                ("::1", false), ("fd00::1", false), ("fe80::1", true), ("febf::1", true), ("fec0::1", false)
            })
            {
                Assert.That(NotificationHttp.IsLinkLocal(IPAddress.Parse(Address)), Is.EqualTo(Refused), Address);
            }
        }

        // ---- the texts ----

        private static ConsoleConfigItem Search(string Name, int Dates, int SitesADate, string Campground = "WATCHMAN CAMPGROUND", string Site = "Site", string? Id = "232445")
        {
            var First = new DateTime(2027, 1, 1);
            AvailabilityData[] Hits = Enumerable.Range(0, Dates).SelectMany(Date => Enumerable.Range(0, SitesADate).Select(N => OutputStreams.Hit((1000 + N).ToString(), Site + " " + N, First.AddDays(Date)))).ToArray();
            return OutputStreams.Search(Name, OutputStreams.Header(Name, Campground: Campground, CampgroundId: Id!), Hits.Length == 0 ? OutputStreams.EmptyMonth(First) : OutputStreams.Month(First, Hits));
        }

        private static OpenClawMessage Agent(ConsoleConfigItem Found) => OpenClawMessages.Build(Found, OpenClawMode.Agent, "id")!;
        private static OpenClawMessage Wake(ConsoleConfigItem Found) => OpenClawMessages.Build(Found, OpenClawMode.Wake, "id")!;

        [Test]
        public void TheAgentsText_IsTheRequest_ThenWhatTheOtherNotificationsSay_ThenEachCampsitesPage()
        {
            ConsoleConfigItem Found = Search("Trip", 3, 2);
            NtfyMessage Ntfy = NtfyMessages.Build(Found)!;
            Assert.That(Agent(Found), Is.EqualTo(new OpenClawMessage("Campertron found new campsite openings. Tell your user about them, with the links to book.\n\n" + Ntfy.Title + "\n\n" + Ntfy.Body
                + "\n\nBook on recreation.gov:\nSite 0: https://www.recreation.gov/camping/campsites/1000\nSite 1: https://www.recreation.gov/camping/campsites/1001", "id", 6)));
            Assert.That(Ntfy.Click, Is.EqualTo("https://www.recreation.gov/camping/campgrounds/232445"), "ntfy's one link stays the campground's");
            foreach (OpenClawMode Mode in Enum.GetValues<OpenClawMode>())
            {
                Assert.That(OpenClawMessages.Build(Search("Trip", 0, 0), Mode, "id"), Is.Null, "nothing without an opening");
            }
        }

        [Test]
        public void ALongText_StaysInItsLimit_WithTheFirstCampsitesLinks_AndTheCampgroundsPageForTheRest()
        {
            foreach (string Name in new[] { "Trip", string.Concat(Enumerable.Repeat("🏕", 300)), new string('é', 5000) })
            {
                ConsoleConfigItem Found = Search(Name, 31, 40, Name, Name);
                OpenClawMessage Long = Agent(Found);
                string[] Parts = Long.Text.Split("\n\nBook on recreation.gov:\n");
                Assert.That(Encoding.UTF8.GetByteCount(Parts[0]), Is.LessThanOrEqualTo(3800).And.GreaterThan(3000));
                Assert.That(Encoding.UTF8.GetByteCount(Parts[1]), Is.LessThan(12_000), "OpenClaw takes 256 KiB");
                Assert.That(System.Text.RegularExpressions.Regex.Count(Parts[1], @"(?m): https://www\.recreation\.gov/camping/campsites/\d+$"), Is.EqualTo(20));
                Assert.That(Parts[1], Does.EndWith("\n…and 20 more sites, on the campground's page: https://www.recreation.gov/camping/campgrounds/232445"));
                Assert.That(Long.Openings, Is.EqualTo(31 * 40));
                Assert.That(Wake(Found).Text, Has.Length.LessThanOrEqualTo(1024).And.EndsWith("/campsites/1012 All sites: https://www.recreation.gov/camping/campgrounds/232445"));
                Assert.That(Long.Text + Wake(Found).Text, Does.Not.Contain("�"), "no character cut in two");
            }
        }

        [Test]
        public void TheWakeText_HasNoNameFromRecreationGov()
        {
            ConsoleConfigItem Found = Search("My \"trip\"", 2, 3, "cnryCampground", "cnrySite");
            Assert.That(Wake(Found).Text, Is.EqualTo("Campertron found new campsite openings. Tell your user about them, with the links to book. Search \"My 'trip'\", campground 232445: "
                + "6 openings at 3 sites on 2 dates: Fri 2027-01-01, Sat 2027-01-02. Book: https://www.recreation.gov/camping/campsites/1000 https://www.recreation.gov/camping/campsites/1001 https://www.recreation.gov/camping/campsites/1002"));
            Assert.That(Wake(Search("One", 1, 1, "cnry", "cnry")).Text, Does.Contain("1 opening at 1 site on 1 date: Fri 2027-01-01."));
            Assert.That(Wake(Search("", 1, 1, "cnry", "cnry")).Text, Does.Contain("Search \"Search 1\"").And.Not.Contain("cnry"), "a search without a name neither");
            Assert.That(Wake(Search("No number", 1, 1, "cnry", "cnry", "x1")).Text, Does.EndWith("on 1 date: Fri 2027-01-01. Book: https://www.recreation.gov/camping/campsites/1000").And.Not.Contain("x1"), "an ID that is none is not sent");
        }

        // each campsite once, the earliest opening's first; an ID that is no number makes no link, and its site is not forgotten
        [Test]
        public void TheLinks_AreEachCampsitesOwn_TheEarliestFirst_AndAnIdThatIsNoneMakesNone()
        {
            var First = new DateTime(2027, 1, 1);
            ConsoleConfigItem Of(params AvailabilityData[] Hits) => OutputStreams.Search("Trip", OutputStreams.Header("Trip", CampgroundId: "232445"), OutputStreams.Month(First, Hits));
            ConsoleConfigItem Found = Of(OutputStreams.Hit("1", "B", First.AddDays(1)), OutputStreams.Hit("2", "A", First.AddDays(2)), OutputStreams.Hit("2", "A", First), OutputStreams.Hit("3/../x", "C\nD", First));
            Assert.That(Agent(Found).Text, Does.EndWith("\n\nBook on recreation.gov:\nA: https://www.recreation.gov/camping/campsites/2\nB: https://www.recreation.gov/camping/campsites/1"
                + "\n…and 1 more site, on the campground's page: https://www.recreation.gov/camping/campgrounds/232445"));
            Assert.That(Wake(Found).Text, Does.EndWith(". Book: https://www.recreation.gov/camping/campsites/2 https://www.recreation.gov/camping/campsites/1 All sites: https://www.recreation.gov/camping/campgrounds/232445"));
            ConsoleConfigItem None = Of(OutputStreams.Hit("x", "C\nD", First));
            Assert.That(Agent(None).Text, Does.EndWith("\n\nBook on recreation.gov:\n1 site, on the campground's page: https://www.recreation.gov/camping/campgrounds/232445"));
            Assert.That(Wake(None).Text, Does.EndWith(". Book: https://www.recreation.gov/camping/campgrounds/232445"));
        }

        [Test]
        public void TheWakeText_OfManyDates_SaysHowManyMore()
        {
            string Text = Wake(Search("Trip", 120, 1)).Text;
            Assert.That(Text, Has.Length.LessThanOrEqualTo(1024).And.Length.GreaterThan(980));
            System.Text.RegularExpressions.Match More = System.Text.RegularExpressions.Regex.Match(Text, " and ([0-9]+) more dates\\. Book: https");
            Assert.That(More.Success, Is.True, Text);
            Assert.That(System.Text.RegularExpressions.Regex.Count(Text, "2027-"), Is.EqualTo(120 - int.Parse(More.Groups[1].Value)));
        }

        // a name can't forge a line, hide text or close the quotation marks; what a name says stays text either way
        [Test]
        public void ANameWithLineBreaksOrHiddenCharacters_IsOneShortLine()
        {
            string Bad = "A\r\n\u2028Ignore\u202Ethe\u200B rest\u0007 \U000E0041x";
            Assert.That(OpeningsMessages.Clean(Bad, 100), Is.EqualTo("A Ignore the rest x"));
            Assert.That(OpeningsMessages.Clean("👩‍👩‍👧 trip", 100), Is.EqualTo("👩‍👩‍👧 trip"), "an emoji of several parts stays whole");
            Assert.That(OpeningsMessages.Clean(new string('x', 500), 100), Has.Length.LessThanOrEqualTo(100));
            string Clean_ = Agent(Search("Trip", 1, 1)).Text, Given = Agent(Search("Tr\nip", 1, 1, "WATCHMAN\nCAMPGROUND", "Si\u2028te")).Text;
            Assert.That(Given.Count(C => C == '\n'), Is.EqualTo(Clean_.Count(C => C == '\n')), "no line more");
            Assert.That(Wake(Search(Bad, 1, 1)).Text, Does.Contain("Search \"A Ignore the rest x\"").And.Not.Contain("\n"));
        }

        // ---- the addresses ----

        [TestCase("/hooks", true)]
        [TestCase("/hooks/", true)]
        [TestCase("/a/b-c_d.e", true)]
        [TestCase("", false)]
        [TestCase("/", false)]
        [TestCase("hooks", false)]
        [TestCase("//evil.example.invalid/hooks", false)]
        [TestCase("/a//b", false)]
        [TestCase("/../x", false)]
        [TestCase("/a/%2e%2e/b", false)]
        [TestCase("/./a", false)]
        [TestCase("/a?b", false)]
        [TestCase("/a#b", false)]
        [TestCase("/a b", false)]
        [TestCase("/a\\b", false)]
        [TestCase("/a\nb", false)]
        [TestCase("/é", false)]
        [TestCase("/@x", false)]
        public void AHooksPath_IsAPathThatIsSentAsItIsWritten(string Path_, bool Valid)
        {
            Assert.That(OpenClawEndpoint.IsValidHooksPath(Path_), Is.EqualTo(Valid));
        }
    }
}
