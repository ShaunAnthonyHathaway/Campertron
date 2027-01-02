using System.Collections.Concurrent;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.RecDotOrg.monitoring;
using CampertronUnitTests.function.Base;

namespace CampertronUnitTests.function.RecDotOrg.monitoring
{
    // OpenClaw in the unattended monitoring (v0.7.2's PR 3, D211, business-rules-settings §56): with outputTo: Notifications and
    // its file's enabled: true only; a start that can't use it refused before a search; a failed send never the monitoring's end
    // (D212); each delivery's ID kept for its retries and new for another delivery, so a gateway that had accepted one starts no
    // second run and drops no new one. No gateway: recorded by the send seam, and once the product's own send to 127.0.0.1.
    public class OpenClawMonitoringTests : MonitoringTestBase
    {
        private const string First = "Alpha", Second = "Bravo";
        private string Token = string.Empty;
        private Action<OpenClawConfig, OpenClawMessage> Original = null!;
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
            Token = OpenClawPublishTests.Made();
            Clock = new FakeClock();
            Began = Clock.Now;
            Sent.Clear();
            Fails = (At, Name) => null;
            Original = Notifications.PublishOpenClaw;
            OriginalEnvironment = BearerTokens.GetEnvironment;
            BearerTokens.GetEnvironment = Name => null;
            Notifications.PublishOpenClaw = (OpenClaw, Message) =>
            {
                Assert.That(BearerTokens.ForSending(OpenClaw), Is.EqualTo(Token));
                string Name = Message.Text.Contains(First, StringComparison.Ordinal) ? First : Second;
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
            Notifications.PublishOpenClaw = Original;
            BearerTokens.GetEnvironment = OriginalEnvironment;
        }

        private CampertronInternalConfig On(string More = "", string Server = "https://claw.example.invalid", OutputType Output = OutputType.Notifications)
        {
            CampertronInternalConfig Config = Settings(Output);
            Config.EmailConfig!.Enabled = false;
            Config.OpenClawConfig = Yaml.LoadSettingsText<OpenClawConfig>("enabled: true\nserver: " + Server + "\ntoken: " + Token + "\n" + More);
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

        private static OpenClawException Down() => new OpenClawException(OpenClawFailure.Busy, 503);
        private int MarkersOf(string Campground) => Markers().Count(M => M.EndsWith("/" + Sites(Campground)[0], StringComparison.Ordinal));

        [Test]
        public void AnOpening_IsSentOnce_SaidAsAccepted_AndRecorded()
        {
            WriteSearch("A.yaml", First);
            Recorder Run = RunFor(20);
            Assert.That(Sent.Select(S => S.Minute), Is.EqualTo(new[] { 0 }));
            MonitoringEvent Said = Run.Of(MonitoringEventKind.OpenClawSent).Single();
            Assert.That((Said.SearchName, Said.Openings), Is.EqualTo((First, MarkersOf(Campground))));
            Assert.That(CampsiteConfig.OpenClawSentText(First, 1), Is.EqualTo("OpenClaw accepted the notification: Alpha (1 opening)"));
            Run.Service.Stop();
            AssertNothingOnTheConsole();
        }

        [Test]
        public void TheOlderOutputs_NeverUseOpenClaw()
        {
            WriteSearch("A.yaml", First);
            CampertronInternalConfig Config = On(Output: OutputType.Email);
            Recorder Run = RunFor(1, Config);
            Assert.That((Sent.Count, Emails.Count > 0, Notifications.OpenClawEnabled(Config)), Is.EqualTo((0, true, false)));
            Run.Service.Stop();
        }

        [Test]
        public void AStartThatCantUseIt_IsRefused_BeforeAnySearch()
        {
            WriteSearch("A.yaml", First);
            CampertronInternalConfig Bad = On(Server: "nowhere"), NoToken = On();
            NoToken.OpenClawConfig!.Token = null;
            foreach ((CampertronInternalConfig Config, string Words) in new[] { (Bad, "the OpenClaw output can't start: server must be"), (NoToken, "the monitoring can't start: the OpenClaw hook token can't be used: there is none.") })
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
            Assert.That(Run.Of(MonitoringEventKind.Warning)[0].Text, Does.Contain("the OpenClaw notification could not be sent: OpenClaw is busy or not ready (HTTP 503).").And.Not.Contain(Token));
            Assert.That(Run.Of(MonitoringEventKind.WorksAgain).Single().Text, Does.StartWith("OpenClaw works again"));
            Run.Service.Stop();
        }

        // the night closes and opens again: another delivery, which OpenClaw must not take for the first one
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

        // another campsite opens a minute after a delivery, within the time OpenClaw remembers that one: the ID must be new, or
        // OpenClaw would answer as if it took it and drop it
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

        [Test]
        public void TheToken_IsASecretOfTheRun_AndForgottenWithIt()
        {
            CampertronInternalConfig Config = On();
            Assert.That(Notifications.KnownSecrets(Config), Does.Contain(Token), "a failure's report hides it");
            Notifications.Of(NotificationProvider.OpenClaw).DropSecrets(Config);
            Assert.That(Notifications.KnownSecrets(Config), Does.Not.Contain(Token));
            Assert.That(() => Notifications.Of(NotificationProvider.OpenClaw).DropSecrets(new CampertronInternalConfig()), Throws.Nothing);
        }

        // what the other provider delivered is delivered: OpenClaw's later message for that search is another delivery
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
            Fails = (At, Name) => Name == First ? new OpenClawException(OpenClawFailure.Refused, 422) : null;
            Recorder Run = RunFor(4);
            Assert.That(Sent.Where(S => S.Search == Second).Select(S => S.Minute), Is.EqualTo(new[] { 0 }));
            Assert.That((MarkersOf(Campground), MarkersOf(OtherCampground) > 0), Is.EqualTo((0, true)));
            Assert.That(Run.Service.GetStatus().SendProblems.Single().Search, Is.EqualTo(First));
            Run.Service.Stop();
        }

        // the product's own send, both modes, to a server on 127.0.0.1
        [TestCase("Agent", "{\"ok\":true,\"runId\":\"r\"}")]
        [TestCase("Wake", "{\"ok\":true,\"mode\":\"now\",\"eventOutcome\":\"queued\"}")]
        public void AMonitoring_ReachesOpenClawsStandIn(string Mode, string Body)
        {
            WriteSearch("A.yaml", First);
            using var Server = new StandInHttpServer(new StandInHttpServer.Reply(StandInHttpServer.Whole(Body)));
            Notifications.PublishOpenClaw = Original;
            Recorder Run = RunFor(1, On("mode: " + Mode + "\n", Server.Address));
            Assert.That(Server.Requests.Single(), Does.StartWith("POST /hooks/" + Mode.ToLowerInvariant() + " HTTP/1.1\r\n").And.Contain("Authorization: Bearer " + Token).And.Contain(First));
            Assert.That(Markers(), Is.Not.Empty);
            Run.Service.Stop();
        }
    }
}
