using System.Globalization;

namespace CampertronLibrary.function.Base
{
    // TD-65 (D160): the words of a search's consecutive stays and of its stayAtOneCampsite, written once for every place
    // that shows them: the search forms (the desktop GUI, the web UI, the interactive console and their guided setups), the
    // results (the console, the results page, the results email, ntfy, the Results tabs and pages, the monitoring's last
    // check) and the console's list of the searches it runs. Fixed words around numbers, dates and campsite names only.
    public static class StayWording
    {
        // the setting
        public const string OneCampsite = "Stay at one campsite without moving";
        public const string OneCampsiteLabel = "Stay at one campsite _without moving (stayAtOneCampsite)";
        public const string OneCampsiteHint = "Select this to show only stays where one campsite is open for every night. "
            + "When it is not selected, Campertron may find a consecutive stay that requires changing campsites between nights. "
            + "It applies when Consecutive nights is 2 or more.";

        // consecutive nights' hint (consecutiveDays)
        public const string ConsecutiveNightsHint = "1 shows single nights; 2 or more shows only stays of at least that many nights in a row "
            + "(see Stay at one campsite without moving).";

        // the results
        public const string MayChange = "May require changing campsites between nights.";
        public const string NoStay = "No qualifying consecutive stay in the months checked.";
        public const string NightsNotChecked = "Some nights were not checked: a consecutive stay that includes them can't be shown.";
        public const string NoneEveryNight = "No one campsite is open every night of this stay: staying every night requires changing campsites between nights.";

        // the facts of a search's consecutive nights where facts are listed (the console's): "at least 3 consecutive nights",
        // then "one campsite for every night" or "may require changing campsites between nights", each short enough to wrap
        // as a whole
        public static IReadOnlyList<string> NightsFacts(int Nights, bool OneCampsite, CultureInfo Culture) =>
            new[] { "at least " + Nights.ToString(Culture) + " consecutive nights", OneCampsite ? OneCampsiteFact : MayChangeFact };
        public const string OneCampsiteFact = "one campsite for every night";
        public const string MayChangeFact = "may require changing campsites between nights";

        // the same in one sentence's part (ntfy's summary): "at least 3 consecutive nights, one campsite for every night",
        // "at least 3 consecutive nights; may require changing campsites between nights"
        public static string NightsRule(int Nights, bool OneCampsite, CultureInfo Culture) =>
            "at least " + Nights.ToString(Culture) + " consecutive nights" + (OneCampsite ? ", " + OneCampsiteFact : "; " + MayChangeFact);

        // the sentence of a results page, a results email and a Results tab about a search's stays
        public static string ResultsNote(int Nights, bool OneCampsite, CultureInfo Culture) => OneCampsite
            ? "Dates shown belong to runs of at least " + Nights.ToString(Culture) + " consecutive available dates at one campsite."
            : "Each stay shown has at least " + Nights.ToString(Culture) + " consecutive nights with a campsite open every night. " + MayChange;

        // "Arrive Friday, June 5, 2026, leave Monday, June 8, 2026 · 3 nights": the dates as the caller writes them
        public static string Stay(string Arrive, string Leave, int Nights, CultureInfo Culture) =>
            "Arrive " + Arrive + ", leave " + Leave + " · " + Count(Nights, "night", "nights", Culture);

        // the campsites open every night of a stay across campsites, by their names as the caller writes them
        public static string EveryNight(IReadOnlyCollection<string> Names) => Names.Count == 0
            ? NoneEveryNight
            : "Open every night of this stay: " + string.Join(", ", Names) + ".";

        internal static string Count(int Number, string One, string Many, CultureInfo Culture) =>
            Number.ToString("N0", Culture) + " " + (Number == 1 ? One : Many);
    }
}
