using System.Globalization;

namespace CampertronLibrary.function.Interactive.Transfer
{
    // The interactive console's own words for Export and Import (v0.4.0's phase 17, D136; business-rules §43): its menu, its
    // choices' labels, its questions and how the shared steps are laid out at a terminal. Only the console says them. Every word
    // of a step both other UIs will show is the transfer core's (TransferFlowWording, TransferFileWording, TransferWording,
    // TransferImportWording) and is shown as it gives it, never written again here. Fixed words: no value, secret, passphrase,
    // path or exception's text.
    internal static class InteractiveTransferWording
    {
        // ---- the menu ----

        internal const string ExportAndImport = "Export and Import";
        internal const string Title = "Export and Import (nothing is written until you confirm it)";
        internal const string Export = "Export settings";
        internal const string Import = "Import settings";
        internal const string Choices = "Export or import";
        internal const string Note = "Export writes the saved settings and the search files you choose into one settings package file; Import reads one, shows what it would change, and changes nothing until you confirm.";
        // since v0.4.0's phase 22 (D150)
        internal const string BeamNote = "Beam sends the settings you choose straight to another Campertron that is receiving, or receives them from one; settings that arrive change nothing until you confirm them here.";
        internal const string BackToExportAndImport = "Back to Export and Import";

        // the settings folder is needed to export from it or import into it (the console never creates it here)
        internal const string NoFolder = "This computer gives Campertron no folder for its settings, so there is nothing to export or import into.";
        internal const string FolderMissing = "The settings folder does not exist yet, so there is nothing to export or import into. Guided setup, in the main menu, offers to create it.";
        internal const string ContainerFolderMissing = "The settings folder was not found, so there is nothing to export or import into. In a container, mount the settings folder at /config.";

        // ---- choosing ----

        internal const string Included = "included";
        internal const string LeftOut = "left out";
        internal const string NotAvailable = "not available";
        internal static string FileChoice(string Name, bool Chosen) => Name + ": " + (Chosen ? Included : LeftOut);
        internal static string SearchesChoice(int Chosen, int All) => "Search files: " + Count(Chosen) + " of " + Count(All) + " " + Included;
        // a secret's choice, set apart from the files' by its first word
        internal static string SecretChoice(string Words, bool Chosen, bool Available) => "SECRET " + Words + ": " + (Chosen ? Included : Available ? LeftOut : NotAvailable);
        internal const string SecretsHeading = "Secrets are the choices marked SECRET: each is left out unless you include it, and none is ever shown.";
        internal const string SecretsImportHeading = "Secrets are the choices marked SECRET: each the package carries is imported unless you leave it out, and none is ever shown.";
        internal static string Unavailable(string Words, string Note) => "SECRET " + Words + " is not available: " + Note;

        internal const string ChooseWhatToExport = "Choose what to export (a number includes or leaves out)";
        internal const string ContinueExport = "Continue with these choices";
        internal const string ChooseWhatToImport = "Choose what to import (a number includes or leaves out)";
        internal const string ShowPreview = "Show what the import would change";

        // the search files' own list, a part at a time
        internal const string ChooseSearches = "Choose the search files (a number includes or leaves out)";
        internal static string SearchChoice(string Name, bool Chosen) => Name + ": " + (Chosen ? Included : LeftOut);
        internal const string IncludeAll = "Include every search file";
        internal const string LeaveAllOut = "Leave every search file out";
        internal const string NextPart = "Show the next search files";
        internal const string PreviousPart = "Show the previous search files";
        internal const string Done = "Done";
        internal static string Part(int First, int Last, int All) => "Search files " + Count(First) + " to " + Count(Last) + " of " + Count(All) + ".";

        // ---- export ----

        internal const string ExportTitle = "Export settings";
        internal const string ReviewHeading = "The settings package";
        internal static string WillHold(IReadOnlyList<string> Names, int More) => "It will hold: " + string.Join(", ", Names) + (More > 0 ? ", and " + Count(More) + " more" : string.Empty) + ".";
        internal static string WillHoldSecrets(IReadOnlyList<string> Words) => "And these secrets, encrypted: " + string.Join(", ", Words) + ".";
        internal const string PathHelp = "Type where to write the settings package: a full path, or one relative to the folder Campertron was started in (a file on a USB drive, for example). Any file name will do: a settings package is recognized by its content. A settings package is never written into the settings folder.";
        internal const string PathQuestion = "Settings package file to write";
        internal const string ReplaceQuestion = "Replace that file with the new settings package?";
        internal const string TypeAnotherPath = "Nothing was replaced. Type another path, or press Esc to go back.";
        internal const string PassphraseQuestion = "Passphrase for the package";
        internal const string PassphraseAgainQuestion = "The same passphrase again";
        internal static string WillWriteTo(string ShownPath) => "It will be written to: " + ShownPath;
        internal const string WriteQuestion = "Write the settings package now?";

        // ---- import ----

        internal const string ImportTitle = "Import settings";
        internal const string ImportPathHelp = "Type the path of the settings package to import: a full path, or one relative to the folder Campertron was started in.";
        internal const string ImportPathQuestion = "Settings package file to import";
        internal const string PassphraseImportQuestion = "Passphrase of the package";
        internal const string PackageHeading = "The settings package";
        internal const string PreviewHeading = "What the import would change";
        // the preview's parts, in its own order (TransferPreview.Lines)
        internal const string FilesHeading = "Files";
        internal const string KeptHeading = "Kept from this computer";
        internal const string SecretsPreviewHeading = "Secrets";
        internal const string OutputToHeading = "outputTo";
        internal const string WarningsHeading = "Warnings";
        internal const string RefusalsHeading = "Why it can't be applied";
        internal const string BackupHeading = "Backup";
        internal const string AfterHeading = "After the import";
        internal const string ApplyChoice = "Apply the import";
        internal const string ChangeChoices = "Change what is imported";
        internal const string ApplyQuestion = "Apply this import to the settings folder now?";

        // ---- Beam (since v0.4.0's phase 22, D150): the console's own layout of the shared steps (BeamFlowWording) ----

        internal const string ChooseWhatToSend = "Choose what to send (a number includes or leaves out)";
        internal const string ContinueSend = "Continue with these choices";
        internal const string SendSummaryHeading = "The send";
        internal const string PortQuestion = "Port";
        internal const string BackToScope = "Back to who may send";
        internal const string ReceiverHeading = "Receiving";
        internal const string StopReceiverHow = "Press Esc or Ctrl+C to stop the receiver.";
        internal const string StopSendHow = "Press Esc or Ctrl+C to stop the send.";
        internal const string StoppingReceiver = "Stopping the receiver.";
        internal const string StoppingSend = "Stopping the send.";
        internal const string ReceiverInputEnded = "The input ended: the receiver is stopped and the console ends.";
        internal const string SendInputEnded = "The input ended: the send is stopped and the console ends.";
        internal const string ReceiverAskedToStop = "Campertron was asked to stop: the receiver is stopped first.";
        internal const string SendAskedToStop = "Campertron was asked to stop: the send is stopped first.";
        internal const string ReceivedTitle = "Settings received by Beam";
        internal const string SendUnsaved = "Save or discard your unsaved changes to the settings or search files first; nothing was sent.";
        internal const string NothingToSend = "There is nothing to send: the settings folder has no settings file and no search file.";
        internal const string CodeNeedsTerminal = "The pairing code is typed without being shown, which this terminal can't do, so nothing can be sent from it.";

        // ---- an operation that can't be cancelled ----

        internal const string InputEndedDuring = "The input ended: the console ends once this has finished.";
        internal const string AskedToStopDuring = "Campertron was asked to stop: it stops once this has finished.";

        private static string Count(int Value) => Value.ToString("N0", CultureInfo.InvariantCulture);
    }
}
