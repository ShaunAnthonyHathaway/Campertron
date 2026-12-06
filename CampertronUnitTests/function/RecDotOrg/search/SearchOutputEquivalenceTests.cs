using System.Globalization;
using CampertronLibrary.function.RecDotOrg.search;

namespace CampertronUnitTests.function.RecDotOrg.search
{
    // v0.5.0's PR 1 (D171): the search's output for fixed synthetic input, held as a reference before the search's local
    // work is made faster (the plan's PR 4). SearchEquivalence runs each scenario in en-US and de-DE and writes all of
    // its output into a transcript; Reference holds each transcript's length and SHA-256. A change that leaves the
    // output as it is leaves every line of Reference as it is.
    //
    // When a transcript changes, the test says so and gives the scenario's new line. To see what changed, write the
    // transcripts of the commit before the change into a folder (CAMPERTRON_EQUIVALENCE_DUMP=<folder>, for one test
    // run), then run the changed code against them (CAMPERTRON_EQUIVALENCE_REFERENCE=<the same folder>): the first line
    // that differs is named, with its section. A line of Reference is replaced by hand, only when the output is meant to
    // change, and the pull request shows the replaced line.
    public class SearchOutputEquivalenceTests : SearchTestBase
    {
        internal const string DumpVariable = "CAMPERTRON_EQUIVALENCE_DUMP";
        internal const string ReferenceVariable = "CAMPERTRON_EQUIVALENCE_REFERENCE";

        private static readonly (string Scenario, string Culture, int Bytes, string Sha256)[] Reference =
        {
            ("one-date", "en-US", 15787, "e0a6e6db3b135af03b746b031a91b081b2bdb4ea9635cde0f090fe72bbacba50"),
            ("one-date", "de-DE", 15803, "cde0567a6e5e8aac65dc4a3535cfb9c3d6e32436e3490e8c667a3db1382798a0"),
            ("full-month", "en-US", 293554, "972c4d5bbed73876043b405a70e34613a62578da43b3a42e08463e2856d22e72"),
            ("full-month", "de-DE", 294266, "8586c1bf6a2b38f5db356c9f1db62a8bd1e7f8a25cec29ed8e7d536ebb004f70"),
            ("one-campsite", "en-US", 36850, "067a536c5214c9edad01bd0bccd3e888a72605a7926dfe17603f547d2b2500c3"),
            ("one-campsite", "de-DE", 36914, "a5023830149b66ef0d4150c2bb0f3a27beffdfdf29937c7958184f89048630cf"),
            ("multiple-campsites", "en-US", 175968, "aebdca9c54c5012801cb9dcf4210887394378e5f44373c3f36a17f2e25f9cdeb"),
            ("multiple-campsites", "de-DE", 176288, "75bbe20c2f5a2fb4999f321626aa98f7ed2337a19d99cf901f0ff30947cfa455"),
            ("no-matching-campsite", "en-US", 18307, "e5930be90c6d7e63af5cbf1ba43d89896ef464689ad5244fb76e72f564b8c42f"),
            ("no-matching-campsite", "de-DE", 18307, "d383ec0443387672845e93629f79fb901936ddf895588ae73c1a378790b1c676"),
            ("moving-stays", "en-US", 40340, "ae3e42c4e8fabf4901b5cdff754e033937c72f4a55b3e298ee950c423d812d0d"),
            ("moving-stays", "de-DE", 40540, "02ab61ce71439374608c314fb6e282c0a69217a5f3a91975710b15149c63f4f5"),
            ("same-campsite-stays", "en-US", 46599, "771c1d8786bfb761efa608494446db0603a3f77804716d21c1bc7bcc1cefd2fa"),
            ("same-campsite-stays", "de-DE", 46711, "af74baf215be84319960f80a1ec187d5f9b6f77126985cf4f6b83ad31992c1f8"),
            ("shared-campground-and-month", "en-US", 275700, "1686c5459b47c9ab3044984a4233aa689737b7ec598f877155094715b025ebbc"),
            ("shared-campground-and-month", "de-DE", 276268, "c48522b576be36fab21e67948f4472e4a9c381c98cd0e1d25a640a5209a1c77e"),
            ("duplicate-and-unsorted-dates", "en-US", 213436, "e5226013e4adb020e99e78e93707252f8235c09995c2fa6e0f7473a0e1f51cc7"),
            ("duplicate-and-unsorted-dates", "de-DE", 214092, "becf810782af9ad7281fc985dfc060d6d00b5346d149da4a79333a00def0fa04"),
            //v0.5.0's PR 4: three scenarios more; their lines are the search's output before that pull request changed how
            //it works, and the eighteen lines above are as they were
            ("nobody-fits", "en-US", 18298, "daf32a6e93e4f344d9dae120730f87d97778e4f828f088c214d738245e00d117"),
            ("nobody-fits", "de-DE", 18298, "210f6fb0d07676221b9959833faccfc9b70795639beaef0f81787814e2b5e62a"),
            ("nights-missing-zero-negative-one-and-more", "en-US", 545139, "996ecc2dd5e608a740157acf02a8bfa65968cfe12214eefad77a1fdebd0eae52"),
            ("nights-missing-zero-negative-one-and-more", "de-DE", 546211, "54a7722b1d8a95a723a3f0026b1a8efc66e517d610b4af94d0b4658ac9e31257"),
            ("written-dates", "en-US", 108748, "7a0cf998e8accc1812ea8907a0479b4de21dac667673ee1099136a6a0d6728fa"),
            ("written-dates", "de-DE", 108916, "97a7e751220a2f52f4f173b21a7ae579eca1c2a770039648b3b31f9eed451f82"),
        };

        private static string CachePath => Path.Join(SearchFixture.Root, "equivalence-cache");

        [OneTimeSetUp]
        public void WriteTheCache() => SearchEquivalence.WriteCache(CachePath);

        private static IEnumerable<TestCaseData> Cases() =>
            from Scenario in SearchEquivalence.Scenarios
            from Culture in SearchEquivalence.Cultures
            select new TestCaseData(Scenario.Name, Culture);

        private static IEnumerable<string> ScenarioNames() => SearchEquivalence.Scenarios.Select(S => S.Name);

        private EquivalenceCapture Capture(string Scenario, string Culture)
        {
            string Folder = Path.Join(ConfigPath, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Folder);
            return SearchEquivalence.Capture(SearchEquivalence.Scenario(Scenario), Culture, Folder, CachePath);
        }

        private List<string> Transcript(string Scenario, string Culture) => SearchEquivalence.Transcript(Capture(Scenario, Culture));

        private static string FileOf(string Folder, string Scenario, string Culture) => Path.Join(Folder, Scenario + "." + Culture + ".txt");

        // ---- the reference ----

        [TestCaseSource(nameof(Cases))]
        public void TheTranscript_IsTheReferences(string Scenario, string Culture)
        {
            List<string> Lines = Transcript(Scenario, Culture);
            byte[] Bytes = SearchEquivalence.Bytes(Lines);
            string Digest = SearchEquivalence.Digest(Lines);

            string? Dump = Environment.GetEnvironmentVariable(DumpVariable);
            if (!string.IsNullOrEmpty(Dump))
            {
                Directory.CreateDirectory(Dump);
                File.WriteAllBytes(FileOf(Dump, Scenario, Culture), Bytes);
            }
            string? Before = Environment.GetEnvironmentVariable(ReferenceVariable);
            if (!string.IsNullOrEmpty(Before))
            {
                string[] Kept = File.ReadAllText(FileOf(Before, Scenario, Culture)).Split('\n')[..^1];
                Assert.That(SearchEquivalence.FirstDifference(Kept, Lines), Is.Null, "the transcript against the one kept in " + Before);
            }

            var Line = Reference.Where(R => R.Scenario == Scenario && R.Culture == Culture).ToList();
            string Now = "(\"" + Scenario + "\", \"" + Culture + "\", " + Bytes.Length.ToString(CultureInfo.InvariantCulture) + ", \"" + Digest + "\"),";
            Assert.That(Line, Has.Count.EqualTo(1), "one line of Reference for the scenario and culture; its transcript now:\n            " + Now);
            Assert.That((Bytes.Length, Digest), Is.EqualTo((Line[0].Bytes, Line[0].Sha256)),
                "The output of \"" + Scenario + "\" in " + Culture + " is not the reference's. A change that only makes the search faster must leave it as it is. " +
                "To see the first line that changed: " + DumpVariable + " on the commit before the change, " + ReferenceVariable + " on the changed code. " +
                "Only if the output is meant to change, the scenario's line of Reference becomes:\n            " + Now);
        }

        [Test]
        public void TheReference_HasOneLineForEveryScenarioAndCulture_AndNoOther()
        {
            Assert.That(Reference.Select(R => (R.Scenario, R.Culture)), Is.EquivalentTo(Cases().Select(C => ((string)C.Arguments[0]!, (string)C.Arguments[1]!))));
            Assert.That(Reference.Select(R => R.Sha256), Is.All.Matches<string>(Hash => Hash.Length == 64 && Hash.All(C => "0123456789abcdef".Contains(C))));
            Assert.That(Reference.Select(R => R.Sha256).Distinct().Count(), Is.EqualTo(Reference.Length), "no two transcripts are the same");
        }

        // ---- the same input twice, and through both entries ----

        [TestCaseSource(nameof(Cases))]
        public void TheSameInput_GivesTheSameTranscript_EveryTime(string Scenario, string Culture)
        {
            Assert.That(SearchEquivalence.FirstDifference(Transcript(Scenario, Culture), Transcript(Scenario, Culture)), Is.Null);
        }

        // the search service keeps the stream the console's call gives for HtmlFile, value for value, and its typed
        // openings are the stream's
        [TestCaseSource(nameof(Cases))]
        public void TheSearchServicesStream_IsTheConsolesCalls_ValueForValue(string Scenario, string Culture)
        {
            EquivalenceCapture Captured = Capture(Scenario, Culture);
            foreach (SearchResult Search in Captured.Run.Searches)
            {
                List<ConsoleConfig.ConsoleConfigValue> Legacy = Captured.Streams.Single(S => S.Output == OutputType.HtmlFile && S.File == Search.FileName).Values;
                Assert.That(Search.OutputValues, Is.Not.Null, Search.FileName);
                Assert.That(SearchEquivalence.FirstDifference(Legacy.Select(SearchEquivalence.Line).ToList(), Search.OutputValues!.Select(SearchEquivalence.Line).ToList()), Is.Null, Search.FileName);
                Assert.That(Keys(CampsiteSearch.OpeningsOf(Legacy, CancellationToken.None, out _)), Is.EqualTo(Keys(Search.Openings)), Search.FileName);
            }
            Assert.That(Captured.Run.Status, Is.EqualTo(SearchRunStatus.Completed));
        }

        // the typed results are written in no culture; the text is (a month's name, a date), so the two transcripts differ
        [TestCaseSource(nameof(ScenarioNames))]
        public void TheTypedResults_AreTheSameInBothCultures_AndTheTextIsNot(string Scenario)
        {
            EquivalenceCapture English = Capture(Scenario, "en-US");
            EquivalenceCapture German = Capture(Scenario, "de-DE");
            Assert.That(SearchEquivalence.FirstDifference(SearchEquivalence.Typed(English.Run), SearchEquivalence.Typed(German.Run)), Is.Null);
            Assert.That(German.Filtered.Select(F => (F.Output, string.Join(",", F.Hits))), Is.EqualTo(English.Filtered.Select(F => (F.Output, string.Join(",", F.Hits)))));
            Assert.That(SearchEquivalence.Digest(SearchEquivalence.Transcript(German)), Is.Not.EqualTo(SearchEquivalence.Digest(SearchEquivalence.Transcript(English))),
                "the culture is really the capture's");
        }

        // ---- what the scenarios hold: a reference of nothing would prove nothing ----

        [Test]
        public void TheScenarios_HoldWhatTheirNamesSay()
        {
            SearchResult Of(string Scenario, string File = "Trip.yaml") => Capture(Scenario, "en-US").Run.Searches.Single(S => S.FileName == File);
            DateTime Day(int Month, int Number) => new DateTime(2027, Month, Number);

            Assert.That(Of("one-date").Openings.Select(O => (O.CampsiteId, O.Night)), Is.EqualTo(new[] { ("9020", Day(6, 18)), ("9300", Day(6, 18)) }), "one date, two campsites, not its neighbors");
            SearchResult Month = Of("full-month");
            Assert.That((Month.Openings.Select(O => O.Night).Distinct().Count(), Month.Openings.Min(O => O.Night), Month.Openings.Max(O => O.Night)), Is.EqualTo((26, Day(7, 1), Day(7, 31))),
                "a whole month: twenty-six of July's nights, from its first to its last");
            Assert.That(Month.Sites.Select(S => S.CampsiteId), Is.EqualTo(new[] { "9020", "9101", "9102", "9110", "9300" }), "every campsite for two people that a cache knows");
            Assert.That(Of("one-campsite").Sites.Select(S => (S.CampsiteId, S.Nights.Count)), Is.EqualTo(new[] { ("9101", 6) }), "one campsite, in both months");
            Assert.That(Of("multiple-campsites").Sites, Has.Count.EqualTo(5));

            EquivalenceCapture Nothing = Capture("no-matching-campsite", "en-US");
            Assert.That(Nothing.Run.Searches.Select(S => (S.State, S.Openings.Count)), Is.All.EqualTo((SearchState.Complete, 0)),
                "the campsite for groups and the campsite no cache knows are open every night, and neither is a result");
            Assert.That(Nothing.Streams.Single(S => S.Output == OutputType.HtmlFile && S.File == "Nights.yaml").Values.Count(V => V.Kind == ConsoleConfig.OutputKind.NoEntries), Is.EqualTo(2));

            SearchResult Moving = Of("moving-stays", "Stay.yaml");
            Assert.That(Moving.AcrossStays.Select(S => (S.FirstNight, S.Nights, S.EveryNight.Count)), Is.EqualTo(new[] { (Day(6, 27), 6, 0), (Day(7, 4), 3, 0) }),
                "two stays across campsites, the first over the month's end, no campsite open every night");
            Assert.That(Moving.AcrossStays[0].Openings.Select(O => O.CampsiteId).Distinct().Count(), Is.EqualTo(4), "four campsites in one stay");

            SearchResult Staying = Of("same-campsite-stays", "Stay.yaml");
            Assert.That(Staying.StayAtOneCampsite, Is.True);
            Assert.That(Staying.Sites.SelectMany(S => S.Stays.Select(Stay => (S.CampsiteId, Stay.FirstNight, Stay.Nights))), Is.EqualTo(new[]
            {
                ("9020", Day(6, 27), 2), ("9020", Day(7, 5), 2), ("9101", Day(6, 28), 3), ("9300", Day(6, 30), 3)
            }), "each stay at one campsite; the single nights of 9102 and 9110 are none");

            EquivalenceCapture Shared = Capture("shared-campground-and-month", "en-US");
            Assert.That(Shared.Run.Searches, Has.Count.EqualTo(5));
            Assert.That(Shared.Asked, Has.Count.EqualTo(2), "four searches of one campground and month ask for it once; the fifth is another campground's");
            Assert.That(Shared.Run.Searches.Select(S => S.Openings.Count), Is.All.GreaterThan(0));

            EquivalenceCapture Dates = Capture("duplicate-and-unsorted-dates", "en-US");
            Assert.That(Dates.Run.Searches[0].Openings.Select(O => O.Night).Distinct(), Is.EqualTo(new[] { Day(6, 19), Day(6, 20), Day(6, 22), Day(7, 1), Day(7, 2) }),
                "seven dates written, five nights: each once, in order");
            Assert.That(Dates.Run.Searches[1].AcrossStays.Select(S => (S.FirstNight, S.Nights, S.EveryNight.Count)), Is.EqualTo(new[] { (Day(6, 19), 2, 4), (Day(7, 1), 2, 4) }));
        }

        // ---- the transcript notices: a change of order, of a tag, of a boundary or of a stay's campsites is a difference ----

        private static List<ConsoleConfig.ConsoleConfigValue> StreamOf(EquivalenceCapture Captured, OutputType Output, string File) =>
            Captured.Streams.Single(S => S.Output == Output && S.File == File).Values;

        // the capture's transcript differs from the unchanged one, and the first difference is in the section named
        private void AssertNoticed(string Scenario, Action<EquivalenceCapture> Change, string Section)
        {
            List<string> Unchanged = Transcript(Scenario, "en-US");
            EquivalenceCapture Changed = Capture(Scenario, "en-US");
            Change(Changed);
            List<string> Lines = SearchEquivalence.Transcript(Changed);
            string? Difference = SearchEquivalence.FirstDifference(Unchanged, Lines);
            Assert.That(Difference, Is.Not.Null, "the change is a difference");
            Assert.That(Difference, Does.Contain("in section \"" + Section + "\""), "and the difference is named where it is");
            Assert.That(SearchEquivalence.Digest(Lines), Is.Not.EqualTo(SearchEquivalence.Digest(Unchanged)), "so the reference's digest would not be met");
        }

        [Test]
        public void TwoResultsInAnotherOrder_AreADifference()
        {
            //two campsites' records of one night exchanged: the same values, the same text length, another order
            AssertNoticed("one-date", Captured =>
            {
                List<ConsoleConfig.ConsoleConfigValue> Values = StreamOf(Captured, OutputType.HtmlFile, "Trip.yaml");
                List<int> Records = Enumerable.Range(0, Values.Count).Where(I => Values[I].Kind == ConsoleConfig.OutputKind.Availability).ToList();
                Assert.That(Records, Has.Count.EqualTo(2));
                int Length = Records[1] - Records[0];
                List<ConsoleConfig.ConsoleConfigValue> First = Values.GetRange(Records[0], Length);
                Values.RemoveRange(Records[0], Length);
                Values.InsertRange(Records[0] + Length, First);
            }, "text HtmlFile Trip.yaml");
            //the typed openings in another order
            AssertNoticed("one-date", Captured =>
            {
                SearchResult Trip = Captured.Run.Searches[0];
                Captured.Run = Captured.Run with { Searches = new[] { Trip with { Openings = Trip.Openings.Reverse().ToList() } } };
            }, "typed");
            //the searches of a run in another order
            AssertNoticed("shared-campground-and-month", Captured => Captured.Run = Captured.Run with { Searches = Captured.Run.Searches.Reverse().ToList() }, "typed");
        }

        [Test]
        public void AValueWithAnotherTag_IsADifference()
        {
            //the text is the same: only the tag a renderer reads changes
            AssertNoticed("one-date", Captured => StreamOf(Captured, OutputType.Email, "Trip.yaml").First(V => V.Kind == ConsoleConfig.OutputKind.Availability).Kind = ConsoleConfig.OutputKind.Detail,
                "values Email Trip.yaml 30");
            AssertNoticed("moving-stays", Captured => StreamOf(Captured, OutputType.Console, "Stay.yaml").First(V => V.Kind == ConsoleConfig.OutputKind.ConsecutiveDate).Kind = ConsoleConfig.OutputKind.Availability,
                "values Console Stay.yaml " + StreamOf(Capture("moving-stays", "en-US"), OutputType.Console, "Stay.yaml").Count);
            AssertNoticed("one-date", Captured => StreamOf(Captured, OutputType.HtmlFile, "Trip.yaml")[1].Color = ConsoleColor.Green, "values HtmlFile Trip.yaml 30");
        }

        [Test]
        public void AMovedBoundary_IsADifference()
        {
            //a stay's boundary: the value that begins the second stay moved one record on, so a night changes its stay
            AssertNoticed("moving-stays", Captured =>
            {
                List<ConsoleConfig.ConsoleConfigValue> Values = StreamOf(Captured, OutputType.HtmlFile, "Stay.yaml");
                int Second = Values.FindLastIndex(V => V.Kind == ConsoleConfig.OutputKind.ConsecutiveStay);
                int Next = Values.FindIndex(Second + 1, V => V.Kind == ConsoleConfig.OutputKind.ConsecutiveDate);
                int After = Values.FindIndex(Next + 1, V => V.Kind == ConsoleConfig.OutputKind.ConsecutiveDate);
                Assert.That((Second >= 0, Next > Second, After > Next), Is.EqualTo((true, true, true)));
                ConsoleConfig.ConsoleConfigValue Boundary = Values[Second];
                Values.RemoveAt(Second);
                Values.Insert(After - 1, Boundary);
            }, "text HtmlFile Stay.yaml");
            //a stay's length
            AssertNoticed("moving-stays", Captured => StreamOf(Captured, OutputType.HtmlFile, "Stay.yaml").First(V => V.Kind == ConsoleConfig.OutputKind.ConsecutiveStay).Metadata!.Nights--,
                "values HtmlFile Stay.yaml " + StreamOf(Capture("moving-stays", "en-US"), OutputType.HtmlFile, "Stay.yaml").Count);
            //a search's boundary: the last value of one search's stream moved to the start of the next search's
            AssertNoticed("shared-campground-and-month", Captured =>
            {
                List<ConsoleConfig.ConsoleConfigValue> One = StreamOf(Captured, OutputType.HtmlFile, "One.yaml");
                List<ConsoleConfig.ConsoleConfigValue> Two = StreamOf(Captured, OutputType.HtmlFile, "Two.yaml");
                Two.Insert(0, One[^1]);
                One.RemoveAt(One.Count - 1);
            }, "text HtmlFile One.yaml");
            //a search's header naming another search
            AssertNoticed("shared-campground-and-month", Captured => StreamOf(Captured, OutputType.Email, "Two.yaml").First(V => V.Kind == ConsoleConfig.OutputKind.SearchHeader).Metadata!.SearchName = "One search",
                "values Email Two.yaml " + StreamOf(Capture("shared-campground-and-month", "en-US"), OutputType.Email, "Two.yaml").Count);
        }

        [Test]
        public void AnotherCampsiteInAStay_IsADifference()
        {
            //a stay across campsites: one night's campsite is another one, in the value's metadata only (the text is unchanged)
            AssertNoticed("moving-stays", Captured =>
            {
                ConsoleConfig.ConsoleConfigValue Night = StreamOf(Captured, OutputType.HtmlFile, "Stay.yaml").First(V => V.Kind == ConsoleConfig.OutputKind.ConsecutiveDate && V.Metadata!.CampsiteID == "9101");
                Night.Metadata!.CampsiteID = "9102";
            }, "values HtmlFile Stay.yaml " + StreamOf(Capture("moving-stays", "en-US"), OutputType.HtmlFile, "Stay.yaml").Count);
            //the typed stay: the night of 29 June at another campsite
            AssertNoticed("moving-stays", Captured =>
            {
                SearchResult Stay = Captured.Run.Searches[0];
                Captured.Run = Captured.Run with
                {
                    Searches = new[] { Stay with { Openings = Stay.Openings.Select(O => O.CampsiteId == "9101" && O.Night == new DateTime(2027, 6, 29) ? O with { CampsiteId = "9102" } : O).ToList() } }
                };
            }, "typed");
            //what the monitoring hands on for its history: one opening less
            AssertNoticed("moving-stays", Captured => Captured.Filtered.Single(F => F.Output == OutputType.Email).Hits.RemoveAt(0), "handed-on Email");
        }

        [Test]
        public void AnotherStayAtOneCampsite_IsADifference()
        {
            //the campsite of a stay's night, in the metadata only
            AssertNoticed("same-campsite-stays", Captured =>
            {
                ConsoleConfig.ConsoleConfigValue Night = StreamOf(Captured, OutputType.Email, "Stay.yaml").Last(V => V.Kind == ConsoleConfig.OutputKind.ConsecutiveDate);
                Night.Metadata!.CampsiteID = "9110";
            }, "values Email Stay.yaml " + StreamOf(Capture("same-campsite-stays", "en-US"), OutputType.Email, "Stay.yaml").Count);
            //a night of a stay a day later
            AssertNoticed("same-campsite-stays", Captured =>
            {
                ConsoleConfig.ConsoleConfigValue Night = StreamOf(Captured, OutputType.HtmlFile, "Stay.yaml").First(V => V.Kind == ConsoleConfig.OutputKind.ConsecutiveDate);
                Night.Metadata!.Date = Night.Metadata.Date!.Value.AddDays(1);
            }, "values HtmlFile Stay.yaml " + StreamOf(Capture("same-campsite-stays", "en-US"), OutputType.HtmlFile, "Stay.yaml").Count);
            //the typed stays: a campsite's nights without one, so its stay is shorter
            AssertNoticed("same-campsite-stays", Captured =>
            {
                SearchResult Stay = Captured.Run.Searches[0];
                List<SearchOpening> Fewer = Stay.Openings.Where(O => !(O.CampsiteId == "9101" && O.Night == new DateTime(2027, 6, 30))).ToList();
                Captured.Run = Captured.Run with { Searches = new[] { Stay with { Openings = Fewer, Sites = CampsiteSearch.SitesOf(Fewer) } } };
            }, "typed");
        }

        // one character of one value, anywhere, is a difference: the comparison is of bytes
        [Test]
        public void OneChangedCharacter_IsADifference_AndEqualTranscriptsAreNone()
        {
            AssertNoticed("one-date", Captured => StreamOf(Captured, OutputType.Console, "Trip.yaml")[^1].ConfigValue = " ", "text Console Trip.yaml");
            AssertNoticed("one-date", Captured => Captured.Asked.Add("another request"), "asked");
            List<string> Lines = Transcript("one-date", "en-US");
            Assert.That(SearchEquivalence.FirstDifference(Lines, Lines.ToList()), Is.Null);
            Assert.That(SearchEquivalence.FirstDifference(Lines, Lines.Take(Lines.Count - 1).ToList()), Does.Contain("actual:   (no line)"), "a transcript that ends early");
            Assert.That(SearchEquivalence.FirstDifference(Lines, Lines.Append("one more").ToList()), Does.Contain("expected: (no line)"));
        }
    }
}
