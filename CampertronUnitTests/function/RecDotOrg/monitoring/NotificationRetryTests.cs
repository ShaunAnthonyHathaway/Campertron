using System.Collections.Concurrent;
using System.Net.Mail;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.RecDotOrg.monitoring;

namespace CampertronUnitTests.function.RecDotOrg.monitoring
{
    // What a failed send does over many checks (v0.7.2's PR 2, D212, business-rules-settings §28): the monitoring goes on, and
    // what nobody delivered is tried again after 1, 2 and 5 minutes, then every 15, by a clock the checks' own waits move, so
    // a check is a minute. What the failures' words are is each provider's own tests'.
    public class NotificationRetryTests : MonitoringTestBase
    {
        private const string First = "Alpha", Second = "Bravo";
        // the minutes at which an always failing provider is tried
        private static readonly int[] Tries = { 0, 1, 3, 8, 23, 38, 53, 68 };

        private FakeClock Clock = null!;
        private DateTime Began;
        // each attempt: the minute and the search
        private readonly ConcurrentQueue<(int Minute, string Search)> Attempts = new();
        private int Minute => (int)(Clock.Now - Began).TotalMinutes;

        [SetUp]
        public void SetUp()
        {
            Clock = new FakeClock();
            Began = Clock.Now;
            Attempts.Clear();
            Answer = Openings;
        }

        private static SmtpException Down() => new SmtpException(SmtpStatusCode.ServiceNotAvailable, "s3rver text");
        private static SmtpException Refused() => new SmtpException(SmtpStatusCode.TransactionFailed, "s3rver text");

        private void Emailing(Func<int, string, Exception?> Fails) => Send = Name =>
        {
            Attempts.Enqueue((Minute, Name));
            if (Fails(Minute, Name) is Exception Error)
            {
                throw Error;
            }
        };

        // the monitoring over the minutes 0 to Minutes, still running and waiting after the last
        private Recorder RunFor(int Minutes, bool Ntfy = false, CampertronInternalConfig? Config = null)
        {
            Recorder Run = NewService(PassWaits: Minutes, Clock: Clock);
            Assert.That(Run.Service.Start(Config ?? Settings(Ntfy: Ntfy)).Started, Is.True);
            Run.AwaitWaits(Minutes + 1);
            Assert.That(Run.Service.GetStatus().State, Is.EqualTo(MonitoringState.Waiting), "it goes on");
            return Run;
        }

        private static List<string> Warned(Recorder Run) => Run.Of(MonitoringEventKind.Warning).Select(W => W.Text!).ToList();
        private int MarkersOf(string Campground) => Markers().Count(M => M.EndsWith("/" + Sites(Campground)[0], StringComparison.Ordinal));

        // ---- the waits ----

        [Test]
        public void AFailingProvider_IsTriedAfter1_2_5_Then15Minutes_AndTheChecksBetweenSayWhatWaits()
        {
            WriteSearch("A.yaml", First);
            Emailing((At, Name) => Down());
            Recorder Run = RunFor(70);

            Assert.That(Attempts.Select(A => A.Minute), Is.EqualTo(Tries));
            List<MonitoringEvent> Checks = Run.Of(MonitoringEventKind.CheckReported);
            int All = Checks[0].NewOpenings;
            Assert.That(All, Is.GreaterThan(0));
            Assert.That((Checks[2].NewOpenings, Checks[2].WaitingOpenings, Checks[2].Emails, Checks[2].NextTry), Is.EqualTo((0, All, 0, (DateTime?)Began.AddMinutes(3))));
            Assert.That(Checks.Where((C, i) => C.NewOpenings > 0).Select(C => C.CheckNumber - 1), Is.EqualTo(Tries), "a check that only waits announces nothing as new");
            Assert.That(Run.Of(MonitoringEventKind.DeliveriesFinished), Has.Count.EqualTo(Tries.Length));
            Assert.That(Markers(), Is.Empty);
            MonitoringSendProblem Problem = Run.Service.GetStatus().SendProblems.Single();
            Assert.That((Problem.Provider, Problem.Search, Problem.Since, Problem.NextTry, Run.Service.GetStatus().Undelivered),
                Is.EqualTo((NotificationProvider.Email, (string?)null, Began, (DateTime?)Began.AddMinutes(83), All)));
            Run.Service.Stop();
            AssertNothingOnTheConsole();
        }

        [Test]
        public void OneDelivery_EndsTheWaits_AndAnOpeningIsSentOnce()
        {
            WriteSearch("A.yaml", First);
            Emailing((At, Name) => At < 8 ? Down() : null);
            Recorder Run = RunFor(100);
            Assert.That(Attempts.Select(A => A.Minute), Is.EqualTo(new[] { 0, 1, 3, 8 }));
            Assert.That(Markers(), Has.Count.EqualTo(Run.Of(MonitoringEventKind.CheckReported)[0].NewOpenings));
            Assert.That((Run.Service.GetStatus().SendProblems.Count, Run.Service.GetStatus().Undelivered), Is.EqualTo((0, 0)));
            Assert.That(Run.Of(MonitoringEventKind.WorksAgain).Single().Text, Is.EqualTo("Email works again (it had failed since " + NotificationDelivery.When(Began) + ")."));
            Run.Service.Stop();
        }

        // an opening that appears while the provider waits is sent at its next try, with the one that waited
        [Test]
        public void AnOpeningFoundDuringAWait_WaitsToo_AndOneThatIsGoneIsNeverSent()
        {
            WriteSearch("A.yaml", First);
            WriteSearch("B.yaml", Second, Id: OtherCampground);
            Answer = Url => Month(Url, (Site, Day) => Site == Campground + "1" ? Minute < 5 : Site == OtherCampground + "1" && Minute >= 5);
            Emailing((At, Name) => At < 8 ? Down() : null);
            Recorder Run = RunFor(10);
            Assert.That(Attempts, Is.EqualTo(new[] { (0, First), (1, First), (3, First), (8, Second) }), "the second try has no empty email of the search without openings; what is gone is not sent");
            List<MonitoringEvent> Checks = Run.Of(MonitoringEventKind.CheckReported);
            Assert.That((Checks[5].NewOpenings, Checks[5].WaitingOpenings > 0, Checks[5].NextTry), Is.EqualTo((0, true, (DateTime?)Began.AddMinutes(8))));
            Assert.That((MarkersOf(Campground), MarkersOf(OtherCampground) > 0), Is.EqualTo((0, true)));
            Run.Service.Stop();
        }

        [Test]
        public void ARetry_TakesWhatTheLastTryDidNotReachFirst()
        {
            WriteSearch("A.yaml", First);
            WriteSearch("B.yaml", Second, Id: OtherCampground);
            Emailing((At, Name) => At < 3 ? Down() : null);
            Recorder Run = RunFor(5);
            Assert.That(Attempts, Is.EqualTo(new[] { (0, First), (1, Second), (3, First), (3, Second) }));
            Run.Service.Stop();
        }

        // ---- a message the receiver refuses ----

        [Test]
        public void ARefusedMessage_DelaysNoOtherSearch_AndIsNeverGivenUpNorMarked()
        {
            WriteSearch("A.yaml", First);
            WriteSearch("B.yaml", Second, Id: OtherCampground);
            Answer = Url => Month(Url, (Site, Day) => Site == Campground + "1" || Site == OtherCampground + "1" && Minute >= 2);
            Emailing((At, Name) => Name == First ? Refused() : null);
            Recorder Run = RunFor(70);
            Assert.That(Attempts.Where(A => A.Search == First).Select(A => A.Minute), Is.EqualTo(Tries));
            Assert.That(Attempts.Where(A => A.Search == Second).Select(A => A.Minute), Is.EqualTo(new[] { 0, 2 }), "its openings of minute 2 at once (minute 0's email has none, D57)");
            Assert.That((MarkersOf(Campground), MarkersOf(OtherCampground) > 0), Is.EqualTo((0, true)));
            Assert.That(Run.Service.GetStatus().SendProblems.Single().Search, Is.EqualTo(First));
            Assert.That(Warned(Run), Has.Count.EqualTo(2), "when it begins and after an hour");
            Assert.That(Warned(Run), Has.All.StartsWith("\"" + First + "\": the email could not be sent: "));
            Assert.That(Run.Of(MonitoringEventKind.WorksAgain), Is.Empty);
            Run.Service.Stop();
        }

        // two searches that show the same campsites and nights: what the second delivered is not owed by the first any more
        [Test]
        public void WhatAnotherSearchDelivered_IsNotTriedAgain()
        {
            WriteSearch("A.yaml", First);
            WriteSearch("B.yaml", Second);
            Emailing((At, Name) => Name == First ? Refused() : null);
            Recorder Run = RunFor(20);
            Assert.That(Attempts, Is.EqualTo(new[] { (0, First), (0, Second) }));
            Assert.That(Markers(), Is.Not.Empty);
            Assert.That((Run.Service.GetStatus().Undelivered, Run.Service.GetStatus().SendProblems.Count), Is.EqualTo((0, 0)));
            Run.Service.Stop();
        }

        // ---- a message that some of its recipients got ----

        [Test]
        public void AnEmailThatSomeRecipientsGot_IsDelivered_SaidAndNotRepeated()
        {
            WriteSearch("A.yaml", First);
            CampertronInternalConfig Config = Settings();
            Config.EmailConfig!.SendToAddressList!.Add("other@example.invalid");
            Emailing((At, Name) => new SmtpFailedRecipientException(SmtpStatusCode.MailboxUnavailable, "other@example.invalid"));
            Recorder Run = RunFor(30, Config: Config);
            Assert.That(Attempts, Has.Count.EqualTo(1));
            Assert.That(Markers(), Is.Not.Empty);
            Assert.That(Warned(Run).Single(), Does.StartWith("the email did not reach 1 recipient of 2").And.EndWith(" The monitoring goes on.").And.Not.Contain("other@"));
            Run.Service.Stop();
        }

        // an entry of sendToAddressList can hold several addresses, as the settings' check accepts it: the server answers for each
        [TestCase("a@example.invalid, b@example.invalid", 1, true)]
        [TestCase("a@example.invalid, b@example.invalid", 2, false)]
        [TestCase("a@example.invalid", 1, false)]
        public void TheRecipients_AreTheAddresses_NotTheEntries(string Entry, int Refused, bool Delivered)
        {
            CampertronInternalConfig Config = Settings();
            Config.EmailConfig!.SendToAddressList = new List<string> { Entry };
            var Each = Enumerable.Range(0, Refused).Select(i => new SmtpFailedRecipientException(SmtpStatusCode.MailboxUnavailable, "x@example.invalid")).ToArray();
            Exception Error = Refused == 1 ? Each[0] : new SmtpFailedRecipientsException("x", Each);
            Assert.That(Notifications.Of(NotificationProvider.Email).DeliveredToSome(Config, Error), Is.EqualTo(Delivered));
        }

        // the same with both addresses in one entry: it was sent again every 15 minutes (v0.7.2's readiness, §IU)
        [Test]
        public void AnEmailThatSomeAddressesOfOneEntryGot_IsNotRepeated()
        {
            WriteSearch("A.yaml", First);
            CampertronInternalConfig Config = Settings();
            Config.EmailConfig!.SendToAddressList = new List<string> { "to@example.invalid, other@example.invalid" };
            Emailing((At, Name) => new SmtpFailedRecipientException(SmtpStatusCode.MailboxUnavailable, "other@example.invalid"));
            Recorder Run = RunFor(30, Config: Config);
            Assert.That((Attempts.Count, Markers().Count > 0), Is.EqualTo((1, true)));
            Assert.That(Warned(Run).Single(), Does.StartWith("the email did not reach 1 recipient of 2"));
            Run.Service.Stop();
        }

        // ---- stopping ----

        [Test]
        public void AStopDuringAWait_KeepsNothingOfIt_AndTheNextStartTriesAtOnce()
        {
            WriteSearch("A.yaml", First);
            Emailing((At, Name) => Down());
            Recorder Run = RunFor(4);
            Assert.That(Attempts.Select(A => A.Minute), Is.EqualTo(new[] { 0, 1, 3 }));
            MonitoringStatus Stopped = Run.Service.Stop();
            Assert.That((Stopped.State, Stopped.SendProblems.Count, Stopped.Undelivered > 0, LockIsHeld()), Is.EqualTo((MonitoringState.Stopped, 1, true, false)));

            Emailing((At, Name) => null);
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(1);
            Assert.That(Attempts.Last(), Is.EqualTo((4, First)));
            Assert.That((Run.Service.GetStatus().SendProblems.Count, Run.Service.GetStatus().Undelivered), Is.EqualTo((0, 0)));
            Run.Service.Stop();
        }

        // ---- the warnings ----

        [Test]
        public void OverAThousandFailingChecks_TheWarningsAreAtMostHourly()
        {
            WriteSearch("A.yaml", First);
            Emailing((At, Name) => At < 990 ? Down() : null);
            Recorder Run = RunFor(1000);
            List<string> Said = Warned(Run);
            Assert.That(Said, Has.Count.InRange(12, 17), "a thousand minutes");
            Assert.That(Said[0], Does.EndWith(" The monitoring goes on; the next try is in 1 minute at the earliest.").And.Not.Contain("It has failed since"));
            Assert.That(Said.Skip(1), Has.All.Contain(" It has failed since " + NotificationDelivery.When(Began) + ". The monitoring goes on; the next try is in 15 minutes at the earliest."));
            Assert.That(Run.Of(MonitoringEventKind.WorksAgain), Has.Count.EqualTo(1));
            Run.Service.Stop();
        }

        [Test]
        public void AFailureOfAnotherKind_IsSaidAtOnce()
        {
            WriteSearch("A.yaml", First);
            Emailing((At, Name) => At < 3 ? Down() : new SmtpException((SmtpStatusCode)535, "s3rver text"));
            Recorder Run = RunFor(30);
            List<string> Said = Warned(Run);
            Assert.That(Said, Has.Count.EqualTo(2));
            Assert.That(Said[1], Does.Contain("(SMTP 535)").And.Contain(" It has failed since " + NotificationDelivery.When(Began)));
            Run.Service.Stop();
        }

        // ---- what still ends it, and what never did ----

        [TestCase(true)]
        [TestCase(false)]
        public void AHistoryThatCantBeWritten_EndsTheMonitoring(bool FromTheStart)
        {
            WriteSearch("A.yaml", First);
            if (FromTheStart)
            {
                BreakHistory();
            }
            Emailing((At, Name) =>
            {
                if (At == 1)
                {
                    BreakHistory();
                }
                return At == 0 && !FromTheStart ? Down() : null;
            });
            Recorder Run = NewService(PassWaits: 5, Clock: Clock);
            Run.Service.Start(Settings());
            MonitoringStatus End = Ended(Run.Service);
            Assert.That((End.State, End.LastError!.Error), Is.EqualTo((MonitoringState.Failed, End.LastError.Error)));
            Assert.That(End.LastError.Error, Is.InstanceOf<IOException>());
            Assert.That((Attempts.Count, LockIsHeld()), Is.EqualTo((FromTheStart ? 1 : 2, false)), "not sent again at every check");
        }

        // a log that can't be written is no failed send: what was delivered is recorded, then the monitoring ends
        [Test]
        public void AWarningTheHostCantSay_EndsTheMonitoring_OnceTheDeliveriesAreRecorded()
        {
            WriteSearch("A.yaml", First);
            Emailing((At, Name) => Down());
            Recorder Run = NewService(Clock: Clock, OnEvent: Event =>
            {
                if (Event.Warning == MonitoringWarningKind.NotificationFailed && Event.Kind == MonitoringEventKind.Warning)
                {
                    throw new IOException("no log");
                }
            });
            Run.Service.Start(Settings(Ntfy: true));
            MonitoringStatus End = Ended(Run.Service);
            Assert.That((End.State, End.LastError!.Error.Message), Is.EqualTo((MonitoringState.Failed, "no log")));
            Assert.That((Published.Count, Markers().Count > 0), Is.EqualTo((1, true)));
        }

        // the search files are read once, at the start: one broken later ends nothing, and refuses the next start
        [Test]
        public void ASearchFileBrokenDuringARun_EndsNothing_AndRefusesTheNextStart()
        {
            string Trip = WriteSearch("A.yaml", First);
            Recorder Run = NewService(PassWaits: 3, Clock: Clock, OnEvent: Event =>
            {
                if (Event.Kind == MonitoringEventKind.CheckReported)
                {
                    File.WriteAllText(Trip, "displayName: [broken\n");
                }
            });
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(4);
            Assert.That((Run.Service.GetStatus().State, Run.Service.GetStatus().CheckNumber), Is.EqualTo((MonitoringState.Waiting, 4)));
            Run.Service.Stop();
            MonitoringStartResult? Next = null;
            Assert.That(() => Next = Run.Service.Start(Settings()), Throws.Nothing);
            Assert.That(Next!.Started, Is.False);
        }

        // a clock that is set back never makes a wait longer
        [Test]
        public void AClockSetBack_MakesNoWaitLonger()
        {
            WriteSearch("A.yaml", First);
            Emailing((At, Name) => Down());
            Recorder Run = NewService(PassWaits: 10, Clock: Clock, OnEvent: Event =>
            {
                if (Event.Kind == MonitoringEventKind.CheckReported && Event.CheckNumber == 10)
                {
                    Clock.Advance(TimeSpan.FromHours(-5));
                }
            });
            Run.Service.Start(Settings());
            Run.AwaitWaits(11);
            Assert.That(Attempts, Has.Count.EqualTo(5), "tried at the check after the change, hours before the time it would have waited for");
            Run.Service.Stop();
        }
    }
}
