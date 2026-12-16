using System.Collections.Concurrent;
using System.Net.Mail;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.RecDotOrg.monitoring;

namespace CampertronUnitTests.function.RecDotOrg.monitoring
{
    // What the monitoring's notification providers did before they became one ordered list (v0.7.1's PR 2, D202,
    // business-rules-settings §28, record §HV): written against v0.7.0's two hard-coded providers and passing there, kept
    // unchanged afterwards. The whole service runs (real searches over the test's own months, the send seams, Camp.History),
    // so nothing here names how a provider is described inside. What it pins beyond the older suites:
    // - the order inside a check: search by search, email then ntfy, each announced right after its own send, and a search's
    //   openings recorded only after every provider had its turn with it;
    // - what an announcement that fails does: an email whose announcement failed is a failed email and is not recorded, a
    //   published ntfy message whose announcement failed stays delivered and is recorded, though ntfy failed;
    // - the failures' order (email before ntfy, whichever failed first), and one failure rethrown as the same exception;
    // - the start's order: Email.yaml, Ntfy.yaml, then the SMTP password, then ntfy's token, each once.
    public class NotificationProviderCharacterizationTests : MonitoringTestBase
    {
        private const string First = "Alpha", Second = "Bravo";

        private void TwoSearches()
        {
            WriteSearch("A.yaml", First);
            WriteSearch("B.yaml", Second, Id: OtherCampground);
            Answer = Openings;
        }

        private int MarkersOf(string Campground) => Markers().Count(M => M.EndsWith("/" + Sites(Campground)[0], StringComparison.Ordinal));

        // ---- the order inside a check ----

        [Test]
        public void ACheck_SendsSearchBySearch_EmailThenNtfy_AnnouncesEachAtOnce_AndRecordsASearchAfterBoth()
        {
            TwoSearches();
            var Steps = new ConcurrentQueue<string>();
            void Step(string What) => Steps.Enqueue(What + " [" + MarkersOf(Campground) + "," + MarkersOf(OtherCampground) + "]");
            Send = Name => Step("email " + Name);
            Publish = Name => Step("ntfy " + Name);
            int Each = 0;
            Recorder Run = NewService(OnEvent: Event =>
            {
                switch (Event.Kind)
                {
                    case MonitoringEventKind.CheckReported:
                        Each = Event.NewOpenings / 2;
                        Assert.That((Event.Emails, Event.NtfyMessages, Event.NewOpenings > 0), Is.EqualTo((2, 2, true)));
                        break;
                    case MonitoringEventKind.EmailSent:
                    case MonitoringEventKind.NtfySent:
                        Assert.That(Event.Openings, Is.EqualTo(Each));
                        Step(Event.Kind + " " + Event.SearchName);
                        break;
                    case MonitoringEventKind.DeliveriesFinished:
                        Step("finished");
                        break;
                }
            });
            Assert.That(Run.Service.Start(Settings(Ntfy: true)).Started, Is.True);
            Run.AwaitWaits(1);

            string None = " [0,0]", A = " [" + Each + ",0]", Both = " [" + Each + "," + Each + "]";
            Assert.That(Steps, Is.EqualTo(new[]
            {
                "email Alpha" + None, "EmailSent Alpha" + None, "ntfy Alpha" + None, "NtfySent Alpha" + None,
                "email Bravo" + A, "EmailSent Bravo" + A, "ntfy Bravo" + A, "NtfySent Bravo" + A,
                "finished" + Both
            }));
            Run.Service.Stop();
            AssertNothingOnTheConsole();
        }

        [Test]
        public void RepeatedChecks_SendOnceForAnOpening_AndReportWhatTheyWouldSend()
        {
            TwoSearches();
            Recorder Run = NewService(PassWaits: 2);
            Assert.That(Run.Service.Start(Settings(Ntfy: true)).Started, Is.True);
            Run.AwaitWaits(3);

            Assert.That((Emails, Published), Is.EqualTo((new[] { First, Second }, new[] { First, Second })));
            List<MonitoringEvent> Checks = Run.Of(MonitoringEventKind.CheckReported);
            Assert.That(Checks.Select(C => C.NewOpenings > 0), Is.EqualTo(new[] { true, false, false }));
            Assert.That(Checks.Select(C => C.Emails), Is.EqualTo(new[] { 2, 2, 2 }), "one email for each search, sent or not");
            Assert.That(Checks[1].NtfyMessages, Is.EqualTo(0), "a search without new openings has no ntfy message");
            Assert.That(Run.Of(MonitoringEventKind.DeliveriesFinished), Has.Count.EqualTo(1), "only a check that sends finishes its deliveries");
            Run.Service.Stop();
        }

        // ---- an announcement that fails ----

        [Test]
        public void AnEmailWhoseAnnouncementFails_IsAFailedEmail_NotRecordedAndNotTriedAgainInTheCheck()
        {
            TwoSearches();
            var Broken = new IOException("the test's host could not say it");
            Recorder Run = NewService(OnEvent: Event => { if (Event.Kind == MonitoringEventKind.EmailSent) { throw Broken; } });
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);

            MonitoringStatus Status = Ended(Run.Service);
            Assert.That(Status.State, Is.EqualTo(MonitoringState.Failed));
            Assert.That(Status.LastError!.Error, Is.SameAs(Broken));
            Assert.That(Emails, Is.EqualTo(new[] { First }), "email failed, so the check sends no other");
            Assert.That(Markers(), Is.Empty);
        }

        [Test]
        public void ANtfyMessageWhoseAnnouncementFails_StaysDelivered_AndIsRecorded_ThoughNtfyFailed()
        {
            TwoSearches();
            var Broken = new IOException("the test's host could not say it");
            Recorder Run = NewService(OnEvent: Event => { if (Event.Kind == MonitoringEventKind.NtfySent) { throw Broken; } });
            Assert.That(Run.Service.Start(Settings(OutputType.Ntfy, Ntfy: true)).Started, Is.True);

            MonitoringStatus Status = Ended(Run.Service);
            Assert.That(Status.State, Is.EqualTo(MonitoringState.Failed));
            Assert.That(Status.LastError!.Error, Is.SameAs(Broken));
            Assert.That(Published, Is.EqualTo(new[] { First }));
            Assert.That((MarkersOf(Campground) > 0, MarkersOf(OtherCampground)), Is.EqualTo((true, 0)));
        }

        // ---- failures ----

        [TestCase(First, Second)]
        [TestCase(Second, First)]
        [TestCase(First, First)]
        public void BothFailures_AreGivenEmailFirst_WhicheverFailedFirst_AndWhatWasDeliveredBeforeIsRecorded(string EmailFailsAt, string NtfyFailsAt)
        {
            TwoSearches();
            var EmailFailure = new SmtpException("the test refused the email");
            var NtfyFailed = new NtfyException(NtfyFailure.RateLimited, 429);
            Send = Name => { if (Name == EmailFailsAt) { throw EmailFailure; } };
            Publish = Name => { if (Name == NtfyFailsAt) { throw NtfyFailed; } };
            Recorder Run = NewService();
            Assert.That(Run.Service.Start(Settings(Ntfy: true)).Started, Is.True);

            MonitoringStatus Status = Ended(Run.Service);
            var Both = (NotificationException)Status.LastError!.Error;
            Assert.That(Both.Failures.Select(F => F.Provider), Is.EqualTo(new[] { NotificationProvider.Email, NotificationProvider.Ntfy }));
            Assert.That((Both.Failures[0].Error, Both.Failures[1].Error), Is.EqualTo(((Exception)EmailFailure, (Exception)NtfyFailed)));
            Assert.That(Both.Message, Is.EqualTo("the notifications could not be sent."));
            Assert.That(Emails, Is.EqualTo(EmailFailsAt == First ? new[] { First } : new[] { First, Second }));
            Assert.That(Published, Is.EqualTo(NtfyFailsAt == First ? new[] { First } : new[] { First, Second }));
            Assert.That(MarkersOf(Campground) > 0, Is.EqualTo(EmailFailsAt != NtfyFailsAt), "the other one delivered the first search");
            Assert.That(MarkersOf(OtherCampground), Is.EqualTo(0), "nobody delivered the second");
            Assert.That(Run.Of(MonitoringEventKind.DeliveriesFinished), Is.Empty);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void OneFailure_IsThrownAsItIs_AndTheOtherProviderFinishesTheCheck(bool EmailFails)
        {
            TwoSearches();
            Exception Failure = EmailFails ? new SmtpException("the test refused the email") : new NtfyException(NtfyFailure.Timeout, null, 30);
            Action<string> Refuse = Name => { if (Name == Second) { throw Failure; } };
            if (EmailFails) { Send = Refuse; } else { Publish = Refuse; }
            Recorder Run = NewService();
            Assert.That(Run.Service.Start(Settings(Ntfy: true)).Started, Is.True);

            MonitoringStatus Status = Ended(Run.Service);
            Assert.That(Status.LastError!.Error, Is.SameAs(Failure));
            Assert.That((Emails, Published), Is.EqualTo((new[] { First, Second }, new[] { First, Second })));
            Assert.That((MarkersOf(Campground) > 0, MarkersOf(OtherCampground) > 0), Is.EqualTo((true, true)), "each search went out with the other one");
        }

        // the whole report of both failures, in the console's words and in a host's, without a secret either provider knows
        [Test]
        public void BothFailures_AreReportedWhole_InTheConsolesWordsAndAHosts_WithoutASecret()
        {
            CampertronInternalConfig Config = Settings(Ntfy: true);
            const string Token = "tk_characterization0token";
            Config.NtfyConfig!.ResolvedToken = NtfyTokenResult.Found(NtfyTokenSource.Environment, Token);
            var Both = new NotificationException(new[]
            {
                (NotificationProvider.Email, (Exception)new SmtpException("refused " + Password + " for " + Topic + " with " + Token)),
                (NotificationProvider.Ntfy, (Exception)new NtfyException(NtfyFailure.ServerError, 503))
            });
            Assert.That(ConsoleUi.DescribeFailure(Both, Config), Is.EqualTo(new[]
            {
                "the notifications could not be sent: both the email and the ntfy notification failed.",
                "Email: the email could not be sent: refused [hidden] for [hidden] with [hidden]",
                SmtpPassword.SendFailureHint(Config.EmailConfig),
                "ntfy: the ntfy notification could not be sent: the ntfy server failed (HTTP 503).",
                "The server has a problem: check it, then start Campertron again (a restart policy does that by itself)."
            }));
            MonitoringHostWords Host = CampertronLibrary.function.Interactive.Monitoring.InteractiveMonitoringWording.Host;
            Assert.That(MonitoringWording.Failure(Both, false, Config.EmailConfig, Host), Is.EqualTo(new[]
            {
                "the notifications could not be sent: both the email and the ntfy notification failed.",
                "Email: the email could not be sent: " + TestNotification.DescribeSmtpFailure(Both.Failures[0].Error),
                "ntfy: the ntfy notification could not be sent: the ntfy server failed (HTTP 503).",
                "The openings that were not delivered are not marked as notified, so the next monitoring notifies them again.",
                Host.NotificationFix
            }));
            // a provider's failure that is none of its own kinds: the console's report keeps two lines of it, without its
            // details; a host names the exception's type only
            var Odd = new NotificationException(new[]
            {
                (NotificationProvider.Email, (Exception)new InvalidOperationException("odd " + Topic)),
                (NotificationProvider.Ntfy, (Exception)new InvalidOperationException("odd"))
            });
            List<string> Console_ = ConsoleUi.DescribeFailure(Odd, Config);
            Assert.That(Console_[1], Is.EqualTo("Email: Campertron stopped because of an unexpected problem: InvalidOperationException: odd [hidden]"));
            Assert.That(Console_, Has.Count.EqualTo(5).And.None.StartWith("Details, for a problem report"));
            Assert.That(MonitoringWording.Failure(Odd, false, Config.EmailConfig, Host).Take(3), Is.EqualTo(new[]
            {
                "the notifications could not be sent: both the email and the ntfy notification failed.",
                "Email: an unexpected problem stopped the send (InvalidOperationException).",
                "ntfy: an unexpected problem stopped the send (InvalidOperationException)."
            }));
        }

        // ---- the start ----

        [Test]
        public void TheStart_ChecksEmailsSettingsThenNtfys_ThenThePasswordThenTheToken_EachOnce()
        {
            TwoSearches();
            var Read = new List<string>();
            SmtpPassword.GetEnvironment = Name => { Read.Add(Name); return ""; };
            NtfyToken.GetEnvironment = Name => { Read.Add(Name); return ""; };
            CampertronInternalConfig Config = Settings(Ntfy: true);
            string Topic_ = Config.NtfyConfig!.Topic!;

            Config.EmailConfig!.SmtpServer = "";
            Config.NtfyConfig.Topic = "";
            Recorder Run = NewService();
            Exception? Email = Run.Service.Start(Config).Error;
            Config.EmailConfig.SmtpServer = "smtp.example.invalid";
            Exception? Ntfy = Run.Service.Start(Config).Error;
            Assert.That(Email!.Message, Does.StartWith("the Email output can't start: "));
            Assert.That(Ntfy!.Message, Does.StartWith("the ntfy output can't start: "));
            Assert.That((Run.Events.Count, Read.Count), Is.EqualTo((0, 0)), "settings that can't be used: nothing said, no secret looked for");

            // a variable that is set is looked for and then read, one that is not set only looked for
            Config.NtfyConfig.Topic = Topic_;
            MonitoringStartResult Refused = Run.Service.Start(Config);
            Assert.That((Refused.Problem, Run.Kinds), Is.EqualTo((MonitoringStartProblem.SmtpPassword, new[] { MonitoringEventKind.Starting })));
            Assert.That(Refused.Lines[0], Does.StartWith("email mode can't start: the SMTP password can't be used: "));
            Assert.That(Read, Is.EqualTo(new[] { SmtpPassword.EnvironmentVariable, SmtpPassword.EnvironmentVariable }), "the token is not looked for");

            Read.Clear();
            Config = Settings(Ntfy: true);
            SmtpPassword.GetEnvironment = Name => { Read.Add(Name); return Password; };
            Refused = Run.Service.Start(Config);
            Assert.That(Refused.Problem, Is.EqualTo(MonitoringStartProblem.NtfyToken));
            Assert.That(Refused.Lines[0], Does.StartWith("email mode can't start: the ntfy access token can't be used: "));
            Assert.That(Read, Is.EqualTo(new[] { SmtpPassword.EnvironmentVariable, SmtpPassword.EnvironmentVariable, NtfyToken.EnvironmentVariable, NtfyToken.EnvironmentVariable }));

            Read.Clear();
            NtfyToken.GetEnvironment = Name => { Read.Add(Name); return null; };
            Config = Settings(Ntfy: true);
            Assert.That(Run.Service.Start(Config).Started, Is.True);
            Run.AwaitWaits(1);
            Assert.That(Read, Is.EqualTo(new[] { SmtpPassword.EnvironmentVariable, SmtpPassword.EnvironmentVariable, NtfyToken.EnvironmentVariable }),
                "each secret resolved once, at the start, and kept for every send");
            Assert.That((Emails.Count, Published.Count), Is.EqualTo((2, 2)));
            Run.Service.Stop();
            AssertNothingOnTheConsole();
        }

        [TestCase(OutputType.Email, false, "Email")]
        [TestCase(OutputType.Email, true, "Email and ntfy")]
        [TestCase(OutputType.Ntfy, true, "Ntfy")]
        public void EachOutput_SendsWithItsProvidersOnly_AndSaysWhich(OutputType Output, bool Ntfy, string Text)
        {
            TwoSearches();
            CampertronInternalConfig Config = Settings(Output, Ntfy);
            Assert.That(Notifications.OutputText(Config), Is.EqualTo(Text));
            Recorder Run = NewService();
            Assert.That(Run.Service.Start(Config).Started, Is.True);
            Run.AwaitWaits(1);
            int OfEmail = Output == OutputType.Email ? 2 : 0, OfNtfy = Ntfy ? 2 : 0;
            Assert.That((Emails.Count, Published.Count), Is.EqualTo((OfEmail, OfNtfy)));
            MonitoringEvent Check = Run.Of(MonitoringEventKind.CheckReported).Single();
            Assert.That((Check.Emails, Check.NtfyMessages), Is.EqualTo((OfEmail, OfNtfy)));
            Assert.That(Run.Of(MonitoringEventKind.EmailSent).Count, Is.EqualTo(OfEmail));
            Assert.That(Run.Of(MonitoringEventKind.NtfySent).Count, Is.EqualTo(OfNtfy));
            Run.Service.Stop();
        }
    }
}
