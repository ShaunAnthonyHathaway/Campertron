using System.Collections.Concurrent;
using CampertronLibrary.function.Base;

namespace CampertronLibrary.function.RecDotOrg.data
{
    // A campground whose answers named campsites that Campertron's campground data does not have, and how many: each
    // campsite once, however many nights, months or searches named it (v0.5.0's PR 5, V050-D8)
    internal sealed record UnmatchedCampground(string CampgroundId, int Campsites);

    // The campsites a run's answers name that the campground data does not have (v0.5.0's PR 5, SA-09, V050-D8).
    // The search joins a month's campsites with the campground's own campsite list (AvailabilityApi.ProcessMonth), so
    // a campsite recreation.gov lists and the campground data lacks is no candidate: nothing of it is found, shown, sent
    // or recorded (TD-50). That is unchanged. What is new is that it is counted, so the run can say so once.
    //
    // Counted here: campsite identities, by campground. A month is judged once for the run, by the first search that
    // reads it, whatever the number of searches that share it; a campsite named under several nights, in several months
    // or twice in one month is one campsite. Only the count leaves this class: never an ID, a name or anything else of
    // an answer.
    //
    // Its lifetime is its owner's, as the campsite details' (CampsiteDetailSet): a manual run's own, or one check of a
    // monitoring (MonitoringService gives each check a new one and drops it when the check's searches have ended).
    // Nothing here is static, written to a file or kept for another run. Safe for the searches a run starts in parallel.
    internal sealed class UnmatchedCampsiteSet
    {
        private readonly ConcurrentDictionary<string, bool> Judged = new(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, bool>> ByCampground = new(StringComparer.Ordinal);

        // the months judged so far
        internal int Months => Judged.Count;

        // One month's answer and the campground's campsite list: the answer's campsites that the list does not have are
        // counted for the campground. The first call for a month's address judges it; every later one does nothing, so
        // the searches that share a month do not repeat the work. A campsite without an ID matches nothing (the search's
        // join leaves it out too) and counts as one
        internal void Note(string Url, string? CampgroundId, AvailabilityEntries? Month, IReadOnlyCollection<CampsitesRecdata>? Sites)
        {
            if (Month?.campsites == null || !Judged.TryAdd(Url, true))
            {
                return;
            }
            var Known = new HashSet<string>(StringComparer.Ordinal);
            foreach (CampsitesRecdata Site in Sites ?? Array.Empty<CampsitesRecdata>())
            {
                if (Site?.CampsiteID != null)
                {
                    Known.Add(Site.CampsiteID);
                }
            }
            ConcurrentDictionary<string, bool>? Unmatched = null;
            foreach (CampsitesDataEntry Entry in Month.campsites)
            {
                string? Id = Entry?.campsite_id;
                if (Id != null && Known.Contains(Id))
                {
                    continue;
                }
                Unmatched ??= ByCampground.GetOrAdd(CampgroundId ?? string.Empty, _ => new ConcurrentDictionary<string, bool>(StringComparer.Ordinal));
                Unmatched.TryAdd(Id ?? string.Empty, true);
            }
        }

        // the campgrounds with campsites that were not matched, by campground ID (ordinal), each with its count
        internal IReadOnlyList<UnmatchedCampground> Counts() =>
            Array.AsReadOnly(ByCampground.Where(Each => !Each.Value.IsEmpty).Select(Each => new UnmatchedCampground(Each.Key, Each.Value.Count))
                .OrderBy(Each => Each.CampgroundId, StringComparer.Ordinal).ToArray());
    }

    // What is said of campsites that were not matched: one sentence for a run or a check, whatever the number of
    // campgrounds, searches, months and nights. Every interface says these words (the results' problems, the console's
    // warning, the monitoring's warning and its last check's line). Fixed words, a count and campground names only: a
    // campground is named as a request's warning names it (its name in the campground data, else "campground" and the
    // ID the search file gives, which is letters, digits and hyphens: Cache.CantBeAnId), at most NamedCampgrounds of them
    internal static class UnmatchedCampsiteWording
    {
        internal const int NamedCampgrounds = 3;

        // null when nothing was unmatched
        internal static string? Text(IReadOnlyList<UnmatchedCampground>? Unmatched)
        {
            List<UnmatchedCampground> Listed = (Unmatched ?? Array.Empty<UnmatchedCampground>()).Where(Each => Each.Campsites > 0)
                .OrderBy(Each => Each.CampgroundId, StringComparer.Ordinal).ToList();
            if (Listed.Count == 0)
            {
                return null;
            }
            long Total = Listed.Sum(Each => (long)Each.Campsites);
            int Shown = (int)Math.Min(Total, int.MaxValue);
            string For;
            if (Listed.Count == 1)
            {
                For = Name(Listed[0].CampgroundId);
            }
            else
            {
                string Names = string.Join(", ", Listed.Take(NamedCampgrounds).Select(Each => Name(Each.CampgroundId)));
                int More = Listed.Count - NamedCampgrounds;
                For = ConsoleUi.Count(Listed.Count, "campground", "campgrounds") + " (" + Names + (More > 0 ? " and " + ConsoleUi.Count(More, "other", "others") : string.Empty) + ")";
            }
            return ConsoleUi.Count(Shown, "campsite", "campsites") + " in recreation.gov's answers for " + For + " could not be matched to Campertron's campground data, so " +
                (Shown == 1 ? "its availability is not shown. Refreshing the campground data may add it." : "their availability is not shown. Refreshing the campground data may add them.");
        }

        private static string Name(string CampgroundId) =>
            Cache.KnownCampgroundNames.TryGetValue(CampgroundId, out string? Known) && !string.IsNullOrWhiteSpace(Known) ? Known : "campground " + CampgroundId;
    }
}
