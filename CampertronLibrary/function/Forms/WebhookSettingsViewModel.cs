using CampertronLibrary.function.Base;
using System.Globalization;

namespace CampertronLibrary.function.Forms
{
    // Webhook.yaml in Settings > Campertron (v0.7.2's PR 5, D211, D214; business-rules-settings §58), beside what every provider's
    // form has (ProviderSettingsViewModel): the address, an optional token and the time limit. The token is write-only. The address
    // works like a password at many receivers, so it is treated as ntfy's topic is: shown in its own box, which the user needs to
    // read and correct it, at a terminal only when asked, and in no message. The monitoring and the test use the file as it is saved.
    public sealed class WebhookSettingsViewModel : ProviderSettingsViewModel<WebhookConfig>
    {
        internal WebhookSettingsViewModel(ConfigEditSession<WebhookConfig> Session)
            : base(Session, NotificationProvider.Webhook, "webhook", "_Enabled: send new openings to the webhook", "the webhook's address", "the webhook")
        {
            Url = new TextSettingField("url", "_Address",
                "The webhook's whole address, as the program that receives it gives it, such as https://automation.example.net/webhook/campsites: http or https, with its path and, if it has one, its query, without a user name or password. In a container, 127.0.0.1 is the container itself. Many addresses hold a key, and then anyone who knows the address can use it: it is shown only here, never in a message, the log or a report. With http to another computer, the address, the token and every message cross the network unencrypted.");
            BearerTokenNames Names = WebhookPublisher.TokenNames;
            Token = AddCredential(Names.Noun,
                new TextSettingField(BearerTokens.FileKey, "Token f_ile (recommended, if it needs a token)",
                    "The full path of a file that holds only the webhook token, such as /run/secrets/webhook_token (a Docker secret) or a file only you can read. Campertron reads it when the monitoring starts and for a test notification you ask for, and never shows what it holds. Clear the box to stop using a file."),
                new TextSettingField(BearerTokens.Key, "_Token (plain text, if it needs one)",
                    "Only if the receiver asks for a bearer token. It is stored as plain text in Webhook.yaml and used only when no webhook token file is set and " + Names.Variable + " is not set.", IsSecret: true),
                Names.Variable, () => BearerTokens.VariableIsSet(Names));
            TimeoutSeconds = new TextSettingField("timeoutSeconds", "Ti_meout (seconds)",
                "How long one notification may take, from 1 to 120 seconds; 30 when it is not set.");
            Add(Url);
            Add(Token.File);
            Add(Token.Plain);
            Add(TimeoutSeconds);
            Load();
        }

        public override string Title => "Webhook settings";
        public override string PreviewNote => "Lines starting with - are replaced by the lines starting with +. Nothing else in the file changes, and no other file is written. The webhook token is never shown.";
        public TextSettingField Url { get; }
        public CredentialSettings Token { get; }
        public TextSettingField TimeoutSeconds { get; }
        internal override TextSettingField? OnRequest => Url;
        internal override string OnRequestNoun => "address";

        // what the receiver gets, which its user needs to set it up
        public override string ModeHelp => base.ModeHelp + " Campertron sends one POST with a JSON object, always with the same fields: source, event (openings or test), id, title, message, link, search, openings, and campsites, a list with each open campsite's name, its dates and the link that books it. Any 2xx answer counts as delivered. A service that needs a format of its own, such as Slack or Discord, needs a program between them that translates.";

        public override string SourcesHeading => "Where the monitoring gets the webhook token";
        public override string Sources =>
            "The token is optional: when none of these is set up, the webhook is called without one. Otherwise the monitoring takes it from the first that is set up, and never falls back to the next one, or sends without it, when that one can't be used:\n" +
            "1. Its file, recommended: the token stays out of Webhook.yaml.\n" +
            "2. The environment variable " + WebhookPublisher.EnvironmentVariable + ", set where the monitoring runs; it can't be set here. Whoever can inspect that process, its service manager or its container (for example with docker inspect) may see it.\n" +
            "3. The plain text stored in Webhook.yaml.\n" +
            "Campertron reads it when the monitoring starts and to send a test notification when you ask for one, and never shows it.";

        protected override void Fill()
        {
            base.Fill();
            Url.Fill(Session.Value(Url.Key) as string ?? string.Empty);
            TimeoutSeconds.Fill(Session.Value(TimeoutSeconds.Key) is int Seconds ? Seconds.ToString(CultureInfo.InvariantCulture) : string.Empty);
        }

        protected override void Apply(SettingField Field)
        {
            if (ReferenceEquals(Field, TimeoutSeconds))
            {
                if (Session.State == ConfigEditState.Editable && Session.Conflict == null)
                {
                    ApplySeconds(TimeoutSeconds, WebhookEndpoint.MinTimeoutSeconds, WebhookEndpoint.MaxTimeoutSeconds);
                }
            }
            else
            {
                base.Apply(Field);
            }
        }
    }
}
