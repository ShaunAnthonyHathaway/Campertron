using CampertronLibrary.function.Base;

namespace CampertronUnitTests.function.Base
{
    // The test notification for Pushover (v0.7.1's PR 3; ER-39, business-rules-settings §32, §53): one message with the saved
    // Pushover.yaml, through the monitoring's loader, checks, sources and publisher, on the user's action only (no interface
    // has one before PR 4). Nothing is searched, written, recorded or locked; fixed words, never a credential, a path or an
    // answer's text; the credentials end with the send.
    public class TestNotificationPushoverTests : ConfigEditTestBase
    {
        private const string Accepted = "{\"status\":1,\"request\":\"cnry\"}";
        private string Pushover => Path.Join(Folder, "Pushover.yaml");
        private string Token = string.Empty, User = string.Empty;
        private Func<HttpMessageHandler> OriginalHandler = null!;
        private Func<string, string?> OriginalEnvironment = null!;
        private readonly Dictionary<string, string> Environment_ = new(StringComparer.Ordinal);

        [SetUp]
        public void Seams()
        {
            (Token, User) = (PushoverPublishTests.Made(), PushoverPublishTests.Made());
            Environment_.Clear();
            OriginalHandler = PushoverPublisher.CreateHandler;
            OriginalEnvironment = PushoverCredentials.GetEnvironment;
            PushoverPublisher.CreateHandler = () => throw new AssertionException("nothing is to be sent");
            PushoverCredentials.GetEnvironment = Name => Environment_.TryGetValue(Name, out string? Value) ? Value : null;
        }

        [TearDown]
        public void RestoreSeams()
        {
            PushoverPublisher.CreateHandler = OriginalHandler;
            PushoverCredentials.GetEnvironment = OriginalEnvironment;
        }

        // the product's own handler, its fixed address turned to the stand-in's
        private sealed class ToStandIn : DelegatingHandler
        {
            private readonly Uri To;
            internal ToStandIn(HttpMessageHandler Product, string To) : base(Product)
            {
                this.To = new Uri(To);
            }
            protected override HttpResponseMessage Send(HttpRequestMessage Request, CancellationToken Cancel)
            {
                Request.RequestUri = To;
                return base.Send(Request, Cancel);
            }
        }

        private StandInHttpServer Answers(string Answer)
        {
            var Server = new StandInHttpServer(new StandInHttpServer.Reply(Answer));
            PushoverPublisher.CreateHandler = () => new ToStandIn(OriginalHandler(), Server.Address);
            return Server;
        }

        private TestNotificationResult SendIt()
        {
            Dictionary<string, string> Before = Contents();
            TestNotificationResult Result = TestNotification.SendPushover(Folder, () => new DateTime(2026, 12, 16, 14, 3, 0));
            Assert.That(Contents(), Is.EqualTo(Before), "nothing written: no file, no Camp.History, no monitoring lock");
            Assert.That(Result.Text, Does.Not.Contain(Token).And.Not.Contain(User).And.Not.Contain("cnry").And.Not.Contain(Folder));
            return Result;
        }

        private Dictionary<string, string> Contents() => Directory.GetFileSystemEntries(Folder, "*", SearchOption.AllDirectories).ToDictionary(P => P, P => File.Exists(P) ? File.ReadAllText(P) : "");

        private string Good(string Enabled = "true") => "enabled: " + Enabled + "\nappToken: " + Token + "\nuserKey: " + User + "\n";

        [TestCase("true")]
        [TestCase("false")]
        public void ATestNotification_IsOneMessageToPushover_AndSaysSo_OnOrOff(string Enabled)
        {
            Write(Pushover, Good(Enabled));
            using StandInHttpServer Server = Answers(StandInHttpServer.Whole(Accepted));
            TestNotificationResult Result = SendIt();
            Assert.That((Result.Sent, Result.Severity, Result.Text), Is.EqualTo((true, "Info",
                "Info: Pushover accepted the test notification at 14:03. It shows on every active device of the user or group. If it does not arrive, check the user key and the devices at Pushover.")));
            string Request = Server.Requests.Single();
            Assert.That(Request.Split("\r\n\r\n", 2)[1], Does.StartWith("token=" + Token + "&user=" + User + "&title=").And.Not.Contain("url=").And.Not.Contain("priority"));
            Assert.That(Server.Connections, Is.EqualTo(1));
        }

        [Test]
        public void TheCredentials_AreReadWhenTheTestIsSent_FromTheirSourcesInOrder()
        {
            string Secret = Path.Join(Folder, "token");
            Write(Secret, Token + "\n");
            Write(Pushover, "appToken: " + PushoverPublishTests.Made() + "\nappTokenFile: '" + Secret + "'\nuserKey: " + PushoverPublishTests.Made() + "\n");
            Environment_["CAMPERTRON_PUSHOVER_USER"] = User;
            using StandInHttpServer Server = Answers(StandInHttpServer.Whole(Accepted));
            Assert.That(SendIt().Sent, Is.True);
            Assert.That(Server.Requests.Single(), Does.Contain("token=" + Token + "&user=" + User + "&"));
        }

        [Test]
        public void WhatTheStartWouldRefuse_IsRefusedBeforeAnyRequest()
        {
            void Refused(string? Text, params string[] Words)
            {
                if (Text != null)
                {
                    Write(Pushover, Text);
                }
                TestNotificationResult Result = SendIt();
                Assert.That((Result.Sent, Result.Severity), Is.EqualTo((false, "Error")));
                Assert.That(Result.Text, Does.StartWith("Error: the test notification can't be sent: "));
                foreach (string Word in Words)
                {
                    Assert.That(Result.Text, Does.Contain(Word));
                }
            }
            Refused(null, "Pushover.yaml does not exist yet.", "save it first");
            Refused("# nothing\n", "Pushover.yaml has no settings.");
            Refused("enabled: " + Token + "\n", "Pushover.yaml can't be read.");
            Refused("appToken: " + Token[1..] + "\nuserKey: " + User + "\n", "appToken must be 30 letters and digits", "Fix and save Pushover.yaml first.");
            Refused("appToken: " + Token + "\n", "the Pushover user key can't be used: there is none.");
            Refused("appTokenFile: '" + Path.Join(Folder, "absent") + "'\nappToken: " + Token + "\nuserKey: " + User + "\n", "the Pushover application token can't be used: the file that appTokenFile");
            Refused("displayName: " + Token + "\ncampgroundID: '232445'\n", ConfigFiles.NameTakenMessage(ConfigFiles.PushoverFileName));
        }

        [TestCase(400, "Pushover refused the application token, the user key or the message (HTTP 400).")]
        [TestCase(429, "Pushover takes no more messages from your account for now (HTTP 429).")]
        [TestCase(500, "Pushover failed (HTTP 500). Pushover has a problem: wait a little, then select Send a test notification again.")]
        [TestCase(200, "the answer (HTTP 200) is not Pushover's, so the delivery can't be confirmed.")]
        public void AFailedTest_IsSaidInFixedWords_AndNotRepeated(int Status, string Words)
        {
            Write(Pushover, Good());
            using StandInHttpServer Server = Answers(StandInHttpServer.Whole("{\"errors\":[\"cnry\"]}", Status));
            TestNotificationResult Result = SendIt();
            Assert.That((Result.Sent, Result.Severity), Is.EqualTo((false, "Error")));
            Assert.That(Result.Text, Does.StartWith("Error: the test notification could not be sent: " + Words));
            Assert.That(Server.Connections, Is.EqualTo(1));
        }

        // sent, refused by Pushover or refused before the request: what the test used holds neither credential afterwards
        [Test]
        public void TheCredentials_EndWithTheTest_HoweverItEnds()
        {
            foreach ((string Answer, string Key, bool Sent) in new[]
            {
                (StandInHttpServer.Whole(Accepted), User, true), (StandInHttpServer.Whole("{\"status\":0}", 400), User, false), (StandInHttpServer.Whole(Accepted), string.Empty, false)
            })
            {
                using StandInHttpServer Server = Answers(Answer);
                PushoverConfig Settings = Yaml.LoadSettingsText<PushoverConfig>("appToken: " + Token + "\nuserKey: '" + Key + "'\n")!;
                Assert.That(TestNotification.SendPushover(Settings, () => DateTime.Now, CancellationToken.None).Sent, Is.EqualTo(Sent));
                Assert.That(Server.Connections, Is.EqualTo(Key.Length == 0 ? 0 : 1));
                Assert.That((Settings.AppToken, Settings.UserKey, Settings.ResolvedAppToken, Settings.ResolvedUserKey),
                    Is.EqualTo(((string?)null, (string?)null, (PushoverCredentialResult?)null, (PushoverCredentialResult?)null)));
                Assert.That(PushoverCredentials.KnownSecrets(Settings), Is.Empty);
            }
        }

        [Test]
        public void ACanceledTest_Ends_WithoutASecondAttempt()
        {
            Write(Pushover, Good());
            using StandInHttpServer Server = Answers(StandInHttpServer.Head("Content-Length: 500\r\n") + "{\"status\":1");
            using var Cancel = new CancellationTokenSource();
            Task<TestNotificationResult> Sending = Task.Run(() => TestNotification.SendPushover(Folder, () => DateTime.Now, Cancel.Token));
            Assert.That(Server.Asked.Wait(TimeSpan.FromSeconds(60)), Is.True);
            Cancel.Cancel();
            Assert.That(Sending.Wait(TimeSpan.FromSeconds(60)), Is.True);
            Assert.That(Sending.Result.Text, Does.StartWith("Error: the test notification could not be sent: the send was canceled."));
            Assert.That(Server.Connections, Is.EqualTo(1));
        }
    }
}
