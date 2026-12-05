using System.Globalization;
using System.Text.RegularExpressions;

namespace CampertronLibrary.function.Base
{
    // how a written date of a search (an entry of searchValueDates) was read
    internal enum SearchDateReading
    {
        // written exactly as yyyy-MM-dd: the same day of the Gregorian calendar on every computer
        Iso,
        // written year first with a hyphen, but not exactly yyyy-MM-dd ("2027-6-5", "2027-06-05 14:30", " 2027-06-05"):
        // read without the computer's culture too, as the Gregorian day it says
        YearFirst,
        // anything else ("6/5/2027", "5 June 2027"): read with the computer's culture, as every written date was before
        Culture
    }

    // The one reader of a search's written dates (v0.5.0's PR 3, V050-D7, D173; business-rules §2): the search's own dates
    // (CampertronConfig.GenerateSearchDates) and the validation (ConfigValidation.CheckDates) read an entry of
    // searchValueDates here and nowhere else, so every interface, a monitoring's check and a search file that came by
    // Import or Beam give a written date the same meaning.
    //
    // 1. Exactly yyyy-MM-dd, the whole text, in the digits 0 to 9: the invariant culture's Gregorian date, whatever the
    //    computer's culture or calendar is. A date that does not exist (2027-02-30) is no date, on every computer: it
    //    is never handed on to another reading.
    // 2. Any other text that begins with a year of four or more digits and a hyphen: read with the invariant culture as
    //    well, never with the computer's, so no calendar and no date order makes another day of it (th-TH read
    //    "2027-6-5" as a day of the Buddhist year 2027). It is the day as written: a time of day, a Z or an offset behind
    //    it moves it to no other day. What the invariant culture does not read is no date.
    // 3. Every other text: Convert.ToDateTime with the computer's culture, the compatibility reading for the spellings a
    //    search file may hold from before ("11/20/2026" in en-US, "20.11.2026" in de-DE). Nothing more is promised of
    //    it than that it reads what it read before.
    //
    // Every date read is the day alone: midnight, DateTimeKind.Unspecified, built from its numbers. A time of day a text
    // holds is not kept, so a written date compares as a day wherever the search compares it. Nothing here reads the
    // clock, and nothing here reads an answer of recreation.gov.
    internal static class SearchDateText
    {
        private const string IsoFormat = "yyyy-MM-dd";
        private static readonly Regex Exact = new Regex(@"\A[0-9]{4}-[0-9]{2}-[0-9]{2}\z", RegexOptions.CultureInvariant);
        private static readonly Regex YearFirst = new Regex(@"\A\s*[0-9]{4,}-", RegexOptions.CultureInvariant);

        // The day Text says, and how it was read. Throws the FormatException the readings themselves throw when Text is
        // no date (its message is the framework's, as before). A null Text is what Convert.ToDateTime makes of it, as
        // before: the calendar's first day
        internal static DateTime Read(string? Text, out SearchDateReading Reading)
        {
            if (Text != null && Exact.IsMatch(Text))
            {
                Reading = SearchDateReading.Iso;
                return Day(DateTime.ParseExact(Text, IsoFormat, CultureInfo.InvariantCulture, DateTimeStyles.None));
            }
            if (Text != null && YearFirst.IsMatch(Text))
            {
                Reading = SearchDateReading.YearFirst;
                //DateTimeOffset keeps the day as written: DateTime.Parse would move a text with a Z or an offset to this
                //computer's time zone, and with it to another day
                return Day(DateTimeOffset.Parse(Text, CultureInfo.InvariantCulture, DateTimeStyles.None).DateTime);
            }
            Reading = SearchDateReading.Culture;
            return Day(System.Convert.ToDateTime(Text));
        }

        internal static DateTime Read(string? Text) => Read(Text, out _);

        // midnight of the day, built from its numbers (as CampertronConfig.ConvertToZeroHour builds the search's own dates)
        private static DateTime Day(DateTime Read) => new DateTime(Read.Year, Read.Month, Read.Day);
    }
}
