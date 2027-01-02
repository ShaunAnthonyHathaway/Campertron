using System.Collections.Concurrent;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.RecDotOrg.data;
using CampertronLibrary.function.RecDotOrg.monitoring;
using CampertronUnitTests.function.Base;

namespace CampertronUnitTests.function.RecDotOrg.monitoring
{
    // outputTo: Notifications and Pushover in the unattended monitoring (v0.7.1's PR 3, D202, business-rules-settings §53,
    // ER-34, ER-36): the providers that are on, each by its own file's enabled: true, send in their one order; none on refuses
    // the start before anything is searched; one that can't be used refuses it too; a failed delivery ends the monitoring
    // and what any provider delivered is in Camp.History, as with the two older outputs. Those never use Pushover, and
    // email's switch means nothing to them. No SMTP, ntfy or Pushover server: recorded by the send seams; every credential
    // is made up.
    public class NotificationsModeTests : MonitoringTestBase
    {
        private const string First = "Alpha", Second = "Bravo";
        private string Token = string.Empty, User = string.Empty;
        private Action<PushoverConfig, OpeningsMessage> OriginalPushover = null!;
        private Func<string, string?> OriginalEnvironment = null!;
        private readonly ConcurrentQueue<string> Steps = new();
        private Action<string> Push = Name => { };

        [SetUp]
        public void SetUp()
        {
            (Token, User) = (PushoverPublishTests.Made(), PushoverPublishTests.Made());
            Steps.Clear();
            Push = Name => { };
            OriginalPushover = Notifications.PublishPushover;
            OriginalEnvironment = PushoverCredentials.GetEnvironment;
            PushoverCredentials.GetEnvironment = Name => null;
            Send = Name => Steps.Enqueue("email " + Name);
            Publish = Name => Steps.Enqueue("ntfy " + Name);
            Notifications.PublishPushover = (Pushover, Message) =>
            {
                string Name = Message.Body.Split('\n')[0];
                Assert.That(new[] { PushoverCredentials.ForSending(Pushover, PushoverCredential.AppToken), PushoverCredentials.ForSending(Pushover, PushoverCredential.UserKey) }, Is.EqualTo(new[] { Token, User }));
                Steps.Enqueue("Pushover " + Name);
                Push(Name);
            };
        }

        [TearDown]
        public void TearDown()
        {
            foreach (MonitoringService Service in Services)
            {
                Service.Stop();
            }
            Notifications.PublishPushover = OriginalPushover;
            PushoverCredentials.GetEnvironment = OriginalEnvironment;
        }

        // what a host loaded: each provider's file on, off or missing (null)
        private CampertronInternalConfig On(OutputType Output, bool? Email = null, bool? Ntfy = null, bool? Pushover = null)
        {
            CampertronInternalConfig Config = Settings(Output);
            Config.EmailConfig!.Enabled = Email == true;
            Config.NtfyConfig = Ntfy == null ? null : Yaml.LoadSettingsText<NtfyConfig>(NtfyText);
            if (Ntfy != null)
            {
                File.WriteAllText(Path.Join(ConfigPath, ConfigFiles.NtfyFileName), NtfyText);
                Config.NtfyConfig!.Enabled = Ntfy.Value;
            }
            Config.PushoverConfig = Pushover == null ? null : Yaml.LoadSettingsText<PushoverConfig>("enabled: " + (Pushover.Value ? "true" : "false") + "\nappToken: " + Token + "\nuserKey: " + User + "\n");
            return Config;
        }

        private void TwoSearches()
        {
            WriteSearch("A.yaml", First);
            WriteSearch("B.yaml", Second, Id: OtherCampground);
            Answer = Openings;
        }

        private int MarkersOf(string Campground) => Markers().Count(M => M.EndsWith("/" + Sites(Campground)[0], StringComparison.Ordinal));

        // ---- who sends ----

        [Test]
        public void EveryOutput_AndEveryStateOfTheThreeFiles_HasItsProviders()
        {
            bool?[] States = { null, false, true };
            foreach (OutputType Output in Enum.GetValues<OutputType>())
            {
                foreach ((bool? E, bool? N, bool? P) in States.SelectMany(E => States.SelectMany(N => States.Select(P => (E, N, P)))))
                {
                    CampertronInternalConfig Config = On(Output, E, N, P);
                    bool Chosen = Output == OutputType.Notifications;
                    bool Email = Output == OutputType.Email || Chosen && E == true, Ntfy = OutputTypes.IsMonitoring(Output) && N == true, Pushover = Chosen && P == true;
                    string Case = Output + " " + (E, N, P);
                    Assert.That(Notifications.Senders.Select(S => S.Enabled(Config)), Is.EqualTo(new[] { Email, Ntfy, Pushover, false, false }), Case);
                    Assert.That(Notifications.Senders.Select(S => S.Used(Config)), Is.EqualTo(new[] { Email, Ntfy || Output == OutputType.Ntfy, Pushover, false, false }), Case);
                    if (Chosen)
                    {
                        Assert.That(Notifications.ModeName(Config), Is.EqualTo("the monitoring"));
                        Assert.That(Notifications.OutputText(Config), Is.EqualTo((Email, Ntfy, Pushover) switch
                        {
                            (true, true, true) => "Email, ntfy and Pushover", (true, true, false) => "Email and ntfy", (true, false, true) => "Email and Pushover", (false, true, true) => "Ntfy and Pushover",
                            (true, false, false) => "Email", (false, true, false) => "Ntfy", (false, false, true) => "Pushover", _ => Notifications.OutputText(Config)
                        }), Case);
                    }
                }
            }
            Assert.That(Enum.GetValues<OutputType>().Where(O => OutputTypes.IsMonitoring(O)), Is.EqualTo(new[] { OutputType.Email, OutputType.Ntfy, OutputType.Notifications }));
        }

        // ---- the start ----

        [Test]
        public void NothingTurnedOn_RefusesTheStart_BeforeAnythingIsSearched()
        {
            TwoSearches();
            foreach (CampertronInternalConfig Config in new[] { On(OutputType.Notifications), On(OutputType.Notifications, false, false, false) })
            {
                Recorder Run = NewService();
                MonitoringStartResult Started = Run.Service.Start(Config);
                Assert.That((Started.Started, Started.Problem, Started.Error), Is.EqualTo((false, MonitoringStartProblem.NoProvider, (Exception?)null)));
                Assert.That(Started.Lines, Is.EqualTo(new[]
                {
                    "the monitoring can't start: outputTo: Notifications sends with every provider that is turned on, and none is.",
                    "Set enabled: true in Email.yaml, Ntfy.yaml, Pushover.yaml, OpenClaw.yaml or Webhook.yaml for each one you want, or choose outputTo: Email or Ntfy.",
                    "Nothing was searched or sent."
                }));
                Assert.That((Run.Events.Count, Requested.Count, LockIsHeld()), Is.EqualTo((0, 0, false)));
            }
            AssertNothingOnTheConsole();
        }

        [Test]
        public void NothingTurnedOn_SaysWhenASearchHasPushoversName()
        {
            TwoSearches();
            WriteSearch("Pushover.yaml", "Mine");
            MonitoringStartResult Started = NewService().Service.Start(On(OutputType.Notifications));
            Assert.That(Started.Problem, Is.EqualTo(MonitoringStartProblem.NoProvider));
            Assert.That(Started.Lines, Has.Count.EqualTo(4));
            Assert.That(Started.Lines[2], Is.EqualTo(ConfigFiles.NameTakenMessage(ConfigFiles.PushoverFileName)));
        }

        [Test]
        public void ACredentialThatCantBeUsed_RefusesTheStart_AndIsNotShown()
        {
            TwoSearches();
            foreach ((string Text, string Words, Exception? Thrown) in new[]
            {
                ("enabled: true\nuserKey: " + User + "\n", "the monitoring can't start: the Pushover application token can't be used: there is none.", (Exception?)null),
                ("enabled: true\nappToken: " + Token + "\n", "the monitoring can't start: the Pushover user key can't be used: there is none.", null),
                ("enabled: true\nappToken: " + Token + "\nuserKeyFile: '" + Path.Join(Root, "absent") + "'\n",
                    "the monitoring can't start: the Pushover user key can't be used: the file that userKeyFile in Pushover.yaml names does not exist, or a folder on its path can't be read.", null)
            })
            {
                CampertronInternalConfig Config = On(OutputType.Notifications, Ntfy: true);
                Config.PushoverConfig = Yaml.LoadSettingsText<PushoverConfig>(Text);
                Recorder Run = NewService();
                MonitoringStartResult Started = Run.Service.Start(Config);
                Assert.That((Started.Started, Started.Problem), Is.EqualTo((false, MonitoringStartProblem.PushoverCredential)));
                Assert.That(Started.Lines[0], Is.EqualTo(Words));
                Assert.That(string.Join("\n", Started.Lines), Does.Not.Contain(Token).And.Not.Contain(User).And.Not.Contain(Root));
                Assert.That((Requested.Count, Steps.Count, LockIsHeld()), Is.EqualTo((0, 0, false)), "also while another provider could send");
            }
        }

        [Test]
        public void SettingsThatCantBeUsed_RefuseTheStart_NamingPushoverYaml()
        {
            TwoSearches();
            CampertronInternalConfig Config = On(OutputType.Notifications, Email: true);
            Config.PushoverConfig = Yaml.LoadSettingsText<PushoverConfig>("enabled: true\nappToken: " + Token + "\nuserKey: " + User[1..] + "\n");
            MonitoringStartResult Started = NewService().Service.Start(Config);
            Assert.That((Started.Started, Started.Problem), Is.EqualTo((false, MonitoringStartProblem.StartFailed)));
            string Shown = string.Join("\n", ConsoleUi.DescribeFailure(Started.Error!));
            Assert.That(Shown, Does.Contain("Pushover.yaml").And.Contain("userKey must be 30 letters and digits, as Pushover shows it."));
            Assert.That(Shown, Does.Not.Contain(Token).And.Not.Contain(User[1..]));
            Assert.That((Requested.Count, Steps.Count), Is.EqualTo((0, 0)));
        }

        // the two older outputs: what Pushover.yaml says, also one that could not be used, changes nothing
        [Test]
        public void TheOlderOutputs_NeverUsePushover_AndIgnoreEmailsSwitch()
        {
            TwoSearches();
            foreach ((OutputType Output, string[] Expected) in new[]
            {
                (OutputType.Email, new[] { "email Alpha", "ntfy Alpha", "email Bravo", "ntfy Bravo" }), (OutputType.Ntfy, new[] { "ntfy Alpha", "ntfy Bravo" })
            })
            {
                Steps.Clear();
                if (Directory.Exists(HistoryPath))
                {
                    Directory.Delete(HistoryPath, true);
                }
                CampertronInternalConfig Config = On(Output, Email: Output == OutputType.Ntfy, Ntfy: true);
                Config.PushoverConfig = Yaml.LoadSettingsText<PushoverConfig>("enabled: true\nappToken: short\n");
                Recorder Run = NewService();
                Assert.That(Run.Service.Start(Config).Started, Is.True, Output.ToString());
                Run.AwaitWaits(1);
                Assert.That(Steps, Is.EqualTo(Expected), Output.ToString());
                Assert.That(Run.Of(MonitoringEventKind.CheckReported).Single().Planned[NotificationProvider.Pushover], Is.Zero);
                Run.Service.Stop();
            }
        }

        // ---- the checks ----

        [Test]
        public void AllThree_SendInTheirOrder_AndEveryOpeningIsRecorded()
        {
            TwoSearches();
            CampertronInternalConfig Config = On(OutputType.Notifications, true, true, true);
            Recorder Run = NewService(PassWaits: 1);
            Assert.That(Run.Service.Start(Config).Started, Is.True);
            Run.AwaitWaits(2);

            Assert.That(Steps, Is.EqualTo(new[] { "email Alpha", "ntfy Alpha", "Pushover Alpha", "email Bravo", "ntfy Bravo", "Pushover Bravo" }), "once each: the second check has nothing new");
            MonitoringEvent Check = Run.Of(MonitoringEventKind.CheckReported)[0];
            Assert.That((Check.Emails, Check.NtfyMessages, Check.Planned[NotificationProvider.Pushover]), Is.EqualTo((2, 2, 2)));
            Assert.That(Run.Of(MonitoringEventKind.PushoverSent).Select(E => (E.SearchName, E.Openings)), Is.EqualTo(new[] { (First, Check.NewOpenings / 2), (Second, Check.NewOpenings / 2) }));
            Assert.That(Run.Of(MonitoringEventKind.CheckReported)[1].NewOpenings, Is.Zero);
            Assert.That(Markers(), Has.Count.EqualTo(Check.NewOpenings));
            Run.Service.Stop();
            AssertNothingOnTheConsole();

            foreach (MonitoringEvent Event in Run.Events.Where(E => E.CheckNumber <= 1))
            {
                MonitoringConsole.Write(Config, Event);
            }
            Assert.That(Out.ToString(), Does.Contain("new openings; sending 2 emails, 2 ntfy notifications and 2 Pushover notifications."));
            Assert.That(Out.ToString(), Does.Contain("  Pushover notification sent: Alpha (" + Check.NewOpenings / 2 + " openings)"));
            Assert.That(Out.ToString() + Err, Does.Not.Contain(Token).And.Not.Contain(User));
        }

        [Test]
        public void PushoverAlone_SendsOnlyForASearchWithAnOpening()
        {
            TwoSearches();
            Answer = Url => Url.Contains("/campground/" + Campground + "/", StringComparison.Ordinal) ? Openings(Url) : Month(Url, (Site, Day) => false);
            Recorder Run = NewService();
            Assert.That(Run.Service.Start(On(OutputType.Notifications, false, false, true)).Started, Is.True);
            Run.AwaitWaits(1);
            Assert.That(Steps, Is.EqualTo(new[] { "Pushover Alpha" }));
            Assert.That((Emails.Count, Published.Count), Is.EqualTo((0, 0)), "complete settings that are off send nothing");
            Assert.That((MarkersOf(Campground) > 0, MarkersOf(OtherCampground)), Is.EqualTo((true, 0)));
        }

        // ---- a failure ----

        [Test]
        public void AFailedPushoverSend_IsAWarning_AndWhatNoOneDeliveredIsNotRecorded()
        {
            TwoSearches();
            Push = Name => throw new PushoverException(PushoverFailure.RateLimited, 429);
            Recorder Run = NewService();
            Run.Service.Start(On(OutputType.Notifications, false, false, true));

            Run.AwaitWaits(1);

            MonitoringStatus Status = Run.Service.Stop();
            Assert.That(Status.SendProblems.Single().Lines[0], Is.EqualTo("the Pushover notification could not be sent: Pushover takes no more messages from your account for now (HTTP 429)."));
            Assert.That(Steps, Is.EqualTo(new[] { "Pushover Alpha" }), "one attempt, and no further search's");
            Assert.That((Markers().Count, LockIsHeld()), Is.EqualTo((0, false)));

            // started again, the same openings are notified at once: no wait is kept
            Push = Name => { };
            Run.Service.Start(On(OutputType.Notifications, false, false, true));
            Run.AwaitWaits(1);
            Assert.That(Steps, Is.EqualTo(new[] { "Pushover Alpha", "Pushover Alpha", "Pushover Bravo" }));
            Assert.That(Markers(), Is.Not.Empty);
        }

        // the any-provider rule (D67): a provider that failed is not tried again in the check, the other goes on, what it
        // delivered is recorded, and the monitoring goes on
        [TestCase(true)]
        [TestCase(false)]
        public void WhatAnotherProviderDelivered_IsRecorded_AndTheMonitoringGoesOn(bool PushoverFails)
        {
            TwoSearches();
            if (PushoverFails)
            {
                Push = Name => throw new PushoverException(PushoverFailure.ServerError, 500);
            }
            else
            {
                Publish = Name => { Steps.Enqueue("ntfy " + Name); throw new NtfyException(NtfyFailure.ServerError, 500); };
            }
            Recorder Run = NewService();
            Run.Service.Start(On(OutputType.Notifications, false, true, true));
            Run.AwaitWaits(1);
            MonitoringStatus Status = Run.Service.GetStatus();
            Assert.That((Status.State, Status.SendProblems.Single().Provider, Status.Undelivered), Is.EqualTo((MonitoringState.Waiting, PushoverFails ? NotificationProvider.Pushover : NotificationProvider.Ntfy, 0)));
            Assert.That(Steps, Is.EqualTo(new[] { "ntfy Alpha", "Pushover Alpha", PushoverFails ? "ntfy Bravo" : "Pushover Bravo" }), "the one that failed is not tried again");
            Assert.That((MarkersOf(Campground) > 0, MarkersOf(OtherCampground) > 0), Is.EqualTo((true, true)));
            Assert.That(Run.Of(PushoverFails ? MonitoringEventKind.NtfySent : MonitoringEventKind.PushoverSent), Has.Count.EqualTo(2));
            Assert.That(Run.Of(PushoverFails ? MonitoringEventKind.PushoverSent : MonitoringEventKind.NtfySent), Is.Empty);
        }

        // ---- the whole path, from the saved files to a stand-in's bytes ----

        [Test]
        public void TheSavedFiles_AreWhatTheControllerAndTheStartRead()
        {
            TwoSearches();
            void File_(string Name, string Text) => File.WriteAllText(Path.Join(ConfigPath, Name), Text);
            File_("General.yaml", "outputTo: Notifications\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: 2026-01-01T00:00:00.0000000Z\nautoRefresh: false\n");
            File_("Email.yaml", "smtpServer: smtp.example.invalid\nsmtpPort: 587\nsmtpUsername: tester\nsmtpPassword: " + Password + "\nsendToAddressList:\n  - to@example.invalid\nsendFromAddress: from@example.invalid\n");
            File_("Pushover.yaml", "enabled: true\nappToken: " + Token + "\nuserKey: " + User + "\n");
            Push = Name => { if (Name == Second) { throw new PushoverException(PushoverFailure.Refused, 400); } };
            MonitoringController Controller = new(new MonitoringControllerOptions
            {
                SettingsFolder = ConfigPath, CachePath = CachePath, PrepareCampgroundData = () => { }, CooldownText = () => null, HoldAfterBlock = () => { }, Line = Text => { },
                Words = CampertronLibrary.function.Interactive.Monitoring.InteractiveMonitoringWording.Host, Now = () => new DateTime(2026, 12, 16, 9, 30, 0), Wait = (Delay, Stop) => Stop.WaitHandle.WaitOne()
            });
            try
            {
                Controller.Act(MonitoringControlAction.Start, Controller.View().Token);
                Assert.That(SpinWait.SpinUntil(() => Controller.View().Status.State == MonitoringState.Waiting, Long), Is.True);
                MonitoringControlView View = Controller.View();
                Assert.That(Steps, Is.EqualTo(new[] { "Pushover Alpha", "Pushover Bravo" }), "Email.yaml is complete and not turned on");
                Assert.That((View.LastCheck!.Sent[NotificationProvider.Pushover], View.LastCheck.EmailsSent, View.LastEnd), Is.EqualTo((1, 0, (MonitoringControlEnd?)null)));
                Assert.That(MonitoringWording.CheckSummary(View.LastCheck, false), Does.Contain("1 of 2 Pushover notifications sent"));
                string Shown = string.Join("\n", MonitoringWording.SendProblemLines(View, CampertronLibrary.function.Interactive.Monitoring.InteractiveMonitoringWording.Host));
                Assert.That(Shown, Does.Contain("Pushover refused the application token, the user key or the message (HTTP 400).").And.Not.Contain("start Campertron again"));
                Assert.That(Shown, Does.Not.Contain(Token).And.Not.Contain(User).And.Not.Contain(Password));
            }
            finally
            {
                Controller.Shutdown();
            }
        }

        [Test]
        public void ANotificationsStart_ReachesPushoversStandIn_AndOtherwiseNothing()
        {
            WriteSearch("A.yaml", First);
            Answer = Openings;
            using var Server = new StandInHttpServer(new StandInHttpServer.Reply(StandInHttpServer.Whole("{\"status\":1,\"request\":\"r\"}")));
            Func<HttpMessageHandler> Product = PushoverPublisher.CreateHandler;
            PushoverPublisher.CreateHandler = () => new ToLoopback(Product(), Server.Address);
            Notifications.PublishPushover = OriginalPushover;
            try
            {
                Recorder Run = NewService();
                Assert.That(Run.Service.Start(On(OutputType.Notifications, false, false, true)).Started, Is.True);
                Run.AwaitWaits(1);
                Assert.That(Server.Requests, Has.Count.EqualTo(1));
                Assert.That(Server.Requests.Single(), Does.Contain("token=" + Token + "&user=" + User + "&title=").And.Contain("&message=Alpha%0A"));
                Assert.That(Markers(), Is.Not.Empty);
                Run.Service.Stop();
            }
            finally
            {
                PushoverPublisher.CreateHandler = Product;
            }
        }

        private sealed class ToLoopback : DelegatingHandler
        {
            private readonly Uri To;
            internal ToLoopback(HttpMessageHandler Product, string To) : base(Product)
            {
                this.To = new Uri(To);
            }
            protected override HttpResponseMessage Send(HttpRequestMessage Request, CancellationToken Cancel)
            {
                Request.RequestUri = To;
                return base.Send(Request, Cancel);
            }
        }

        // ---- a search named Pushover.yaml ----

        // it is monitored as before, with every output that can send, and stays byte for byte as it was
        [Test]
        public void ASearchNamedPushoverYaml_IsMonitoredAsBefore_AndNeverChanged()
        {
            string Mine = WriteSearch("Pushover.yaml", "Mine");
            byte[] Before = File.ReadAllBytes(Mine);
            Answer = Openings;
            foreach ((CampertronInternalConfig Config, string Step) in new[]
            {
                (On(OutputType.Email), "email Mine"), (On(OutputType.Ntfy, Ntfy: true), "ntfy Mine"), (On(OutputType.Notifications, Email: true), "email Mine"), (On(OutputType.Notifications, Ntfy: true), "ntfy Mine")
            })
            {
                Steps.Clear();
                if (Directory.Exists(HistoryPath))
                {
                    Directory.Delete(HistoryPath, true);
                }
                Config.PushoverConfig = Yaml.PushoverConfigGetConfig(ConfigPath);
                Recorder Run = NewService();
                Assert.That(Run.Service.Start(Config).Started, Is.True);
                Run.AwaitWaits(1);
                Assert.That(Steps, Is.EqualTo(new[] { Step }));
                Run.Service.Stop();
                Assert.That(File.ReadAllBytes(Mine), Is.EqualTo(Before));
            }
            Assert.That(Directory.GetFiles(ConfigPath).Select(Path.GetFileName), Is.EquivalentTo(new[] { "Pushover.yaml", "Ntfy.yaml", MonitoringLock.FileName }));
        }
    }
}
