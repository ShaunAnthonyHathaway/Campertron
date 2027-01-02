using System.Security.Cryptography;
using System.Text;
using CampertronLibrary.function.Base;

namespace CampertronLibrary.function.Transfer
{
    // The kinds of a settings-transfer package's entries (D132; v0.4.0-settings-transfer.md §Entry kinds): an allow-list.
    // An entry of any other kind makes the whole package refused, never skipped. The values' order is the writer's; Pushover
    // and its two secrets are format 2's (v0.7.1's PR 5), OpenClaw, the webhook and their three secrets format 3's (v0.7.2's
    // PR 6), so an older format's kinds keep their order.
    internal enum TransferEntryKind
    {
        General,
        Email,
        Ntfy,
        Pushover,
        OpenClaw,
        Webhook,
        Search,
        SecretSmtpPassword,
        SecretNtfyToken,
        SecretNtfyTopic,
        SecretPushoverToken,
        SecretPushoverUser,
        SecretOpenClawToken,
        SecretWebhookUrl,
        SecretWebhookToken
    }

    // The secrets a transfer can carry, each only after its own opt-in (D132 points 1 and 6; §Secret classification)
    internal enum TransferSecretKind
    {
        SmtpPassword,
        NtfyToken,
        NtfyTopic,
        PushoverToken,
        PushoverUser,
        OpenClawToken,
        WebhookUrl,
        WebhookToken
    }

    // The formats of the settings-transfer package (v0.4.0's phase 16a; D132; v0.4.0-settings-transfer.md, the design that is the
    // authority for every name and number here). One UTF-8 JSON document, never compressed and never an archive, of a header
    // and entries; names, never paths. The limits are the reader's policy, not the format (§Format versioning).
    //  - Format 1 is v0.4.0's, unchanged: its kinds, its bytes, its reader.
    //  - Format 2 (v0.7.1's PR 5, D205) is format 1 with the notification settings v0.7.1 added: Pushover.yaml and its two
    //    secrets as kinds, the Output Notifications in General.yaml and email's own switch in Email.yaml. The envelope, the
    //    members, the limits, the order of the checks and the cryptography are format 1's.
    //  - Format 3 (v0.7.2's PR 6, D211) is format 2 with the two providers v0.7.2 added: OpenClaw.yaml and Webhook.yaml with
    //    their secrets, as kinds. Nothing else of it is new.
    // A package is written in the oldest format that carries all of it (VersionFor), so a Campertron from v0.4.0 on still
    // reads every package it can understand, and refuses any other as a newer version's.
    internal static class TransferFormat
    {
        internal const int Version = 1;
        internal const int NotificationsVersion = 2;
        internal const int WebhooksVersion = 3;
        // the newest format this Campertron reads and writes
        internal const int NewestVersion = WebhooksVersion;
        // the Campertron that reads a format newer than format 1: what the one who receives such a package needs
        internal static string Needs(int FormatVersion) => FormatVersion >= WebhooksVersion ? "0.7.2" : "0.7.1";

        // the document's members, in the writer's order (§Plain envelope, §Encrypted envelope)
        internal const string VersionMember = "campertronSettingsPackage";
        internal const string ProtectionMember = "protection";
        internal const string ExportedByMember = "exportedBy";
        internal const string PayloadMember = "payload";
        internal const string KdfMember = "kdf";
        internal const string CipherMember = "cipher";
        internal const string CiphertextMember = "ciphertext";
        internal const string TagMember = "tag";
        internal const string EntriesMember = "entries";
        internal const string ManifestMember = "manifestSha256";
        internal const string KindMember = "kind";
        internal const string NameMember = "name";
        internal const string TextMember = "text";
        internal const string Sha256Member = "sha256";
        internal const string IterationsMember = "iterations";
        internal const string SaltMember = "salt";
        internal const string NonceMember = "nonce";

        internal const string ProtectionNone = "none";
        internal const string ProtectionPassphrase = "passphrase";

        // the encrypted envelope's fixed parameters (§Integrity and authenticated encryption): a header that asks for any
        // other value is refused before a key is derived
        internal const string KdfName = "pbkdf2-sha256";
        internal const int Iterations = 600_000;
        internal const string CipherName = "aes-256-gcm";
        internal const int SaltBytes = 16;
        internal const int NonceBytes = 12;
        internal const int TagBytes = 16;
        internal const int KeyBytes = 32;
        // the first line of the associated data
        internal const string AssociatedDataLabel = "campertron-settings-package";

        // §Limits: each enforced before the work it bounds
        internal const int MaxPackageBytes = 1_048_576;
        internal const int MaxEntries = 256;
        internal const int MaxTextBytes = 65_536;
        // a secret is one SecretFile would read, so that a secret an import writes is one the monitoring's start reads
        internal const int MaxSecretBytes = SecretFile.MaxFileBytes;
        internal const int MaxExportedByLength = 64;
        internal const int MaxDepth = 4;

        // the kinds' texts in the package, in the writer's order
        internal static readonly IReadOnlyList<(TransferEntryKind Kind, string Text)> Kinds = new[]
        {
            (TransferEntryKind.General, "general"),
            (TransferEntryKind.Email, "email"),
            (TransferEntryKind.Ntfy, "ntfy"),
            (TransferEntryKind.Pushover, "pushover"),
            (TransferEntryKind.OpenClaw, "openclaw"),
            (TransferEntryKind.Webhook, "webhook"),
            (TransferEntryKind.Search, "search"),
            (TransferEntryKind.SecretSmtpPassword, "secret-smtp-password"),
            (TransferEntryKind.SecretNtfyToken, "secret-ntfy-token"),
            (TransferEntryKind.SecretNtfyTopic, "secret-ntfy-topic"),
            (TransferEntryKind.SecretPushoverToken, "secret-pushover-token"),
            (TransferEntryKind.SecretPushoverUser, "secret-pushover-user"),
            (TransferEntryKind.SecretOpenClawToken, "secret-openclaw-token"),
            (TransferEntryKind.SecretWebhookUrl, "secret-webhook-url"),
            (TransferEntryKind.SecretWebhookToken, "secret-webhook-token")
        };

        // the settings files' kinds, in the writer's order
        internal static readonly IReadOnlyList<TransferEntryKind> SettingsKinds = Kinds.Select(K => K.Kind).Where(K => K != TransferEntryKind.Search && !IsSecret(K)).ToList();

        // the format that introduced a kind: a package of an older format with it is refused as one with an unknown kind,
        // which is what that format's own readers say
        internal static int VersionOf(TransferEntryKind Kind) => Kind switch
        {
            TransferEntryKind.Pushover or TransferEntryKind.SecretPushoverToken or TransferEntryKind.SecretPushoverUser => NotificationsVersion,
            TransferEntryKind.OpenClaw or TransferEntryKind.Webhook or TransferEntryKind.SecretOpenClawToken or TransferEntryKind.SecretWebhookUrl
                or TransferEntryKind.SecretWebhookToken => WebhooksVersion,
            _ => Version
        };

        internal static string KindText(TransferEntryKind Kind) => Kinds.First(K => K.Kind == Kind).Text;

        // the kind of a text in a format, compared exactly; null for any other text
        internal static TransferEntryKind? KindOf(string Text, int FormatVersion = NewestVersion)
        {
            foreach ((TransferEntryKind Kind, string KindText_) in Kinds)
            {
                if (string.Equals(KindText_, Text, StringComparison.Ordinal))
                {
                    return VersionOf(Kind) <= FormatVersion ? Kind : null;
                }
            }
            return null;
        }

        // the one name an entry of a kind has; null for a search, whose name is its file's
        internal static string? FixedName(TransferEntryKind Kind) => Kind switch
        {
            TransferEntryKind.General => ConfigFiles.GeneralFileName,
            TransferEntryKind.Email => ConfigFiles.EmailFileName,
            TransferEntryKind.Ntfy => ConfigFiles.NtfyFileName,
            TransferEntryKind.Pushover => ConfigFiles.PushoverFileName,
            TransferEntryKind.OpenClaw => ConfigFiles.OpenClawFileName,
            TransferEntryKind.Webhook => ConfigFiles.WebhookFileName,
            TransferEntryKind.SecretSmtpPassword => "smtpPassword",
            TransferEntryKind.SecretNtfyToken => "ntfyToken",
            TransferEntryKind.SecretNtfyTopic => "ntfyTopic",
            TransferEntryKind.SecretPushoverToken => "pushoverToken",
            TransferEntryKind.SecretPushoverUser => "pushoverUser",
            TransferEntryKind.SecretOpenClawToken => "openClawToken",
            TransferEntryKind.SecretWebhookUrl => "webhookUrl",
            TransferEntryKind.SecretWebhookToken => "webhookToken",
            _ => null
        };

        internal const string EmailEnabledKey = "enabled";

        // What format 1 does not carry, in words (null: nothing): Pushover's settings, the Output Notifications and email's own
        // switch, on or off (v0.7.1), and OpenClaw's and the webhook's settings (v0.7.2). Campertron until v0.7.0 refuses a file that has one. The one place
        // that decides a package's format (VersionFor), what an interface says about it beforehand, and why an import refuses
        // a format 1 package that has one
        internal static string? NotInFormatOne(TransferEntryKind Kind, string Text) => Kind switch
        {
            TransferEntryKind.General => Output(Text) == OutputType.Notifications ? "the Output Notifications" : null,
            TransferEntryKind.Email => Yaml.TopLevelKeys(Text, out _).Contains(EmailEnabledKey) ? "email's own Enabled setting" : null,
            TransferEntryKind.Pushover => "Pushover's settings",
            TransferEntryKind.OpenClaw => "OpenClaw's settings",
            TransferEntryKind.Webhook => "the webhook's settings",
            _ => null
        };

        // the oldest format that carries an entry: its kind's, and at least format 2 for what of it format 1 does not carry
        internal static int VersionFor(TransferEntryKind Kind, string Text) =>
            Math.Max(VersionOf(Kind), NotInFormatOne(Kind, Text) != null ? NotificationsVersion : Version);

        // the format a package of these entries is written as: the oldest that carries each of them
        internal static int VersionFor(IEnumerable<(TransferEntryKind Kind, string Text)> Entries) =>
            Entries.Select(E => VersionFor(E.Kind, E.Text)).DefaultIfEmpty(Version).Max();

        // General.yaml's outputTo as the loader reads it; null when the loader refuses the text (its caller says that)
        private static OutputType? Output(string Text)
        {
            try
            {
                return Yaml.LoadSettingsText<GeneralConfig>(Text)?.OutputTo;
            }
            catch (Exception ex) when (ex is YamlDotNet.Core.YamlException || ex is Yaml.SettingsLimitException)
            {
                return null;
            }
        }

        internal static bool IsSecret(TransferEntryKind Kind) =>
            Kind is TransferEntryKind.SecretSmtpPassword or TransferEntryKind.SecretNtfyToken or TransferEntryKind.SecretNtfyTopic
                or TransferEntryKind.SecretPushoverToken or TransferEntryKind.SecretPushoverUser
                or TransferEntryKind.SecretOpenClawToken or TransferEntryKind.SecretWebhookUrl or TransferEntryKind.SecretWebhookToken;

        // the settings file a secret belongs to, which must be in the same package
        internal static TransferEntryKind OwnerOf(TransferSecretKind Secret) => Secret switch
        {
            TransferSecretKind.SmtpPassword => TransferEntryKind.Email,
            TransferSecretKind.PushoverToken or TransferSecretKind.PushoverUser => TransferEntryKind.Pushover,
            TransferSecretKind.OpenClawToken => TransferEntryKind.OpenClaw,
            TransferSecretKind.WebhookUrl or TransferSecretKind.WebhookToken => TransferEntryKind.Webhook,
            _ => TransferEntryKind.Ntfy
        };

        // the Pushover credential a secret is; null for the others
        internal static PushoverCredential? CredentialOf(TransferSecretKind Secret) => Secret switch
        {
            TransferSecretKind.PushoverToken => PushoverCredential.AppToken,
            TransferSecretKind.PushoverUser => PushoverCredential.UserKey,
            _ => null
        };

        // the names of the bearer token a secret is (BearerTokens); null for the others
        internal static BearerTokenNames? BearerOf(TransferSecretKind Secret) => Secret switch
        {
            TransferSecretKind.OpenClawToken => OpenClawPublisher.TokenNames,
            TransferSecretKind.WebhookToken => WebhookPublisher.TokenNames,
            _ => null
        };

        // a secret that an import writes into its settings file, where its form shows it, and not into a file of its own: ntfy's
        // topic and the webhook's address
        internal static bool IsInItsSettings(TransferSecretKind Secret) => Secret is TransferSecretKind.NtfyTopic or TransferSecretKind.WebhookUrl;

        internal static TransferEntryKind EntryKindOf(TransferSecretKind Secret) => Secret switch
        {
            TransferSecretKind.SmtpPassword => TransferEntryKind.SecretSmtpPassword,
            TransferSecretKind.NtfyToken => TransferEntryKind.SecretNtfyToken,
            TransferSecretKind.PushoverToken => TransferEntryKind.SecretPushoverToken,
            TransferSecretKind.PushoverUser => TransferEntryKind.SecretPushoverUser,
            TransferSecretKind.OpenClawToken => TransferEntryKind.SecretOpenClawToken,
            TransferSecretKind.WebhookUrl => TransferEntryKind.SecretWebhookUrl,
            TransferSecretKind.WebhookToken => TransferEntryKind.SecretWebhookToken,
            _ => TransferEntryKind.SecretNtfyTopic
        };

        internal static TransferSecretKind SecretOf(TransferEntryKind Kind) => Kind switch
        {
            TransferEntryKind.SecretSmtpPassword => TransferSecretKind.SmtpPassword,
            TransferEntryKind.SecretNtfyToken => TransferSecretKind.NtfyToken,
            TransferEntryKind.SecretNtfyTopic => TransferSecretKind.NtfyTopic,
            TransferEntryKind.SecretPushoverToken => TransferSecretKind.PushoverToken,
            TransferEntryKind.SecretPushoverUser => TransferSecretKind.PushoverUser,
            TransferEntryKind.SecretOpenClawToken => TransferSecretKind.OpenClawToken,
            TransferEntryKind.SecretWebhookUrl => TransferSecretKind.WebhookUrl,
            TransferEntryKind.SecretWebhookToken => TransferSecretKind.WebhookToken,
            _ => throw new ArgumentException("Not a secret's kind.", nameof(Kind))
        };

        // strict UTF-8: invalid text throws instead of becoming U+FFFD; no byte-order mark is added
        internal static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

        // the SHA-256 of a text's UTF-8 bytes as 64 lower-case hexadecimal digits; null for text that is no valid Unicode
        internal static string? Sha256Hex(string Text)
        {
            byte[] Bytes;
            try
            {
                Bytes = StrictUtf8.GetBytes(Text);
            }
            catch (EncoderFallbackException)
            {
                return null;
            }
            return System.Convert.ToHexStringLower(SHA256.HashData(Bytes));
        }

        // the UTF-8 length of a text; null for text that is no valid Unicode
        internal static int? Utf8Length(string Text)
        {
            try
            {
                return StrictUtf8.GetByteCount(Text);
            }
            catch (EncoderFallbackException)
            {
                return null;
            }
        }

        internal static bool IsSha256Hex(string? Text) =>
            Text != null && Text.Length == 64 && Text.All(C => (C >= '0' && C <= '9') || (C >= 'a' && C <= 'f'));

        // §Header fields: 1 to 64 characters, each an ASCII letter, a digit or one of . - +
        internal static bool IsExportedBy(string? Text) =>
            Text != null && Text.Length >= 1 && Text.Length <= MaxExportedByLength
            && Text.All(C => (C >= 'A' && C <= 'Z') || (C >= 'a' && C <= 'z') || (C >= '0' && C <= '9') || C == '.' || C == '-' || C == '+');

        // §Exporting Campertron version: the application's version without its build's commit hash (the part after "+"),
        // as RuntimeInfo reads it; information only, never a reason to accept or refuse a package
        internal static string CurrentExportedBy()
        {
            System.Reflection.Assembly Library = typeof(TransferFormat).Assembly;
            string? Informational = System.Reflection.CustomAttributeExtensions.GetCustomAttribute<System.Reflection.AssemblyInformationalVersionAttribute>(Library)?.InformationalVersion;
            string Version_ = Informational == null ? string.Empty : Informational.Split('+')[0];
            if (IsExportedBy(Version_))
            {
                return Version_;
            }
            Version? Numbers = Library.GetName().Version;
            return Numbers == null ? "0.0.0" : Numbers.Major + "." + Numbers.Minor + "." + Math.Max(0, Numbers.Build);
        }

        // §Integrity and authenticated encryption: the manifest is the SHA-256 of these lines, each ended by a line feed: the
        // format version, the number of entries, then each entry's kind, name and sha256 in the package's order
        internal static string ManifestSha256(int FormatVersion, IReadOnlyList<(string Kind, string Name, string Sha256)> Entries)
        {
            var Lines = new StringBuilder();
            Lines.Append(FormatVersion.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append('\n');
            Lines.Append(Entries.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append('\n');
            foreach ((string Kind, string Name, string Sha256) in Entries)
            {
                Lines.Append(Kind).Append('\n').Append(Name).Append('\n').Append(Sha256).Append('\n');
            }
            return System.Convert.ToHexStringLower(SHA256.HashData(StrictUtf8.GetBytes(Lines.ToString())));
        }

        // standard base64 with padding, read strictly: only that alphabet, and the bytes must encode back to the same text
        // (System.Convert.FromBase64String also accepts white space, which is refused here)
        internal static byte[]? FromBase64Strict(string? Text, int MaxBytes)
        {
            if (string.IsNullOrEmpty(Text) || Text.Length % 4 != 0 || Text.Length / 4 * 3 > MaxBytes + 2)
            {
                return null;
            }
            foreach (char C in Text)
            {
                if (!((C >= 'A' && C <= 'Z') || (C >= 'a' && C <= 'z') || (C >= '0' && C <= '9') || C == '+' || C == '/' || C == '='))
                {
                    return null;
                }
            }
            byte[] Bytes;
            try
            {
                Bytes = System.Convert.FromBase64String(Text);
            }
            catch (FormatException)
            {
                return null;
            }
            return Bytes.Length <= MaxBytes && string.Equals(System.Convert.ToBase64String(Bytes), Text, StringComparison.Ordinal) ? Bytes : null;
        }
    }
}
