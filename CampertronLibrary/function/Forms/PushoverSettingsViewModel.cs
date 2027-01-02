using CampertronLibrary.function.Base;

namespace CampertronLibrary.function.Forms
{
    // Pushover.yaml in Settings > Campertron (v0.7.1's PR 4, D204, business-rules-settings §54): whether Pushover is on and
    // where its two credentials come from. What every provider's form has is ProviderSettingsViewModel's.
    public sealed class PushoverSettingsViewModel : ProviderSettingsViewModel<PushoverConfig>
    {
        internal PushoverSettingsViewModel(ConfigEditSession<PushoverConfig> Session)
            : base(Session, NotificationProvider.Pushover, "Pushover", "_Enabled: send new openings with Pushover", "your Pushover devices")
        {
            AppToken = Credential(PushoverCredential.AppToken, "Application token f_ile (recommended)", "Application _token (plain text)", "/run/secrets/pushover_token",
                "The API token of the application you registered at Pushover (pushover.net), 30 letters and digits. Campertron brings none of its own: each user registers their own application there.");
            UserKey = Credential(PushoverCredential.UserKey, "User key fi_le (recommended)", "User _key (plain text)", "/run/secrets/pushover_user",
                "Your user key, which Pushover shows on its dashboard when you are signed in, or the key of a group, 30 letters and digits.");
            foreach (CredentialSettings Each in Credentials)
            {
                Add(Each.File);
                Add(Each.Plain);
            }
            Load();
        }

        private CredentialSettings Credential(PushoverCredential Which, string FileLabel, string PlainLabel, string FileExample, string What)
        {
            (string Noun, string Variable) = (PushoverCredentials.Noun(Which), PushoverCredentials.Variable(Which));
            return AddCredential(Noun,
                new TextSettingField(PushoverCredentials.FileKey(Which), FileLabel,
                    "The full path of a file that holds only the " + Noun + ", such as " + FileExample + " (a Docker secret) or a file only you can read. Campertron reads it when the monitoring starts and for a test notification you ask for, and never shows what it holds. Clear the box to stop using a file."),
                new TextSettingField(PushoverCredentials.Key(Which), PlainLabel,
                    What + " It is stored as plain text in Pushover.yaml and used only when no " + Noun + " file is set and " + Variable + " is not set.", IsSecret: true),
                Variable, () => PushoverCredentials.VariableIsSet(Which));
        }

        public override string Title => "Pushover settings";
        public override string PreviewNote => "Lines starting with - are replaced by the lines starting with +. Nothing else in the file changes, and no other file is written. The application token and the user key are never shown.";
        public CredentialSettings AppToken { get; }
        public CredentialSettings UserKey { get; }

        // where the monitoring takes each credential from (PushoverCredentials' order)
        public override string SourcesHeading => "Where the monitoring gets the application token and the user key";
        public override string Sources =>
            "The monitoring takes the application token and the user key each from the first of these that is set up for it, and never falls back to the next one when it can't be used:\n" +
            "1. Its file, recommended: the value stays out of Pushover.yaml.\n" +
            "2. Its environment variable, " + PushoverCredentials.AppTokenVariable + " or " + PushoverCredentials.UserKeyVariable + ", set where the monitoring runs; it can't be set here. Whoever can inspect that process, its service manager or its container (for example with docker inspect) may see it.\n" +
            "3. The plain text stored in Pushover.yaml.\n" +
            "Campertron reads them when the monitoring starts and to send a test notification when you ask for one, and never shows them.";
    }
}
