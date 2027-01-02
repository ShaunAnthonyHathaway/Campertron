using CampertronLibrary.function.Base;

namespace CampertronLibrary.function.Transfer
{
    // why a package, an entry, a passphrase or an export was refused (v0.4.0-settings-transfer.md §Safe errors)
    internal enum TransferProblem
    {
        // the package as a whole: these name nothing
        Unreadable,
        TooLarge,
        NotAPackage,
        Damaged,
        NewerFormat,
        TooManyEntries,
        NoEntries,
        UnknownKind,
        NameRefused,
        SecretNotEncrypted,
        // a search from a Campertron that did not know Pushover's settings (v0.7.1's PR 5)
        SearchNamedPushover,
        // the same for OpenClaw's (v0.7.2's PR 3)
        SearchNamedOpenClaw,
        // and for the webhook's (v0.7.2's PR 5)
        SearchNamedWebhook,
        // one sentence for a wrong passphrase, a changed header, ciphertext or tag, and an encrypted header that is not
        // the format's: it never says which
        WrongPassphraseOrChanged,
        EncryptionUnavailable,
        // an entry that passed the name rules: these name it
        DuplicateName,
        EntryTooLarge,
        // a secret entry: these name the secret's kind
        SecretUnusable,
        SecretWithoutItsFile,
        // the passphrase the user typed
        PassphraseEmpty,
        PassphraseTooShort,
        PassphraseTooLong,
        PassphraseOnlySpaces,
        PassphraseInvalid,
        // an export's choices and files: these name a file the name rules accepted, or a secret's kind
        ExportNothingChosen,
        ExportFileMissing,
        ExportFileTooLarge,
        ExportFileUnreadable,
        ExportFileRefused,
        ExportFileNotEditable,
        ExportFileHoldsSecret,
        ExportSecretWithoutFile,
        ExportSecretNotConfigured,
        ExportSecretFromEnvironment,
        ExportSecretFileUnusable,
        ExportSecretUnusable,
        ExportTooLarge,
        ExportTooManyEntries
    }

    // A refusal: its kind and its fixed sentence. The sentence holds at most a settings or search file's name that passed the
    // name rules, a secret's kind, an environment variable's name, a count or a limit: never a value of a settings file, a
    // secret, the passphrase, a path, an exception's or the system's message (§Logging and redaction)
    internal sealed class TransferFailure
    {
        internal TransferFailure(TransferProblem Problem, string Message, string? Name = null, TransferSecretKind? Secret = null)
        {
            this.Problem = Problem;
            this.Message = Message;
            this.Name = Name;
            this.Secret = Secret;
        }
        internal TransferProblem Problem { get; }
        internal string Message { get; }
        // the file the sentence names, if any
        internal string? Name { get; }
        // the secret the sentence names, if any
        internal TransferSecretKind? Secret { get; }
        public override string ToString() => Problem + ": " + Message;
    }

    // The transfer core's fixed sentences (§Safe errors, §Interface parity: an adapter shows them and defines none). Phase 16a
    // settles the sentences of the package, the passphrase and the export; the menus' and pages' words are phases 17 to 19's.
    internal static class TransferWording
    {
        private static string Limit(int Bytes) => Bytes.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

        // the secret's words, as a preview names it by its kind only
        internal static string SecretWords(TransferSecretKind Secret) => Secret switch
        {
            TransferSecretKind.SmtpPassword => "the SMTP password",
            TransferSecretKind.NtfyToken => "ntfy's access token",
            TransferSecretKind.PushoverToken or TransferSecretKind.PushoverUser => PushoverCredentials.Words(TransferFormat.CredentialOf(Secret)!.Value),
            TransferSecretKind.OpenClawToken => "OpenClaw's hook token",
            TransferSecretKind.WebhookUrl => "the webhook's address",
            TransferSecretKind.WebhookToken => "the webhook's token",
            _ => "ntfy's topic"
        };

        // "a", "a and b" or "a, b and c", as the notifications' sentences list their providers
        internal static string Listed(IReadOnlyList<string> Words) => Notifications.Listed(Words);

        // all of them, as an export's and a send's explanations list them
        internal const string EverySecret = "the SMTP password, ntfy's access token, ntfy's topic, Pushover's application token and user key, OpenClaw's hook token, and the webhook's address and token";

        private static string Capitalized(string Words) => char.ToUpperInvariant(Words[0]) + Words.Substring(1);

        // the settings file a secret belongs to
        internal static string FileOf(TransferSecretKind Secret) => TransferFormat.FixedName(TransferFormat.OwnerOf(Secret))!;

        // the provider whose settings a name belongs to since a later version, whose files a search could have; null for any other
        internal static string? LaterProvider(string FileName) => ConfigFiles.LaterProvider(FileName);

        // what of a settings file is secret, in words, for the sentences that name the file
        private static string SecretsOf(string Name, string Default) => Name switch
        {
            ConfigFiles.OpenClawFileName => "token",
            ConfigFiles.WebhookFileName => "address or token",
            _ => Default
        };
        internal static string SecretsInExport(string Name) => SecretsOf(Name, Name == ConfigFiles.PushoverFileName ? "application token or user key" : "password or topic");
        internal static string SecretsInBackup(string Name) => SecretsOf(Name, Name == ConfigFiles.PushoverFileName ? "credentials" : "password or topic");

        // the environment variable a secret can come from instead (ntfy's topic and the webhook's address have none)
        internal static string VariableOf(TransferSecretKind Secret) => Secret == TransferSecretKind.SmtpPassword ? SmtpPassword.EnvironmentVariable
            : TransferFormat.BearerOf(Secret) is BearerTokenNames Bearer ? Bearer.Variable
            : TransferFormat.CredentialOf(Secret) is PushoverCredential Credential ? PushoverCredentials.Variable(Credential) : NtfyToken.EnvironmentVariable;

        internal static TransferFailure Package(TransferProblem Problem) => new TransferFailure(Problem, Problem switch
        {
            TransferProblem.Unreadable => "This file can't be read.",
            TransferProblem.TooLarge => $"This file is larger than a Campertron settings package can be (at most {Limit(TransferFormat.MaxPackageBytes)} bytes), so it was not read.",
            TransferProblem.NotAPackage => "This file is not a Campertron settings package.",
            TransferProblem.Damaged => "This Campertron settings package is damaged and can't be read.",
            TransferProblem.NewerFormat => "This settings package was made by a newer version of Campertron. Update Campertron to read it.",
            TransferProblem.TooManyEntries => $"This settings package holds more than {TransferFormat.MaxEntries} files and secrets, more than Campertron reads.",
            TransferProblem.NoEntries => "This settings package holds no settings or search file.",
            TransferProblem.UnknownKind => "This settings package holds an entry of a kind Campertron does not know, so none of it can be read.",
            TransferProblem.NameRefused => "This settings package holds a name Campertron does not accept for a settings or search file, so none of it can be read.",
            TransferProblem.SecretNotEncrypted => "This settings package holds a secret but is not encrypted, so none of it can be read.",
            TransferProblem.SearchNamedPushover => "This settings package holds a search file named Pushover.yaml, which is now the name of Pushover's settings, so none of it can be read. Rename that search file where the package was made, then export or send it again.",
            TransferProblem.SearchNamedOpenClaw => "This settings package holds a search file named OpenClaw.yaml, which is now the name of OpenClaw's settings, so none of it can be read. Rename that search file where the package was made, then export or send it again.",
            TransferProblem.SearchNamedWebhook => "This settings package holds a search file named Webhook.yaml, which is now the name of the webhook's settings, so none of it can be read. Rename that search file where the package was made, then export or send it again.",
            TransferProblem.WrongPassphraseOrChanged => "The passphrase is wrong, or the package was changed or damaged.",
            TransferProblem.EncryptionUnavailable => "Encryption is not available on this computer, so Campertron can't make or read an encrypted settings package.",
            _ => throw new ArgumentException("Not a package's problem.", nameof(Problem))
        });

        // an entry that passed the name rules
        internal static TransferFailure Entry(TransferProblem Problem, string Name) => new TransferFailure(Problem, Problem switch
        {
            TransferProblem.DuplicateName => $"This settings package holds {Name} more than once (or two names that differ only in upper and lower case), so none of it can be read.",
            TransferProblem.EntryTooLarge => $"{Name} in this settings package is larger than {Limit(TransferFormat.MaxTextBytes)} bytes, more than Campertron reads, so none of it can be read.",
            _ => throw new ArgumentException("Not an entry's problem.", nameof(Problem))
        }, Name);

        internal static TransferFailure Secret(TransferProblem Problem, TransferSecretKind Secret) => new TransferFailure(Problem, Problem switch
        {
            TransferProblem.SecretUnusable => $"{Capitalized(SecretWords(Secret))} in this settings package can't be used (a secret is 1 to {Limit(TransferFormat.MaxSecretBytes)} bytes of text on one line), so none of it can be read.",
            TransferProblem.SecretWithoutItsFile => $"This settings package holds {SecretWords(Secret)} without {FileOf(Secret)}, so none of it can be read.",
            _ => throw new ArgumentException("Not a secret's problem.", nameof(Problem))
        }, null, Secret);

        internal static TransferFailure Passphrase(TransferProblem Problem) => new TransferFailure(Problem, Problem switch
        {
            TransferProblem.PassphraseEmpty => "Enter the passphrase.",
            TransferProblem.PassphraseTooShort => $"The passphrase is too short: use at least {TransferPassphrase.MinLength} characters.",
            TransferProblem.PassphraseTooLong => $"The passphrase is too long: use at most {TransferPassphrase.MaxLength} characters.",
            TransferProblem.PassphraseOnlySpaces => "The passphrase can't be only spaces.",
            TransferProblem.PassphraseInvalid => "The passphrase has characters that can't be used; choose another.",
            _ => throw new ArgumentException("Not a passphrase's problem.", nameof(Problem))
        });

        // an export's file, by a name the name rules accepted (a settings file's, or a search file's from the listing)
        internal static TransferFailure ExportFile(TransferProblem Problem, string Name) => new TransferFailure(Problem, Problem switch
        {
            TransferProblem.ExportFileMissing => $"{Name} is not in the settings folder, so it can't be exported.",
            TransferProblem.ExportFileTooLarge => $"{Name} is larger than {Limit(TransferFormat.MaxTextBytes)} bytes, so it can't be exported.",
            TransferProblem.ExportFileUnreadable => $"{Name} can't be read, so it can't be exported.",
            TransferProblem.ExportFileRefused => $"{Name} has settings Campertron can't read, so it can't be exported.",
            TransferProblem.ExportFileNotEditable => $"Campertron can't leave this computer's own settings out of {Name} without changing the rest of it, so it can't be exported.",
            TransferProblem.ExportFileHoldsSecret => $"{Name} holds its {SecretsInExport(Name)} outside that setting too (for example in a comment), so it can't be exported.",
            TransferProblem.DuplicateName => $"{Name} is chosen more than once (or with a name that differs only in upper and lower case).",
            _ => throw new ArgumentException("Not an export file's problem.", nameof(Problem))
        }, Name);

        // an export's choice of a secret that can't be made: why it is disabled, or why the export stopped
        internal static TransferFailure ExportSecret(TransferProblem Problem, TransferSecretKind Secret, string? Reason = null) => new TransferFailure(Problem, Problem switch
        {
            TransferProblem.ExportSecretWithoutFile => $"{Capitalized(SecretWords(Secret))} can be exported only with {FileOf(Secret)}.",
            TransferProblem.ExportSecretNotConfigured => Secret switch
            {
                TransferSecretKind.SmtpPassword => "There is no SMTP password in Email.yaml or in a password file to export.",
                TransferSecretKind.NtfyToken => "There is no ntfy access token file to export.",
                TransferSecretKind.PushoverToken => "There is no Pushover application token in Pushover.yaml or in a file to export.",
                TransferSecretKind.PushoverUser => "There is no Pushover user key in Pushover.yaml or in a file to export.",
                TransferSecretKind.OpenClawToken => "There is no OpenClaw hook token in OpenClaw.yaml or in a file to export.",
                TransferSecretKind.WebhookUrl => "There is no webhook address in Webhook.yaml to export.",
                TransferSecretKind.WebhookToken => "There is no webhook token in Webhook.yaml or in a file to export.",
                _ => "There is no ntfy topic in Ntfy.yaml to export."
            },
            TransferProblem.ExportSecretFromEnvironment => $"{Capitalized(SecretWords(Secret))} comes only from the environment variable {VariableOf(Secret)}, which Campertron never exports; set it on the other computer too.",
            TransferProblem.ExportSecretFileUnusable => $"{Capitalized(SecretWords(Secret))} can't be exported: the file that holds it can't be used ({Reason ?? "it can't be read"}).",
            TransferProblem.ExportSecretUnusable when TransferFormat.CredentialOf(Secret) != null => $"{Capitalized(SecretWords(Secret))} can't be exported: it is not {CredentialForm}.",
            TransferProblem.ExportSecretUnusable when Reason != null => $"{Capitalized(SecretWords(Secret))} can't be exported: {Reason}.",
            TransferProblem.ExportSecretUnusable => $"{Capitalized(SecretWords(Secret))} can't be exported: a secret is 1 to {Limit(TransferFormat.MaxSecretBytes)} bytes of text on one line.",
            _ => throw new ArgumentException("Not an export secret's problem.", nameof(Problem))
        }, null, Secret);

        internal static TransferFailure Export(TransferProblem Problem) => new TransferFailure(Problem, Problem switch
        {
            TransferProblem.ExportNothingChosen => "Choose at least one settings or search file to export.",
            TransferProblem.ExportTooLarge => $"The chosen files would make a package larger than {Limit(TransferFormat.MaxPackageBytes)} bytes; choose fewer files.",
            TransferProblem.ExportTooManyEntries => $"The chosen files and secrets are more than the {TransferFormat.MaxEntries} a package holds; choose fewer files.",
            TransferProblem.NameRefused => "A chosen search file's name is not one Campertron accepts, so it can't be exported.",
            _ => throw new ArgumentException("Not an export's problem.", nameof(Problem))
        });

        // a secret file's problem, by its kind only (never the path)
        internal static string SecretFileReason(SecretFileProblem Problem) => Problem switch
        {
            SecretFileProblem.PathEmpty => "its path is empty",
            SecretFileProblem.PathNotAbsolute => "its path is not a full path",
            SecretFileProblem.Missing => "it does not exist",
            SecretFileProblem.IsFolder => "it is a folder",
            SecretFileProblem.NotReadable => "it can't be read",
            SecretFileProblem.Empty => "it is empty",
            SecretFileProblem.TooLarge => $"it is larger than {Limit(SecretFile.MaxFileBytes)} bytes",
            SecretFileProblem.HasByteOrderMark => "it starts with a byte-order mark",
            SecretFileProblem.NotUtf8 => "it is not UTF-8 text",
            SecretFileProblem.HasNul => "it holds a NUL character",
            SecretFileProblem.OnlyLineBreak => "it holds only a line break",
            _ => "it holds more than one line"
        };

        // a token holds characters an HTTP header can't carry (NtfyToken.IsValidToken, BearerTokens.IsValid)
        internal const string TokenCharactersReason = "it holds characters a token can't have";
        // the webhook's address is none (WebhookEndpoint.TryAddress)
        internal const string AddressReason = "it is not an address Campertron can send to";
        // Pushover's form of both of its credentials (PushoverCredentials.IsValid)
        internal const string CredentialForm = "30 letters and digits, as Pushover's are";
        internal const string CredentialFormReason = "what it holds is not " + CredentialForm;
    }
}
