using System.Runtime.ExceptionServices;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.RecDotOrg.data;

namespace CampertronLibrary.function.RecDotOrg.monitoring
{
    // The console's email and ntfy mode (outputTo: Email or Ntfy): an adapter of the host-neutral MonitoringService
    // (v0.3.0, decisions D83 and D90), as RefreshRidbRecreationData is the refresh service's. It writes the service's
    // events through ConsoleUi exactly as the loop of Load.RunConsoleSearch wrote them before the service (the same calls
    // in the same order, so the same bytes) and lets a failure end the program as before: the service's exception is rethrown unchanged, so
    // Program.Main still reports it with exit code 1. The console starts one monitoring and never stops or restarts it:
    // its process ends (a signal, a failure) instead. Since v0.7.2's PR 2 (D212) neither a failed send nor a block by
    // recreation.gov ends it: each is a warning, and the line of a check that only waits says so.
    internal static class MonitoringConsole
    {
        // False when the monitoring did not start its checks and one error on standard error has said why (the console
        // then exits with code 1): a secret that can't be used, no search to check (D64), or another monitoring of the
        // same settings folder (the monitoring lock). Throws what the start or a check threw. Otherwise it returns only
        // when the monitoring was stopped, which nothing in the console does. CheckWait replaces the wait between two
        // checks (tests)
        internal static bool Run(CampertronInternalConfig Config, Action<TimeSpan, CancellationToken>? CheckWait)
        {
            var Service = new MonitoringService(new MonitoringOptions
            {
                Report = Event => Write(Config, Event),
                Now = () => ConsoleUi.Now(),
                Wait = CheckWait
            });
            MonitoringStartResult Started = Service.Start(Config);
            if (!Started.Started)
            {
                if (Started.Error != null)
                {
                    ExceptionDispatchInfo.Throw(Started.Error);
                }
                ConsoleUi.Error(Started.Lines[0], Started.Lines.Skip(1).ToArray());
                return false;
            }
            MonitoringStatus Ended = Service.WaitForEnd();
            if (Ended.LastError != null)
            {
                ExceptionDispatchInfo.Throw(Ended.LastError.Error);
            }
            return false;
        }

        // one event of the service, as the console always wrote it
        internal static void Write(CampertronInternalConfig Config, MonitoringEvent Event)
        {
            switch (Event.Kind)
            {
                case MonitoringEventKind.Starting:
                    ConsoleUi.UseUtf8Output();
                    ConsoleUi.InstallTerminalHandlers();
                    ConsoleUi.LoopLine(ConsoleUi.ProgramIdentity() + " | settings " + Config?.ConfigPath + " | cache " + Config?.CachePath + " | output " + Notifications.OutputText(Config));
                    break;
                case MonitoringEventKind.Status:
                    ConsoleUi.Status(Event.Text ?? string.Empty);
                    break;
                case MonitoringEventKind.Warning:
                    ConsoleUi.Warning(Event.Text ?? string.Empty);
                    break;
                case MonitoringEventKind.SearchesLoaded:
                    //what is about to be checked, and what cannot find anything as it is written
                    Load.WriteScope(Config!, Event.Searches ?? Array.Empty<CampertronConfig>());
                    break;
                case MonitoringEventKind.CheckReported:
                    //one timestamped line per check (and one per notification, written when it is sent)
                    ConsoleUi.LoopLine(Event.WaitingOpenings > 0
                        ? Load.WaitingText(Event.CheckNumber, Event.SearchCount, Event.WaitingOpenings, Event.NextTry, ConsoleUi.Now())
                        : Load.CheckText(Event.CheckNumber, Event.SearchCount, Event.NewOpenings, ConsoleUi.Now(), Event.Planned));
                    break;
                case MonitoringEventKind.Blocked:
                    if (Event.Text != null)
                    {
                        ConsoleUi.Warning(Event.Text);
                    }
                    break;
                case MonitoringEventKind.WorksAgain:
                    ConsoleUi.LoopLine(Event.Text ?? string.Empty);
                    break;
                case MonitoringEventKind.DeliveriesFinished:
                    ConsoleUi.LoopLine(Load.NextCheckText(ConsoleUi.Now()));
                    break;
                default:
                    //a provider's sent notification (EmailSent, NtfySent)
                    if (Notifications.AnnouncedBy(Event.Kind) is NotificationSender Sender)
                    {
                        ConsoleUi.LoopLine(Sender.SentText(Event.SearchName ?? string.Empty, Event.Openings));
                    }
                    break;
            }
        }

        // one check's report on the console, numbered as given: the service's report with the console's lines. The
        // console's monitoring reaches it through its service; Load.ReportResults keeps it reachable for one check alone
        internal static void ReportCheck(CampertronInternalConfig Config, RunningData RunData, int Number)
        {
            Action<MonitoringEvent> Report = Event => Write(Config, Event);
            MonitoringService.ReportCheck(Config, RunData, Number, Report, () => ConsoleUi.Now(), new NotificationDelivery(() => ConsoleUi.Now(),
                Text => Report(new MonitoringEvent(MonitoringEventKind.Warning) { Text = Text, Warning = MonitoringWarningKind.NotificationFailed })));
        }
    }
}
