using CampertronLibrary.function.Base;
using CampertronLibrary.function.RecDotOrg.monitoring;

namespace CampertronUnitTests.function.RecDotOrg.monitoring
{
    // A block by recreation.gov during the monitoring (v0.7.2's PR 2, D212, business-rules-settings §28): the check is
    // abandoned, the next one starts 15 minutes later, by a clock the waits move, and the monitoring never ends because of one.
    public class MonitoringBlockTests : MonitoringTestBase
    {
        private const string BlockPage = "<html><body><h1>Request blocked.</h1></body></html>";
        private static readonly TimeSpan Block = TimeSpan.FromMinutes(15), Minute = TimeSpan.FromMinutes(1);
        private FakeClock Clock = null!;
        private DateTime Began;

        [SetUp]
        public void SetUp()
        {
            Clock = new FakeClock();
            Began = Clock.Now;
            WriteSearch("Trip.yaml", "Trip");
        }

        private int Elapsed => (int)(Clock.Now - Began).TotalMinutes;

        [Test]
        public void EachBlock_MeansFifteenMinutes_AndACheckThatIsAnsweredEndsIt()
        {
            Answer = Url => Elapsed < 30 ? BlockPage : Openings(Url);
            Recorder Run = NewService(PassWaits: 3, Clock: Clock);
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(4);

            Assert.That(Run.Delays, Is.EqualTo(new[] { Block, Block, Minute, Minute }));
            List<MonitoringEvent> Blocks = Run.Of(MonitoringEventKind.Blocked);
            Assert.That(Blocks.Select(B => (B.Text != null, B.NextTry)), Is.EqualTo(new[] { (true, (DateTime?)Began.AddMinutes(15)), (false, Began.AddMinutes(30)) }));
            Assert.That(Run.Of(MonitoringEventKind.WorksAgain).Single().Text, Is.EqualTo("recreation.gov answers again (it had limited Campertron's requests since " + NotificationDelivery.When(Began) + ")."));
            Assert.That(Run.Of(MonitoringEventKind.CheckReported).Select(C => C.CheckNumber), Is.EqualTo(new[] { 1, 2 }), "a blocked check is not reported nor counted");
            Assert.That(Emails, Is.EqualTo(new[] { "Trip" }), "its openings were still free and are found then");
            Assert.That(Markers(), Is.Not.Empty);
            Assert.That(Run.Service.GetStatus().BlockedSince, Is.Null);
            Assert.That(BlockedSteps, Is.Empty);
            Run.Service.Stop();
            AssertNothingOnTheConsole();
        }

        // after the wait the network is down: no month was answered, so nothing says that recreation.gov answers again
        [Test]
        public void ACheckThatNothingAnswers_EndsNoBlock()
        {
            Answer = Url => Elapsed < 15 ? BlockPage : Elapsed < 17 ? throw new HttpRequestException("the test's network is down") : Openings(Url);
            var Early = new List<DateTime?>();
            Recorder Run = null!;
            Run = NewService(PassWaits: 3, Clock: Clock, CheckWait: (For, Token) => { }, OnEvent: E =>
            {
                if (E.Kind == MonitoringEventKind.CheckReported)
                {
                    Early.Add(Run.Service.GetStatus().BlockedSince);
                }
            });
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(4);
            Assert.That(Run.Delays, Is.EqualTo(new[] { Block, Minute, Minute, Minute }), "it checks each minute again");
            Assert.That(Early, Is.EqualTo(new DateTime?[] { Began, Began, null }));
            Assert.That(Run.Of(MonitoringEventKind.WorksAgain), Has.Count.EqualTo(1), "once recreation.gov did answer");
            Run.Service.Stop();
        }

        [Test]
        public void ALongBlock_IsSaidAtMostHourly()
        {
            Answer = Url => BlockPage;
            Recorder Run = NewService(PassWaits: 9, Clock: Clock);
            Run.Service.Start(Settings());
            Run.AwaitWaits(10);
            List<string?> Texts = Run.Of(MonitoringEventKind.Blocked).Select(B => B.Text).ToList();
            Assert.That(Texts.Select((T, i) => (T, i)).Where(T => T.T != null).Select(T => T.i * 15), Is.EqualTo(new[] { 0, 60, 120 }));
            Assert.That(Texts[0], Does.Not.Contain("since"));
            Assert.That(Texts[4], Does.Contain(" It has limited them since " + NotificationDelivery.When(Began) + ". The monitoring goes on; the next check is in 15 minutes."));
            Assert.That(Run.Service.GetStatus().BlockedSince, Is.EqualTo(Began));
            Run.Service.Stop();
        }

        // a stop ends it at once; a start during the wait asks nothing before its end
        [Test]
        public void AStopDuringTheWait_EndsItAtOnce_AndAStartDuringItWaitsTheRest()
        {
            Answer = Url => BlockPage;
            Recorder Run = NewService(Clock: Clock);
            Run.Service.Start(Settings());
            Run.AwaitWaits(1);
            int Asked = Requested.Count;
            MonitoringStatus Stopped = Run.Service.Stop();
            Assert.That((Stopped.State, Stopped.LastError, LockIsHeld()), Is.EqualTo((MonitoringState.Stopped, (MonitoringFailure?)null, false)));

            Clock.Advance(TimeSpan.FromMinutes(5));
            Run.PassWaits = 2;
            Answer = Openings;
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(2);
            Assert.That(Run.Delays, Is.EqualTo(new[] { Block, TimeSpan.FromMinutes(10), Minute }));
            Assert.That((Asked, Emails.Count), Is.EqualTo((Asked, 1)));
            Run.Service.Stop();
        }

        [Test]
        public void NoRequest_IsMadeDuringTheWait()
        {
            Answer = Url => BlockPage;
            Recorder Run = NewService(Clock: Clock);
            Run.Service.Start(Settings());
            Run.AwaitWaits(1);
            int Asked = Requested.Count;
            Run.Service.Stop();
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(1);
            MonitoringStatus Status = Run.Service.GetStatus();
            Assert.That((Requested.Count, Status.State, Status.NextCheckAt), Is.EqualTo((Asked, MonitoringState.Waiting, (DateTime?)Began.AddMinutes(15))));
            Run.Service.Stop();
        }

        // whatever was done to the clock, a wait is never longer than the block's own
        [Test]
        public void AClockSetBack_MakesTheWaitNoLonger_AndAPassedOneIsNotWaitedFor()
        {
            Answer = Url => BlockPage;
            Recorder Run = NewService(Clock: Clock);
            Run.Service.Start(Settings());
            Run.AwaitWaits(1);
            Run.Service.Stop();
            Clock.Advance(TimeSpan.FromHours(-3));
            Run.Service.Start(Settings());
            Run.AwaitWaits(1);
            Run.Service.Stop();
            Assert.That(Run.Delays.Last(), Is.EqualTo(Block));

            Clock.Advance(TimeSpan.FromHours(6));
            Answer = Openings;
            Run.Service.Start(Settings());
            Run.AwaitWaits(1);
            Assert.That(Run.Delays.Last(), Is.EqualTo(Minute));
            Run.Service.Stop();
        }

        // what a provider could not deliver before the block is still owed after it, and its times go on
        [Test]
        public void WhatWasNotDeliveredBeforeABlock_IsSentAfterIt()
        {
            Answer = Url => Elapsed == 1 ? BlockPage : Openings(Url);
            Send = Name => { if (Elapsed == 0) { throw new System.Net.Mail.SmtpException("down"); } };
            Recorder Run = NewService(PassWaits: 2, Clock: Clock);
            Run.Service.Start(Settings());
            Run.AwaitWaits(3);
            Assert.That(Run.Delays, Is.EqualTo(new[] { Minute, Block, Minute }));
            Assert.That((Emails.Count, Markers().Count > 0, Run.Service.GetStatus().Undelivered), Is.EqualTo((2, true, 0)));
            Run.Service.Stop();
        }
    }
}
