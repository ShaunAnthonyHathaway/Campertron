using System.Runtime.ExceptionServices;
using CampertronLibrary.function.RecDotOrg.data;
using static ConsoleConfig;

namespace CampertronLibrary.function.Base
{
    // the notification providers of the unattended monitoring (decision D67; Pushover since v0.7.1's PR 3, D202)
    internal enum NotificationProvider
    {
        Email,
        Ntfy,
        Pushover
    }

    // more than one provider failed in one check: each one's failure, in provider order. Its message is fixed text; the
    // failures' own words come from ConsoleUi.DescribeFailure
    internal sealed class NotificationException : Exception
    {
        internal NotificationException(IReadOnlyList<(NotificationProvider Provider, Exception Error)> Failures) : base("the notifications could not be sent.")
        {
            this.Failures = Failures;
        }
        internal IReadOnlyList<(NotificationProvider Provider, Exception Error)> Failures { get; }

        // the report's first line, in every interface: "the notifications could not be sent: both the email and the ntfy
        // notification failed."
        internal string Summary => "the notifications could not be sent: " + (Failures.Count == 2 ? "both " : string.Empty) +
            Notifications.Listed(Failures.Select(F => "the " + Notifications.Of(F.Provider).One)) + " failed.";
    }

    // The unattended monitoring and its providers (decision D67, business-rules §28): one definition for the start, the
    // checks and the history. Since v0.7.1's PR 2 (D202) the providers are one ordered list, Senders (email, ntfy, then
    // Pushover), and the rules below are written once, for each of them.
    // - The monitoring is outputTo: Email (email, plus ntfy when Ntfy.yaml enables it), outputTo: Ntfy (ntfy only) or, since
    //   v0.7.1's PR 3, outputTo: Notifications (each provider whose own file has enabled: true). The first two never use
    //   Pushover, whatever Pushover.yaml says.
    // - Email is enabled by outputTo: Email, and with Notifications by Email.yaml's enabled: true; ntfy by Ntfy.yaml's in
    //   every monitoring mode; Pushover by Pushover.yaml's with Notifications only. An enabled provider must be usable: its
    //   settings and secret are checked at the start, which stops with one error and exit code 1 otherwise; with outputTo:
    //   Ntfy and ntfy not enabled, or Notifications and nothing enabled, the start stops too (no provider). A provider is
    //   never silently ignored, and nothing is sent to test it.
    // - One check, one result set: each search's stream (the same search, the same openings) goes to every enabled
    //   provider: email as before (one email per search, D57), ntfy for each search with an opening. A provider that fails
    //   is not tried again for the rest of that check; the other goes on. Openings are recorded in Camp.History once any
    //   enabled provider delivered them (the maintainer's decision of 2026-11-22): no duplicates and no resend storm; a
    //   provider that failed misses those openings; when every provider fails nothing is recorded and everything comes
    //   again (D36). After the check a failure ends the run with exit code 1, as a failed email always did.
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

        // the mode's name in its messages: "email mode" (outputTo: Email, with or without ntfy), "ntfy mode" or, with
        // outputTo: Notifications, "the monitoring"
        internal static string ModeName(CampertronInternalConfig? Config) => Config?.GeneralConfig?.OutputTo switch
        {
            OutputType.Ntfy => "ntfy mode",
            OutputType.Notifications => "the monitoring",
            _ => "email mode"
        };

        // outputTo: Notifications with nothing turned on: the start's refusal. A search in the place of Pushover's settings
        // (ConfigFiles.KindOf) is said, for its user may take the file for them
        internal static List<string> NoProviderProblem(string? ConfigPath)
        {
            var Lines = new List<string>
            {
                "the monitoring can't start: " + ConfigValidation.NoProviderMessage,
                ConfigValidation.NoProviderFix
            };
            if (ConfigPath != null && ConfigFiles.PushoverNameIsTaken(ConfigPath))
            {
                Lines.Add(ConfigValidation.PushoverNameTakenMessage);
            }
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
                Prepare = (Config, Search, Now) => () =>
                {
                    ConsoleConfigItem Sent = CampsiteConfig.SendSearchEmail(Search.Values ?? new List<ConsoleConfigValue>(), Config.EmailConfig!, Config.CachePath, Now);
                    return (ConsoleResults.SearchName(Sent), ConsoleResults.Openings(Sent));
                },
                DeliveredOnceAnnounced = true,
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
                Prepare = (Config, Search, Now) => NtfyMessages.Build(Search) is NtfyMessage Message
                    ? () =>
                    {
                        PublishNtfy(Config.NtfyConfig!, Message);
                        return (ConsoleResults.SearchName(Search), Message.Openings);
                    }
                    : null,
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
                Prepare = (Config, Search, Now) => PushoverMessages.Build(Search) is OpeningsMessage Message
                    ? () =>
                    {
                        PublishPushover(Config.PushoverConfig!, Message);
                        return (ConsoleResults.SearchName(Search), Message.Openings);
                    }
                    : null,
                SentEvent = MonitoringEventKind.PushoverSent,
                SentText = CampsiteConfig.PushoverSentText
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

        // how many messages a check that has news sends: one email per search, one ntfy or Pushover message per search with an
        // opening
        internal static NotificationCounts Planned(CampertronInternalConfig Config, IEnumerable<ConsoleConfigItem> Searches)
        {
            List<ConsoleConfigItem> All = Searches.ToList();
            return Senders.Where(S => S.Enabled(Config)).Aggregate(NotificationCounts.None, (Counts, Sender) => Counts.With(Sender.Provider, All.Count(Sender.Notifies)));
        }

        // one check's notifications, in the searches' order, each search to each enabled provider in the providers' order.
        // Record is called with a search's stream once any provider delivered it. A provider that failed is not tried again
        // in this check; the others go on. Throws after the check: one provider's failure as it is (a failed email as
        // before), several as a NotificationException
        internal static void Deliver(CampertronInternalConfig Config, GeneralConfig GenConfig, IEnumerable<ConsoleConfigItem> Ordered, ref ConfigType LastConfigType,
            Action<ConsoleConfigItem> Record)
        {
            Deliver(Config, Ordered, Record, DeliveryOutput.Console);
        }
        // the same, announced through Output (the monitoring service's events, or the console's lines)
        internal static void Deliver(CampertronInternalConfig Config, IEnumerable<ConsoleConfigItem> Ordered, Action<ConsoleConfigItem> Record, DeliveryOutput Output)
        {
            List<NotificationSender> Using = Senders.Where(S => S.Enabled(Config)).ToList();
            var Failures = new Exception?[Using.Count];
            foreach (ConsoleConfigItem Search in Ordered)
            {
                bool Delivered = false;
                for (int i = 0; i < Using.Count; i++)
                {
                    if (Failures[i] != null || Using[i].Prepare(Config, Search, Output.Now) is not Func<(string Search, int Openings)> Send)
                    {
                        continue;
                    }
                    try
                    {
                        (string Name, int Openings) = Send();
                        Delivered |= !Using[i].DeliveredOnceAnnounced;
                        Output.Sent(Using[i], Name, Openings);
                        Delivered = true;
                    }
                    catch (Exception ex)
                    {
                        Failures[i] = ex;
                    }
                }
                if (Delivered)
                {
                    Record(Search);
                }
            }
            List<(NotificationProvider Provider, Exception Error)> Failed = Using.Select((Sender, i) => (Sender.Provider, Error: Failures[i]!)).Where(F => F.Error != null).ToList();
            if (Failed.Count > 1)
            {
                throw new NotificationException(Failed);
            }
            if (Failed.Count == 1)
            {
                ExceptionDispatchInfo.Capture(Failed[0].Error).Throw();
            }
        }
    }
}
