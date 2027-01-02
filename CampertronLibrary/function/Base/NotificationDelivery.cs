using System.Globalization;
using System.Runtime.ExceptionServices;
using CampertronLibrary.function.RecDotOrg.data;
using static ConsoleConfig;

namespace CampertronLibrary.function.Base
{
    // what a check sends now: its searches in sending order, how many notifications each provider has for them, and, when
    // nothing can be sent yet although openings wait, the first time a provider is tried again
    internal sealed record NotificationPlan(IReadOnlyList<ConsoleConfigItem> Order, NotificationCounts Planned, bool Waits, DateTime? NextTry);

    // How one check reaches the searches' openings and what it found already notified, and where a failure and its end are said
    internal sealed class NotificationHistoryAccess
    {
        // how many of a search's openings have no Camp.History marker, judged when it is asked
        internal required Func<ConsoleConfigItem, int> Undelivered { get; init; }
        // records a search's openings, once any provider delivered them
        internal required Action<ConsoleConfigItem> Record { get; init; }
    }

    // The deliveries of one run of the unattended monitoring (v0.7.2's PR 2, D212; business-rules §28): a send that fails never
    // ends the monitoring, whichever provider it is. One object for a run, used by the run's thread alone but for Problems and
    // Undelivered, which any thread reads; kept in memory only, so a Start begins anew.
    //  - In a check each search goes to each enabled provider, in the providers' order, and is recorded once any delivered it.
    //    A provider that failed is not tried again in that check and the others go on.
    //  - A provider that failed is then left out for 1, 2 and 5 minutes, and for 15 each time after that; one delivery ends it.
    //  - A message its receiver refuses (RefusesMessage), or that can't be composed, is that search's alone: the provider goes
    //    on with the other searches, and the search waits the same times for that provider. It is never given up.
    //  - What nobody delivered stays without a marker, so a later check finds it again while it is free. Until none is left a
    //    check sends only the searches that have such an opening, those the last try did not reach first: otherwise email, which
    //    has one for every search of a check with news (D57), would send the empty ones again at every try.
    //  - A failure is said when it begins, when its kind changes and at most once an hour while tries go on failing, and its
    //    end once: never at every check.
    //  - Each delivery of a search by a provider has a random ID (v0.7.2's PR 3), made when it is first tried and kept for its
    //    retries: until any provider delivered the search or its opening is gone, and only while the openings are the same ones
    //    (v0.7.2's readiness, §IU). So a receiver can drop a repeat and loses no opening by it, and a night that closed and
    //    opened again is another delivery.
    // An announcement that fails (a log that can't be written) is no failed send: it ends the monitoring, as before.
    internal sealed class NotificationDelivery
    {
        internal static readonly TimeSpan RemindAfter = TimeSpan.FromHours(1);

        // how long after the n-th failure in a row (from 1) the next try waits
        internal static TimeSpan WaitAfter(int Failures) => TimeSpan.FromMinutes(Failures <= 1 ? 1 : Failures == 2 ? 2 : Failures == 3 ? 5 : 15);

        private sealed class Trouble
        {
            internal NotificationSender Sender = null!;
            // the search whose message is refused, or null: the provider's own failure
            internal string? Search;
            internal DateTime Since;
            internal int Failures;
            internal DateTime From;
            internal DateTime? Until;
            internal IReadOnlyList<string> Lines = Array.Empty<string>();
            internal DateTime SaidAt;

            // a clock that was set back never makes a wait longer
            internal bool Waits(DateTime Now) => Until is DateTime End && Now < End && Now >= From;
        }

        private readonly Func<DateTime> _Now;
        private readonly Action<string> _Failed;
        private readonly Action<string> _WorksAgain;
        private readonly Dictionary<(NotificationProvider Provider, object? Search), Trouble> _Troubles = new();
        private readonly HashSet<object> _NotReached = new();
        private readonly Dictionary<(NotificationProvider Provider, object Search), (string Id, HashSet<(DateTime Date, string? CampsiteID)> Openings)> _DeliveryIds = new();
        private bool _Retrying;
        private IReadOnlyList<MonitoringSendProblem> _Problems = Array.Empty<MonitoringSendProblem>();
        private int _Undelivered;
        // what the host could not say: it ends the monitoring once the check's deliveries are recorded
        private ExceptionDispatchInfo? _Unsaid;

        // Failed: a failure to say now (a warning's text); WorksAgain: its end
        internal NotificationDelivery(Func<DateTime> Now, Action<string>? Failed = null, Action<string>? WorksAgain = null)
        {
            _Now = Now;
            _Failed = Failed ?? (Text => { });
            _WorksAgain = WorksAgain ?? (Text => { });
        }

        // what fails now, for a status; and how many openings the last check left without a delivery
        internal IReadOnlyList<MonitoringSendProblem> Problems => Volatile.Read(ref _Problems);
        internal int Undelivered => Volatile.Read(ref _Undelivered);

        // a search is the same at every check by its loaded settings, which a run keeps; its name when it has none
        private static object KeyOf(ConsoleConfigItem Search) => (object?)Search.Source ?? Search.Name ?? string.Empty;

        internal static string NewDeliveryId() => System.Security.Cryptography.RandomNumberGenerator.GetHexString(32, true);

        private string DeliveryIdOf(NotificationSender Sender, ConsoleConfigItem Search)
        {
            (NotificationProvider, object) Key = (Sender.Provider, KeyOf(Search));
            HashSet<(DateTime Date, string? CampsiteID)> Openings = Load.OpeningsOf(Search.Values).ToHashSet();
            if (!_DeliveryIds.TryGetValue(Key, out (string Id, HashSet<(DateTime Date, string? CampsiteID)> Openings) Known) || !Known.Openings.SetEquals(Openings))
            {
                _DeliveryIds[Key] = Known = (NewDeliveryId(), Openings);
            }
            return Known.Id;
        }

        private void EndDeliveries(Func<object, bool> Ended)
        {
            foreach ((NotificationProvider, object) Key in _DeliveryIds.Keys.Where(K => Ended(K.Search)).ToList())
            {
                _DeliveryIds.Remove(Key);
            }
        }

        // the check found nothing that is not notified: nothing waits any more
        internal void NothingToSend()
        {
            _Retrying = false;
            _NotReached.Clear();
            Forget(new HashSet<object>());
            Volatile.Write(ref _Undelivered, 0);
        }

        // what this check sends. Ordered: its searches by name
        internal NotificationPlan Plan(CampertronInternalConfig Config, IReadOnlyList<ConsoleConfigItem> Ordered, NotificationHistoryAccess History)
        {
            DateTime Now = _Now();
            Dictionary<ConsoleConfigItem, int> Left = Ordered.ToDictionary(S => S, History.Undelivered, ReferenceEqualityComparer.Instance as IEqualityComparer<ConsoleConfigItem>);
            Volatile.Write(ref _Undelivered, Left.Values.Sum());
            Forget(Left.Where(S => S.Value > 0).Select(S => KeyOf(S.Key)).ToHashSet());
            List<ConsoleConfigItem> Order = Ordered.ToList();
            if (_Retrying)
            {
                Order = Order.Where(S => Left[S] > 0).OrderBy(S => _NotReached.Contains(KeyOf(S)) ? 0 : 1).ToList();
            }
            NotificationCounts Planned = NotificationCounts.None;
            DateTime? NextTry = null;
            foreach (NotificationSender Sender in Notifications.Senders.Where(S => S.Enabled(Config)))
            {
                int Count = 0;
                foreach (ConsoleConfigItem Search in Order.Where(Sender.Notifies))
                {
                    DateTime? Free = FreeAt(Sender, Search, Now);
                    if (Free == null)
                    {
                        Count++;
                    }
                    else if (Left[Search] > 0 && (NextTry == null || Free < NextTry))
                    {
                        NextTry = Free;
                    }
                }
                Planned = Planned.With(Sender.Provider, Count);
            }
            bool Sends = Notifications.Senders.Any(S => Planned[S.Provider] > 0);
            return new NotificationPlan(Order, Planned, !Sends && NextTry != null, Sends ? null : NextTry);
        }

        // when a provider may send a search again, or null: now
        private DateTime? FreeAt(NotificationSender Sender, ConsoleConfigItem Search, DateTime Now)
        {
            DateTime? Free = null;
            foreach (object? Of in new[] { null, KeyOf(Search) })
            {
                if (_Troubles.TryGetValue((Sender.Provider, Of), out Trouble? Known) && Known.Waits(Now) && (Free == null || Known.Until > Free))
                {
                    Free = Known.Until;
                }
            }
            return Free;
        }

        // sends what Plan planned. Throws only what is no failed send: an announcement or a record that fails
        internal void Deliver(CampertronInternalConfig Config, NotificationPlan Plan, NotificationHistoryAccess History, DeliveryOutput Output)
        {
            List<NotificationSender> Using = Notifications.Senders.Where(S => S.Enabled(Config)).ToList();
            var Ended = new HashSet<NotificationProvider>();
            var Reached = new HashSet<object>();
            _Unsaid = null;
            foreach (ConsoleConfigItem Search in Plan.Order)
            {
                //another search of this check may have delivered the same campsite and night meanwhile
                if (_Retrying && History.Undelivered(Search) == 0)
                {
                    continue;
                }
                bool Delivered = false;
                foreach (NotificationSender Sender in Using)
                {
                    if (Ended.Contains(Sender.Provider) || FreeAt(Sender, Search, _Now()) != null)
                    {
                        continue;
                    }
                    bool Composed = false;
                    (string Name, int Openings) Sent;
                    try
                    {
                        Func<(string Search, int Openings)>? Send = Sender.Prepare(Config, Search, Output.Now, DeliveryIdOf(Sender, Search));
                        if (Send == null)
                        {
                            continue;
                        }
                        Composed = true;
                        Reached.Add(KeyOf(Search));
                        Sent = Send();
                    }
                    catch (Exception ex)
                    {
                        Reached.Add(KeyOf(Search));
                        if (Sender.DeliveredToSome(Config, ex))
                        {
                            Delivered = true;
                            Failed(Sender, null, Config, ex, false);
                        }
                        else if (!Composed || Sender.RefusesMessage(ex))
                        {
                            Failed(Sender, Search, Config, ex, true);
                        }
                        else
                        {
                            Ended.Add(Sender.Provider);
                            Failed(Sender, null, Config, ex, true);
                        }
                        continue;
                    }
                    Delivered |= !Sender.DeliveredOnceAnnounced;
                    try
                    {
                        Output.Sent(Sender, Sent.Name, Sent.Openings);
                        Delivered = true;
                    }
                    catch (Exception ex)
                    {
                        Ended.Add(Sender.Provider);
                        _Unsaid ??= ExceptionDispatchInfo.Capture(ex);
                        continue;
                    }
                    WorksAgain(Sender, null);
                    WorksAgain(Sender, Search);
                }
                if (Delivered)
                {
                    EndDeliveries(Key => Key.Equals(KeyOf(Search)));
                    History.Record(Search);
                }
            }
            _Unsaid?.Throw();
            List<(object Key, int Openings)> Left = Plan.Order.Select(S => (KeyOf(S), History.Undelivered(S))).Where(S => S.Item2 > 0).ToList();
            _Retrying = Left.Count > 0;
            _NotReached.Clear();
            _NotReached.UnionWith(Left.Select(S => S.Key).Where(S => !Reached.Contains(S)));
            Volatile.Write(ref _Undelivered, Left.Sum(S => S.Openings));
        }

        // ---- failures ----

        private void Failed(NotificationSender Sender, ConsoleConfigItem? Search, CampertronInternalConfig Config, Exception Error, bool Waits)
        {
            DateTime Now = _Now();
            (NotificationProvider, object?) Key = (Sender.Provider, Search == null ? null : KeyOf(Search));
            bool Begins = !_Troubles.TryGetValue(Key, out Trouble? Known);
            Known ??= _Troubles[Key] = new Trouble { Sender = Sender, Search = Search == null ? null : Forms.MonitoringWording.Bounded(ConsoleResults.SearchName(Search)), Since = Now };
            IReadOnlyList<string> Lines = Sender.FailureLines(Error, Config);
            bool Changed = Begins || !string.Equals(Lines[0], Known.Lines[0], StringComparison.Ordinal);
            Known.Lines = Lines;
            Known.Failures = Waits ? Known.Failures + 1 : 0;
            Known.From = Now;
            Known.Until = Waits ? Now + WaitAfter(Known.Failures) : null;
            Show();
            if (Changed || Now - Known.SaidAt >= RemindAfter || Now < Known.SaidAt)
            {
                Known.SaidAt = Now;
                Say(_Failed, FailedText(Known, Begins));
            }
        }

        private void WorksAgain(NotificationSender Sender, ConsoleConfigItem? Search)
        {
            if (_Troubles.Remove((Sender.Provider, Search == null ? null : KeyOf(Search)), out Trouble? Known))
            {
                Show();
                Say(_WorksAgain, WorksAgainText(Known));
            }
        }

        private void Say(Action<string> How, string Text)
        {
            try
            {
                How(Text);
            }
            catch (Exception ex)
            {
                _Unsaid ??= ExceptionDispatchInfo.Capture(ex);
            }
        }

        // a refused message whose opening is gone, or that another provider delivered, is over once its wait is
        private void Forget(HashSet<object> StillLeft)
        {
            EndDeliveries(Key => !StillLeft.Contains(Key));
            DateTime Now = _Now();
            List<(NotificationProvider, object?)> Over = _Troubles.Where(T => T.Key.Search != null && !StillLeft.Contains(T.Key.Search) && !T.Value.Waits(Now)).Select(T => T.Key).ToList();
            foreach ((NotificationProvider, object?) Key in Over)
            {
                _Troubles.Remove(Key);
            }
            if (Over.Count > 0)
            {
                Show();
            }
        }

        private void Show() => Volatile.Write(ref _Problems, _Troubles.Values.OrderBy(T => T.Since).ThenBy(T => T.Search ?? string.Empty, StringComparer.Ordinal)
            .Select(T => new MonitoringSendProblem(T.Sender.Provider, T.Search, T.Since, T.Until, T.Lines)).ToList().AsReadOnly());

        // ---- the words: fixed, but for a search's own name ----

        internal static string When(DateTime At) => At.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

        private static string FailedText(Trouble Known, bool Begins) =>
            (Known.Search == null ? string.Empty : "\"" + Known.Search + "\": ") + string.Join(" ", Known.Lines) +
            (Begins ? string.Empty : " It has failed since " + When(Known.Since) + ".") +
            (Known.Until == null ? " The monitoring goes on."
                : " The monitoring goes on; the next try is in " + ConsoleUi.Count((int)WaitAfter(Known.Failures).TotalMinutes, "minute", "minutes") + " at the earliest.");

        private static string WorksAgainText(Trouble Known) =>
            (Known.Search == null ? (Known.Sender.Subject ?? Known.Sender.Name) + " works again" : "\"" + Known.Search + "\": its " + Known.Sender.One + " was sent") + " (it had failed since " + When(Known.Since) + ").";
    }
}
