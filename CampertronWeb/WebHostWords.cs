using CampertronLibrary.function.Forms;
using CampertronWeb.Pages;

namespace CampertronWeb
{
    // What a web UI says about the program that runs it (v0.7.0's PR B, D195 M1 point 5): CampertronConsole's web mode, alone or
    // in its container (Console: the words every page said before, unchanged), or an application that hosts the web UI in its
    // own process (Desktop: the desktop GUI, WebInterfaceHost). Only the sentences that name where the setup code is shown, what
    // restarts Campertron, whose monitoring it is and what starts it; every other word of the web UI is the same for both.
    // Fixed words: never a path, an address, a value or an exception's message.
    internal sealed class WebHostWords
    {
        // an application runs this web UI in its own process: the pages' own paragraphs that differ (Hosted's below) are shown
        internal bool Hosted { get; init; }

        // ---- the setup page (D81, D92): where the one-time setup code is ----
        internal required string WrongCode { get; init; }
        internal required string ExpiredCode { get; init; }
        internal required string NotSaved { get; init; }
        internal required string NewCodeWritten { get; init; }
        internal required string CodeStillValid { get; init; }
        // Hosted only: the page's introduction, the paragraph before the new code's button and its label (the console's keep
        // their markup in the page)
        internal string? SetupIntro { get; init; }
        internal string? NewCodeIntro { get; init; }
        internal string? NewCodeButton { get; init; }

        // ---- the sign-in page: a forgotten password (Hosted only; the console's in the page) ----
        internal string? ForgotPassword { get; init; }

        // ---- the error page of an unexpected failure (WebFixedPages) ----
        internal required string Unexpected { get; init; }

        // ---- the system page: what follows a refresh (D61, D84) ----
        internal required string RefreshConfirmationAfter { get; init; }
        internal required string RefreshRestartNote { get; init; }

        // ---- the monitoring page and the guided setup: whose monitoring it is and what starts it ----
        internal required string MonitoringIntro { get; init; }
        internal required string MonitoringStopHelp { get; init; }
        internal required WebLiveWords MonitoringLive { get; init; }
        internal required MonitoringHostWords Monitoring { get; init; }
        internal required Func<GuidedSetupMethod, string> TurnOnHelp { get; init; }
        internal required string MonitoringNotRunning { get; init; }

        // CampertronConsole's web mode and its container: every page's words as before v0.7.0
        internal static readonly WebHostWords Console = new WebHostWords
        {
            Hosted = false,
            WrongCode = SetupModel.WrongCode,
            ExpiredCode = SetupModel.ExpiredCode,
            NotSaved = SetupModel.NotSaved,
            NewCodeWritten = SetupModel.NewCodeWritten,
            CodeStillValid = SetupModel.CodeStillValid,
            Unexpected = WebFixedPages.UnexpectedText,
            RefreshConfirmationAfter = WebSystemWording.ConfirmationAfter,
            RefreshRestartNote = WebSystemWording.RestartNote,
            MonitoringIntro = WebMonitoringWording.Intro,
            MonitoringStopHelp = WebMonitoringWording.StopHelp,
            MonitoringLive = WebMonitoringWording.Live,
            Monitoring = WebMonitoringWording.Host,
            TurnOnHelp = WebGuidedSetupWording.TurnOnHelp,
            MonitoringNotRunning = WebGuidedSetupWording.MonitoringNotRunning
        };

        // The desktop GUI's own web UI (v0.7.0): the setup code is shown in its window (Settings > System > Web interface, the
        // card of PR C), never written to an output; Campertron is restarted by closing it and opening it again; the monitoring
        // is the application's, borrowed (BorrowedMonitoring), never started or stopped by the web UI's own start or stop
        internal static readonly WebHostWords Desktop = new WebHostWords
        {
            Hosted = true,
            WrongCode = "That setup code is not right. Enter the code that Campertron's window shows.",
            ExpiredCode = "The setup code is no longer valid: it was used, or it is older than 30 minutes. Show a new one in Campertron's window with the button below, then enter it.",
            NotSaved = "The password could not be saved: Campertron can't write to its settings folder. A new setup code is in Campertron's window; correct the folder's permissions, then try again.",
            NewCodeWritten = "A new setup code is in Campertron's window.",
            CodeStillValid = "The last setup code is still valid: it is in Campertron's window.",
            SetupIntro = "No password is set yet. To set it, enter the one-time setup code that Campertron's window shows in Settings > System > Web interface, and choose a password.",
            NewCodeIntro = "Campertron shows a new one-time setup code in its window when you ask for it here, once the last one is used or older than 30 minutes.",
            NewCodeButton = "Show a new setup code in Campertron's window",
            ForgotPassword = "Forgot the password? Stop the web interface in Campertron's window, delete the file Web.password in Campertron's settings folder and start the web interface again: "
                + "the window then shows a one-time setup code to set a new password.",
            Unexpected = "Campertron could not show this page because of an unexpected error. Nothing was changed.",
            RefreshConfirmationAfter = "While it runs, no search can be started on the results page, and the monitoring, if it runs, pauses: it starts again by itself when the refresh has finished. "
                + "The refresh belongs to this web UI, not to this browser: it goes on if you sign out or close the page. "
                + "This web UI can't restart Campertron: after a successful refresh, close Campertron and open it again so that every page uses the new data.",
            RefreshRestartNote = "Close Campertron and open it again so that every page uses the new data: until then the searches and results pages "
                + "may still list the campgrounds they read before. This web UI can't restart Campertron.",
            MonitoringIntro = "The monitoring checks the Enabled (autoRun) searches every minute and notifies you of new openings by email, ntfy, Pushover, OpenClaw or a webhook, as Output in General.yaml says. "
                + "It notifies an opening once, and again only after a check has seen it unavailable. It is Campertron's own, the one its window's Monitoring tab shows, not this web UI's "
                + "or a browser's: it goes on when you sign out, close the page or stop the web interface, until it is stopped, an unexpected problem ends it or you close Campertron. "
                + "A notification that can't be sent does not stop it: it is tried again. "
                + "It never starts by itself when the web interface starts.",
            MonitoringStopHelp = "Stop ends the monitoring until you start it again, here or in Campertron's window: it saves nothing. A check that is searching ends at its next step "
                + "and sends nothing; a check that is sending finishes sending its notifications first.",
            MonitoringLive = new WebLiveWords(WebMonitoringWording.LiveManual, WebMonitoringWording.LiveUpdating, WebMonitoringWording.LiveFailing, WebMonitoringWording.LiveResumed,
                WebMonitoringWording.LiveEndedNotShown,
                "This page stopped updating: this browser is no longer signed in. The monitoring is Campertron's own and goes on; sign in again to see how it goes.",
                WebMonitoringWording.LiveOutOfDate),
            Monitoring = WebMonitoringWording.Desktop,
            TurnOnHelp = Method => "This saves Output " + GuidedSetupStatus.OutputOf(Method) + " in General.yaml and changes nothing else: it does not start the monitoring. "
                + "Campertron monitors only after you select Start the monitoring (the next step offers it) and only while its window is open; it then checks your enabled searches every minute and "
                + (Method == GuidedSetupMethod.Email ? "emails new openings (and sends them with ntfy too when Ntfy.yaml turns ntfy on)." : "sends new openings with ntfy.")
                + " The console's web UI, the container and the console's monitoring start it by themselves with the same setting.",
            MonitoringNotRunning = "Campertron monitors only after you start it and only while its window is open: closing Campertron stops it. "
                + "To start it now, select Start the monitoring; the monitoring page shows how it goes."
        };
    }
}
