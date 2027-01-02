using System.Net.Mail;
using CampertronLibrary.function.RecDotOrg.data;
using static ConsoleConfig;

namespace CampertronLibrary.function.Base
{
    // the notification providers of the unattended monitoring (decision D67; Pushover since v0.7.1's PR 3, D202; OpenClaw and the
    // webhook since v0.7.2, D211)
    internal enum NotificationProvider
    {
        Email,
        Ntfy,
        Pushover,
        OpenClaw,
        Webhook
    }

    // The unattended monitoring and its providers (decision D67, business-rules §28): one definition for the start, the
    // checks and the history. Since v0.7.1's PR 2 (D202) the providers are one ordered list, Senders (email, ntfy,
    // Pushover, OpenClaw, then the webhook), and the rules below are written once, for each of them.
    // - The monitoring is outputTo: Email (email, plus ntfy when Ntfy.yaml enables it), outputTo: Ntfy (ntfy only) or, since
    //   v0.7.1's PR 3, outputTo: Notifications (each provider whose own file has enabled: true). The first two never use
    //   Pushover, OpenClaw or the webhook, whatever their files say.
    // - Email is enabled by outputTo: Email, and with Notifications by Email.yaml's enabled: true; ntfy by Ntfy.yaml's in
    //   every monitoring mode; the others by their files' with Notifications only. An enabled provider must be usable: its
    //   settings and secret are checked at the start, which stops with one error and exit code 1 otherwise; with outputTo:
    //   Ntfy and ntfy not enabled, or Notifications and nothing enabled, the start stops too (no provider). A provider is
    //   never silently ignored, and nothing is sent to test it.
    // - One check, one result set: each search's stream (the same search, the same openings) goes to every enabled
    //   provider: email as before (one email per search, D57), ntfy for each search with an opening. Openings are recorded in
    //   Camp.History once any enabled provider delivered them (the maintainer's decision of 2026-11-22): no duplicates and no
    //   resend storm; a provider that failed misses those openings; when every provider fails nothing is recorded and
    //   everything comes again (D36). Since v0.7.2's PR 2 (D212) a failed send never ends the monitoring: what follows one,
    //   the waits and the words, is NotificationDelivery's, written once for every provider.
    //
    // Since the monitoring service (D90) a check's deliveries announce themselves through a DeliveryOutput: the console's
    // lines (DeliveryOutput.Console, what they always wrote) or the service's events.
    internal sealed class DeliveryOutput
    {
        internal DeliveryOutput(Func<DateTime> Now, Action<NotificationSender, string, int> Sent)
        {
            this.Now = Now;
            this.Sent = Sent;
        }
        // the time a results email carries, asked once per email when it is composed
        internal Func<DateTime> Now { get; }
        // a provider sent a search's notification: the search's name and how many openings it showed
        internal Action<NotificationSender, string, int> Sent { get; }

        // the console: its clock and its timestamped lines
        internal static DeliveryOutput Console => new DeliveryOutput(ConsoleUi.Now, (Sender, Name, Openings) => ConsoleUi.LoopLine(Sender.SentText(Name, Openings)));
    }

    internal static class Notifications
    {
        internal static bool IsMonitoring(OutputType? OutputTo) => OutputTypes.IsMonitoring(OutputTo);

        internal static bool EmailEnabled(CampertronInternalConfig? Config) => EmailRequired(Config)
            || Config?.GeneralConfig?.OutputTo == OutputType.Notifications && Config.EmailConfig?.Enabled == true;

        internal static bool EmailRequired(CampertronInternalConfig? Config) => Config?.GeneralConfig?.OutputTo == OutputType.Email;

        internal static bool NtfyEnabled(CampertronInternalConfig? Config) => IsMonitoring(Config?.GeneralConfig?.OutputTo) && Config?.NtfyConfig?.Enabled == true;

        // outputTo: Ntfy needs ntfy (Ntfy.yaml with enabled: true); outputTo: Email has email
        internal static bool NtfyRequired(CampertronInternalConfig? Config) => Config?.GeneralConfig?.OutputTo == OutputType.Ntfy;

        internal static bool PushoverEnabled(CampertronInternalConfig? Config) => Config?.GeneralConfig?.OutputTo == OutputType.Notifications && Config.PushoverConfig?.Enabled == true;

        internal static bool OpenClawEnabled(CampertronInternalConfig? Config) => Config?.GeneralConfig?.OutputTo == OutputType.Notifications && Config.OpenClawConfig?.Enabled == true;

        internal static bool WebhookEnabled(CampertronInternalConfig? Config) => Config?.GeneralConfig?.OutputTo == OutputType.Notifications && Config.WebhookConfig?.Enabled == true;

        // the mode's name in its messages: "email mode" (outputTo: Email, with or without ntfy), "ntfy mode" or, with
        // outputTo: Notifications, "the monitoring"
        internal static string ModeName(CampertronInternalConfig? Config) => Config?.GeneralConfig?.OutputTo switch
        {
            OutputType.Ntfy => "ntfy mode",
            OutputType.Notifications => "the monitoring",
            _ => "email mode"
        };

        // outputTo: Notifications with nothing turned on: the start's refusal. A search in the place of a provider's settings
        // (ConfigFiles.KindOf) is said, for its user may take the file for them
        internal static List<string> NoProviderProblem(string? ConfigPath)
        {
            var Lines = new List<string>
            {
                "the monitoring can't start: " + ConfigValidation.NoProviderMessage,
                ConfigValidation.NoProviderFix
            };
            Lines.AddRange(ConfigPath == null ? new List<string>() : ConfigFiles.TakenNames(ConfigPath));
            Lines.Add("Nothing was searched or sent.");
            return Lines;
        }

        // the start line's output, a monitoring's providers: "Email", "Email and ntfy" or "Ntfy", or with Notifications those
        // that are on, such as "Email, ntfy and Pushover"
        internal static string OutputText(CampertronInternalConfig? Config)
        {
            string Text = Listed(Senders.Where(S => S.Used(Config)).Select(S => S.Name));
            return Text.Length == 0 ? Text : char.ToUpperInvariant(Text[0]) + Text.Substring(1);
        }

        // publishes one ntfy message, or throws; replaceable so tests can record the messages and make a publish fail
        // without a network (the production publish is NtfyPublisher's)
        internal static Action<NtfyConfig, NtfyMessage> PublishNtfy { get; set; } = (Ntfy, Message) => NtfyPublisher.Publish(Ntfy, Message);
        // the same for Pushover (PushoverPublisher's)
        internal static Action<PushoverConfig, OpeningsMessage> PublishPushover { get; set; } = (Pushover, Message) => PushoverPublisher.Publish(Pushover, Message);
        // the same for OpenClaw (OpenClawPublisher's)
        internal static Action<OpenClawConfig, OpenClawMessage> PublishOpenClaw { get; set; } = (OpenClaw, Message) => OpenClawPublisher.Publish(OpenClaw, Message);
        // the same for the webhook (WebhookPublisher's)
        internal static Action<WebhookConfig, WebhookMessage> PublishWebhook { get; set; } = (Webhook, Message) => WebhookPublisher.Publish(Webhook, Message);

        // ---- the providers, in sending order ----

        // replaceable so tests can run the monitoring with a provider of their own; a host never sets it
        internal static IReadOnlyList<NotificationSender> Senders { get; set; } = new[]
        {
            new NotificationSender
            {
                Provider = NotificationProvider.Email,
                Name = "Email",
                One = "email",
                Many = "emails",
                Enabled = EmailEnabled,
                Required = EmailRequired,
                CheckSettings = Load.CheckEmailOutputSettings,
                SecretProblem = Load.SmtpPasswordStartProblem,
                SecretRefused = MonitoringStartProblem.SmtpPassword,
                KnownSecrets = Config => SmtpPassword.KnownSecrets(Config?.EmailConfig),
                DropSecrets = Config =>
                {
                    if (Config.EmailConfig != null)
                    {
                        Config.EmailConfig.ResolvedPassword = null;
                        Config.EmailConfig.SmtpPassword = null;
                    }
                },
                //every search of a check that has news has its email (D57), composed and sent together
                Notifies = Search => true,
                Prepare = (Config, Search, Now, DeliveryId) => () =>
                {
                    ConsoleConfigItem Sent = CampsiteConfig.SendSearchEmail(Search.Values ?? new List<ConsoleConfigValue>(), Config.EmailConfig!, Config.CachePath, Now);
                    return (ConsoleResults.SearchName(Sent), ConsoleResults.Openings(Sent));
                },
                DeliveredOnceAnnounced = true,
                Describe = (Error, Config) => EmailFailure(Error, Config?.EmailConfig),
                //552 and 554: the message itself (its size, its content), as far as SMTP tells
                RefusesMessage = Error => SmtpCode(Error) is 552 or 554,
                DeliveredToSome = (Config, Error) => EmailRefused(Error) is int Refused && Refused < Recipients(Config.EmailConfig),
                SentEvent = MonitoringEventKind.EmailSent,
                SentText = CampsiteConfig.EmailSentText
            },
            new NotificationSender
            {
                Provider = NotificationProvider.Ntfy,
                Name = "ntfy",
                One = "ntfy notification",
                Many = "ntfy notifications",
                Enabled = NtfyEnabled,
                Required = NtfyRequired,
                CheckSettings = Load.CheckNtfyOutputSettings,
                SecretProblem = Load.NtfyTokenStartProblem,
                SecretRefused = MonitoringStartProblem.NtfyToken,
                KnownSecrets = Config => NtfyToken.KnownSecrets(Config?.NtfyConfig),
                DropSecrets = Config =>
                {
                    if (Config.NtfyConfig != null)
                    {
                        Config.NtfyConfig.ResolvedToken = null;
                    }
                },
                //ntfy is told only about openings
                Notifies = Search => ConsoleResults.Openings(Search) > 0,
                Prepare = (Config, Search, Now, DeliveryId) => NtfyMessages.Build(Search) is NtfyMessage Message
                    ? () =>
                    {
                        PublishNtfy(Config.NtfyConfig!, Message);
                        return (ConsoleResults.SearchName(Search), Message.Openings);
                    }
                    : null,
                Describe = (Error, Config) => NtfyFailureOf(Error),
                RefusesMessage = Error => Chain(Error).OfType<NtfyException>().FirstOrDefault() is NtfyException Ntfy
                    && (Ntfy.Failure == NtfyFailure.TooLarge || Ntfy.Failure == NtfyFailure.ClientError && Ntfy.Status is 400 or 422),
                SentEvent = MonitoringEventKind.NtfySent,
                SentText = CampsiteConfig.NtfySentText
            },
            new NotificationSender
            {
                Provider = NotificationProvider.Pushover,
                Name = "Pushover",
                One = "Pushover notification",
                Many = "Pushover notifications",
                Enabled = PushoverEnabled,
                //outputTo: Notifications needs no one provider, only that one is on (MonitoringService.StartRun)
                Required = Config => false,
                CheckSettings = Load.CheckPushoverOutputSettings,
                SecretProblem = Load.PushoverCredentialStartProblem,
                SecretRefused = MonitoringStartProblem.PushoverCredential,
                KnownSecrets = Config => PushoverCredentials.KnownSecrets(Config?.PushoverConfig),
                DropSecrets = Config => PushoverCredentials.Drop(Config.PushoverConfig),
                //as ntfy: told only about openings
                Notifies = Search => ConsoleResults.Openings(Search) > 0,
                Prepare = (Config, Search, Now, DeliveryId) => PushoverMessages.Build(Search) is OpeningsMessage Message
                    ? () =>
                    {
                        PublishPushover(Config.PushoverConfig!, Message);
                        return (ConsoleResults.SearchName(Search), Message.Openings);
                    }
                    : null,
                Describe = (Error, Config) => PushoverFailureOf(Error),
                //Pushover answers any other refusal alike, whether a credential or the message is wrong
                RefusesMessage = Error => Chain(Error).OfType<PushoverException>().FirstOrDefault()?.Status == 413,
                SentEvent = MonitoringEventKind.PushoverSent,
                SentText = CampsiteConfig.PushoverSentText
            },
            new NotificationSender
            {
                Provider = NotificationProvider.OpenClaw,
                Name = "OpenClaw",
                One = "OpenClaw notification",
                Many = "OpenClaw notifications",
                Enabled = OpenClawEnabled,
                Required = Config => false,
                CheckSettings = Load.CheckOpenClawOutputSettings,
                SecretProblem = Load.OpenClawTokenStartProblem,
                SecretRefused = MonitoringStartProblem.OpenClawToken,
                KnownSecrets = Config => BearerTokens.KnownSecrets(Config?.OpenClawConfig),
                DropSecrets = Config => BearerTokens.Drop(Config.OpenClawConfig),
                //as ntfy: told only about openings
                Notifies = Search => ConsoleResults.Openings(Search) > 0,
                Prepare = (Config, Search, Now, DeliveryId) => OpenClawMessages.Build(Search, Config.OpenClawConfig!.Mode, DeliveryId) is OpenClawMessage Message
                    ? () =>
                    {
                        PublishOpenClaw(Config.OpenClawConfig!, Message);
                        return (ConsoleResults.SearchName(Search), Message.Openings);
                    }
                    : null,
                Describe = (Error, Config) => OpenClawFailureOf(Error),
                //400, 413 and 422: the message or the agent asked for, never the token, which has its own status
                RefusesMessage = Error => Chain(Error).OfType<OpenClawException>().FirstOrDefault()?.Failure == OpenClawFailure.Refused,
                SentEvent = MonitoringEventKind.OpenClawSent,
                SentText = CampsiteConfig.OpenClawSentText
            },
            new NotificationSender
            {
                Provider = NotificationProvider.Webhook,
                Name = "webhook",
                Subject = "The webhook",
                One = "webhook notification",
                Many = "webhook notifications",
                Enabled = WebhookEnabled,
                Required = Config => false,
                CheckSettings = Load.CheckWebhookOutputSettings,
                SecretProblem = Load.WebhookTokenStartProblem,
                SecretRefused = MonitoringStartProblem.WebhookToken,
                //the address too: many receivers put their key in it
                KnownSecrets = Config => BearerTokens.KnownSecrets(Config?.WebhookConfig).Concat(WebhookEndpoint.Secrets(Config?.WebhookConfig?.Url)).ToList(),
                DropSecrets = Config =>
                {
                    BearerTokens.Drop(Config.WebhookConfig);
                    if (Config.WebhookConfig != null)
                    {
                        Config.WebhookConfig.Url = null;
                    }
                },
                //as ntfy: told only about openings
                Notifies = Search => ConsoleResults.Openings(Search) > 0,
                Prepare = (Config, Search, Now, DeliveryId) => WebhookMessages.Build(Search, DeliveryId) is WebhookMessage Message
                    ? () =>
                    {
                        PublishWebhook(Config.WebhookConfig!, Message);
                        return (ConsoleResults.SearchName(Search), Message.Openings);
                    }
                    : null,
                Describe = (Error, Config) => WebhookFailureOf(Error),
                //400, 413 and 422: this one message, as far as a status tells
                RefusesMessage = Error => Chain(Error).OfType<WebhookException>().FirstOrDefault()?.Failure == WebhookFailure.Refused,
                SentEvent = MonitoringEventKind.WebhookSent,
                SentText = CampsiteConfig.WebhookSentText
            }
        };

        internal static NotificationSender Of(NotificationProvider Provider) => Senders.First(S => S.Provider == Provider);

        // the provider whose sent notification this event announces, or null for any other event
        internal static NotificationSender? AnnouncedBy(MonitoringEventKind Kind) => Senders.FirstOrDefault(S => S.SentEvent == Kind);

        // the secrets this process knows for the settings' providers, to remove from a failure's report
        internal static List<string> KnownSecrets(CampertronInternalConfig? Config) => Senders.SelectMany(S => S.KnownSecrets(Config)).ToList();

        // "a", "a and b" or "a, b and c"
        internal static string Listed(IEnumerable<string> Parts)
        {
            List<string> All = Parts.ToList();
            return All.Count < 2 ? string.Concat(All) : string.Join(", ", All.Take(All.Count - 1)) + " and " + All[All.Count - 1];
        }

        // ---- a check's notifications ----

        // how many messages a check that has news sends: one email per search, one message of each other provider per search with an
        // opening
        internal static NotificationCounts Planned(CampertronInternalConfig Config, IEnumerable<ConsoleConfigItem> Searches)
        {
            List<ConsoleConfigItem> All = Searches.ToList();
            return Senders.Where(S => S.Enabled(Config)).Aggregate(NotificationCounts.None, (Counts, Sender) => Counts.With(Sender.Provider, All.Count(Sender.Notifies)));
        }

        // ---- a send that failed: each provider's own words ----

        internal static List<Exception> Chain(Exception? Error)
        {
            var All = new List<Exception>();
            for (Exception? Next = Error; Next != null; Next = Next.InnerException)
            {
                All.Add(Next);
            }
            return All;
        }

        internal static Exception Unwrap(Exception Error)
        {
            Exception Shown = Error;
            while ((Shown is AggregateException || Shown is System.Reflection.TargetInvocationException) && Shown.InnerException != null)
            {
                Shown = Shown.InnerException;
            }
            return Shown;
        }

        // the words of the provider whose failure this is, or null when it is no send's
        internal static IReadOnlyList<string>? DescribeFailure(Exception Error, CampertronInternalConfig? Config) =>
            Senders.Select(S => S.Describe(Error, Config)).FirstOrDefault(L => L != null);

        private static IReadOnlyList<string>? EmailFailure(Exception Error, EmailConfig? Email)
        {
            if (Chain(Error).OfType<SmtpPasswordException>().FirstOrDefault() is SmtpPasswordException Password)
            {
                return Prefixed("the email could not be sent: ", SmtpPassword.Describe(Password.Result));
            }
            if (EmailRefused(Error) is int Refused && Refused < Recipients(Email))
            {
                return new[]
                {
                    "the email did not reach " + ConsoleUi.Count(Refused, "recipient", "recipients") + " of " + Recipients(Email).ToString(System.Globalization.CultureInfo.InvariantCulture)
                        + ": " + TestNotification.DescribeSmtpFailure(Error),
                    "Check sendToAddressList in " + ConfigFiles.EmailFileName + ". It was sent to the others, so its openings count as notified."
                };
            }
            return Chain(Error).Any(E => E is SmtpException)
                ? new[] { "the email could not be sent: " + TestNotification.DescribeSmtpFailure(Error), TestNotification.SmtpCheck(Error, Email) } : null;
        }

        // the SMTP status that says most: the innermost one that is not GeneralFailure
        private static int? SmtpCode(Exception Error) =>
            (int?)Chain(Error).OfType<SmtpException>().LastOrDefault(E => E.StatusCode != SmtpStatusCode.GeneralFailure)?.StatusCode;

        // how many recipients the server refused, or null when the failure is no recipient's. SmtpClient sends the message to
        // the others first and then throws; it sends nothing only when every one was refused
        private static int? EmailRefused(Exception Error) => Unwrap(Error) switch
        {
            SmtpFailedRecipientsException Several => Several.InnerExceptions.Length,
            SmtpFailedRecipientException => 1,
            _ => null
        };

        // how many addresses an email goes to: an entry of sendToAddressList can hold several, separated by commas, and the
        // server answers for each address (v0.7.2's readiness, §IU)
        internal static int Recipients(EmailConfig? Email) => Email?.SendToAddressList?.Sum(Entry => ConfigValidation.RecipientAddresses(Entry)?.Count ?? 1) ?? 0;

        private static IReadOnlyList<string>? NtfyFailureOf(Exception Error)
        {
            if (Chain(Error).OfType<NtfyException>().FirstOrDefault() is NtfyException Ntfy)
            {
                return NtfyPublisher.Describe(Ntfy.Failure, Ntfy.Status, Ntfy.TimeoutSeconds, Ntfy.ExceptionType);
            }
            return Chain(Error).OfType<NtfyTokenException>().FirstOrDefault() is NtfyTokenException Token
                ? Prefixed("the ntfy notification could not be sent: ", NtfyToken.Describe(Token.Result)) : null;
        }

        private static IReadOnlyList<string>? PushoverFailureOf(Exception Error)
        {
            if (Chain(Error).OfType<PushoverException>().FirstOrDefault() is PushoverException Pushover)
            {
                return PushoverPublisher.Describe(Pushover.Failure, Pushover.Status, Pushover.TimeoutSeconds, Pushover.ExceptionType);
            }
            return Chain(Error).OfType<PushoverCredentialException>().FirstOrDefault() is PushoverCredentialException Credential
                ? Prefixed("the Pushover notification could not be sent: ", PushoverCredentials.Describe(Credential.Result)) : null;
        }

        private static IReadOnlyList<string>? OpenClawFailureOf(Exception Error)
        {
            if (Chain(Error).OfType<OpenClawException>().FirstOrDefault() is OpenClawException OpenClaw)
            {
                return OpenClawPublisher.Describe(OpenClaw.Failure, OpenClaw.Status, OpenClaw.TimeoutSeconds, OpenClaw.ExceptionType);
            }
            return Chain(Error).OfType<BearerTokenException>().FirstOrDefault(T => T.Result.Names == OpenClawPublisher.TokenNames) is BearerTokenException Token
                ? Prefixed("the OpenClaw notification could not be sent: ", BearerTokens.Describe(Token.Result)) : null;
        }

        private static IReadOnlyList<string>? WebhookFailureOf(Exception Error)
        {
            if (Chain(Error).OfType<WebhookException>().FirstOrDefault() is WebhookException Webhook)
            {
                return WebhookPublisher.Describe(Webhook.Failure, Webhook.Status, Webhook.TimeoutSeconds, Webhook.ExceptionType);
            }
            return Chain(Error).OfType<BearerTokenException>().FirstOrDefault(T => T.Result.Names == WebhookPublisher.TokenNames) is BearerTokenException Token
                ? Prefixed("the webhook notification could not be sent: ", BearerTokens.Describe(Token.Result)) : null;
        }

        private static IReadOnlyList<string> Prefixed(string Prefix, IReadOnlyList<string> Lines) => Lines.Select((L, i) => i == 0 ? Prefix + L : L).ToList();
    }
}
