namespace CampertronWeb
{
    // The web UI's own words for Export and Import (v0.4.0's phase 19, D139; business-rules-settings §47): the system page's card,
    // the transfer page's headings, buttons, fields and confirmations, the upload's and the download's words, a step that is busy,
    // out of date or expired, and how the core's steps are laid out on a page. Only the web UI says them, as the desktop GUI's and
    // the interactive console's own words are their own. Every word of a step all three show is the transfer core's (the shared
    // steps' words of Transfer.Flow and Transfer.Files, the package's and the import's own) and is shown as it gives it, never
    // written again here. Fixed words: no value, secret, passphrase, path, file name of an upload or exception's text.
    internal static class WebTransferWording
    {
        // ---- the card (the system page) and the page ----

        internal const string Heading = "Export and Import";
        internal const string Description = "Export makes one settings package file of your saved settings files and the search files you choose, which your browser downloads. "
            + "Import reads one you upload, shows what it would change on this computer, and changes nothing until you confirm.";
        internal const string ExportLabel = "Export settings…";
        internal const string ExportHelp = "Choose what to export, then download the settings package. Nothing is made until you confirm it.";
        internal const string ImportLabel = "Import settings…";
        internal const string ImportHelp = "Upload a settings package, then see what it would change. Nothing is written until you confirm it.";
        internal const string ContinueLabel = "Continue the export or import";
        internal const string InProgress = "An export or import of this browser session is not finished: it waits on the Export and Import page.";
        internal const string OpenPageLabel = "Open Export and Import";
        internal const string CancelLabel = "Cancel";
        internal const string CancelHelp = "Ends this export or import without making, writing or keeping anything.";
        internal const string DoneLabel = "Done";
        internal const string BackToSystem = "Back to System";

        // ---- export ----

        internal const string ExportHeading = "Export settings";
        internal const string FilesHeading = "Settings files";
        internal const string SearchesHeading = "Search files";
        internal const string SecretsHeading = "Secrets (sensitive)";
        internal const string SecretPrefix = "Secret: ";
        internal const string SecretsNote = "Each secret is left out unless you check it. No secret is ever shown, on this page or in the browser.";
        internal const string IncludeAllSearches = "Include every search file";
        internal const string LeaveAllSearchesOut = "Leave every search file out";
        internal const string ContinueExportLabel = "Continue with these choices";
        internal const string ReviewHeading = "Review the export";
        internal const string WillHoldHeading = "It will hold";
        internal const string WillHoldSecretsHeading = "And these secrets, encrypted";
        internal static string WillDownloadAs(string Name) => "Your browser downloads it as " + Name + " (any name will do: a settings package is recognized by its content) and saves it where it saves downloads.";
        internal const string PassphraseLabel = "Passphrase";
        internal const string PassphraseAgainLabel = "The same passphrase again";
        internal const string PassphraseHelp = "Neither is ever shown again or kept: type both each time.";
        internal const string ConfirmDownloadLabel = "Make the settings package and download it now";
        internal const string ConfirmDownloadHelp = "Not checked: nothing is made.";
        internal const string DownloadLabel = "Download the settings package";
        internal const string DownloadNotConfirmed = "Nothing was made: check “" + ConfirmDownloadLabel + "” to download the settings package.";
        internal const string BackToChoicesLabel = "Back to the choices";
        internal const string DownloadedNote = "Your browser received it as a download. This web UI kept no copy of it.";

        // ---- import ----

        internal const string ImportHeading = "Import settings";
        internal const string UploadLabel = "Settings package file";
        internal const string UploadHelp = "Choose one settings package file on this device (any name will do). It is read in this web UI's memory only and never kept on its disk.";
        internal const string ReadLabel = "Read the settings package";
        internal const string NoFile = "Choose a settings package file first; nothing was read.";
        internal const string ImportPassphraseLabel = "Passphrase of the package";
        internal const string UnlockLabel = "Open the package";
        internal const string PackageHeading = "The settings package";
        internal const string ImportSecretsNote = "Each secret the package carries is imported unless you uncheck it. No secret is ever shown.";
        internal const string ShowPreviewLabel = "Show what the import would change";
        internal const string PreviewHeading = "What the import would change";
        // the preview's parts, in the order of the core's preview (TransferPreviewParts)
        internal const string FilesPart = "Files";
        internal const string KeptPart = "Kept from this computer";
        internal const string SecretsPart = "Secrets";
        internal const string OutputToPart = "outputTo";
        internal const string WarningsPart = "Warnings";
        internal const string RefusalsPart = "Why it can't be applied";
        internal const string BackupPart = "Backup";
        internal const string AfterPart = "After the import";
        internal const string ConfirmHeading = "Apply this import now?";
        internal const string ConfirmText = "Campertron writes the changes shown above to the settings folder, after keeping a backup of the files it replaces. "
            + "Once it starts it can't be cancelled; it takes a moment.";
        internal const string ConfirmApplyLabel = "Apply this import to this computer's settings now";
        internal const string ConfirmApplyHelp = "Not checked: nothing is written.";
        internal const string ApplyLabel = "Apply now";
        internal const string ApplyNotConfirmed = "Nothing was imported: check “" + ConfirmApplyLabel + "” to apply the import.";
        internal const string CantApply = "This import can't be applied as it is: the reasons are shown above. Change what is imported, or cancel.";
        internal const string ChangeChoicesLabel = "Change what is imported";
        internal const string ShowPreviewAgainLabel = "Show the preview again";
        internal const string ResultHeading = "The import's result";

        // ---- a step that can't run now ----

        internal const string Busy = "Another export or import step is running in this web UI. Wait a moment for it to end, then try again; nothing was done.";
        internal const string Stale = "This page was out of date (the export or import moved on in another tab, or the page was sent again), so nothing was done. The page shows where it is now.";
        internal const string Expired = "The uploaded settings package and its preview were kept for 15 minutes only and are gone now; nothing was imported. Upload the settings package again to import it.";
        internal const string ShuttingDown = "Nothing was done: web mode is stopping.";
        // a step that ended with an exception the core does not expect: its kind only, never its message
        internal static string Unexpected(string Kind) => "This step stopped because of an unexpected error (" + Kind + "), so its result is not known. "
            + "Look at the settings before you try again.";

        // ---- Beam (v0.4.0's phase 23, D154): the page's own layout of the shared steps (BeamFlowWording); every word of a step the
        // other UIs show too is the flow's (its refusals and ends the core's sentences, through it) or the transfer core's, never written again here ----

        internal const string SendBeamLabel = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.Send + "…";
        internal const string SendBeamHelp = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.SendHelp;
        internal const string ReceiveBeamLabel = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.Receive + "…";
        internal const string ReceiveBeamHelp = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.ReceiveHelp;
        // another browser session's receiver or send is on (this session sees only that), or this session's own
        internal const string BeamElsewhere = "Beam is in use by another browser session of this web UI: a receiver or a send is on there. Wait for it to end; nothing was done.";
        internal const string BeamElsewhereNote = "Beam is in use by another browser session of this web UI. Export, Import and Beam wait until it ends.";
        internal const string BeamOwnOn = "This browser session's receiver or send is still on. Stop it first; nothing was done.";
        internal const string ContinueToReceiverLabel = "Continue to the receiver";
        internal const string ReceiverHeading = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.ReceiverHeading;
        internal const string ContinueToReviewLabel = "Continue to the review";
        internal const string ReceiveAddressHelp = "Only for Local network: the receiver listens on this one address. A device that can reach it can try to pair; the pairing code protects it.";
        internal const string NoAddressChosen = "Choose an address";
        internal const string ReviewSendHeading = "Review the send";
        internal const string BackToReceiverLabel = "Back to the receiver";
        internal const string ConfirmSendLabel = "Send these settings to this receiver now";
        internal const string ConfirmSendHelp = "Not checked: nothing is sent.";
        internal const string SendNowLabel = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.SendNowLabel;
        internal const string SendNotConfirmed = "Nothing was sent: check “" + ConfirmSendLabel + "” to send the settings.";
        internal const string CancelSendLabel = "Stop the send";
        internal const string CancelSendHelp = "Stops the send now; nothing more is sent.";
        internal const string StopReceiverHelp = "Stops listening now; nothing is changed.";
        internal const string ReceiveAddressNone = "Choose one of this computer's addresses for Local network, or choose This computer only.";
        internal const string ShowLatest = "Show the latest state";
        internal const string ReceiveResultHeading = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.ReceiverHeading;
        internal const string SendResultHeading = "The send";
        internal const string CopyFailed = "Nothing was copied: this browser gives the page no clipboard here. Select the text instead.";
        // a container (Load.GetFolders: /config and /cache): what a receiver for another computer needs there
        internal static string ContainerNote => "Campertron runs in its container: This computer only is the container itself. "
            + "To receive from another computer, publish the port deliberately when the container is started (for example -p " + RecommendedPort + ":" + RecommendedPort + "), choose the container's address under Local network, "
            + "and give the sender the address of the computer that runs the container. Campertron publishes no port by itself.";
        private static string RecommendedPort => CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowRules.RecommendedPort.ToString(System.Globalization.CultureInfo.InvariantCulture);
        internal const string ProxyNote = "Beam has a port of its own, apart from this web UI's: a reverse proxy in front of the web UI never forwards it.";
        // the page's automatic progress while a receiver listens or a send runs (D109; WebLive): the web UI's own words
        internal const string LiveManual = "Select Show the latest state to see how it is going.";
        internal const string LiveUpdating = "This page updates by itself while Beam is on. Last update: {time}.";
        internal const string LiveFailing = "This page can't get Beam's state right now (last update: {time}). That does not stop the receiver or the send, and the page keeps trying. Show the latest state shows the page as it is now.";
        internal const string LiveResumed = "This page gets Beam's state again.";
        internal const string LiveEndedNotShown = "Beam has ended, but this page can't show how right now, and it keeps trying. Show the latest state shows it.";
        internal const string LiveSignedOut = "This page stopped updating: this browser is no longer signed in, so its receiver or send was stopped and anything that arrived was discarded.";
        internal const string LiveOutOfDate = "This page stopped updating: it no longer shows this browser session's receiver or send. Show the latest state shows the page as it is now.";
        internal static readonly WebLiveWords Live = new WebLiveWords(LiveManual, LiveUpdating, LiveFailing, LiveResumed, LiveEndedNotShown, LiveSignedOut, LiveOutOfDate);
    }
}
