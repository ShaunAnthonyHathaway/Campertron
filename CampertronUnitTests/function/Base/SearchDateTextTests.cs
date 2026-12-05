using System.Globalization;
using CampertronLibrary.function.Base;

namespace CampertronUnitTests.function.Base
{
    // v0.5.0's PR 3 (V050-D7, D173; SA-08): the one reader of a search's written dates (SearchDateText), which the search's
    // own dates and the validation both use. Until PR 3 every written date was read with Convert.ToDateTime and the
    // computer's culture: "2027-06-05" was 5 June 1484 in th-TH (the Thai Buddhist calendar) and 26 August 2648 in fa-IR
    // (the Persian one), "2027-02-29", which does not exist, was a date in both, and a time of day stayed in the value.
    // Now exactly yyyy-MM-dd is the same Gregorian day everywhere, a date that does not exist is no date everywhere, a
    // text that only begins year first is read without the culture too, and every other text is read as before; every
    // date is the day alone. Each test sets the culture it needs and puts back the one it found, also when it fails.
    // Nothing here reads the clock, a file or the network.
    public class SearchDateTextTests
    {
        // the cultures the instruction names (en-US, de-DE, th-TH, fa-IR and the invariant one, ""), a day-first English
        // one, a year-first one and one more whose default calendar is not Gregorian
        public static readonly string[] Cultures = { "en-US", "de-DE", "th-TH", "fa-IR", "", "en-GB", "ja-JP", "ar-SA" };

        private CultureInfo Original = null!;

        [SetUp]
        public void Keep()
        {
            Original = CultureInfo.CurrentCulture;
            if (new CultureInfo("de-DE").DateTimeFormat.GetDayName(DayOfWeek.Friday) != "Freitag")
            {
                Assert.Ignore("culture data not available (invariant globalization)");
            }
        }

        [TearDown]
        public void PutBack()
        {
            CultureInfo.CurrentCulture = Original;
        }

        private static CultureInfo Culture(string Name) => Name == "" ? CultureInfo.InvariantCulture : new CultureInfo(Name);

        // Action with the culture, which is put back whatever happens
        private static T In<T>(string Name, Func<T> Action)
        {
            CultureInfo Before = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = Culture(Name);
                return Action();
            }
            finally
            {
                CultureInfo.CurrentCulture = Before;
            }
        }

        // what the reader gives: the day and how it was read, or the exception's type
        private static (DateTime? Day, SearchDateReading? Reading, Type? Error) Read(string? Text, string CultureName) => In(CultureName, () =>
        {
            try
            {
                DateTime Day = SearchDateText.Read(Text, out SearchDateReading Reading);
                return ((DateTime?)Day, (SearchDateReading?)Reading, (Type?)null);
            }
            catch (Exception Error)
            {
                return (null, null, Error.GetType());
            }
        });

        private static void AssertADayAlone(DateTime Day, string What)
        {
            Assert.That(Day.TimeOfDay, Is.EqualTo(TimeSpan.Zero), What + ": midnight, no time of day");
            Assert.That(Day.Kind, Is.EqualTo(DateTimeKind.Unspecified), What + ": no time zone");
        }

        // ---- exactly yyyy-MM-dd ----

        [Test]
        public void ExactlyIso_IsTheSameGregorianDay_InEveryCulture([ValueSource(nameof(Cultures))] string CultureName,
            [Values("2027-06-05", "2028-02-29", "2000-02-29", "2026-12-31", "2027-01-01", "0001-01-01", "9999-12-31", "2570-06-05", "1406-03-15")] string Text)
        {
            var (Day, Reading, Error) = Read(Text, CultureName);

            Assert.That(Error, Is.Null, Text);
            int[] Numbers = Text.Split('-').Select(Part => int.Parse(Part, CultureInfo.InvariantCulture)).ToArray();
            Assert.That(Day, Is.EqualTo(new DateTime(Numbers[0], Numbers[1], Numbers[2])), "the Gregorian day its numbers say");
            Assert.That(Reading, Is.EqualTo(SearchDateReading.Iso));
            AssertADayAlone(Day!.Value, Text);
        }

        // 2027-02-29 was 29 February 1484 in th-TH (2027 of the Buddhist era is a leap year) and 18 May 2648 in fa-IR;
        // 2027-06-31 was a day of the Persian month with 31 days. Each is no date now, everywhere
        [Test]
        public void AnIsoDateThatDoesNotExist_IsNoDate_InEveryCulture([ValueSource(nameof(Cultures))] string CultureName,
            [Values("2027-02-29", "2027-02-30", "2100-02-29", "2027-13-01", "2027-00-10", "2027-06-31", "2027-06-00", "0000-01-01")] string Text)
        {
            var (Day, _, Error) = Read(Text, CultureName);

            Assert.That(Day, Is.Null, Text + " is no date");
            Assert.That(Error, Is.EqualTo(typeof(FormatException)), "the exception the search and the validation expect of a text that is no date");
        }

        [Test]
        public void TheWholeTextMustBeIso_ToBeReadAsIso([Values("2027-06-05 ", " 2027-06-05", "2027-06-05\n", "2027-6-5", "2027-06-05T00:00:00", "02027-06-05")] string Text)
        {
            foreach (string CultureName in Cultures)
            {
                Assert.That(Read(Text, CultureName).Reading, Is.EqualTo(SearchDateReading.YearFirst), "[" + Text + "] in " + CultureName);
            }
        }

        // ---- a text that begins year first and is not exactly yyyy-MM-dd ----

        // th-TH read each of these as a day of the Buddhist year 2027 (1484) and fa-IR as a day of the Persian year 2027
        // (2648); a text with a Z or an offset was moved to the computer's time zone, and with it to another day. Each is
        // 5 June 2027 now, on every computer
        [Test]
        public void YearFirstText_IsReadWithoutTheCulture_AsTheDayItSays_InEveryCulture([ValueSource(nameof(Cultures))] string CultureName,
            [Values("2027-6-5", "2027-06-5", "2027-6-05", " 2027-06-05", "2027-06-05 ", "2027-06-05\n", "02027-06-05", "2027-06-05T00:00:00", "2027-06-05T14:30:00", "2027-06-05 14:30",
                "2027-06-05 2:30 PM", "2027-06-05T23:59:59.9999999", "2027-06-05Z", "2027-06-05T23:30:00Z", "2027-06-05T00:30:00+14:00", "2027-06-05T23:30:00-11:00")] string Text)
        {
            var (Day, Reading, Error) = Read(Text, CultureName);

            Assert.That(Error, Is.Null, Text);
            Assert.That(Day, Is.EqualTo(new DateTime(2027, 6, 5)), "[" + Text + "]: the day as written, whatever the culture and the time zone");
            Assert.That(Reading, Is.EqualTo(SearchDateReading.YearFirst));
            AssertADayAlone(Day!.Value, Text);
        }

        // what the invariant culture does not read is no date: it is never handed to the computer's culture, which would
        // make a day of some of these (th-TH and fa-IR read "2027-2-29"; fa-IR read "2027-6-31")
        [Test]
        public void YearFirstText_ThatIsNoDate_IsNoDate_InEveryCulture_NeverTheCulturesReading([ValueSource(nameof(Cultures))] string CultureName,
            [Values("2027-2-29", "2027-2-30", "2027-6-31", "2027-13-1", "2027-31-12", "2027-06-05x", "2027-W23-5", "2027-", "12345-06-05", "2027-02-29T10:00:00", "2027-02-30 ")] string Text)
        {
            var (Day, _, Error) = Read(Text, CultureName);

            Assert.That(Day, Is.Null, "[" + Text + "] is no date");
            Assert.That(Error, Is.EqualTo(typeof(FormatException)));
        }

        // ---- every other text: the compatibility reading, as before ----

        // The oracle is the former reading itself, Convert.ToDateTime with the culture: a text it read is the same day now
        // (without its time of day), and a text it refused is refused the same way. Nothing more is promised of these
        // spellings than that
        [Test]
        public void OtherText_IsReadAsBefore_WithTheComputersCulture([ValueSource(nameof(Cultures))] string CultureName,
            [Values("6/5/2027", "06/05/2027", "5.6.2027", "05.06.2027", "June 5, 2027", "5 June 2027", "6/5/2027 2:30 PM", "12/31/2027", "31/12/2027", "31.12.2027", "2027/06/05", "2027.06.05",
                "27-06-05", "20270605", "", "   ", "today", "+2027-06-05", "5-6-2027", "Jun 2027")] string Text)
        {
            (DateTime? Former, Type? FormerError) = In(CultureName, () =>
            {
                try
                {
                    return ((DateTime?)System.Convert.ToDateTime(Text), (Type?)null);
                }
                catch (Exception Error)
                {
                    return (null, Error.GetType());
                }
            });

            var (Day, Reading, Error) = Read(Text, CultureName);

            Assert.That(Error, Is.EqualTo(FormerError), "[" + Text + "] in " + CultureName + ": refused as before, or not at all");
            if (Former != null)
            {
                Assert.That(Day, Is.EqualTo(new DateTime(Former.Value.Year, Former.Value.Month, Former.Value.Day)), "[" + Text + "] in " + CultureName + ": the day it was before");
                Assert.That(Reading, Is.EqualTo(SearchDateReading.Culture));
                AssertADayAlone(Day!.Value, Text);
            }
        }

        // what that reading gives in the cultures the documents name, written out: the same text is another day, or no
        // date, from culture to culture (business-rules §2), which is why only yyyy-MM-dd is the portable spelling
        [TestCase("en-US", "6/5/2027", 2027, 6, 5)]
        [TestCase("de-DE", "6/5/2027", 2027, 5, 6)]
        [TestCase("en-GB", "6/5/2027", 2027, 5, 6)]
        [TestCase("", "6/5/2027", 2027, 6, 5)]
        [TestCase("de-DE", "05.06.2027", 2027, 6, 5)]
        [TestCase("en-US", "11/20/2026", 2026, 11, 20)]
        [TestCase("en-US", "June 5, 2027", 2027, 6, 5)]
        [TestCase("en-US", "6/5/2027 2:30 PM", 2027, 6, 5)]
        [TestCase("th-TH", "5/6/2570", 2027, 6, 5)]
        [TestCase("fa-IR", "1406/03/15", 2027, 6, 5)]
        public void TheCompatibilityReading_InTheCulturesTheDocumentsName(string CultureName, string Text, int Year, int Month, int Day_)
        {
            var (Day, Reading, Error) = Read(Text, CultureName);

            Assert.That(Error, Is.Null);
            Assert.That(Day, Is.EqualTo(new DateTime(Year, Month, Day_)));
            Assert.That(Reading, Is.EqualTo(SearchDateReading.Culture));
        }

        [TestCase("en-GB", "11/20/2026")]
        [TestCase("de-DE", "11/20/2026")]
        [TestCase("en-US", "20.11.2026")]
        [TestCase("en-US", "31/12/2027")]
        public void TheCompatibilityReading_RefusesWhatTheCultureDoesNotRead(string CultureName, string Text)
        {
            Assert.That(Read(Text, CultureName).Error, Is.EqualTo(typeof(FormatException)));
        }

        // an entry without a value is what it was: Convert.ToDateTime's first day of the calendar, which no night matches
        [Test]
        public void NoText_IsTheCalendarsFirstDay_AsBefore([ValueSource(nameof(Cultures))] string CultureName)
        {
            var (Day, Reading, Error) = Read(null, CultureName);

            Assert.That((Day, Reading, Error), Is.EqualTo(((DateTime?)DateTime.MinValue, (SearchDateReading?)SearchDateReading.Culture, (Type?)null)));
        }

        // ---- the culture is left as it was ----

        [Test]
        public void TheReader_ChangesNoCulture([ValueSource(nameof(Cultures))] string CultureName)
        {
            CultureInfo.CurrentCulture = Culture(CultureName);
            CultureInfo Ui = CultureInfo.CurrentUICulture;
            foreach (string Text in new[] { "2027-06-05", "2027-6-5", "6/5/2027", "2027-02-30", "nothing" })
            {
                try
                {
                    SearchDateText.Read(Text);
                }
                catch (FormatException)
                {
                }
                Assert.That(CultureInfo.CurrentCulture, Is.EqualTo(Culture(CultureName)), Text);
                Assert.That(CultureInfo.CurrentUICulture, Is.EqualTo(Ui), Text);
            }
        }
    }
}
