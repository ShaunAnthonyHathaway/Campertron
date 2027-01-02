using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.RecDotOrg.monitoring;
using CampertronUnitTests.function.Base;

namespace CampertronUnitTests.function.RecDotOrg.monitoring
{
    // The monitoring's providers as one ordered list (v0.7.1's PR 2, D202, business-rules-settings §28, ER-34): email, then
    // ntfy, and nothing else yet; and that a provider more is one entry more. A stand-in of the tests' own ("bell", which
    // only records) goes through the whole service, the console's adapter, the controller and the reports with no other
    // change: its start's checks, its turn in each check, its event, its counts, its failure alone and with the others, its
    // openings in Camp.History, its secret out of every report. What email and ntfy do is
    // NotificationProviderCharacterizationTests', unchanged.
    public class NotificationSenderTests : MonitoringTestBase
    {
        private const string First = "Alpha", Second = "Bravo";
        private const NotificationProvider Bell = (NotificationProvider)99;
        private const MonitoringEventKind BellRang = (MonitoringEventKind)99;
        private const string BellSecret = "b3ll-S3cret";

        private IReadOnlyList<NotificationSender> Original = null!;
        private readonly ConcurrentQueue<string> Rang = new();
        private Action<string> Ring = Name => { };
        private Func<string, bool> Compose = Name => true;
        private Action Settings_ = () => { };
        private List<string>? Secret;
        private int Dropped;

        [SetUp]
        public void SetUp()
        {
            Original = Notifications.Senders;
            Rang.Clear();
            Ring = Name => { };
            Compose = Name => true;
            Settings_ = () => { };
            Secret = null;
            Dropped = 0;
        }

        // before the base's TearDown stops the services: none may be left with the stand-in
        [TearDown]
        public void TearDown()
        {
            foreach (MonitoringService Service in Services)
            {
                Service.Stop();
            }
            Notifications.Senders = Original;
        }

        private NotificationSender TheBell() => new NotificationSender
        {
            Provider = Bell,
            Name = "Bell",
            One = "bell",
            Many = "bells",
            Enabled = Config => Notifications.IsMonitoring(Config?.GeneralConfig?.OutputTo),
            Required = Config => false,
            CheckSettings = Config => Settings_(),
            SecretProblem = Config => Secret,
            SecretRefused = (MonitoringStartProblem)99,
            KnownSecrets = Config => new[] { BellSecret },
            DropSecrets = Config => Interlocked.Increment(ref Dropped),
            Notifies = Search => ConsoleResults.Openings(Search) > 0,
            Prepare = (Config, Search, Now, DeliveryId) => Compose(ConsoleResults.SearchName(Search)) && ConsoleResults.Openings(Search) == 0 ? null : () =>
            {
                string Name = ConsoleResults.SearchName(Search);
                Rang.Enqueue(Name);
                Ring(Name);
                return (Name, ConsoleResults.Openings(Search));
            },
            SentEvent = BellRang,
            SentText = (Name, Openings) => "Bell rang: " + Name + " (" + Openings + ")",
            RefusesMessage = Error => Error is FormatException
        };

        private void WithTheBell() => Notifications.Senders = Original.Append(TheBell()).ToList();

        private void TwoSearches()
        {
            WriteSearch("A.yaml", First);
            WriteSearch("B.yaml", Second, Id: OtherCampground);
            Answer = Openings;
        }

        private int MarkersOf(string Campground) => Markers().Count(M => M.EndsWith("/" + Sites(Campground)[0], StringComparison.Ordinal));

        // ---- the five providers (Pushover since v0.7.1's PR 3, OpenClaw since v0.7.2's, the webhook since its PR 5) ----

        [Test]
        public void TheProviders_AreEmailNtfyPushoverOpenClawAndTheWebhook_EachOnce_AndNoOther()
        {
            Assert.That(Original.Select(S => S.Provider), Is.EqualTo(new[] { NotificationProvider.Email, NotificationProvider.Ntfy, NotificationProvider.Pushover, NotificationProvider.OpenClaw, NotificationProvider.Webhook }), "the sending order");
            Assert.That(Enum.GetValues<NotificationProvider>(), Is.EqualTo(Original.Select(S => S.Provider)));
            Assert.That(Original.Select(S => (S.Name, S.One, S.Many)), Is.EqualTo(new[] { ("Email", "email", "emails"), ("ntfy", "ntfy notification", "ntfy notifications"), ("Pushover", "Pushover notification", "Pushover notifications"), ("OpenClaw", "OpenClaw notification", "OpenClaw notifications"), ("webhook", "webhook notification", "webhook notifications") }));
            Assert.That(Original.Select(S => S.SentEvent), Is.EqualTo(new[] { MonitoringEventKind.EmailSent, MonitoringEventKind.NtfySent, MonitoringEventKind.PushoverSent, MonitoringEventKind.OpenClawSent, MonitoringEventKind.WebhookSent }));
            Assert.That(Original.Select(S => S.SecretRefused), Is.EqualTo(new[] { MonitoringStartProblem.SmtpPassword, MonitoringStartProblem.NtfyToken, MonitoringStartProblem.PushoverCredential, MonitoringStartProblem.OpenClawToken, MonitoringStartProblem.WebhookToken }));
            Assert.That(Original.Select(S => S.DeliveredOnceAnnounced), Is.EqualTo(new[] { true, false, false, false, false }));
            Assert.That(Enum.GetValues<MonitoringEventKind>().Where(K => Notifications.AnnouncedBy(K) != null), Is.EqualTo(new[] { MonitoringEventKind.EmailSent, MonitoringEventKind.NtfySent, MonitoringEventKind.PushoverSent, MonitoringEventKind.OpenClawSent, MonitoringEventKind.WebhookSent }));
            Assert.That(Enum.GetNames<OutputType>(), Is.EqualTo(new[] { "Console", "Email", "HtmlFile", "UnitTest", "Ntfy", "Notifications" }), "no output more");
        }

        // who sends, for every outputTo and every state of Ntfy.yaml, without Pushover.yaml, OpenClaw.yaml, Webhook.yaml and email's switch: as before PR 2,
        // where each case was written out; Notifications (PR 3) has ntfy only here (its whole table: NotificationsModeTests)
        [Test]
        public void WhoSends_FollowsOutputToAndNtfyYaml_ForEveryValue()
        {
            foreach (OutputType Output in Enum.GetValues<OutputType>())
            {
                foreach (bool? Ntfy in new bool?[] { null, false, true })
                {
                    var Config = new CampertronInternalConfig { GeneralConfig = new GeneralConfig { OutputTo = Output }, NtfyConfig = Ntfy == null ? null : new NtfyConfig { Enabled = Ntfy.Value } };
                    bool Email = Output == OutputType.Email, OnlyNtfy = Output == OutputType.Ntfy, Chosen = Output == OutputType.Notifications, WithNtfy = (Email || OnlyNtfy || Chosen) && Ntfy == true;
                    string Case = Output + " " + Ntfy;
                    Assert.That(Original.Select(S => S.Enabled(Config)), Is.EqualTo(new[] { Email, WithNtfy, false, false, false }), Case);
                    Assert.That(Original.Select(S => S.Used(Config)), Is.EqualTo(new[] { Email, WithNtfy || OnlyNtfy, false, false, false }), Case);
                    Assert.That(Notifications.IsMonitoring(Output), Is.EqualTo(Email || OnlyNtfy || Chosen), Case);
                    if (Email || OnlyNtfy)
                    {
                        Assert.That(Notifications.OutputText(Config), Is.EqualTo(Email ? (WithNtfy ? "Email and ntfy" : "Email") : "Ntfy"), Case);
                        Assert.That(Notifications.ModeName(Config), Is.EqualTo(OnlyNtfy ? "ntfy mode" : "email mode"), Case);
                    }
                }
            }
            Assert.That(Original.Select(S => S.Used(null)), Is.EqualTo(new[] { false, false, false, false, false }));
        }

        // ---- the settings and secrets ----

        [Test]
        public void EachProviders_KnownSecretsAreItsOwn_AndAreForgotten()
        {
            CampertronInternalConfig Config = Settings(Ntfy: true);
            Config.EmailConfig!.ResolvedPassword = SmtpPasswordResult.Found(SmtpPasswordSource.Environment, "other-" + Password);
            Config.NtfyConfig!.ResolvedToken = NtfyTokenResult.Found(NtfyTokenSource.Environment, "tk_sender");
            Assert.That(Original.Select(S => string.Join("|", S.KnownSecrets(Config))), Is.EqualTo(new[] { "other-" + Password + "|" + Password, "tk_sender|" + Topic, string.Empty, string.Empty, string.Empty }));
            Assert.That(Notifications.KnownSecrets(Config), Is.EquivalentTo(new[] { "other-" + Password, Password, "tk_sender", Topic }));
            Assert.That(Notifications.KnownSecrets(null), Is.Empty);
            Original[0].DropSecrets(Config);
            Assert.That((Config.EmailConfig.ResolvedPassword, Config.EmailConfig.SmtpPassword, Config.NtfyConfig.ResolvedToken != null), Is.EqualTo(((SmtpPasswordResult?)null, (string?)null, true)));
            Original[1].DropSecrets(Config);
            Assert.That(Notifications.KnownSecrets(Config), Is.EqualTo(new[] { Topic }), "the topic stays: it is a setting, not a resolved secret");
            foreach (NotificationSender Sender in Original)
            {
                Assert.That(() => Sender.DropSecrets(new CampertronInternalConfig()), Throws.Nothing);
            }
        }

        // ---- a provider more ----

        // a message that can't be composed, or that is refused, is its search's alone: the provider goes on with the other one
        [TestCase(true)]
        [TestCase(false)]
        public void AMessageThatCantBeComposed_OrIsRefused_HoldsBackItsSearchAlone(bool Composing)
        {
            WithTheBell();
            TwoSearches();
            if (Composing) { Compose = Name => Name == First ? throw new InvalidOperationException("odd " + BellSecret) : true; }
            else { Ring = Name => { if (Name == First) { throw new FormatException("odd " + BellSecret); } }; }
            Recorder Run = NewService(PassWaits: 1, Clock: new FakeClock());
            Assert.That(Run.Service.Start(Settings(OutputType.Notifications)).Started, Is.True);
            Run.AwaitWaits(2);

            MonitoringSendProblem Problem = Run.Service.GetStatus().SendProblems.Single();
            Assert.That((Problem.Provider, Problem.Search), Is.EqualTo((Bell, First)));
            Assert.That(Rang, Is.EqualTo(Composing ? new[] { Second } : new[] { First, Second, First }), "the good one went out at once, and only once");
            Assert.That((MarkersOf(Campground), MarkersOf(OtherCampground) > 0), Is.EqualTo((0, true)));
            Assert.That(Run.Of(MonitoringEventKind.Warning).Single().Text, Does.StartWith("\"" + First + "\": the bell could not be sent: ").And.Not.Contain(BellSecret));
            Run.Service.Stop();
        }

        [Test]
        public void AThirdProvider_HasItsTurnLast_AndIsAnnouncedCountedAndRecorded_ByTheListAlone()
        {
            WithTheBell();
            TwoSearches();
            var Steps = new ConcurrentQueue<string>();
            Send = Name => Steps.Enqueue("email " + Name);
            Publish = Name => Steps.Enqueue("ntfy " + Name);
            Ring = Name => Steps.Enqueue("bell " + Name);
            CampertronInternalConfig Config = Settings(Ntfy: true);
            Recorder Run = NewService();
            Assert.That(Run.Service.Start(Config).Started, Is.True);
            Run.AwaitWaits(1);

            Assert.That(Steps, Is.EqualTo(new[] { "email Alpha", "ntfy Alpha", "bell Alpha", "email Bravo", "ntfy Bravo", "bell Bravo" }));
            MonitoringEvent Check = Run.Of(MonitoringEventKind.CheckReported).Single();
            Assert.That((Check.Emails, Check.NtfyMessages, Check.Planned[Bell]), Is.EqualTo((2, 2, 2)));
            Assert.That(Run.Of(BellRang).Select(E => (E.SearchName, E.Openings)), Is.EqualTo(new[] { (First, Check.NewOpenings / 2), (Second, Check.NewOpenings / 2) }));
            Assert.That(Markers(), Has.Count.EqualTo(Check.NewOpenings));
            Assert.That(Run.Kinds.Last(), Is.EqualTo(MonitoringEventKind.DeliveriesFinished));
            Run.Service.Stop();
            AssertNothingOnTheConsole();

            // the console's lines of the same events
            foreach (MonitoringEvent Event in Run.Events.Where(E => E.Kind is MonitoringEventKind.CheckReported or BellRang))
            {
                MonitoringConsole.Write(Config, Event);
            }
            Assert.That(Out.ToString(), Does.Contain("new openings; sending 2 emails, 2 ntfy notifications and 2 bells."));
            Assert.That(Out.ToString(), Does.Contain("  Bell rang: Alpha (" + Check.NewOpenings / 2 + ")").And.Contain("  Bell rang: Bravo ("));
            Assert.That(Notifications.OutputText(Config), Is.EqualTo("Email, ntfy and Bell"));
        }

        private MonitoringController NewController() => new(new MonitoringControllerOptions
        {
            SettingsFolder = ConfigPath,
            CachePath = CachePath,
            PrepareCampgroundData = () => { },
            CooldownText = () => null,
            HoldAfterBlock = () => { },
            Line = Text => { },
            Words = CampertronLibrary.function.Interactive.Monitoring.InteractiveMonitoringWording.Host,
            Now = () => new DateTime(2026, 12, 16, 9, 30, 0),
            Wait = (Delay, Token) => Token.WaitHandle.WaitOne()
        });

        [Test]
        public void AThirdProvider_IsOnTheHostsView_PlannedAndSent()
        {
            WithTheBell();
            MonitoringController Controller = NewController();
            MonitoringControlCheck Check = Controller.Snapshot(new MonitoringEvent(MonitoringEventKind.CheckReported)
            {
                CheckNumber = 1, SearchCount = 2, NewOpenings = 7, Planned = NotificationCounts.Of(2, 1).With(Bell, 3)
            });
            Assert.That((Check.Emails, Check.NtfyMessages, Check.Planned[Bell], Check.Delivered), Is.EqualTo((2, 1, 3, false)));
            Assert.That((Check.EmailsSent, Check.NtfySent, Check.Sent[Bell]), Is.EqualTo((0, 0, 0)));
            Assert.That(MonitoringWording.CheckSummary(Check, false), Does.EndWith("7 new openings; 0 of 2 emails, 0 of 1 ntfy notification and 0 of 3 bells sent so far."));
            Check = Check with { Sent = Check.Sent.With(Bell, 1).With(NotificationProvider.Email, 2), Delivered = true };
            Assert.That((Check.EmailsSent, Check.NtfySent), Is.EqualTo((2, 0)));
            Assert.That(MonitoringWording.CheckSummary(Check, false), Does.EndWith("7 new openings; 2 of 2 emails, 0 of 1 ntfy notification and 1 of 3 bells sent."));
        }

        // the controller counts each provider's sent notifications from the service's events, and lets every provider's
        // secrets go when the run has ended
        [Test]
        public void TheController_CountsWhatEachProviderSent_AndForgetsEachOnesSecretsAtTheEnd()
        {
            WithTheBell();
            TwoSearches();
            File.WriteAllText(Path.Join(ConfigPath, "General.yaml"), "outputTo: Email\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: 2026-01-01T00:00:00.0000000Z\nautoRefresh: false\n");
            File.WriteAllText(Path.Join(ConfigPath, "Email.yaml"), "smtpServer: smtp.example.invalid\nsmtpPort: 587\nsmtpUsername: tester\nsmtpPassword: " + Password
                + "\nsendToAddressList:\n  - to@example.invalid\nsendFromAddress: from@example.invalid\n");
            File.WriteAllText(Path.Join(ConfigPath, ConfigFiles.NtfyFileName), NtfyText);
            Ring = Name => { if (Name == Second) { throw new InvalidOperationException("no clapper " + BellSecret); } };
            MonitoringController Controller = NewController();
            try
            {
                Controller.Act(MonitoringControlAction.Start, Controller.View().Token);
                Assert.That(SpinWait.SpinUntil(() => Controller.View().Status.State == MonitoringState.Waiting, Long), Is.True);
                MonitoringControlView View = Controller.View();
                Assert.That((View.LastCheck!.EmailsSent, View.LastCheck.NtfySent, View.LastCheck.Sent[Bell]), Is.EqualTo((2, 2, 1)));
                IReadOnlyList<string> Lines = MonitoringWording.SendProblemLines(View, CampertronLibrary.function.Interactive.Monitoring.InteractiveMonitoringWording.Host);
                Assert.That(Lines[0], Does.StartWith("Bell: the bell could not be sent: an unexpected problem stopped the send (InvalidOperationException). It has failed since "));
                Assert.That(string.Join("\n", Lines), Does.Not.Contain(BellSecret));
                Controller.Act(MonitoringControlAction.Stop, Controller.View().Token);
                Assert.That(SpinWait.SpinUntil(() => Volatile.Read(ref Dropped) == 1, Long), Is.True, "once, when the run ended");
            }
            finally
            {
                Controller.Shutdown();
            }
        }

        // ---- one, two and three providers, each failing or not ----

        [Test]
        public void EveryCombinationOfFailures_OfThreeProviders_LeavesTheMonitoringRunning_AndOnlyWhatWasDeliveredIsRecorded(
            [Range(0, 7)] int Failing, [Values(First, Second)] string At)
        {
            WithTheBell();
            TwoSearches();
            bool EmailFails = (Failing & 1) != 0, NtfyFails = (Failing & 2) != 0, BellFails = (Failing & 4) != 0;
            var Errors = new Exception[] { new IOException("email"), new IOException("ntfy"), new IOException("bell") };
            Send = Name => { if (EmailFails && Name == At) { throw Errors[0]; } };
            Publish = Name => { if (NtfyFails && Name == At) { throw Errors[1]; } };
            Ring = Name => { if (BellFails && Name == At) { throw Errors[2]; } };
            Recorder Run = NewService();
            Assert.That(Run.Service.Start(Settings(Ntfy: true)).Started, Is.True);

            int Count = new[] { EmailFails, NtfyFails, BellFails }.Count(F => F);
            Run.AwaitWaits(1);
            MonitoringStatus Status = Run.Service.Stop();
            Assert.That((Status.State, Status.LastError), Is.EqualTo((MonitoringState.Stopped, (MonitoringFailure?)null)));
            NotificationProvider[] Expected = new[] { NotificationProvider.Email, NotificationProvider.Ntfy, Bell }.Where((P, i) => (Failing & (1 << i)) != 0).ToArray();
            Assert.That(Status.SendProblems.Select(P => P.Provider), Is.EquivalentTo(Expected));
            Assert.That(Run.Of(MonitoringEventKind.Warning), Has.Count.EqualTo(Count), "each one's own words, once");
            // a provider that failed at the first search is not tried at the second
            string[] Turns(bool Fails) => Fails && At == First ? new[] { First } : new[] { First, Second };
            Assert.That((Emails, Published, Rang), Is.EqualTo((Turns(EmailFails), Turns(NtfyFails), Turns(BellFails))));
            // a search is recorded when any provider delivered it
            Assert.That(MarkersOf(Campground) > 0, Is.EqualTo(Count < 3 || At == Second));
            Assert.That(MarkersOf(OtherCampground) > 0, Is.EqualTo(Count < 3));
        }

        // ---- the start and a stop ----

        [Test]
        public void AThirdProvidersStart_IsCheckedAfterTheOthers_AndRefusedInItsOwnWords()
        {
            WithTheBell();
            TwoSearches();
            var Order = new List<string>();
            Settings_ = () => { Order.Add("settings"); throw new InvalidOperationException("the bell can't ring"); };
            SmtpPassword.GetEnvironment = Name => { Order.Add(Name); return null; };
            NtfyToken.GetEnvironment = Name => { Order.Add(Name); return null; };
            Recorder Run = NewService();
            Assert.That(Run.Service.Start(Settings(Ntfy: true)).Error!.Message, Is.EqualTo("the bell can't ring"));
            Assert.That((Order, Run.Kinds.Count), Is.EqualTo((new[] { "settings" }, 0)), "before any secret and any event");

            Settings_ = () => Order.Add("settings");
            Secret = new List<string> { "the bell's secret can't be used.", "Check it." };
            Order.Clear();
            MonitoringStartResult Refused = Run.Service.Start(Settings(Ntfy: true));
            Assert.That(((int)Refused.Problem, Refused.Lines, Refused.Error), Is.EqualTo((99, Secret, (Exception?)null)));
            Assert.That(Order, Is.EqualTo(new[] { "settings", SmtpPassword.EnvironmentVariable, NtfyToken.EnvironmentVariable }));
            Assert.That((Requested.Count, Emails.Count, Published.Count, Rang.Count, LockIsHeld()), Is.EqualTo((0, 0, 0, 0, false)));
        }

        [Test]
        public void AStop_WhileAProviderSends_LetsEveryProviderFinishTheCheck()
        {
            WithTheBell();
            TwoSearches();
            using var InSend = new ManualResetEventSlim(false);
            using var Release = new ManualResetEventSlim(false);
            Publish = Name => { if (Name == First) { InSend.Set(); Release.Wait(Long); } };
            Recorder Run = NewService();
            Assert.That(Run.Service.Start(Settings(Ntfy: true)).Started, Is.True);
            Assert.That(InSend.Wait(Long), Is.True);
            Task<MonitoringStatus> Stopping = Task.Run(() => Run.Service.Stop());
            Assert.That(SpinWait.SpinUntil(() => Run.Service.GetStatus().StopRequested, Long), Is.True);
            Release.Set();
            Assert.That(Stopping.Wait(Long), Is.True);
            Assert.That((Emails, Published, Rang), Is.EqualTo((new[] { First, Second }, new[] { First, Second }, new[] { First, Second })));
            Assert.That(Markers(), Has.Count.EqualTo(Run.Of(MonitoringEventKind.CheckReported).Single().NewOpenings));
            Assert.That(Stopping.Result.State, Is.EqualTo(MonitoringState.Stopped));
        }

        [TestCase("", "")]
        [TestCase("a", "a")]
        [TestCase("a|b", "a and b")]
        [TestCase("a|b|c", "a, b and c")]
        public void AList_ReadsAsASentencesPart(string Parts, string Text) =>
            Assert.That(Notifications.Listed(Parts.Split('|', StringSplitOptions.RemoveEmptyEntries)), Is.EqualTo(Text));

        [Test]
        public void Counts_AreNeverChangedInPlace()
        {
            NotificationCounts Some = NotificationCounts.Of(2, 1);
            NotificationCounts More = Some.With(Bell, 4).With(NotificationProvider.Email, 5);
            Assert.That((Some[NotificationProvider.Email], Some[NotificationProvider.Ntfy], Some[Bell]), Is.EqualTo((2, 1, 0)));
            Assert.That((More[NotificationProvider.Email], More[NotificationProvider.Ntfy], More[Bell]), Is.EqualTo((5, 1, 4)));
            Assert.That(NotificationCounts.None[NotificationProvider.Email], Is.EqualTo(0));
        }

        // ---- one place for the rules ----

        // "Is this a monitoring value" is asked of OutputTypes.IsMonitoring, beside the enum (Notifications', for what sends, is
        // the same). A line that compares with both values itself is the predicate, the guided setup's choice between the two
        // methods, or the settings transfer's, which this pull request leaves as it is (its own change, with format 2, comes
        // later)
        [Test]
        public void OnePlace_SaysWhichOutputsMonitor()
        {
            string Library = DocumentationTests.Repo("CampertronLibrary");
            string[] Both = Directory.GetFiles(Library, "*.cs", SearchOption.AllDirectories).Where(F => !Regex.IsMatch(F, @"[\\/](bin|obj)[\\/]"))
                .SelectMany(F => File.ReadAllLines(F).Where(L => Regex.IsMatch(L, @"OutputType\.Email\b.*OutputType\.Ntfy\b")).Select(L => Path.GetFileName(F))).OrderBy(F => F, StringComparer.Ordinal).ToArray();
            Assert.That(Both, Is.EqualTo(new[] { "Config.cs", "GuidedSetup.cs" }));
            // and no host sets the list of providers: only the tests do
            string[] Sets = new[] { "CampertronLibrary", "CampertronConsole", "CampertronGUI", "CampertronWeb" }
                .SelectMany(P => Directory.GetFiles(DocumentationTests.Repo(P), "*.cs", SearchOption.AllDirectories)).Where(F => !Regex.IsMatch(F, @"[\\/](bin|obj)[\\/]"))
                .Where(F => Regex.IsMatch(File.ReadAllText(F), @"Notifications\.Senders\s*=[^=]")).Select(F => Path.GetFileName(F)).ToArray();
            Assert.That(Sets, Is.Empty);
        }
    }
}
