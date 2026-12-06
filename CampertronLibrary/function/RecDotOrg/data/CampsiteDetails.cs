using System.Collections.Concurrent;

namespace CampertronLibrary.function.RecDotOrg.data
{
    // The campsite details a run's searches read from the search cache (v0.5.0's PR 4, SA-10): a campsite's permitted
    // equipment ({CampsiteID}-Equipment.json) and its attributes ({CampsiteID}-Attributes.json), each read at most once
    // for the run, and only when a search asks for it. Before, a search read both files of a campsite twice for every
    // night the campsite was open in a month, whatever the search asked for.
    //
    // Its lifetime is its owner's and no longer: a manual run's RunningData (CampsiteSearch.Run), or one check of a
    // monitoring (MonitoringService gives each check a new one and drops it when the check ends), never the process's
    // and never the next check's. Nothing here is static, written to disk or kept for another run.
    //
    // What it holds is never handed out: each search gets copies of its own (SearchCampsiteDetails), so nothing one
    // search does to a result's lists is seen by another search of the run. The files are read by Cache's own readers,
    // unchanged, so a missing or unreadable file fails the search that needs it with the reader's own exception, and is
    // read again by the next search that needs it (a failure is not kept). Safe for the searches a run starts in parallel.
    internal sealed class CampsiteDetailSet
    {
        private sealed class Entry
        {
            internal List<string>? Equipment;
            internal AttributeValueLists? Attributes;
        }

        private readonly ConcurrentDictionary<(string CachePath, string CampsiteID), Entry> Entries = new();

        // the campsites this run read anything of
        internal int Count => Entries.Count;

        // one search's view of the run's details: its own copies
        internal SearchCampsiteDetails ForSearch(string? CachePath) => new SearchCampsiteDetails(this, CachePath!);

        private Entry Of(string CampsiteID, string CachePath) => Entries.GetOrAdd((CachePath, CampsiteID), Key => new Entry());

        // a copy of the campsite's permitted equipment; the file is read by the first search of the run that asks
        internal List<string> Equipment(string CampsiteID, string CachePath)
        {
            Entry Held = Of(CampsiteID, CachePath);
            lock (Held)
            {
                Held.Equipment ??= Cache.GetPermittedEquipmentByCampsite(CampsiteID, CachePath);
                return new List<string>(Held.Equipment);
            }
        }

        // a copy of the campsite's attributes, with their "Name:Value" texts; the file is read by the first search of the
        // run that asks
        internal AttributeValueLists Attributes(string CampsiteID, string CachePath)
        {
            Entry Held = Of(CampsiteID, CachePath);
            lock (Held)
            {
                Held.Attributes ??= Cache.GetCampsiteAttributeList(CampsiteID, CachePath);
                return new AttributeValueLists
                {
                    AttValuePair = Held.Attributes.AttValuePair?.Select(Pair => Pair == null ? null! : new AttributeValuePair { AttributeName = Pair.AttributeName, AttributeValue = Pair.AttributeValue }).ToList(),
                    AttValuePairStr = Held.Attributes.AttValuePairStr == null ? null : new List<string>(Held.Attributes.AttValuePairStr)
                };
            }
        }
    }

    // One search's campsite details (AvailabilityApi.GetAvailabilitiesByCampground makes one for each search it runs):
    // the search's own copy of a campsite's equipment and of its attributes, taken from the run's set when the search
    // first needs it and given to every candidate night of that campsite. Only the search's own thread uses it. A
    // search's results keep these lists (AvailableData.AvailablityObj), as they kept the lists read for them before;
    // nothing in Campertron writes them.
    internal sealed class SearchCampsiteDetails
    {
        private readonly CampsiteDetailSet Run;
        private readonly string CachePath;
        private readonly Dictionary<string, List<string>> EquipmentOf = new(StringComparer.Ordinal);
        private readonly Dictionary<string, AttributeValueLists> AttributesOf = new(StringComparer.Ordinal);

        internal SearchCampsiteDetails(CampsiteDetailSet Run, string CachePath)
        {
            this.Run = Run;
            this.CachePath = CachePath;
        }

        // the candidate's permitted equipment, set on it when it has none yet
        internal List<string> Equipment(AvailabilityData Candidate)
        {
            if (Candidate.PermittedEquipmentList == null)
            {
                //a candidate is a campsite of the campground's cache (the search's join), so it has an ID
                string Id = Candidate.CampsiteID!;
                if (!EquipmentOf.TryGetValue(Id, out List<string>? Mine))
                {
                    Mine = Run.Equipment(Id, CachePath);
                    EquipmentOf[Id] = Mine;
                }
                Candidate.PermittedEquipmentList = Mine;
            }
            return Candidate.PermittedEquipmentList;
        }

        // the candidate's attributes, set on it when it has none yet
        internal AttributeValueLists Attributes(AvailabilityData Candidate)
        {
            if (Candidate.CampsiteAttributeLists == null)
            {
                string Id = Candidate.CampsiteID!;
                if (!AttributesOf.TryGetValue(Id, out AttributeValueLists? Mine))
                {
                    Mine = Run.Attributes(Id, CachePath);
                    AttributesOf[Id] = Mine;
                }
                Candidate.CampsiteAttributeLists = Mine;
            }
            return Candidate.CampsiteAttributeLists;
        }
    }
}
