using System.Collections.Concurrent;
using System.Text.Json;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.RecDotOrg.monitoring;
using CampertronUnitTests.function.Base;

namespace CampertronUnitTests.function.RecDotOrg.monitoring
{
    // The webhook in the unattended monitoring (v0.7.2's PR 5, D211, D214, business-rules-settings §58): with outputTo:
    // Notifications and its file's enabled: true only; a start that can't use it refused before a search, a missing token no
    // problem; a failed send never the monitoring's end (D212); each delivery's ID kept for its retries and new for another, so a
    // receiver can tell them apart. No receiver: recorded by the send seam, and once the product's own send to 127.0.0.1.
    public class WebhookMonitoringTests : MonitoringTestBase
    {
        private const string First = "Alpha", Second = "Bravo";
        private string Token = string.Empty;
        private Action<WebhookConfig, WebhookMessage> Original = null!;
        private Func<string, string?> OriginalEnvironment = null!;
        private FakeClock Clock = null!;
        private DateTime Began;
        private int Minute => (int)(Clock.Now - Began).TotalMinutes;
        // each attempt: the minute, the search, the delivery's ID
        private readonly ConcurrentQueue<(int Minute, string Search, string Id)> Sent = new();
        private Func<int, string, Exception?> Fails = (At, Name) => null;

        [SetUp]
        public void SetUp()
        {
            Token = WebhookPublishTests.Made();
            Clock = new FakeClock();
            Began = Clock.Now;
            Sent.Clear();
            Fails = (At, Name) => null;
            Original = Notifications.PublishWebhook;
            OriginalEnvironment = BearerTokens.GetEnvironment;
            BearerTokens.GetEnvironment = Name => null;
            Notifications.PublishWebhook = (Webhook, Message) =>
            {
                Assert.That(BearerTokens.ForSending(Webhook), Is.EqualTo(Token));
                string Name = Message.Search!;
                Sent.Enqueue((Minute, Name, Message.DeliveryId));
                if (Fails(Minute, Name) is Exception Error)
                {
                    throw Error;
                }
            };
            Answer = Openings;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (MonitoringService Service in Services)
            {
                Service.Stop();
            }
            Notifications.PublishWebhook = Original;
            BearerTokens.GetEnvironment = OriginalEnvironment;
        }

        private CampertronInternalConfig On(string More = "", string Server = "https://hooks.example.invalid", OutputType Output = OutputType.Notifications)
        {
            CampertronInternalConfig Config = Settings(Output);
            Config.EmailConfig!.Enabled = false;
            Config.WebhookConfig = Yaml.LoadSettingsText<WebhookConfig>("enabled: true\nurl: " + Server + "/in/cnryKey\ntoken: " + Token + "\n" + More);
            return Config;
        }

        private Recorder RunFor(int Minutes, CampertronInternalConfig? Config = null)
        {
            Recorder Run = NewService(PassWaits: Minutes, Clock: Clock);
            Assert.That(Run.Service.Start(Config ?? On()).Started, Is.True);
            Run.AwaitWaits(Minutes + 1);
            Assert.That(Run.Service.GetStatus().State, Is.EqualTo(MonitoringState.Waiting), "it goes on");
            return Run;
        }

        private static WebhookException Down() => new WebhookException(WebhookFailure.ServerError, 503);
        private int MarkersOf(string Campground) => Markers().Count(M => M.EndsWith("/" + Sites(Campground)[0], StringComparison.Ordinal));

        [Test]
        public void AnOpening_IsSentOnce_SaidAsAnswered_AndRecorded()
        {
            WriteSearch("A.yaml", First);
            Recorder Run = RunFor(20);
            Assert.That(Sent.Select(S => S.Minute), Is.EqualTo(new[] { 0 }));
            MonitoringEvent Said = Run.Of(MonitoringEventKind.WebhookSent).Single();
            Assert.That((Said.SearchName, Said.Openings), Is.EqualTo((First, MarkersOf(Campground))));
            Assert.That(CampsiteConfig.WebhookSentText(First, 1), Is.EqualTo("The webhook answered with success: Alpha (1 opening)"));
            Run.Service.Stop();
            AssertNothingOnTheConsole();
        }

        [Test]
        public void TheOlderOutputs_NeverUseTheWebhook()
        {
            WriteSearch("A.yaml", First);
            CampertronInternalConfig Config = On(Output: OutputType.Email);
            Recorder Run = RunFor(1, Config);
            Assert.That((Sent.Count, Emails.Count > 0, Notifications.WebhookEnabled(Config)), Is.EqualTo((0, true, false)));
            Run.Service.Stop();
        }

        [Test]
        public void AStartThatCantUseIt_IsRefused_BeforeAnySearch()
        {
            WriteSearch("A.yaml", First);
            CampertronInternalConfig Bad = On(Server: "nowhere"), BadToken = On("tokenFile: '" + Path.Join(Path.GetTempPath(), "cnry-no-such-folder", "webhook-token") + "'\n");
            foreach ((CampertronInternalConfig Config, string Words) in new[] { (Bad, "the webhook output can't start: url must be"), (BadToken, "the monitoring can't start: the webhook token can't be used: ") })
            {
                Recorder Run = NewService();
                MonitoringStartResult Started = Run.Service.Start(Config);
                Assert.That(Started.Started, Is.False);
                Assert.That(string.Join("\n", Started.Lines.Append(Started.Error?.Message)), Does.Contain(Words).And.Not.Contain(Token));
                Assert.That((Sent.Count, Requested.Count, LockIsHeld()), Is.EqualTo((0, 0, false)));
            }
        }

        [Test]
        public void AFailedSend_IsAWarning_AndItsRetriesAreTheSameDelivery()
        {
            WriteSearch("A.yaml", First);
            WriteSearch("B.yaml", Second, Id: OtherCampground);
            Fails = (At, Name) => At < 8 ? Down() : null;
            Recorder Run = RunFor(30);
            Assert.That(Sent.Select(S => S.Minute).Distinct(), Is.EqualTo(new[] { 0, 1, 3, 8 }));
            foreach (string Name in new[] { First, Second })
            {
                Assert.That(Sent.Where(S => S.Search == Name).Select(S => S.Id).Distinct(), Has.Exactly(1).Matches("^[0-9a-f]{32}$"), "one delivery, tried again: " + Name);
            }
            Assert.That(Sent.Select(S => S.Id).Distinct().Count(), Is.EqualTo(2), "each search's is its own");
            Assert.That((MarkersOf(Campground) > 0, MarkersOf(OtherCampground) > 0), Is.EqualTo((true, true)));
            Assert.That(Run.Of(MonitoringEventKind.Warning)[0].Text, Does.Contain("the webhook notification could not be sent: the receiver failed (HTTP 503).").And.Not.Contain(Token).And.Not.Contain("cnry"));
            Assert.That(Run.Of(MonitoringEventKind.WorksAgain).Single().Text, Does.StartWith("The webhook works again"));
            Run.Service.Stop();
        }

        // the night closes and opens again: another delivery, which a receiver must not take for the first one
        [Test]
        public void AReopenedNight_IsAnotherDelivery_DeliveredBeforeOrNot()
        {
            WriteSearch("A.yaml", First);
            Answer = Url => Month(Url, (Site, Day) => Site == Campground + "1" && Minute is not (5 or 20));
            // delivered at 0; tried in vain from 6 until the night closes again at 20; delivered at 21
            Fails = (At, Name) => At is > 0 and < 20 ? Down() : null;
            Recorder Run = RunFor(40);
            Assert.That(Sent.Select(S => S.Minute).First(), Is.Zero);
            List<(int Minute, string Search, string Id)> Between = Sent.Where(S => S.Minute is > 5 and < 20).ToList(), After = Sent.Where(S => S.Minute > 20).ToList();
            Assert.That((Between.Count > 1, Between.Select(S => S.Id).Distinct().Count(), After.Select(S => S.Id).Distinct().Count()), Is.EqualTo((true, 1, 1)));
            Assert.That(new[] { Sent.First().Id, Between[0].Id, After[0].Id }, Is.Unique);
            Run.Service.Stop();
        }

        // another campsite opens a minute after a delivery: a receiver that drops an ID it knows must not drop this one
        [Test]
        public void AnOpeningFoundRightAfterADelivery_IsAnotherDelivery()
        {
            WriteSearch("A.yaml", First);
            Answer = Url => Month(Url, (Site, Day) => Site == Campground + "1" || Site == Campground + "2" && Minute >= 1);
            Recorder Run = RunFor(5);
            Assert.That(Sent.Select(S => S.Minute), Is.EqualTo(new[] { 0, 1 }));
            Assert.That(Sent.Select(S => S.Id), Is.Unique);
            Run.Service.Stop();
        }

        // the first send's answer is lost, and the retry has other openings: under the old ID a receiver that drops repeats would
        // drop the new one for good (v0.7.2's readiness, §IU)
        [Test]
        public void ARetryWithOtherOpenings_IsAnotherDelivery()
        {
            WriteSearch("A.yaml", First);
            Answer = Url => Month(Url, (Site, Day) => Site == Campground + "1" && Minute < 2 || Site == Campground + "2" && Minute >= 2);
            Fails = (At, Name) => At < 8 ? new WebhookException(WebhookFailure.Timeout, null, 30) : null;
            Recorder Run = RunFor(10);
            Assert.That(Sent.Select(S => S.Minute), Is.EqualTo(new[] { 0, 1, 3, 8 }));
            List<string> Ids = Sent.Select(S => S.Id).ToList();
            Assert.That((Ids[0] == Ids[1], Ids[1] == Ids[2], Ids[2] == Ids[3]), Is.EqualTo((true, false, true)));
            Run.Service.Stop();
        }

        [Test]
        public void TheTokenAndTheAddress_AreSecretsOfTheRun_AndForgottenWithIt()
        {
            CampertronInternalConfig Config = On();
            Assert.That(Notifications.KnownSecrets(Config), Does.Contain(Token).And.Contain("https://hooks.example.invalid/in/cnryKey").And.Contain("/in/cnryKey"), "a failure's report hides it");
            Notifications.Of(NotificationProvider.Webhook).DropSecrets(Config);
            Assert.That(Notifications.Of(NotificationProvider.Webhook).KnownSecrets(Config), Is.Empty);
            Assert.That(() => Notifications.Of(NotificationProvider.Webhook).DropSecrets(new CampertronInternalConfig()), Throws.Nothing);
        }

        // what the other provider delivered is delivered: the webhook's later message for that search is another delivery
        [Test]
        public void WhatAnotherProviderDelivered_EndsItsDeliveryToo()
        {
            WriteSearch("A.yaml", First);
            Answer = Url => Month(Url, (Site, Day) => Site == Campground + "1" && Minute != 5);
            Fails = (At, Name) => Down();
            CampertronInternalConfig Config = On();
            Config.EmailConfig!.Enabled = true;
            Recorder Run = RunFor(30, Config);
            Assert.That(Emails, Has.Count.EqualTo(2), "at the start and after the reopening");
            Assert.That(Sent.Select(S => S.Id).ToList(), Has.Count.EqualTo(2).And.Unique);
            Run.Service.Stop();
        }

        [Test]
        public void ARefusedMessage_HoldsBackItsSearchAlone()
        {
            WriteSearch("A.yaml", First);
            WriteSearch("B.yaml", Second, Id: OtherCampground);
            Fails = (At, Name) => Name == First ? new WebhookException(WebhookFailure.Refused, 422) : null;
            Recorder Run = RunFor(4);
            Assert.That(Sent.Where(S => S.Search == Second).Select(S => S.Minute), Is.EqualTo(new[] { 0 }));
            Assert.That((MarkersOf(Campground), MarkersOf(OtherCampground) > 0), Is.EqualTo((0, true)));
            Assert.That(Run.Service.GetStatus().SendProblems.Single().Search, Is.EqualTo(First));
            Run.Service.Stop();
        }

        // the product's own send, to a server on 127.0.0.1, with a token and without one
        [TestCase(true)]
        [TestCase(false)]
        public void AMonitoring_ReachesAReceiver_WithTheCampsitesInItsJson(bool WithToken)
        {
            WriteSearch("A.yaml", First);
            using var Server = new StandInHttpServer(new StandInHttpServer.Reply("HTTP/1.1 204 No Content\r\n\r\n"));
            Notifications.PublishWebhook = Original;
            CampertronInternalConfig Config = On(Server: Server.Address);
            Config.WebhookConfig!.Token = WithToken ? Token : null;
            Recorder Run = RunFor(1, Config);
            string[] Parts = Server.Requests.Single().Split("\r\n\r\n", 2);
            Assert.That(Parts[0], Does.StartWith("POST /in/cnryKey HTTP/1.1\r\n"));
            Assert.That(Parts[0].Contains("Authorization: Bearer " + Token, StringComparison.Ordinal), Is.EqualTo(WithToken));
            JsonElement Root = JsonDocument.Parse(Parts[1]).RootElement;
            Assert.That((Root.GetProperty("event").GetString(), Root.GetProperty("search").GetString()), Is.EqualTo(("openings", First)));
            Assert.That(Root.GetProperty("campsites").EnumerateArray().Sum(C => C.GetProperty("dates").GetArrayLength()), Is.EqualTo(Root.GetProperty("openings").GetInt32()).And.EqualTo(Markers().Count()).And.GreaterThan(0));
            Run.Service.Stop();
        }
    }
}
