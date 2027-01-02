using System.Globalization;
using static ConsoleConfig;

namespace CampertronLibrary.function.Base
{
    // One push notification of one search's new openings (decision D67, business-rules §28): a title, a plain-text body and,
    // when the campground's page is known, its URL. Built only from the search's results (ResultsHtml's model, the email
    // page's authority), never from settings: no password, token, topic, path or other value of a file
    internal class OpeningsMessage
    {
        internal OpeningsMessage(string Title, string Body, string? Click, int Openings)
        {
            this.Title = Title;
            this.Body = Body;
            this.Click = Click;
            this.Openings = Openings;
        }
        internal string Title { get; }
        internal string Body { get; }
        internal string? Click { get; }
        internal int Openings { get; }
    }

    // How much a provider's message holds: the title in characters, the body in the provider's own measure (Size) and, where
    // the body is short, the characters of the search's name and of its place (null: as long as they are). NameChars, for the
    // providers since v0.7.2: every name is cleaned (OpeningsMessages.Clean) and at most that long; null leaves names as they are
    internal sealed record OpeningsLimits(int TitleChars, int Body, Func<string, int> Size, int? LineChars = null, int? NameChars = null);

    // The one builder of the push notifications' text (ntfy's until v0.7.1's PR 3; what it makes for ntfy is the same, byte
    // for byte): every provider says the same of the same openings, as much of it as its limits hold
    internal static class OpeningsMessages
    {
        // the campground's page on recreation.gov (the email's booking links open single campsites)
        internal const string CampgroundUrlPrefix = "https://www.recreation.gov/camping/campgrounds/";

        // the notification of one search, or null when its results hold no opening (a push provider is told only about
        // openings; the email of D57/TD-06 is sent for every search of a check that has news)
        internal static OpeningsMessage? Build(ConsoleConfigItem Search, OpeningsLimits Limits)
        {
            ResultsHtml.SearchModel Model = ResultsHtml.Build(Search, 1);
            if (Model.Entries == 0)
            {
                return null;
            }
            OutputMetadata? Header = Model.Header;
            string Named(string Name) => Limits.NameChars is int Chars ? Clean(Name, Chars) : Name;
            string Campground = !string.IsNullOrWhiteSpace(Header?.CampgroundName) ? Named(Header!.CampgroundName!.Trim())
                : !string.IsNullOrWhiteSpace(Header?.CampgroundID) ? "campground " + Header!.CampgroundID!.Trim() : "the campground";
            string Title = Count(Model.Entries, "new opening", "new openings") + " at " + Campground;
            if (Title.Length > Limits.TitleChars)
            {
                Title = Title.Substring(0, Limits.TitleChars - 1) + "…";
            }

            // every opening as a date and a site, from the model's date groups and consecutive-night cards, by date
            var ByDate = new SortedDictionary<DateTime, SortedSet<string>>();
            foreach (OutputMetadata Hit in Hits(Model))
            {
                if (Hit.Date is DateTime Date)
                {
                    string Site = Named(!string.IsNullOrWhiteSpace(Hit.CampsiteName) ? Hit.CampsiteName!.Trim() : Hit.CampsiteID ?? "?");
                    if (!ByDate.TryGetValue(Date.Date, out SortedSet<string>? Sites))
                    {
                        Sites = new SortedSet<string>(StringComparer.Ordinal);
                        ByDate.Add(Date.Date, Sites);
                    }
                    Sites.Add(Site);
                }
            }

            var Lines = new List<string> { Cut(Named(Model.Name), Limits.LineChars) };
            string Place = string.Join(", ", new[] { Header?.CampgroundName, Header?.ParkName }.Where(P => !string.IsNullOrWhiteSpace(P)).Select(P => Named(P!.Trim())));
            if (Place.Length > 0)
            {
                Lines.Add(Cut(Place, Limits.LineChars));
            }
            string Summary = Count(Model.Entries, "opening", "openings") + " at " + Count(Model.Sites, "site", "sites") + " on " + Count(Model.Dates, "date", "dates");
            if (Header != null && Header.ConsecutiveDays > 1)
            {
                Summary += ", " + StayWording.NightsRule(Header.ConsecutiveDays, Header.StayAtOneCampsite, CultureInfo.InvariantCulture);
            }
            Lines.Add(Summary + ".");
            Lines.Add(string.Empty);
            string Text = string.Join("\n", Lines);

            // the dates, while they fit; then one line that says how many are left (deterministic: by date, sites by name)
            var DateLines = ByDate.Select(P => P.Key.ToString("ddd yyyy-MM-dd", CultureInfo.InvariantCulture) + ": " + SitesText(P.Value)).ToList();
            int Shown = 0;
            foreach (string Line in DateLines)
            {
                string More = "\n…and " + Count(DateLines.Count - Shown - 1, "more date", "more dates") + "; recreation.gov shows them all.";
                bool Last = Shown == DateLines.Count - 1;
                if (Limits.Size(Text + "\n" + Line + (Last ? string.Empty : More)) > Limits.Body)
                {
                    break;
                }
                Text += "\n" + Line;
                Shown++;
            }
            if (Shown < DateLines.Count)
            {
                Text += "\n…and " + Count(DateLines.Count - Shown, "more date", "more dates") + "; recreation.gov shows them all.";
            }

            return new OpeningsMessage(Title, Text, CampgroundPage(Header), Model.Entries);
        }

        // every opening of a search's results: the date groups' and the consecutive-night cards'
        internal static IEnumerable<OutputMetadata> Hits(ResultsHtml.SearchModel Model) => Model.Blocks.SelectMany(Block => Block switch
        {
            ResultsHtml.MonthBlock Month => Month.Groups.SelectMany(G => G.Hits),
            ResultsHtml.DateGroup Group => Group.Hits,
            ResultsHtml.SiteCard Card => Card.Dates,
            ResultsHtml.StayBlock Stay => Stay.NightGroups.SelectMany(N => N.Hits),
            _ => Enumerable.Empty<OutputMetadata>()
        });

        // the campground's ID when it is one (digits), and its page
        internal static string? CampgroundId(OutputMetadata? Header) => Digits(Header?.CampgroundID);
        private static string? Digits(string? Value) => Value?.Trim() is string Id && Id.Length > 0 && Id.All(char.IsAsciiDigit) ? Id : null;
        internal static string? CampgroundPage(OutputMetadata? Header) => CampgroundId(Header) is string Id ? CampgroundUrlPrefix + Id : null;

        // each campsite with an opening once, the one with the earliest opening first, with the page that books it (the email's
        // booking link); no page when its ID is none
        internal static List<(string Name, string? Page)> Campsites(ResultsHtml.SearchModel Model) => CampsitesWithDates(Model).Select(S => (S.Name, S.Page)).ToList();

        // the same with each campsite's open nights, in order
        internal static List<(string Name, string? Page, IReadOnlyList<DateTime> Dates)> CampsitesWithDates(ResultsHtml.SearchModel Model) =>
            Hits(Model).GroupBy(H => H.CampsiteID ?? H.CampsiteName ?? string.Empty, StringComparer.Ordinal)
                .Select(G => (First: G.Min(H => H.Date ?? DateTime.MaxValue), Name: !string.IsNullOrWhiteSpace(G.First().CampsiteName) ? G.First().CampsiteName!.Trim() : G.First().CampsiteID ?? "?", Id: Digits(G.First().CampsiteID),
                    Dates: (IReadOnlyList<DateTime>)G.Where(H => H.Date != null).Select(H => H.Date!.Value.Date).Distinct().OrderBy(D => D).ToList()))
                .OrderBy(S => S.First).ThenBy(S => S.Name, StringComparer.Ordinal).ThenBy(S => S.Id, StringComparer.Ordinal)
                .Select(S => (S.Name, S.Id == null ? null : ResultsHtml.BookingUrlPrefix + S.Id, S.Dates)).ToList();

        // A name for a message that a program or an agent reads (v0.7.2's PR 3): one line of at most Max characters. Control
        // characters, line breaks and characters that show nothing (a text direction's, Unicode's tags; not the joiner inside an
        // emoji) become spaces, several spaces one, so a name can't forge a line or hide text
        internal static string Clean(string Name, int Max)
        {
            var Text = new System.Text.StringBuilder(Name.Length);
            foreach (System.Text.Rune Next in Name.EnumerateRunes())
            {
                bool Hidden = System.Text.Rune.GetUnicodeCategory(Next) is UnicodeCategory.Control or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator
                    or UnicodeCategory.Format && Next.Value != 0x200D;
                if (!Hidden && !System.Text.Rune.IsWhiteSpace(Next))
                {
                    Text.Append(Next.ToString());
                }
                else if (Text.Length > 0 && Text[Text.Length - 1] != ' ')
                {
                    Text.Append(' ');
                }
            }
            return Cut(Text.ToString().Trim(), Max);
        }

        // at most ten site names on a date's line, then how many more
        private static string SitesText(SortedSet<string> Sites)
        {
            List<string> Names = Sites.Take(10).ToList();
            return string.Join(", ", Names) + (Sites.Count > 10 ? " and " + (Sites.Count - 10).ToString(CultureInfo.InvariantCulture) + " more" : string.Empty);
        }

        // a line of at most Max characters, never ending in half of one
        private static string Cut(string Line, int? Max)
        {
            if (Max is not int Length || Line.Length <= Length)
            {
                return Line;
            }
            return Line.Substring(0, char.IsHighSurrogate(Line[Length - 2]) ? Length - 2 : Length - 1) + "…";
        }

        private static string Count(int Value, string Singular, string Plural) =>
            Value.ToString(CultureInfo.InvariantCulture) + " " + (Value == 1 ? Singular : Plural);
    }
}
