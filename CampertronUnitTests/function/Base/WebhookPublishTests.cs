using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CampertronLibrary.function.Base;
using static ConsoleConfig;

namespace CampertronUnitTests.function.Base
{
    // The webhook's send (v0.7.2's PR 5, D211, D214, business-rules-settings §58): one POST of one fixed JSON object, with a
    // bearer token only when one is configured; any 2xx is delivered by its status alone; every other end a failure of its own
    // kind in fixed words; one attempt; never a redirect, never a link-local address. In memory, and the product's own handler
    // against servers on 127.0.0.1. The address's key and the token are made up for each test.
    public class WebhookPublishTests
    {
        private static readonly TimeSpan Guard = TimeSpan.FromSeconds(60);
        private string Token = string.Empty, Key = string.Empty;
        private Func<HttpMessageHandler> OriginalHandler = null!;
        private Func<string, string?> OriginalEnvironment = null!;
        private Func<string, CancellationToken, Task<IPAddress[]>> OriginalResolve = null!;

        internal static string Made(string Start = "wh-") => Start + RandomNumberGenerator.GetHexString(40, true);

        [SetUp]
        public void Setup()
        {
            Token = Made();
            Key = Made("key-");
            OriginalHandler = WebhookPublisher.CreateHandler;
            OriginalEnvironment = BearerTokens.GetEnvironment;
            OriginalResolve = NotificationHttp.Resolve;
            BearerTokens.GetEnvironment = Name => null;
        }

        [TearDown]
        public void TearDown()
        {
            WebhookPublisher.CreateHandler = OriginalHandler;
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
                Seen.Add((Request.Method, Request.RequestUri!.AbsoluteUri, Request.Headers.ToString().ReplaceLineEndings("\n"), Request.Content!.Headers.ContentType?.ToString(),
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

        // an answer's body that must not be read
        private sealed class Unread : HttpContent
        {
            protected override Task SerializeToStreamAsync(Stream To, TransportContext? Context) => throw new AssertionException("the answer's body was read");
            protected override Stream CreateContentReadStream(CancellationToken Cancel) => throw new AssertionException("the answer's body was read");
            protected override Task<Stream> CreateContentReadStreamAsync() => throw new AssertionException("the answer's body was read");
            protected override bool TryComputeLength(out long Length)
            {
                Length = 0;
                return false;
            }
        }

        private static Recording Use(int Status = 200)
        {
            var Handler = new Recording { Answer = () => new HttpResponseMessage((HttpStatusCode)Status) { Content = new Unread() } };
            WebhookPublisher.CreateHandler = () => Handler;
            return Handler;
        }

        private WebhookConfig Config(string More = "", string Server = "http://127.0.0.1:5678", bool WithToken = true) =>
            Yaml.LoadSettingsText<WebhookConfig>("enabled: true\nurl: '" + Server + "/hook/" + Key + "?k=" + Key + "q'\n" + (WithToken ? "token: " + Token + "\n" : "") + More);

        private static WebhookMessage Message() => new WebhookMessage("openings", "cnryTitle", "Two \"new\" openings\né at cnry", "https://www.recreation.gov/camping/campgrounds/1", "cnryTrip", 2,
            new[] { new WebhookCampsite("Site \"A\"", new[] { new DateTime(2027, 1, 1), new DateTime(2027, 1, 3) }, "https://www.recreation.gov/camping/campsites/7"), new WebhookCampsite("B", new[] { new DateTime(2027, 1, 1) }, null) }, "0123abcd");

        private WebhookException Fails(WebhookConfig? With = null, CancellationToken Cancel = default)
        {
            WebhookException Failure = Assert.Throws<WebhookException>(() => WebhookPublisher.Publish(With ?? Config(), Message(), Cancel))!;
            AssertNoValue(Failure);
            return Failure;
        }

        // no token, address, message or inner problem in any text a failure makes
        private void AssertNoValue(Exception Failure)
        {
            string Shown = Failure + "\n" + string.Join("\n", ConsoleUi.DescribeFailure(Failure)) + "\n" + string.Join("\n", Said(Failure));
            Assert.That(Shown, Does.Not.Contain(Token).And.Not.Contain(Key).And.Not.Contain("cnry").And.Not.Contain("5678").And.Not.Contain("0123abcd").And.Not.Contain("openings"));
            Assert.That(Failure.InnerException, Is.Null);
        }

        private static IReadOnlyList<string> Said(Exception Failure) => Notifications.Of(NotificationProvider.Webhook).FailureLines(Failure, null);

        // ---- the request ----

        [Test]
        public void ADelivery_IsOnePost_OfOneFixedObject_WithTheTokenInItsHeaderOnly()
        {
            Recording Handler = Use();
            WebhookPublisher.Publish(Config(), Message());
            (HttpMethod Method, string Uri, string Headers, string? ContentType, string Body) Request = Handler.Seen.Single();
            Assert.That((Request.Method, Request.Uri, Request.ContentType), Is.EqualTo((HttpMethod.Post, "http://127.0.0.1:5678/hook/" + Key + "?k=" + Key + "q", "application/json; charset=utf-8")));
            Assert.That(Request.Headers, Is.EqualTo("Accept: application/json\nUser-Agent: Campertron\nAuthorization: Bearer " + Token + "\n"));
            JsonElement Root = JsonDocument.Parse(Request.Body).RootElement;
            Assert.That(Keys(Root), Is.EqualTo(new[] { "source", "event", "id", "title", "message", "link", "search", "openings", "campsites" }));
            Assert.That(new[] { "source", "event", "id", "title", "message", "link", "search" }.Select(Name => Root.GetProperty(Name).GetString()), Is.EqualTo(new[]
            {
                "Campertron", "openings", "0123abcd", "cnryTitle", "Two \"new\" openings\né at cnry", "https://www.recreation.gov/camping/campgrounds/1", "cnryTrip"
            }));
            Assert.That(Root.GetProperty("openings").GetInt32(), Is.EqualTo(2));
            Assert.That(Root.GetProperty("campsites").GetRawText(), Is.EqualTo("[{\"name\":\"Site \\u0022A\\u0022\",\"dates\":[\"2027-01-01\",\"2027-01-03\"],\"link\":\"https://www.recreation.gov/camping/campsites/7\"},{\"name\":\"B\",\"dates\":[\"2027-01-01\"],\"link\":null}]"));
            Assert.That(Handler.Disposed, Is.EqualTo(1), "its client is let go");
        }

        private static string[] Keys(JsonElement Object) => Object.EnumerateObject().Select(P => P.Name).ToArray();

        // the same fields, so a receiver tests event and nothing else
        [Test]
        public void TheTest_HasEveryField_AndSaysItIsOne()
        {
            JsonElement Root = JsonDocument.Parse(WebhookPublisher.Json(WebhookMessages.Test("abc"))).RootElement;
            Assert.That(Keys(Root), Is.EqualTo(Keys(JsonDocument.Parse(WebhookPublisher.Json(Message())).RootElement)));
            Assert.That((Root.GetProperty("event").GetString(), Root.GetProperty("openings").GetInt32(), Root.GetProperty("campsites").GetArrayLength()), Is.EqualTo(("test", 0, 0)));
            Assert.That((Root.GetProperty("link").ValueKind, Root.GetProperty("search").ValueKind), Is.EqualTo((JsonValueKind.Null, JsonValueKind.Null)));
            Assert.That(Root.GetProperty("title").GetString(), Is.EqualTo(TestNotification.NtfyTitle));
        }

        [Test]
        public void WithoutAToken_NoHeaderIsSent_AndAConfiguredOneThatCantBeUsed_StopsTheSend()
        {
            Recording Handler = Use();
            WebhookConfig Without = Config(WithToken: false);
            Assert.That(BearerTokens.ResolveOnce(Without).ToString(), Is.EqualTo("webhook token Settings: none"));
            WebhookPublisher.Publish(Without, Message());
            Assert.That(Handler.Seen.Single().Headers, Is.EqualTo("Accept: application/json\nUser-Agent: Campertron\n"));
            foreach ((string More, string? Variable, BearerTokenProblem Problem) in new[]
            {
                ("tokenFile: " + Path.Join(TestContext.CurrentContext.WorkDirectory, "cnry-no-such-file"), null, BearerTokenProblem.FileUnusable),
                ("tokenFile: ''", null, BearerTokenProblem.FileUnusable), ("", "", BearerTokenProblem.EnvironmentEmpty), ("", "two words", BearerTokenProblem.Invalid)
            })
            {
                BearerTokens.GetEnvironment = Name => Name == "CAMPERTRON_WEBHOOK_TOKEN" ? Variable : null;
                BearerTokenException Refused = Assert.Throws<BearerTokenException>(() => WebhookPublisher.Publish(Config(More + "\n"), Message()))!;
                Assert.That(Refused.Result.Problem, Is.EqualTo(Problem), "the stored token is no way out");
                Assert.That(Said(Refused)[0], Does.StartWith("the webhook notification could not be sent: the webhook token can't be used: "));
                Assert.That(Said(Refused).Last(), Does.Contain("Campertron never uses another source, and never sends without the token, when the one configured can't be used"));
                AssertNoValue(Refused);
            }
            Assert.That(Handler.Seen, Has.Count.EqualTo(1), "nothing was sent without it");
        }

        // ---- the address ----

        [TestCase("https://automation.example.net/webhook/abc", true)]
        [TestCase("http://192.0.2.1:5678/webhook-test/abc?key=1&x=%20", true)]
        [TestCase("https://example.net", true)]
        [TestCase("https://example.net?key=1", true)]
        [TestCase("https://example.net/a@b?c=d@e", true)]
        [TestCase("HTTPS://[2001:db8::1]:8443/x", true)]
        [TestCase("", false)]
        [TestCase("example.net/webhook", false)]
        [TestCase("https:/example.net/x", false)]
        [TestCase("https:///x", false)]
        [TestCase("ftp://example.net/x", false)]
        [TestCase("file:///etc/passwd", false)]
        [TestCase("https://user:pass@example.net/x", false)]
        [TestCase("https://user@example.net/x", false)]
        [TestCase("https://@example.net/x", false)]
        [TestCase("https://example.net/x#part", false)]
        [TestCase("https://example.net\\x", false)]
        [TestCase("https://example.net/a b", false)]
        [TestCase(" https://example.net/x", false)]
        [TestCase("https://example.net/x\n", false)]
        [TestCase("https://example.net:99999/x", false)]
        public void AnAddress_IsHttpOrHttps_WithItsPathAndQuery_AndNothingElse(string Url, bool Usable)
        {
            Recording Handler = Use();
            WebhookConfig With = new WebhookConfig { Enabled = true, Url = Url };
            Assert.That(WebhookEndpoint.TryAddress(Url, out Uri? Address), Is.EqualTo(Usable));
            if (Usable)
            {
                WebhookPublisher.Publish(With, Message());
                Assert.That(Handler.Seen.Single().Uri, Is.EqualTo(Address!.AbsoluteUri));
            }
            else
            {
                Assert.That(Fails(With).Failure, Is.EqualTo(WebhookFailure.AddressInvalid));
                Assert.That(Handler.Seen, Is.Empty);
            }
            Assert.That(ConfigValidation.WebhookErrors(With, true).Select(D => D.Code), Is.EqualTo(Usable ? Array.Empty<ConfigCode>() : new[] { Url.Length == 0 ? ConfigCode.WebhookUrlMissing : ConfigCode.WebhookUrlInvalid }), "the start judges it alike");
        }

        // a report that quotes the address in any of its forms shows none of it
        [Test]
        public void TheAddress_IsASecret_WholeAndInItsParts()
        {
            string Url = "https://Example.net/hook/" + Key + "/é?k=" + Key + "q";
            var Settings = new CampertronInternalConfig { WebhookConfig = new WebhookConfig { Url = Url, Token = Token } };
            IReadOnlyList<string> Secrets = Notifications.Of(NotificationProvider.Webhook).KnownSecrets(Settings);
            var Address = new Uri(Url);
            Assert.That(Secrets, Is.SupersetOf(new[] { Token, Url, Address.AbsoluteUri, Address.PathAndQuery, "/hook/" + Key + "/é", "/hook/" + Key + "/%C3%A9", "k=" + Key + "q", "?k=" + Key + "q" }));
            Assert.That(WebhookEndpoint.Secrets("https://example.net/"), Is.EquivalentTo(new[] { "https://example.net/" }), "a lone / hides nothing else");
            Assert.That(WebhookEndpoint.Secrets(null), Is.Empty);
            Notifications.Of(NotificationProvider.Webhook).DropSecrets(Settings);
            Assert.That((Settings.WebhookConfig!.Url, Settings.WebhookConfig.Token), Is.EqualTo(((string?)null, (string?)null)));
        }

        // ---- the answers ----

        [TestCase(200)]
        [TestCase(201)]
        [TestCase(202)]
        [TestCase(204)]
        [TestCase(299)]
        public void AnySuccess_IsDelivered_ByItsStatusAlone(int Status)
        {
            Recording Handler = Use(Status);
            Assert.That(() => WebhookPublisher.Publish(Config(), Message()), Throws.Nothing);
            Assert.That((Handler.Seen.Count, Handler.Disposed), Is.EqualTo((1, 1)));
        }

        [TestCase(300, WebhookFailure.Redirect)]
        [TestCase(302, WebhookFailure.Redirect)]
        [TestCase(304, WebhookFailure.Redirect)]
        [TestCase(400, WebhookFailure.Refused)]
        [TestCase(401, WebhookFailure.Unauthorized)]
        [TestCase(403, WebhookFailure.Unauthorized)]
        [TestCase(404, WebhookFailure.NotFound)]
        [TestCase(405, WebhookFailure.UnexpectedStatus)]
        [TestCase(409, WebhookFailure.UnexpectedStatus)]
        [TestCase(410, WebhookFailure.NotFound)]
        [TestCase(413, WebhookFailure.Refused)]
        [TestCase(422, WebhookFailure.Refused)]
        [TestCase(429, WebhookFailure.RateLimited)]
        [TestCase(500, WebhookFailure.ServerError)]
        [TestCase(503, WebhookFailure.ServerError)]
        [TestCase(600, WebhookFailure.UnexpectedStatus)]
        public void EveryOtherStatus_IsAFailureOfItsKind(int Status, object Expected)
        {
            Recording Handler = Use(Status);
            WebhookException Failure = Fails();
            Assert.That((Failure.Failure, Failure.Status), Is.EqualTo(((WebhookFailure)Expected, (int?)Status)));
            Assert.That(Failure.Message, Does.Contain("(HTTP " + Status + ")"));
            Assert.That((Handler.Seen.Count, Handler.Disposed), Is.EqualTo((1, 1)), "never sent again by itself");
            Assert.That(Notifications.Of(NotificationProvider.Webhook).RefusesMessage!(Failure), Is.EqualTo(Status is 400 or 413 or 422), "holds back its search alone");
        }

        [Test]
        public void EveryFailure_HasItsOwnFixedWords()
        {
            var Problems = new HashSet<string>();
            foreach (WebhookFailure Kind in Enum.GetValues<WebhookFailure>())
            {
                int? Status = Kind is WebhookFailure.Refused ? 400 : Kind is WebhookFailure.ServerError ? 503 : null;
                var Failure = new WebhookException(Kind, Status, 30, "SomeException");
                List<string> Lines = WebhookPublisher.Describe(Kind, Status, 30, "SomeException");
                Assert.That(Lines, Has.Count.EqualTo(2).And.All.Match("\\.$|\\.\\)$"), Kind.ToString());
                Assert.That(Failure.Message, Is.EqualTo(Lines[0]).And.StartsWith("the webhook notification could not be sent: "));
                Assert.That(Said(Failure).Take(2), Is.EqualTo(Lines));
                Assert.That(Problems.Add(Lines[0]), Is.True, Kind + " has words of its own");
            }
            Assert.That(WebhookPublisher.Describe(WebhookFailure.ServerError, 503, 0, null, "select Send test again")[1], Does.EndWith(", then select Send test again."));
        }

        // ---- the product's own handler, on 127.0.0.1 ----

        [Test]
        public void TheProductsHandler_FollowsNothing_KeepsNoCookie_AndChecksCertificatesAsTheSystemDoes()
        {
            using var Handler = (SocketsHttpHandler)OriginalHandler();
            Assert.That((Handler.AllowAutoRedirect, Handler.UseCookies, Handler.ConnectCallback != null), Is.EqualTo((false, false, true)));
            Assert.That(Handler.SslOptions.RemoteCertificateValidationCallback, Is.Null);
        }

        // delivered once the status is there: an empty answer, one over every limit, one that stops in its body, one without an end
        [TestCase("HTTP/1.1 204 No Content\r\n\r\n", 0)]
        [TestCase("HTTP/1.1 200 OK\r\nContent-Length: 99999999\r\n\r\ncnry", 0)]
        [TestCase("HTTP/1.1 202 Accepted\r\nContent-Length: 50000\r\n\r\ncnry", 50)]
        public void ADelivery_OverTheProductsHandler_IsOneRequest_AndWaitsForNoBody(string Part, int DripMilliseconds)
        {
            using var Server = new StandInHttpServer(new StandInHttpServer.Reply(Part, Drip: TimeSpan.FromMilliseconds(DripMilliseconds)));
            Task Sending = Task.Run(() => WebhookPublisher.Publish(Config("timeoutSeconds: 120\n", Server.Address), Message()));
            Assert.That(Sending.Wait(Guard), Is.True, "not the time limit's end");
            string[] Parts = Server.Requests.Single().Split("\r\n\r\n", 2);
            Assert.That(Parts[0], Does.StartWith("POST /hook/" + Key + "?k=" + Key + "q HTTP/1.1\r\n").And.Contain("Authorization: Bearer " + Token).And.Not.Contain("Cookie"));
            Assert.That(JsonDocument.Parse(Parts[1]).RootElement.GetProperty("message").GetString(), Is.EqualTo(Message().Body));
            Assert.That(Server.Ended.Wait(Guard), Is.True, "its connection ended");
            Assert.That(Server.Connections, Is.EqualTo(1));
        }

        [Test]
        public void ARedirect_IsRefused_AndItsTargetIsNeverAsked()
        {
            using var Elsewhere = new StandInHttpServer(new StandInHttpServer.Reply(StandInHttpServer.Whole("")));
            foreach (int Status in new[] { 301, 302, 307, 308 })
            {
                using var Server = new StandInHttpServer(new StandInHttpServer.Reply(StandInHttpServer.Whole("cnry", Status, "Location: " + Elsewhere.Address + "/x\r\n")));
                Assert.That(Fails(Config(Server: Server.Address)).Failure, Is.EqualTo(WebhookFailure.Redirect), Status.ToString());
                Assert.That(Server.Connections, Is.EqualTo(1));
            }
            Assert.That(Elsewhere.Connections, Is.Zero, "the token and the openings go nowhere else");
        }

        [Test]
        public void AStalledAnswer_EndsAtTheTimeLimit_OrWithTheCancellation()
        {
            foreach (string Part in new[] { "", "HTTP/1.1 200 OK\r\nContent-Le" })
            {
                using (var Server = new StandInHttpServer(new StandInHttpServer.Reply(Part)))
                {
                    WebhookException Failure = Fails(Config("timeoutSeconds: 2\n", Server.Address));
                    Assert.That((Failure.Failure, Failure.TimeoutSeconds), Is.EqualTo((WebhookFailure.Timeout, 2)));
                    Assert.That(Server.Connections, Is.EqualTo(1));
                }
                using (var Server = new StandInHttpServer(new StandInHttpServer.Reply(Part)))
                {
                    using var Cancel = new CancellationTokenSource();
                    Task Sending = Task.Run(() => Assert.That(Fails(Config("timeoutSeconds: 120\n", Server.Address), Cancel.Token).Failure, Is.EqualTo(WebhookFailure.Canceled)));
                    Assert.That(Server.Asked.Wait(Guard), Is.True);
                    Cancel.Cancel();
                    Assert.That(Sending.Wait(Guard), Is.True);
                }
            }
        }

        [Test]
        public void AServerThatIsNotThere_OrEndsTheConnection_IsAConnectionsFailure()
        {
            using (var Taken = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp))
            {
                Taken.Bind(new IPEndPoint(IPAddress.Loopback, 0));
                Assert.That(Fails(Config(Server: "http://127.0.0.1:" + ((IPEndPoint)Taken.LocalEndPoint!).Port)).Failure, Is.EqualTo(WebhookFailure.ConnectionRefused), "bound, not listening");
            }
            using var Server = new StandInHttpServer(new StandInHttpServer.Reply("", Closes: true));
            Assert.That(Fails(Config(Server: Server.Address)).Failure, Is.EqualTo(WebhookFailure.Network));
        }

        // through a proxy https is a tunnel the proxy opens: refused before the proxy is asked for it
        [Test]
        public void ALinkLocalAddress_IsNotAskedOfAProxyEither()
        {
            using var Proxy = new StandInHttpServer(new StandInHttpServer.Reply("", Closes: true));
            WebhookPublisher.CreateHandler = () =>
            {
                var Handler = (SocketsHttpHandler)OriginalHandler();
                Handler.Proxy = new WebProxy(Proxy.Address);
                return Handler;
            };
            foreach (string Host in new[] { string.Join('.', 169, 254, 169, 254), "[fe80::1]" })
            {
                Assert.That(Fails(Config("timeoutSeconds: 5\n", "https://" + Host + "/in")).Failure, Is.EqualTo(WebhookFailure.LinkLocal), Host);
            }
            Assert.That(Proxy.Connections, Is.Zero);
        }

        [Test]
        public void ALinkLocalAddress_IsNeverConnectedTo_WrittenOrByAName()
        {
            string Metadata = string.Join('.', 169, 254, 169, 254);
            NotificationHttp.Resolve = (Host, Cancel) => Task.FromResult(new[] { IPAddress.Parse(Metadata), IPAddress.Parse("fe80::1") });
            // the product's handler without the suite's proxy (NoLiveNetwork), which would resolve a name in its place
            WebhookPublisher.CreateHandler = () =>
            {
                var Handler = (SocketsHttpHandler)OriginalHandler();
                Handler.UseProxy = false;
                return Handler;
            };
            foreach (string Server in new[] { "http://" + Metadata, "http://[fe80::1]", "http://receiver.example.invalid" })
            {
                Assert.That(Fails(Config("timeoutSeconds: 5\n", Server)).Failure, Is.EqualTo(WebhookFailure.LinkLocal), Server);
            }
        }

        // ---- the message ----

        private static ConsoleConfigItem Search(string Name, int Dates, int SitesADate, string Site = "Site", string? Id = "232445")
        {
            var First = new DateTime(2027, 1, 1);
            AvailabilityData[] Hits = Enumerable.Range(0, Dates).SelectMany(Date => Enumerable.Range(0, SitesADate).Select(N => OutputStreams.Hit((1000 + N).ToString(), Site + " " + N, First.AddDays(Date)))).ToArray();
            return OutputStreams.Search(Name, OutputStreams.Header(Name, Campground: "WATCHMAN CAMPGROUND", CampgroundId: Id!), Hits.Length == 0 ? OutputStreams.EmptyMonth(First) : OutputStreams.Month(First, Hits));
        }

        // the maintainer's decision (D214): the campground's page stays the link, and every open campsite is there with its page
        [Test]
        public void TheMessage_IsNtfysTexts_TheCampgroundsPage_AndEveryCampsiteWithItsDates()
        {
            ConsoleConfigItem Found = Search("Trip", 3, 2);
            NtfyMessage Ntfy = NtfyMessages.Build(Found)!;
            WebhookMessage Message = WebhookMessages.Build(Found, "id")!;
            Assert.That((Message.Event, Message.Title, Message.Body, Message.Link, Message.Openings, Message.DeliveryId), Is.EqualTo(("openings", Ntfy.Title, Ntfy.Body, "https://www.recreation.gov/camping/campgrounds/232445", 6, "id")));
            Assert.That(Message.Search, Is.EqualTo("Trip"));
            Assert.That(Message.Campsites.Select(C => (C.Name, string.Join(",", C.Dates.Select(D => D.Day)), C.Link)), Is.EqualTo(new[]
            {
                ("Site 0", "1,2,3", "https://www.recreation.gov/camping/campsites/1000"), ("Site 1", "1,2,3", "https://www.recreation.gov/camping/campsites/1001")
            }));
            Assert.That(WebhookMessages.Build(Search("Trip", 0, 0), "id"), Is.Null, "nothing without an opening");
        }

        [Test]
        public void EveryCampsiteIsInTheList_HoweverMany_AndItsNameIsCleaned()
        {
            WebhookMessage Message = WebhookMessages.Build(Search("Trip", 31, 400, "S\u0007" + new string('é', 300)), "id")!;
            Assert.That(Message.Campsites, Has.Count.EqualTo(400));
            Assert.That(Message.Campsites.All(C => C.Dates.Count == 31 && C.Name.Length <= 100 && !C.Name.Any(char.IsControl)), Is.True);
            Assert.That((Encoding.UTF8.GetByteCount(Message.Body), Message.Title.Length), Is.LessThanOrEqualTo((3800, 200)));
            Assert.That(JsonDocument.Parse(WebhookPublisher.Json(Message)).RootElement.GetProperty("campsites").GetArrayLength(), Is.EqualTo(400));
        }
    }
}
