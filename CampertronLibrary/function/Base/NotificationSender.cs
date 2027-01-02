using static ConsoleConfig;

namespace CampertronLibrary.function.Base
{
    // One notification provider of the unattended monitoring (v0.7.1's PR 2, D202, business-rules-settings §28): what the
    // start, a check, its events and a failure's report need of it, and nothing more. Notifications.Senders lists them in
    // sending order; everything that has to do something for each provider goes through that list, so a further provider is
    // one more entry, with its own settings and transport, and not another branch in the monitoring. Functions, as the code's
    // other seams: nothing is looked up, loaded or registered at run time.
    internal sealed class NotificationSender
    {
        internal required NotificationProvider Provider { get; init; }
        // how the output's name and a report of several failures name it ("Email", "ntfy")
        internal required string Name { get; init; }
        // the same where it begins a sentence, for a name that is no proper one ("The webhook works again")
        internal string? Subject { get; init; }
        // one of its notifications and several, as a check counts them ("email", "emails")
        internal required string One { get; init; }
        internal required string Many { get; init; }

        // ---- whether it is used ----

        // the settings turn it on
        internal required Func<CampertronInternalConfig?, bool> Enabled { get; init; }
        // outputTo needs it, so its settings must be usable even when they do not turn it on (the start then refuses)
        internal required Func<CampertronInternalConfig?, bool> Required { get; init; }
        internal bool Used(CampertronInternalConfig? Config) => Enabled(Config) || Required(Config);

        // ---- the start (MonitoringService.StartRun) ----

        // its settings can send, or this throws, naming settings and never their values
        internal required Action<CampertronInternalConfig> CheckSettings { get; init; }
        // resolves its secret from its configured source, once, and keeps it for every send of these settings: null, or the
        // start's error (no secret, path or value), and the problem the start is then refused with
        internal required Func<CampertronInternalConfig, List<string>?> SecretProblem { get; init; }
        internal required MonitoringStartProblem SecretRefused { get; init; }
        // the secrets this process knows for it, to remove from a failure's report (nothing is read for it)
        internal required Func<CampertronInternalConfig?, IReadOnlyList<string>> KnownSecrets { get; init; }
        // forgets them, once nothing sends with these settings any more
        internal required Action<CampertronInternalConfig> DropSecrets { get; init; }

        // ---- a check ----

        // whether a search of a check that has news gets a notification of its own
        internal required Func<ConsoleConfigItem, bool> Notifies { get; init; }
        // one search's notification, ready to send, or null when the search has nothing for it. Sending sends it, or throws,
        // and gives what is announced: the search's name and its openings. Email asks the clock when it composes. The last
        // argument is the delivery's ID (NotificationDelivery), for a provider whose receiver can tell a repeat by it
        internal required Func<CampertronInternalConfig, ConsoleConfigItem, Func<DateTime>, string, Func<(string Search, int Openings)>?> Prepare { get; init; }
        // when a sent notification counts as delivered (and the search is recorded in Camp.History): once its announcement
        // went through too (email, since before D67), else as soon as it was sent. It matters only when the announcement
        // itself fails, a log that can't be written for example
        internal bool DeliveredOnceAnnounced { get; init; }

        // ---- a send that failed (v0.7.2's PR 2, D212: it never ends the monitoring) ----

        // what to tell the user, in fixed words: the problem, then what to check. Never a server's text, an exception's
        // message, a secret or an address. Null for a failure that is none of this provider's own kinds
        internal Func<Exception, CampertronInternalConfig?, IReadOnlyList<string>?> Describe { get; init; } = (Error, Config) => null;
        // the receiver refused this one message (its size or its content), so another search's can still be sent. A failure
        // that can't be told apart is the provider's
        internal Func<Exception, bool> RefusesMessage { get; init; } = Error => false;
        // it failed for some of its recipients only and reached the others: it counts as delivered, or a later try would send
        // it to those again and again
        internal Func<CampertronInternalConfig, Exception, bool> DeliveredToSome { get; init; } = (Config, Error) => false;

        internal IReadOnlyList<string> FailureLines(Exception Error, CampertronInternalConfig? Config) => Describe(Error, Config)
            ?? new[] { "the " + One + " could not be sent: an unexpected problem stopped the send (" + Notifications.Unwrap(Error).GetType().Name + ")." };

        // ---- its announcement ----

        // the event that announces it, and its line on the console
        internal required MonitoringEventKind SentEvent { get; init; }
        internal required Func<string, int, string> SentText { get; init; }
    }

    // How many notifications each provider has: what a check sends when it has news, or what it has sent. Nothing in it
    // changes: With gives another one
    internal sealed class NotificationCounts
    {
        internal static readonly NotificationCounts None = new(new Dictionary<NotificationProvider, int>());
        private readonly Dictionary<NotificationProvider, int> Counts;

        private NotificationCounts(Dictionary<NotificationProvider, int> Counts)
        {
            this.Counts = Counts;
        }
        internal static NotificationCounts Of(int Emails, int NtfyMessages) =>
            None.With(NotificationProvider.Email, Emails).With(NotificationProvider.Ntfy, NtfyMessages);

        internal int this[NotificationProvider Provider] => Counts.GetValueOrDefault(Provider);

        internal NotificationCounts With(NotificationProvider Provider, int Count) =>
            new(new Dictionary<NotificationProvider, int>(Counts) { [Provider] = Count });
    }
}
