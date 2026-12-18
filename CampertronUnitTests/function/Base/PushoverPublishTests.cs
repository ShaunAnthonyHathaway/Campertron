using System.Net;
using System.Net.Http.Headers;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using CampertronLibrary.function.Base;
using static ConsoleConfig;

namespace CampertronUnitTests.function.Base
{
    // Pushover's send (v0.7.1's PR 3, D202, business-rules-settings §53; https://pushover.net/api): one HTTPS POST of a form
    // to the one fixed address, both credentials in its body only; delivered only with HTTP 200 and Pushover's own status 1;
    // every other answer, a redirect, a certificate that is not trusted, a stalled answer and a cancellation a failure of its
    // own kind in fixed words; one attempt. In memory, and the product's own handler against servers on 127.0.0.1 to which the
    // fixed address is turned: nothing reaches Pushover (NoLiveNetwork). The credentials are made up for each test.
    public class PushoverPublishTests
    {
        private const string Address = "https://api.pushover.net/1/messages.json";
        private const string Accepted = "{\"status\":1,\"request\":\"cnryRequest\"}";
        private static readonly TimeSpan Guard = TimeSpan.FromSeconds(60);
        private string Root = string.Empty, Token = string.Empty, User = string.Empty;
        private Func<HttpMessageHandler> OriginalHandler = null!;
        private Func<string, string?> OriginalEnvironment = null!;

        // it starts with a letter, so that YAML writes it plain, always (one that starts with a digit: PushoverSettingsTests)
        internal static string Made() => RandomNumberGenerator.GetString("abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ", 1) +
            RandomNumberGenerator.GetString("abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789", 29);

        [SetUp]
        public void Setup()
        {
            Root = Path.Join(Path.GetTempPath(), "CampertronPushoverPublishTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Root);
            (Token, User) = (Made(), Made());
            OriginalHandler = PushoverPublisher.CreateHandler;
            OriginalEnvironment = PushoverCredentials.GetEnvironment;
            PushoverCredentials.GetEnvironment = Name => null;
        }

        [TearDown]
        public void TearDown()
        {
            PushoverPublisher.CreateHandler = OriginalHandler;
            PushoverCredentials.GetEnvironment = OriginalEnvironment;
            Directory.Delete(Root, true);
        }

        private sealed class Recording : HttpMessageHandler
        {
            internal Func<HttpResponseMessage> Answer = () => Json(Accepted);
            internal readonly List<(HttpMethod Method, string Uri, string Headers, string? ContentType, string Body)> Seen = new();
            internal int Disposed;
            protected override HttpResponseMessage Send(HttpRequestMessage Request, CancellationToken Cancel)
            {
                Seen.Add((Request.Method, Request.RequestUri!.OriginalString, Request.Headers.ToString(), Request.Content!.Headers.ContentType?.ToString(),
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

        // the product's own handler, with Pushover's fixed address turned to a stand-in's; it counts the requests it passes on
        private sealed class ToStandIn : DelegatingHandler
        {
            private readonly Uri To;
            internal int Passed;
            internal ToStandIn(HttpMessageHandler Product, string To) : base(Product)
            {
                this.To = new Uri(To);
            }
            protected override HttpResponseMessage Send(HttpRequestMessage Request, CancellationToken Cancel)
            {
                Assert.That(Request.RequestUri!.OriginalString, Is.EqualTo(Address));
                Passed++;
                Request.RequestUri = To;
                return base.Send(Request, Cancel);
            }
        }

        private static HttpResponseMessage Json(string Body, int Status = 200) =>
            new HttpResponseMessage((HttpStatusCode)Status) { Content = new StringContent(Body, Encoding.UTF8, "application/json") };

        private Recording Use(string Body = Accepted, int Status = 200)
        {
            var Handler = new Recording { Answer = () => Json(Body, Status) };
            PushoverPublisher.CreateHandler = () => Handler;
            return Handler;
        }

        private PushoverConfig Config() => Yaml.LoadSettingsText<PushoverConfig>("enabled: true\nappToken: " + Token + "\nuserKey: " + User + "\n");

        private static OpeningsMessage Message(string? Click = "https://www.recreation.gov/camping/campgrounds/232445") =>
            new OpeningsMessage("3 new openings at WATCHMAN CAMPGROUND", "Zion & Bryce + 100% é\nline=2", Click, 3);

        private PushoverException Fails(CancellationToken Cancel = default, int Seconds = PushoverPublisher.TimeoutSeconds)
        {
            PushoverException Failure = Assert.Throws<PushoverException>(() => PushoverPublisher.Publish(Config(), Message(), Cancel, Seconds))!;
            AssertNoValue(Failure);
            return Failure;
        }

        // no credential, message, answer or inner problem in any text a failure makes
        private void AssertNoValue(Exception Failure)
        {
            string Shown = Failure + "\n" + string.Join("\n", ConsoleUi.DescribeFailure(Failure)) + "\n"
                + string.Join("\n", Said(Failure));
            Assert.That(Shown, Does.Not.Contain(Token).And.Not.Contain(User).And.Not.Contain("cnry").And.Not.Contain("WATCHMAN").And.Not.Contain("Bryce").And.Not.Contain(Root));
            Assert.That(Failure.InnerException, Is.Null);
        }

        // a host's words for a monitoring that the failure ended
        private static IReadOnlyList<string> Said(Exception Failure) =>
            CampertronLibrary.function.Forms.MonitoringWording.Failure(Failure, false, null, CampertronLibrary.function.Interactive.Monitoring.InteractiveMonitoringWording.Host);

        private static Dictionary<string, string> Form(string Body) =>
            Body.Split('&').Select(P => P.Split('=')).ToDictionary(P => Decoded(P[0]), P => Decoded(P[1]));
        private static string Decoded(string Value) => Uri.UnescapeDataString(Value.Replace('+', ' '));

        // ---- the request ----

        [Test]
        public void ASend_IsOneFormPostToPushoversAddress_WithTheCredentialsInItsBodyOnly()
        {
            Recording Handler = Use();
            PushoverPublisher.Publish(Config(), Message());

            (HttpMethod Method, string Uri, string Headers, string? ContentType, string Body) Request = Handler.Seen.Single();
            Assert.That((Request.Method, Request.Uri, Request.ContentType), Is.EqualTo((HttpMethod.Post, Address, "application/x-www-form-urlencoded")));
            Assert.That(PushoverPublisher.Address, Is.EqualTo(Address));
            Assert.That(Request.Headers.ReplaceLineEndings("\n"), Is.EqualTo("Accept: application/json\nUser-Agent: Campertron\n"), "no credential and no version in a header");
            Assert.That(Form(Request.Body), Is.EqualTo(new Dictionary<string, string>
            {
                ["token"] = Token, ["user"] = User, ["title"] = "3 new openings at WATCHMAN CAMPGROUND", ["message"] = "Zion & Bryce + 100% é\nline=2",
                ["url"] = "https://www.recreation.gov/camping/campgrounds/232445"
            }), "nothing else: no priority, retry, expire, sound, device, html or attachment");
            Assert.That(Handler.Disposed, Is.EqualTo(1), "its client is let go");
        }

        [Test]
        public void ACampgroundWithoutAPage_SendsNoUrl_NorAnAddressOverPushoversLimit()
        {
            Recording Handler = Use();
            PushoverPublisher.Publish(Config(), Message(null));
            PushoverPublisher.Publish(Config(), Message("https://www.recreation.gov/" + new string('1', 486)));
            PushoverPublisher.Publish(Config(), Message("https://www.recreation.gov/" + new string('1', 485)));
            Assert.That(Handler.Seen.Select(R => Form(R.Body).ContainsKey("url")), Is.EqualTo(new[] { false, false, true }), "512 characters at most");
        }

        [Test]
        public void ACredentialThatCantBeUsed_StopsTheSendBeforeAnyRequest()
        {
            Recording Handler = Use();
            foreach ((string Yaml_, PushoverCredential Which) in new[]
            {
                ("enabled: true\nuserKey: " + User, PushoverCredential.AppToken), ("enabled: true\nappToken: " + Token, PushoverCredential.UserKey),
                ("enabled: true\nappToken: " + Token + "\nuserKey: cnry", PushoverCredential.UserKey)
            })
            {
                var Failure = Assert.Throws<PushoverCredentialException>(() => PushoverPublisher.Publish(Yaml.LoadSettingsText<PushoverConfig>(Yaml_ + "\n"), Message()))!;
                Assert.That(Failure.Result.Credential, Is.EqualTo(Which));
                AssertNoValue(Failure);
            }
            Assert.That(Handler.Seen, Is.Empty);
        }

        // ---- the answers ----

        [TestCase("{\"status\":1,\"request\":\"x\"}", null)]
        [TestCase("{\"request\":\"x\",\"status\":1,\"info\":\"no active devices to send to\"}", null)]
        [TestCase("{\"status\":0,\"errors\":[\"cnry\"]}", PushoverFailure.NotAccepted)]
        [TestCase("{\"status\":2}", PushoverFailure.NotAccepted)]
        [TestCase("{\"status\":1.5}", PushoverFailure.NotAccepted)]
        [TestCase("{\"status\":99999999999}", PushoverFailure.NotAccepted)]
        [TestCase("{\"status\":\"1\"}", PushoverFailure.MalformedResponse)]
        [TestCase("{\"status\":true}", PushoverFailure.MalformedResponse)]
        [TestCase("{}", PushoverFailure.MalformedResponse)]
        [TestCase("[1]", PushoverFailure.MalformedResponse)]
        [TestCase("1", PushoverFailure.MalformedResponse)]
        [TestCase("", PushoverFailure.MalformedResponse)]
        [TestCase("<html>cnry: sign in</html>", PushoverFailure.MalformedResponse)]
        [TestCase("{\"status\":1", PushoverFailure.MalformedResponse)]
        [TestCase("{\"status\":1}{\"status\":1}", PushoverFailure.MalformedResponse)]
        public void A200_IsADeliveryOnlyWithPushoversStatusOne(string Body, object? Expected)
        {
            Recording Handler = Use(Body);
            if (Expected == null)
            {
                Assert.That(() => PushoverPublisher.Publish(Config(), Message()), Throws.Nothing);
            }
            else
            {
                PushoverException Failure = Fails();
                Assert.That((Failure.Failure, Failure.Status), Is.EqualTo(((PushoverFailure)Expected, (int?)200)));
            }
            Assert.That(Handler.Seen, Has.Count.EqualTo(1));
        }

        [TestCase(201, PushoverFailure.UnexpectedStatus)]
        [TestCase(202, PushoverFailure.UnexpectedStatus)]
        [TestCase(204, PushoverFailure.UnexpectedStatus)]
        [TestCase(301, PushoverFailure.Redirect)]
        [TestCase(307, PushoverFailure.Redirect)]
        [TestCase(400, PushoverFailure.Refused)]
        [TestCase(401, PushoverFailure.Unauthorized)]
        [TestCase(403, PushoverFailure.Unauthorized)]
        [TestCase(404, PushoverFailure.Refused)]
        [TestCase(413, PushoverFailure.Refused)]
        [TestCase(429, PushoverFailure.RateLimited)]
        [TestCase(500, PushoverFailure.ServerError)]
        [TestCase(503, PushoverFailure.ServerError)]
        [TestCase(600, PushoverFailure.UnexpectedStatus)]
        public void EveryOtherStatus_IsAFailureOfItsKind_EvenWithAnAnswerThatSaysOne(int Status, object Expected)
        {
            Recording Handler = Use(Accepted, Status);
            PushoverException Failure = Fails();
            Assert.That((Failure.Failure, Failure.Status), Is.EqualTo(((PushoverFailure)Expected, (int?)Status)));
            Assert.That(Failure.Message, Does.Contain("(HTTP " + Status + ")"));
            Assert.That((Handler.Seen.Count, Handler.Disposed), Is.EqualTo((1, 1)), "never sent again");
        }

        // ---- the words ----

        [Test]
        public void EveryFailure_HasItsOwnFixedWords_AndNothingElse()
        {
            var Problems = new Dictionary<string, PushoverFailure>();
            foreach (PushoverFailure Kind in Enum.GetValues<PushoverFailure>())
            {
                int? Status = Kind switch
                {
                    PushoverFailure.Redirect => 302, PushoverFailure.Unauthorized => 401, PushoverFailure.Refused => 400, PushoverFailure.RateLimited => 429,
                    PushoverFailure.ServerError => 502, PushoverFailure.UnexpectedStatus => 204, PushoverFailure.NotAccepted or PushoverFailure.MalformedResponse => 200, _ => null
                };
                var Failure = new PushoverException(Kind, Status, 30, "SomeException");
                List<string> Lines = PushoverPublisher.Describe(Kind, Status, 30, "SomeException");
                Assert.That(Lines, Has.Count.EqualTo(2).And.All.Match("\\.$|\\.\\)$"), Kind.ToString());
                Assert.That(Failure.Message, Is.EqualTo(Lines[0]).And.StartsWith("the Pushover notification could not be sent: "));
                Assert.That(ConsoleUi.DescribeFailure(Failure).Take(2), Is.EqualTo(Lines), "the console's report");
                Assert.That(Problems.TryAdd(Lines[0], Kind), Is.True, Kind + " has words of its own");
                Assert.That(string.Join(" ", Lines), Does.Not.Contain("appToken").And.Not.Contain("userKey"), "no key's name: both graphical interfaces show these words (ER-53)");
            }
            Assert.That(Problems.Keys.Where(P => P.Contains("30 seconds")), Has.Exactly(1).Items);
        }

        // a host that goes on says nothing about a restart
        [Test]
        public void AServersProblem_IsSaidForTheHostThatShowsIt()
        {
            List<string> Of(bool Ends, string? Again = null) => PushoverPublisher.Describe(PushoverFailure.ServerError, 500, 0, null, Ends, Again);
            Assert.That(Of(true)[1], Is.EqualTo("Pushover has a problem: wait a little, then start Campertron again (a restart policy does that by itself)."));
            Assert.That(Of(false)[1], Is.EqualTo("Pushover has a problem: wait a little."));
            Assert.That(Of(false, "select Send test again")[1], Is.EqualTo("Pushover has a problem: wait a little, then select Send test again."));
            Assert.That(Said(new PushoverException(PushoverFailure.ServerError, 500)).Take(2), Is.EqualTo(Of(false)));
        }

        // ---- the product's own handler, on 127.0.0.1 ----

        private ToStandIn Through(string To)
        {
            var Handler = new ToStandIn(OriginalHandler(), To);
            PushoverPublisher.CreateHandler = () => Handler;
            return Handler;
        }

        [Test]
        public void TheProductsHandler_IsTheSharedOne_ItsTimeLimitTheWholeRequests()
        {
            using var Handler = (SocketsHttpHandler)OriginalHandler();
            Assert.That((Handler.AllowAutoRedirect, Handler.UseCookies, Handler.ConnectTimeout), Is.EqualTo((false, false, TimeSpan.FromSeconds(30))));
            Assert.That(Handler.SslOptions.RemoteCertificateValidationCallback, Is.Null, "the system's certificate check");
            Assert.That(PushoverPublisher.TimeoutSeconds, Is.EqualTo(30));
        }

        [Test]
        public void ADelivery_OverTheProductsHandler_IsOneRequest_AndItsBytesAreTheForm()
        {
            using var Server = new StandInHttpServer(new StandInHttpServer.Reply(StandInHttpServer.Whole(Accepted)));
            Through(Server.Address + "/1/messages.json");
            PushoverPublisher.Publish(Config(), Message());

            string[] Parts = Server.Requests.Single().Split("\r\n\r\n", 2);
            Assert.That(Parts[0], Does.StartWith("POST /1/messages.json HTTP/1.1\r\n").And.Contain("Content-Type: application/x-www-form-urlencoded"));
            Assert.That(Parts[0], Does.Not.Contain(Token).And.Not.Contain(User).And.Not.Contain("Cookie").And.Not.Contain("Authorization"));
            Assert.That(Form(Parts[1])["message"], Is.EqualTo(Message().Body));
            Assert.That(Server.Connections, Is.EqualTo(1));
        }

        [Test]
        public void ARedirect_IsRefused_AndItsTargetIsNeverAsked()
        {
            using var Elsewhere = new StandInHttpServer(new StandInHttpServer.Reply(StandInHttpServer.Whole(Accepted)));
            foreach (int Status in new[] { 301, 302, 303, 307, 308 })
            {
                using var Server = new StandInHttpServer(new StandInHttpServer.Reply(StandInHttpServer.Whole("cnry", Status, "Location: " + Elsewhere.Address + "/1/messages.json\r\n")));
                ToStandIn Handler = Through(Server.Address);
                Assert.That(Fails().Failure, Is.EqualTo(PushoverFailure.Redirect), Status.ToString());
                Assert.That((Handler.Passed, Server.Connections), Is.EqualTo((1, 1)));
            }
            Assert.That(Elsewhere.Connections, Is.Zero, "the credentials go nowhere else");
        }

        [Test]
        public void AnAnswerOverTheLimit_IsNotPushovers()
        {
            string Long = "{\"status\":1,\"cnry\":\"" + new string('x', NotificationHttp.MaxResponseBytes) + "\"}";
            using var Server = new StandInHttpServer(new StandInHttpServer.Reply(StandInHttpServer.Whole(Long)));
            Through(Server.Address);
            PushoverException Failure = Fails();
            Assert.That((Failure.Failure, Failure.Status), Is.EqualTo((PushoverFailure.MalformedResponse, (int?)200)));
            Assert.That(Server.Connections, Is.EqualTo(1));
        }

        // TD-94's limit and cancellation hold for Pushover: in the head's place and in the body
        [TestCase("")]
        [TestCase("HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: 5000\r\n\r\n{\"status\":1,\"request\":\"cnry")]
        public void AStalledAnswer_EndsAtTheTimeLimit_OrWithTheCancellation(string Part)
        {
            using (var Server = new StandInHttpServer(new StandInHttpServer.Reply(Part)))
            {
                Through(Server.Address);
                PushoverException Failure = Fails(Seconds: 2);
                Assert.That((Failure.Failure, Failure.TimeoutSeconds), Is.EqualTo((PushoverFailure.Timeout, 2)));
                Assert.That(Failure.Message, Is.EqualTo("the Pushover notification could not be sent: Pushover did not answer within 2 seconds."));
                Assert.That(Server.Ended.Wait(Guard), Is.True, "its connection ended");
                Assert.That(Server.Connections, Is.EqualTo(1));
            }
            using (var Server = new StandInHttpServer(new StandInHttpServer.Reply(Part)))
            {
                Through(Server.Address);
                using var Cancel = new CancellationTokenSource();
                Task Sending = Task.Run(() => Assert.That(Fails(Cancel.Token, 300).Failure, Is.EqualTo(PushoverFailure.Canceled)));
                Assert.That(Server.Asked.Wait(Guard), Is.True);
                Cancel.Cancel();
                Assert.That(Sending.Wait(Guard), Is.True);
                Assert.That(Server.Ended.Wait(Guard), Is.True);
                Assert.That(Server.Connections, Is.EqualTo(1), "not sent again");
            }
        }

        [Test]
        public void AServerThatIsNotThere_OrEndsTheConnection_IsAConnectionsFailure()
        {
            int Free;
            using (var Taken = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp))
            {
                Taken.Bind(new IPEndPoint(IPAddress.Loopback, 0));
                Free = ((IPEndPoint)Taken.LocalEndPoint!).Port;
                Through("http://127.0.0.1:" + Free);
                Assert.That(Fails().Failure, Is.EqualTo(PushoverFailure.ConnectionRefused), "bound, not listening");
            }
            using var Server = new StandInHttpServer(new StandInHttpServer.Reply("", Closes: true));
            Through(Server.Address);
            Assert.That(Fails().Failure, Is.EqualTo(PushoverFailure.Network));
        }

        // a server in Pushover's place whose certificate the system does not trust gets no byte of the request
        [Test]
        public void ACertificateTheSystemDoesNotTrust_EndsTheSend_BeforeTheCredentialsAreSent()
        {
            using var Key = RSA.Create(2048);
            var Asked = new CertificateRequest("CN=api.pushover.net", Key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            var Names = new SubjectAlternativeNameBuilder();
            Names.AddDnsName("api.pushover.net");
            Names.AddIpAddress(IPAddress.Loopback);
            Asked.CertificateExtensions.Add(Names.Build());
            // the stand-in's certificate through PKCS #12: Windows' TLS (Schannel) cannot serve one whose key is ephemeral, as
            // CreateSelfSigned's is, and its handshake would end before the client judged the certificate (record §IE)
            using X509Certificate2 Created = Asked.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
            using X509Certificate2 Certificate = X509CertificateLoader.LoadPkcs12(Created.Export(X509ContentType.Pkcs12), null);
            using var Listener = new TcpListener(IPAddress.Loopback, 0);
            Listener.Start();
            int Received = -1;
            Exception? ServersEnd = null;
            Task Serving = Task.Run(async () =>
            {
                using TcpClient Client = await Listener.AcceptTcpClientAsync();
                using var Secure = new SslStream(Client.GetStream());
                try
                {
                    await Secure.AuthenticateAsServerAsync(Certificate);
                    Received = await Secure.ReadAsync(new byte[1024]);
                }
                catch (Exception ex) when (ex is IOException or System.Security.Authentication.AuthenticationException)
                {
                    Received = 0;
                    ServersEnd = ex;
                }
            });
            ToStandIn Handler = Through("https://127.0.0.1:" + ((IPEndPoint)Listener.LocalEndpoint).Port + "/1/messages.json");
            PushoverFailure Seen = Fails().Failure;
            Assert.That(Serving.Wait(Guard), Is.True);
            Assert.That(Seen, Is.EqualTo(PushoverFailure.Tls), "the stand-in's end of the handshake: " + (ServersEnd?.ToString() ?? "none"));
            Assert.That((Received, Handler.Passed), Is.EqualTo((0, 1)), "no byte of the request, and no second attempt");
        }

        // ---- the message ----

        private static ConsoleConfigItem Search(string Name, int Dates, int SitesADate, string Campground = "WATCHMAN CAMPGROUND")
        {
            var First = new DateTime(2027, 1, 1);
            AvailabilityData[] Hits = Enumerable.Range(0, Dates).SelectMany(Date => Enumerable.Range(0, SitesADate)
                .Select(Site => OutputStreams.Hit((1000 + Site).ToString(), "Site " + Site, First.AddDays(Date)))).ToArray();
            return OutputStreams.Search(Name, OutputStreams.Header(Name, Campground: Campground), Hits.Length == 0 ? OutputStreams.EmptyMonth(First) : OutputStreams.Month(First, Hits));
        }

        [Test]
        public void TheMessage_SaysWhatNtfysSays_WhileItFits()
        {
            ConsoleConfigItem Found = Search("Trip", 3, 2);
            OpeningsMessage Pushover = PushoverMessages.Build(Found)!;
            NtfyMessage Ntfy = NtfyMessages.Build(Found)!;
            Assert.That((Pushover.Title, Pushover.Body, Pushover.Click, Pushover.Openings), Is.EqualTo((Ntfy.Title, Ntfy.Body, Ntfy.Click, Ntfy.Openings)));
            Assert.That(Pushover.Openings, Is.EqualTo(6));
            Assert.That(PushoverMessages.Build(Search("Trip", 0, 0)), Is.Null, "nothing without an opening");
        }

        // Pushover refuses a message over its limits, and a refused message would stop the monitoring
        [Test]
        public void TheMessage_StaysWithinPushoversLimits_WhateverTheSearchIs()
        {
            foreach ((string Name, string Campground, int Dates, int Sites) in new[]
            {
                ("Trip", "WATCHMAN", 400, 12), (new string('n', 5000), new string('c', 5000), 30, 3), (string.Concat(Enumerable.Repeat("🏕", 3000)), string.Concat(Enumerable.Repeat("é🏕", 900)), 90, 30),
                ("", "", 1, 1), (new string('n', 198) + "🏕🏕", "y", 60, 9)
            })
            {
                OpeningsMessage Built = PushoverMessages.Build(Search(Name, Dates, Sites, Campground))!;
                Assert.That((Built.Body.Length <= 1024, Built.Title.Length <= 250, Built.Click!.Length <= 512), Is.EqualTo((true, true, true)), Name.Length + " " + Dates);
                Assert.That(Built.Body.Split('\n').Take(2), Has.All.Length.LessThanOrEqualTo(200));
                Assert.That(() => new UTF8Encoding(false, true).GetByteCount(Built.Body), Throws.Nothing, "no half of a character");
                Assert.That(Built.Body, Does.Contain(Dates == 1 ? "2027-01-01" : "recreation.gov shows them all."));
            }
        }

        // ntfy's title is cut as it always was, also in the middle of a pair; the form then carries the replacement character
        [Test]
        public void ATextWithHalfACharacter_IsStillSentAsValidText()
        {
            Recording Handler = Use();
            PushoverPublisher.Publish(Config(), new OpeningsMessage("cut \ud83c…", "body", null, 1));
            Assert.That(Form(Handler.Seen.Single().Body)["title"], Is.EqualTo("cut \ufffd…"));
        }
    }
}
