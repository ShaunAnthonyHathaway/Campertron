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
        public void BothFailures_AreWarnings_TheMonitoringGoesOn_AndWhatWasDeliveredBeforeIsRecorded(string EmailFailsAt, string NtfyFailsAt)
        {
            TwoSearches();
            Send = Name => { if (Name == EmailFailsAt) { throw new SmtpException("the test refused the email"); } };
            Publish = Name => { if (Name == NtfyFailsAt) { throw new NtfyException(NtfyFailure.RateLimited, 429); } };
            Recorder Run = NewService();
            Assert.That(Run.Service.Start(Settings(Ntfy: true)).Started, Is.True);
            Run.AwaitWaits(1);

            MonitoringStatus Status = Run.Service.GetStatus();
            Assert.That((Status.State, Status.LastError), Is.EqualTo((MonitoringState.Waiting, (MonitoringFailure?)null)));
            Assert.That(Status.SendProblems.Select(P => (P.Provider, P.Search)), Is.EquivalentTo(new[] { (NotificationProvider.Email, (string?)null), (NotificationProvider.Ntfy, (string?)null) }));
            Assert.That(Run.Of(MonitoringEventKind.Warning).Select(W => W.Warning), Is.EqualTo(new[] { MonitoringWarningKind.NotificationFailed, MonitoringWarningKind.NotificationFailed }), "each said once");
            Assert.That(Emails, Is.EqualTo(EmailFailsAt == First ? new[] { First } : new[] { First, Second }));
            Assert.That(Published, Is.EqualTo(NtfyFailsAt == First ? new[] { First } : new[] { First, Second }));
            Assert.That(MarkersOf(Campground) > 0, Is.EqualTo(EmailFailsAt != NtfyFailsAt), "the other one delivered the first search");
            Assert.That(MarkersOf(OtherCampground), Is.EqualTo(0), "nobody delivered the second");
            Assert.That(Status.Undelivered, Is.EqualTo(Run.Of(MonitoringEventKind.CheckReported).Single().NewOpenings / (EmailFailsAt != NtfyFailsAt ? 2 : 1)));
            Run.Service.Stop();
        }

        [TestCase(true)]
        [TestCase(false)]
        public void OneFailure_IsAWarning_AndTheOtherProviderFinishesTheCheck(bool EmailFails)
        {
            TwoSearches();
            Exception Failure = EmailFails ? new SmtpException("the test refused the email") : new NtfyException(NtfyFailure.Timeout, null, 30);
            Action<string> Refuse = Name => { if (Name == Second) { throw Failure; } };
            if (EmailFails) { Send = Refuse; } else { Publish = Refuse; }
            Recorder Run = NewService();
            Assert.That(Run.Service.Start(Settings(Ntfy: true)).Started, Is.True);
            Run.AwaitWaits(1);

            MonitoringSendProblem Problem = Run.Service.GetStatus().SendProblems.Single();
            Assert.That(Problem.Provider, Is.EqualTo(EmailFails ? NotificationProvider.Email : NotificationProvider.Ntfy));
            Assert.That((Emails, Published), Is.EqualTo((new[] { First, Second }, new[] { First, Second })));
            Assert.That((MarkersOf(Campground) > 0, MarkersOf(OtherCampground) > 0), Is.EqualTo((true, true)), "each search went out with the other one");
            Assert.That(Run.Service.GetStatus().Undelivered, Is.Zero);
            Run.Service.Stop();
        }

        // each provider's failure in its own fixed words, without a secret it knows; one that is none of its kinds by its type only
        [Test]
        public void EachFailure_IsSaidInItsProvidersWords_WithoutASecret()
        {
            CampertronInternalConfig Config = Settings(Ntfy: true);
            NotificationSender Email = Notifications.Of(NotificationProvider.Email), Ntfy = Notifications.Of(NotificationProvider.Ntfy), Pushover = Notifications.Of(NotificationProvider.Pushover);
            var Smtp = new SmtpException((SmtpStatusCode)535, "refused " + Password + " for " + Topic);
            Assert.That(Email.FailureLines(Smtp, Config), Is.EqualTo(new[]
            {
                "the email could not be sent: the SMTP server refused the sign-in or wants a secure connection first (SMTP 535).", SmtpPassword.SendFailureHint(Config.EmailConfig)
            }));
            Assert.That(Ntfy.FailureLines(new NtfyException(NtfyFailure.ServerError, 503), Config), Is.EqualTo(new[]
            {
                "the ntfy notification could not be sent: the ntfy server failed (HTTP 503).", "The server has a problem: check it."
            }));
            Assert.That(Pushover.FailureLines(new PushoverException(PushoverFailure.ServerError, 500), Config)[1], Is.EqualTo("Pushover has a problem: wait a little."));
            foreach (NotificationSender Sender in Notifications.Senders)
            {
                Assert.That(Sender.FailureLines(new InvalidOperationException("odd " + Topic), Config), Is.EqualTo(new[]
                {
                    "the " + Sender.One + " could not be sent: an unexpected problem stopped the send (InvalidOperationException)."
                }));
            }
            Assert.That(Notifications.DescribeFailure(new InvalidOperationException("odd"), Config), Is.Null, "no provider's own");
        }

        // which failures are one message's alone: the plan's 400, 413 and 422 and each provider's equivalent
        [Test]
        public void ARefusedMessage_IsToldFromAProviderThatFails()
        {
            bool Refused(NotificationProvider Of, Exception Error) => Notifications.Of(Of).RefusesMessage(Error);
            Assert.That(Refused(NotificationProvider.Ntfy, new NtfyException(NtfyFailure.TooLarge, 413)), Is.True);
            Assert.That(new[] { 400, 422, 404, 409 }.Select(S => Refused(NotificationProvider.Ntfy, new NtfyException(NtfyFailure.ClientError, S))), Is.EqualTo(new[] { true, true, false, false }));
            foreach (NtfyFailure Failure in Enum.GetValues<NtfyFailure>().Where(F => F is not (NtfyFailure.TooLarge or NtfyFailure.ClientError)))
            {
                Assert.That(Refused(NotificationProvider.Ntfy, new NtfyException(Failure, 400)), Is.False, Failure.ToString());
            }
            Assert.That(new[] { 400, 401, 413, 429, 500 }.Select(S => Refused(NotificationProvider.Pushover, new PushoverException(PushoverFailure.Refused, S))),
                Is.EqualTo(new[] { false, false, true, false, false }), "Pushover's 400 is also a wrong credential's");
            Assert.That(new[] { 421, 450, 535, 550, 552, 554 }.Select(S => Refused(NotificationProvider.Email, new SmtpException((SmtpStatusCode)S, "x"))),
                Is.EqualTo(new[] { false, false, false, false, true, true }));
        }

        // .NET's SmtpClient sends the message to the recipients the server took and then throws for the others
        [TestCase(1, 1, false)]
        [TestCase(1, 2, true)]
        [TestCase(2, 2, false)]
        [TestCase(2, 3, true)]
        public void AnEmailThatSomeRecipientsGot_IsDelivered_AndOneThatNobodyGotIsNot(int Refused, int Recipients, bool Delivered)
        {
            CampertronInternalConfig Config = Settings();
            Config.EmailConfig!.SendToAddressList = Enumerable.Range(0, Recipients).Select(i => "r" + i + "@example.invalid").ToList();
            var Each = Enumerable.Range(0, Refused).Select(i => new SmtpFailedRecipientException(SmtpStatusCode.MailboxUnavailable, "r" + i + "@example.invalid")).ToArray();
            Exception Error = Refused == 1 ? Each[0] : new SmtpFailedRecipientsException("x", Each);
            NotificationSender Email = Notifications.Of(NotificationProvider.Email);
            Assert.That(Email.DeliveredToSome(Config, Error), Is.EqualTo(Delivered));
            string Said = string.Join(" ", Email.FailureLines(Error, Config));
            Assert.That(Said, Does.StartWith(Delivered ? "the email did not reach " + Refused + " recipient" : "the email could not be sent: ").And.Not.Contain("@"));
            Assert.That(Email.DeliveredToSome(Config, new SmtpException(SmtpStatusCode.MailboxUnavailable, "x")), Is.False);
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
