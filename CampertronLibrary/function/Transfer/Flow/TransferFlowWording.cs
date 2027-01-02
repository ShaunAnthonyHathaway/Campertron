using CampertronLibrary.function.Base;

namespace CampertronLibrary.function.Transfer.Flow
{
    // The words of Export's and Import's steps that every adapter shows (v0.4.0's phase 17, D136; §Interface parity: written once
    // here, as the shared form layer's words are, ER-37). The package's, the export's and the import's own refusals and results
    // stay the core's (TransferWording, TransferImportWording, TransferFileWording). Fixed words: no value, secret, passphrase,
    // path or system message; a name only where the caller gives one that passed the name rules.
    internal static class TransferFlowWording
    {
        private static string Capitalized(string Words) => char.ToUpperInvariant(Words[0]) + Words.Substring(1);

        // ---- export ----

        internal const string ExportExplanation = "Export writes the saved settings files and the search files you choose into one settings package file, which Import reads on another computer (or on this one). Only what is saved is exported: an unsaved change never is.";
        internal const string NeverExported = "Web.yaml (the web UI's settings), the record of notified openings, the campground data, backups and every other file are never exported.";
        internal const string SecretsExplanation = "Secrets (" + TransferWording.EverySecret + ") are left out unless you choose each one. A package with a secret is encrypted with a passphrase you choose.";
        internal const string ExportUnsaved = "Save or discard your unsaved changes to the settings or search files first; nothing was exported.";
        internal const string NothingToExport = "There is nothing to export: the settings folder has no settings file and no search file.";
        // a listed search file whose name the name rules refuse (a file made by hand): its name as the caller shows it safely.
        // A search under the name of Pushover's settings (ConfigFiles.KindOf) has its own sentence, which says what to do;
        // OpenClaw.yaml (v0.7.2's PR 3) and Webhook.yaml (its PR 5), a provider's settings or a search under their name, one
        // sentence for both until PR 6
        internal static string SearchNotOffered(string ShownName) => string.Equals(ShownName, ConfigFiles.OpenClawFileName, StringComparison.OrdinalIgnoreCase)
            ? $"{ShownName} can't be exported: a settings package does not carry OpenClaw's settings yet, nor a search file with their name."
            : string.Equals(ShownName, ConfigFiles.WebhookFileName, StringComparison.OrdinalIgnoreCase)
            ? $"{ShownName} can't be exported: a settings package does not carry the webhook's settings yet, nor a search file with their name."
            : string.Equals(ShownName, ConfigFiles.PushoverFileName, StringComparison.OrdinalIgnoreCase)
            ? $"{ShownName} can't be exported: it is a search file with the name of Pushover's settings. Rename it to export it."
            : $"{ShownName} can't be exported: its name is not one Campertron accepts for a search file.";
        // what is said before an export or a send that needs format 2 (v0.7.1's PR 5), and why (TransferExportOffer.NeedsNewer)
        internal static string NeedsNewer(IReadOnlyList<string> Why) =>
            $"Because of {TransferWording.Listed(Why)}, the receiving Campertron must be version {TransferFormat.NotificationsVersionNeeds} or later: an older one can't read these settings and changes nothing.";
        // the same in an export's result, from the package as it was made
        private static string ReadBy(int FormatVersion) =>
            FormatVersion >= TransferFormat.NotificationsVersion ? $" Reading it needs Campertron {TransferFormat.NotificationsVersionNeeds} or later." : string.Empty;
        internal const string PlainPackage = "This package will not be encrypted, because it holds no secret: whoever has the file can read its settings (email addresses, server names and campgrounds, for example). Its checksums detect damage only, not a change someone made on purpose.";
        internal const string EncryptedPackage = "This package holds a secret, so it will be encrypted with a passphrase you choose, of 10 to 128 characters. Campertron can't recover a forgotten passphrase, and the package can't be read without it.";
        internal const string PassphrasesDiffer = "The two passphrases are not the same, so nothing was written. Type the passphrase again.";
        internal const string Writing = "Writing the settings package. This takes a moment.";
        internal const string WritingEncrypted = "Encrypting and writing the settings package. This takes a moment.";
        internal const string StillWriting = "The settings package is being written and can't be cancelled now; it ends in a moment.";
        internal const string NothingWritten = "Nothing was written.";

        internal static string Exported(int Files, bool Encrypted, int Secrets, int FormatVersion = TransferFormat.Version) =>
            $"The settings package was written and read back: it holds {Count(Files, "settings or search file", "settings and search files")}"
            + (Encrypted ? $" and {Count(Secrets, "secret", "secrets")}, encrypted with your passphrase." : ", not encrypted.") + ReadBy(FormatVersion);

        // a package made for a download (the web UI, D139): the same counts as Exported's, nothing written on this computer
        internal static string Made(int Files, bool Encrypted, int Secrets, int FormatVersion = TransferFormat.Version) =>
            $"The settings package was made and read back: it holds {Count(Files, "settings or search file", "settings and search files")}"
            + (Encrypted ? $" and {Count(Secrets, "secret", "secrets")}, encrypted with your passphrase." : ", not encrypted.") + ReadBy(FormatVersion);

        // ---- import ----

        internal const string ImportExplanation = "Import reads a settings package, shows what it would change on this computer, and writes nothing until you confirm. A search file the package does not hold is never deleted, and Web.yaml, the record of notified openings, the campground data and the monitoring are never changed.";
        internal const string Encrypted = "This settings package is encrypted. Type the passphrase it was exported with; Campertron can't recover a forgotten one.";
        internal const string Unlocking = "Checking the passphrase. This takes a moment.";
        internal const string StillUnlocking = "The passphrase is being checked and can't be cancelled now; it ends in a moment.";

        internal static string ImportSecretNeedsItsFile(TransferSecretKind Secret) => $"{Capitalized(TransferWording.SecretWords(Secret))} can be imported only with {TransferWording.FileOf(Secret)}.";

        internal static string Holds(int SettingsFiles, int SearchFiles, int Secrets) =>
            $"It holds {Count(SettingsFiles, "settings file", "settings files")}, {Count(SearchFiles, "search file", "search files")} and {Count(Secrets, "secret", "secrets")}.";

        internal const string Applying = "Applying the import. It can't be cancelled now, and it takes a moment.";
        internal const string StillApplying = "The import is being applied and can't be cancelled now; it ends in a moment.";
        internal const string NothingImported = "Nothing was imported.";
        // the heading of a result that leaves files the import could not put back
        internal const string ManualRecovery = "Manual recovery needed";

        private static string Count(int Value, string Singular, string Plural) => Value.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " " + (Value == 1 ? Singular : Plural);
    }
}
