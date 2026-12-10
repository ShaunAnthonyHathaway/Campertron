using System.Linq;
namespace Campertron
{
    // The desktop GUI's own words for Export and Import (v0.4.0's phase 18, D138; business-rules-gui §46): the card's heading,
    // its description, its buttons and headings, the file dialogs' titles, what is said when the platform gives no file dialog
    // or no file on this computer, the confirmations' words and how the core's steps are laid out in the window (since D139 the
    // save dialog's suggested name is the transfer core's, shared with the web UI's download). Only the desktop GUI says them,
    // as the interactive console's own words are its own. Every word of a step both other UIs show is the transfer core's (the
    // shared steps' words of Transfer.Flow and Transfer.Files, the package's and the import's own) and is shown as it gives it,
    // never written again here. Fixed words: no value, secret, passphrase, path or exception's text. Public, with public constants, because the views bind them (x:Static).
    public static class DesktopTransferWording
    {
        // ---- the card ----

        public const string Heading = "Export and Import";
        public const string Description = "Export writes your saved settings files and the search files you choose into one settings package file. "
            + "Import reads one, shows what it would change on this computer, and changes nothing until you confirm. "
            // since v0.4.0's phase 22b (D151): Beam's shared sentence, which the console's Export and Import menu shows too
            + CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.Note;
        public const string ExportLabel = "Export settings…";
        public const string ExportHelp = "Choose what to export, then where to save the settings package. Nothing is written until you confirm it.";
        public const string ImportLabel = "Import settings…";
        public const string ImportHelp = "Choose a settings package, then see what it would change. Nothing is written until you confirm it.";
        public const string CancelLabel = "Cancel";
        public const string CancelHelp = "Close this without exporting or importing anything (Escape)";
        public const string DoneLabel = "Done";

        // ---- the file dialogs ----

        public const string ExportPickerTitle = "Export Campertron settings";
        public const string ImportPickerTitle = "Import Campertron settings";
        public const string PickerUnavailable = "This computer gives Campertron no file dialog here, so it can't choose a file for a settings package. Nothing was changed.";
        public const string NotLocal = "That file is not one Campertron can open directly on this computer (it may be in an online location). "
            + "Choose a file on this computer or a USB drive. Nothing was changed.";

        // ---- export ----

        public const string ExportHeading = "Export settings";
        public const string FilesHeading = "Settings files";
        public const string SearchesHeading = "Search files";
        public const string SecretsHeading = "Secrets (sensitive)";
        public const string SecretsName = "Secrets";
        // a secret's check box, for screen readers: set apart from the files' by its first word
        public static string SecretName(string Words) => "Secret: " + Words;
        public const string IncludeAllSearches = "Include every search file";
        public const string LeaveAllSearchesOut = "Leave every search file out";
        public const string ChooseFileLabel = "Choose where to save…";
        public const string ChooseFileHelp = "Choose the settings package's file in the file dialog. Nothing is written yet.";
        public const string ReviewHeading = "Review the export";
        public const string WillHoldHeading = "It will hold";
        public const string WillHoldSecretsHeading = "And these secrets, encrypted";
        public static string WillWriteTo(string ShownName) => "It will be written to the file " + ShownName + ".";
        public const string ReplaceLabel = "Replace the existing file with the new settings package";
        public const string ReplaceNeeded = "Check Replace to write over the existing file, or choose another file.";
        public const string ChooseAnotherFileLabel = "Choose another file…";
        public const string PassphraseLabel = "Passphrase";
        public const string PassphraseAgainLabel = "The same passphrase again";
        public const string WriteLabel = "Write the settings package";
        public const string WriteHelp = "Writes the settings package to the chosen file and reads it back. It can't be cancelled once it starts.";
        public const string BackToChoicesLabel = "Back to the choices";

        // ---- import ----

        public const string ImportHeading = "Import settings";
        public const string ImportPassphraseLabel = "Passphrase of the package";
        public const string UnlockLabel = "Open the package";
        public const string PackageHeading = "The settings package";
        public const string ImportSecretsNote = "Each secret the package carries is imported unless you uncheck it. No secret is ever shown.";
        public const string ShowPreviewLabel = "Show what the import would change";
        public const string PreviewHeading = "What the import would change";
        // the preview's parts, in the order of the core's preview
        public const string FilesPart = "Files";
        public const string KeptPart = "Kept from this computer";
        public const string SecretsPart = "Secrets";
        public const string OutputToPart = "outputTo";
        public const string WarningsPart = "Warnings";
        public const string RefusalsPart = "Why it can't be applied";
        public const string BackupPart = "Backup";
        public const string AfterPart = "After the import";
        public const string ApplyLabel = "Apply the import…";
        public const string ApplyHelp = "Asks once more before anything is written.";
        public const string CantApply = "This import can't be applied as it is: the reasons are shown above. Change what is imported, or cancel.";
        public const string ChangeChoicesLabel = "Change what is imported";
        public const string ConfirmHeading = "Apply this import now?";
        public const string ConfirmText = "Campertron writes the changes shown above to the settings folder, after keeping a backup of the files it replaces. "
            + "Once it starts it can't be cancelled; it takes a moment.";
        public const string ApplyNowLabel = "Apply now";
        public const string DontApplyLabel = "Don't apply";
        public const string DontApplyHelp = "Close this question without writing anything (Escape)";
        public const string ShowPreviewAgainLabel = "Show the preview again";

        // ---- Beam (since v0.4.0's phase 22b, D151): the window's own layout of the shared steps (BeamFlowWording) ----

        public const string SendBeamLabel = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.Send + "…";
        public const string SendBeamHelp = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.SendHelp;
        public const string ReceiveBeamLabel = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.Receive + "…";
        public const string ReceiveBeamHelp = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.ReceiveHelp;
        public const string ContinueLabel = "Continue";
        // since D189 the send's address and port are the receiving Campertron's, in the flow's words
        public const string AddressLabel = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.ShownAddressField;
        public const string AddressHelp = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.ShownAddressHelp;
        public const string PortLabel = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.ShownPortField;
        public const string CodeLabel = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.CodeField;
        public const string CodeHelp = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.CodeFieldHelp;
        public static string BeamSummaryWithoutDestination(int Files) => "Send " + Files.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + (Files == 1 ? " settings or search file" : " settings and search files") + " to the receiving Campertron you give above.";
        public const string SendLabel = "Send…";
        public const string SendHelp = "Asks once more before anything is sent.";
        public const string SendConfirmHeading = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.SendQuestion;
        public const string SendNowLabel = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.SendNowLabel;
        public const string DontSendLabel = "Don't send";
        public const string DontSendHelp = "Close this question without sending anything (Escape)";
        public const string BackToSendChoicesLabel = "Back to the choices";
        public const string SendProgressName = "Beam send progress";
        public const string ScopeHeading = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.ScopeQuestion;
        public const string ThisComputerOnlyLabel = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.ThisComputerOnly;
        public const string LocalNetworkLabel = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.LocalNetwork;
        public const string LocalAddressLabel = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.AddressQuestion;
        public const string ReceivePortLabel = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.ReceivePortField;
        public const string StartReceiverLabel = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.StartReceiverLabel;
        public const string StartReceiverHelp = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.StartReceiverHelp;
        public const string ReceiverOnHeading = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.ReceiverOn;
        public const string CodeHeading = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.CodeLabel;
        // the code on screen is kept out of the accessibility tree; this button is the explicit way to hear it (since phase 23, D154,
        // these words are the shared flow's, which the web UI shows too)
        public const string SpellCodeLabel = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.SpellCodeLabel;
        public const string SpellCodeHelp = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.SpellCodeHelp;
        public const string SpelledLabel = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.SpelledLabel;
        public static string Spelled(string Code) => CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.Spelled(Code);
        public const string CopyCodeLabel = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.CopyCodeLabel;
        public const string CopyAddressLabel = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.CopyAddressLabel;
        public const string CopyPortLabel = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.CopyPortLabel;
        public const string CodeName = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.CodeName;
        public const string AddressName = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.AddressName;
        public const string PortName = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.PortName;
        public static string Copied(string What) => CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.Copied(What);
        public const string CopyFailed = "Nothing was copied: this computer gives Campertron no clipboard here.";
        public const string StopReceiverLabel = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording.StopReceiverLabel;
        public const string StopReceiverHelp = "Stops listening now; nothing is changed (Escape)";
        public const string ReceiverProgressName = "Beam receiver";
        // the window's close while Beam is on (a receiver, a send, or settings that arrived and wait)
        public const string BeamCloseHeading = "Beam is still on";
        public const string BeamCloseText = "A receiver is on, a send runs, or settings that arrived wait for you to look at them. Closing Campertron stops it and discards what arrived; nothing is changed.";
        public const string BeamKeepOpenLabel = "Keep Campertron open";
        public const string BeamKeepOpenHelp = "Close this question; Beam goes on (Escape)";
        public const string BeamStopAndCloseLabel = "Stop Beam and close";
        public const string BeamStopAndCloseHelp = "Stops the receiver or the send, discards what arrived, and closes Campertron";

        // ---- steps that run a moment ----

        public const string Reading = "Reading the settings package. This takes a moment.";
        public const string BuildingPreview = "Building the preview. This takes a moment.";
        public const string ProgressName = "Export and Import progress";
        // a step that ended with an exception the core does not expect: its kind only, never its message
        public static string Unexpected(string Kind) => "This step stopped because of an unexpected error (" + Kind + "), so its result is not known. "
            + "Look at the settings folder and the chosen file before you try again.";

        // Settings > System > Campground data while an import is applied: a refresh is not started then (D132); the shared words since
        // D139, which the web UI's system page shows too
        public const string RefreshWhileImporting = CampertronLibrary.function.Forms.RefreshWording.ImportApplyingReason;
    }
}
