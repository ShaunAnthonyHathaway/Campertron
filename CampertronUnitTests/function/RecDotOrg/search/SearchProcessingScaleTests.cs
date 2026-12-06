using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using CampertronLibrary.function.RecDotOrg.data;
using CampertronLibrary.function.RecDotOrg.search;

namespace CampertronUnitTests.function.RecDotOrg.search
{
    // v0.5.0's PR 4 (SA-10, SA-11): what a search reads from the cache, counted, at a size that shows it, and its output
    // held as it was. Before that pull request a search read both detail files of a campsite twice for every night the
    // campsite was open in a month, whatever the search asked for: 24,800 reads for one search of a month of a campground
    // with 200 campsites, also when it asked for one night at one campsite. Now a campsite's two files are read at most
    // once for a run, and only when a search needs them: the equipment for a search with an equipment list, the
    // attributes for one with an attribute list, both for an opening the search shows.
    //
    // The numbers each test asserts follow from the search's rule and are counted, never timed: a campsite's files are
    // read when one of its nights passes every condition that needs no file (the party's size, the night still ahead,
    // the search's dates and weekdays, the campsite's type and name), so the reads are bounded by the campsites, not by
    // the campsite-nights. Reference holds each scenario's output (the length and SHA-256 of its values and of what it
    // hands on), taken from the search as it was before that pull request changed how it works: an unchanged line is an
    // unchanged output. Elapsed time and allocated bytes are written down for a maintainer (SearchScale.Measure,
    // CAMPERTRON_SEARCH_MEASUREMENTS) and are never a condition.
    public class SearchProcessingScaleTests : SearchTestBase
    {
        private static readonly ScaleCampground Two = SearchScale.Two;
        private static readonly ScaleCampground Three = SearchScale.Three;
        private static readonly DateTime Night = new DateTime(2027, 7, 15);

        internal static string CachePath => Path.Join(SearchFixture.Root, "scale-cache");

        [OneTimeSetUp]
        public void WriteTheCaches()
        {
            SearchScale.WriteCache(CachePath, Two);
            SearchScale.WriteCache(CachePath, Three);
        }

        private static readonly (string Scenario, int Bytes, string Sha256)[] Reference =
        {
            ("200-one-night-one-campsite", 1975, "95c653a537fadb0d5448b835817c2779a902028614ed81f9c9e2a26a98c11929"),
            ("200-one-night", 174785, "eba20984bea6121e015a643e6cd25441da44b1109b17903cc7cbeb8c3da052fa"),
            ("200-one-night-nobody-fits", 1500, "fbd7bedba001ae77fc06f4f09d22b287a63fc34509e0602922517e2ad1b8da06"),
            ("200-one-night-equipment", 129885, "f8ef8b3c130a1aed7f8598529067e57258fbd87eced48e1ba4093e15e08a130b"),
            ("200-one-night-attributes", 59296, "d6a64d521ca508322827151f7d0e6bad11eddd70b1a6be70e1afa0d691506aff"),
            ("200-month", 5378786, "0080a55106d05a5fd410d6c4359db59c5e743eb26ba9c773597f104df3e980a1"),
            ("200-month-moving-stays", 3492442, "aff8c1d2a162e0475787abf55e504ff725d723cf84b687ec0bf91ef62d6c5aea"),
            ("200-month-stays-at-one-campsite", 3630875, "ed881c7c6cbbddfd52d05cbea28b672814f0c3061e36285da82a843d91345410"),
            ("200-month-one-in-ten", 538927, "a7858a9577441b1ca97829a33a3da535c3ed3cbc9b8b1ebd0ab701aa80a8efc9"),
            ("200-month-one-in-ten-moving-stays", 350273, "c972a57ed49c64c0715bb09ea779e22376dcf94126479aaff49dff06079b406c"),
            ("200-month-one-in-ten-stays-at-one-campsite", 633, "3c4830dd13995e81f0b4eaae2958283009e67f1740b7561a15e5b8f1ea869a34"),
            ("360-month", 9680959, "470b79634b8cb4692882a4001a53bdee884f9a52f195846ef456f07f70c9ff42"),
            ("360-month-moving-stays", 6285534, "dd7ade45300085a68a8c5d2419c77e3cd831d006f79704dad69a5de9bed9cc21"),
            ("360-month-stays-at-one-campsite", 6535087, "2fbf14ee17a0ec3bbf97dd448165c8955fa5d67bd7fb0c298e1caeb52ce0b1be"),
            ("360-run-of-five-searches", 29063840, "af7bd0c4c67875d2a5720e672c15c668468f5631d28d0e86b474e7af4e069e57"),
            ("200-ragged-stays-at-one-campsite", 2079034, "ae5346b8faf130cd90ce20de0ac2cdcfb14df511b16b6de8ec4bb398112c1f93"),
            ("200-ragged-moving-stays", 2508292, "2d7c84ac61a3e75c0e5781177a9a2839d544caef83b928086bede733c60bc4ec"),
        };

        private ScaleMeasurement Search(string Scenario, ScaleCampground Campground, Func<int, DateTime, bool> Open, string Text, RunningData? Shared = null) =>
            SearchScale.Measure(Scenario, Text, Shared ?? SearchScale.RunWith(Campground, Open), ConfigPath, CachePath);

        // the output is the reference's, and the search read what its rule says and no file twice
        private static void AssertIs(ScaleMeasurement Measured, int Hits, int Equipment, int Attributes)
        {
            var Line = Reference.Where(R => R.Scenario == Measured.Scenario).ToList();
            string Now = "(\"" + Measured.Scenario + "\", " + Measured.Bytes.ToString(CultureInfo.InvariantCulture) + ", \"" + Measured.Digest + "\"),";
            Assert.Multiple(() =>
            {
                Assert.That(Line, Has.Count.EqualTo(1), "one line of Reference for the scenario; its output now:\n            " + Now);
                if (Line.Count == 1)
                {
                    Assert.That((Measured.Bytes, Measured.Digest), Is.EqualTo((Line[0].Bytes, Line[0].Sha256)),
                        "The output of \"" + Measured.Scenario + "\" is not the reference's: a change of how the search works must leave it as it is. Its output now:\n            " + Now);
                }
                Assert.That(Measured.Hits, Is.EqualTo(Hits), "the openings handed on");
                Assert.That(Measured.Reads.Equipment, Is.EqualTo(Equipment), "equipment files read");
                Assert.That(Measured.Reads.Attributes, Is.EqualTo(Attributes), "attribute files read");
                Assert.That(Measured.Reads.Campground, Is.EqualTo(2), "the campground's own two files, once for the search");
                Assert.That(Measured.Reads.Other, Is.Zero, "no other file");
                Assert.That(Measured.Reads.MostReadsOfOneFile, Is.LessThanOrEqualTo(1), "no file is read twice");
            });
        }

        // ---- 200 campsites, every night of the month open at each: 6,200 open campsite-nights ----

        [Test]
        public void OneNightAtOneCampsite_ReadsThatCampsitesTwoFiles_AndNoOther()
        {
            ScaleMeasurement Measured = Search("200-one-night-one-campsite", Two, SearchScale.FullyOpen,
                SearchScale.SearchText("One", Two, SearchScale.OneDate(Night), Extra: "includeSites:\n- " + SearchScale.SiteName(99) + "\n"));

            AssertIs(Measured, Hits: 1, Equipment: 1, Attributes: 1);
            Assert.That(Measured.Reads.SitesWithEquipment.Concat(Measured.Reads.SitesWithAttributes).Distinct(), Is.EqualTo(new[] { SearchScale.SiteId(Two, 99) }),
                "only the campsite the search names");
        }

        [Test]
        public void OneNightAtEveryCampsite_ReadsEachCampsitesFilesOnce_NotOnceForEveryNightOfTheMonth()
        {
            ScaleMeasurement Measured = Search("200-one-night", Two, SearchScale.FullyOpen, SearchScale.SearchText("Night", Two, SearchScale.OneDate(Night)));

            AssertIs(Measured, Hits: 200, Equipment: 200, Attributes: 200);
        }

        [Test]
        public void OneNightWhereNobodyFits_ReadsNoCampsitesFiles()
        {
            ScaleMeasurement Measured = Search("200-one-night-nobody-fits", Two, SearchScale.FullyOpen, SearchScale.SearchText("Crowd", Two, SearchScale.OneDate(Night), Humans: 40));

            AssertIs(Measured, Hits: 0, Equipment: 0, Attributes: 0);
        }

        [Test]
        public void AWholeMonthOfSingleNights_ReadsEachCampsitesFilesOnce()
        {
            ScaleMeasurement Measured = Search("200-month", Two, SearchScale.FullyOpen, SearchScale.SearchText("Month", Two, SearchScale.WholeJuly));

            AssertIs(Measured, Hits: 200 * 31, Equipment: 200, Attributes: 200);
        }

        [Test]
        public void AWholeMonthOfStaysAcrossCampsites_ReadsEachCampsitesFilesOnce()
        {
            ScaleMeasurement Measured = Search("200-month-moving-stays", Two, SearchScale.FullyOpen, SearchScale.SearchText("Moving", Two, SearchScale.WholeJuly, 3));

            AssertIs(Measured, Hits: 200 * 31, Equipment: 200, Attributes: 200);
        }

        [Test]
        public void AWholeMonthOfStaysAtOneCampsite_ReadsEachCampsitesFilesOnce()
        {
            ScaleMeasurement Measured = Search("200-month-stays-at-one-campsite", Two, SearchScale.FullyOpen, SearchScale.SearchText("Staying", Two, SearchScale.WholeJuly, 3, OneCampsite: true));

            AssertIs(Measured, Hits: 200 * 31, Equipment: 200, Attributes: 200);
        }

        // an equipment list needs each candidate's equipment, and only an opening that is shown needs the attributes
        [Test]
        public void OneNightWithAnEquipmentList_ReadsEveryCandidatesEquipment_AndOnlyTheShownCampsitesAttributes()
        {
            int Tents = Enumerable.Range(0, Two.Sites).Count(SearchScale.PermitsTent);
            ScaleMeasurement Measured = Search("200-one-night-equipment", Two, SearchScale.FullyOpen,
                SearchScale.SearchText("Tents", Two, SearchScale.OneDate(Night), Extra: "includeEquipment:\n- Tent\n"));

            Assert.That(Tents, Is.EqualTo(150));
            AssertIs(Measured, Hits: Tents, Equipment: 200, Attributes: Tents);
        }

        // an attribute list needs each candidate's attributes, and only an opening that is shown needs the equipment
        [Test]
        public void OneNightWithAnAttributeList_ReadsEveryCandidatesAttributes_AndOnlyTheShownCampsitesEquipment()
        {
            int NoPets = Enumerable.Range(0, Two.Sites).Count(Index => Index % 3 == 0);
            ScaleMeasurement Measured = Search("200-one-night-attributes", Two, SearchScale.FullyOpen,
                SearchScale.SearchText("NoPets", Two, SearchScale.OneDate(Night), Extra: "filterMatching: Exact\nincludeAttributes:\n- Pets Allowed:No\n"));

            Assert.That(NoPets, Is.EqualTo(67));
            AssertIs(Measured, Hits: NoPets, Equipment: NoPets, Attributes: 200);
        }

        // ---- 200 campsites, about one campsite-night in ten open ----

        [Test]
        public void AMonthWithOneNightInTenOpen_ReadsTheFilesOfTheCampsitesWithAnOpening()
        {
            ScaleMeasurement Measured = Search("200-month-one-in-ten", Two, SearchScale.OneInTen, SearchScale.SearchText("Sparse", Two, SearchScale.WholeJuly));

            AssertIs(Measured, Hits: 620, Equipment: 200, Attributes: 200);
        }

        [Test]
        public void AMonthWithOneNightInTenOpen_AsStays_ReadsTheSameFiles()
        {
            ScaleMeasurement Moving = Search("200-month-one-in-ten-moving-stays", Two, SearchScale.OneInTen, SearchScale.SearchText("SparseMoving", Two, SearchScale.WholeJuly, 3));
            //no campsite has two of its nights in a row: its files are read for its candidate nights, and no stay is found
            ScaleMeasurement Staying = Search("200-month-one-in-ten-stays-at-one-campsite", Two, SearchScale.OneInTen,
                SearchScale.SearchText("SparseStaying", Two, SearchScale.WholeJuly, 3, OneCampsite: true));

            AssertIs(Moving, Hits: 620, Equipment: 200, Attributes: 200);
            AssertIs(Staying, Hits: 0, Equipment: 200, Attributes: 200);
        }

        // ---- 360 campsites (the largest campground of the bundled data), every night open: 11,160 open campsite-nights ----

        [Test]
        public void TheLargestCampgroundsMonth_ReadsEachCampsitesFilesOnce()
        {
            ScaleMeasurement Measured = Search("360-month", Three, SearchScale.FullyOpen, SearchScale.SearchText("Month", Three, SearchScale.WholeJuly));

            AssertIs(Measured, Hits: 360 * 31, Equipment: 360, Attributes: 360);
        }

        [Test]
        public void TheLargestCampgroundsMonth_AsStays_ReadsEachCampsitesFilesOnce()
        {
            ScaleMeasurement Moving = Search("360-month-moving-stays", Three, SearchScale.FullyOpen, SearchScale.SearchText("Moving", Three, SearchScale.WholeJuly, 3));
            ScaleMeasurement Staying = Search("360-month-stays-at-one-campsite", Three, SearchScale.FullyOpen, SearchScale.SearchText("Staying", Three, SearchScale.WholeJuly, 3, OneCampsite: true));

            AssertIs(Moving, Hits: 360 * 31, Equipment: 360, Attributes: 360);
            AssertIs(Staying, Hits: 360 * 31, Equipment: 360, Attributes: 360);
        }

        // ---- several searches of one run ----

        // the searches of the run below, in its order: all of the largest campground and of July
        private static readonly (string File, string Text, int Openings)[] RunSearches =
        {
            ("Month.yaml", SearchScale.SearchText("Month", Three, SearchScale.WholeJuly), 360 * 31),
            ("One.yaml", SearchScale.SearchText("One", Three, SearchScale.WholeJuly, Extra: "includeSites:\n- " + SearchScale.SiteName(200) + "\n"), 31),
            ("Crowd.yaml", SearchScale.SearchText("Crowd", Three, SearchScale.WholeJuly, Humans: 40), 0),
            ("Moving.yaml", SearchScale.SearchText("Moving", Three, SearchScale.WholeJuly, 3), 360 * 31),
            ("Staying.yaml", SearchScale.SearchText("Staying", Three, SearchScale.WholeJuly, 3, OneCampsite: true), 360 * 31)
        };

        private (SearchRunResult Result, ReadCounts Reads, List<string> Asked) RunTheSearches(CancellationToken Token = default, Action<string>? OnRead = null)
        {
            foreach ((string Name, string Text, _) in RunSearches)
            {
                File.WriteAllText(Path.Join(ConfigPath, Name), Text);
            }
            var Asked = new ConcurrentQueue<string>();
            SearchRunPlan Plan = CampsiteSearch.Plan(new SearchRunRequest(ConfigPath, CachePath, RunSearches.Select(S => S.File).ToArray()), SearchScale.Clock);
            using var Reads = new CacheReads(CachePath, OnRead);
            SearchRunResult Result = RunOf(Plan, new SearchHostOptions
            {
                Transport = (Request, RequestToken) =>
                {
                    Asked.Enqueue(Request.Url);
                    return new SearchResponse(200, SearchScale.Month(Three, Request.Month, SearchScale.FullyOpen));
                },
                RetryDelay = TimeSpan.Zero,
                HeavyTrafficDelay = TimeSpan.Zero,
                Now = () => SearchScale.Clock,
                KeepOutputValues = true
            }, Token);
            return (Result, Reads.Snapshot(), Asked.ToList());
        }

        // five searches of one campground and month in one run: one request, as before; each campsite's two files read
        // once for the run, whichever search needed them first; each search's results its own
        [Test]
        public void FiveSearchesOfOneCampgroundAndMonth_ShareOneRequest_AndReadEachCampsitesFilesOnceForTheRun()
        {
            (SearchRunResult Result, ReadCounts Reads, List<string> Asked) = RunTheSearches();

            var Lines = new List<string>(SearchEquivalence.Typed(Result));
            foreach (SearchResult Each in Result.Searches)
            {
                Lines.Add("## values " + Each.FileName);
                Lines.AddRange(Each.OutputValues!.Select(SearchEquivalence.Line));
            }
            var Measured = new ScaleMeasurement("360-run-of-five-searches", new List<ConsoleConfig.ConsoleConfigValue>(), Result.Searches.Sum(S => S.Openings.Count), Reads, 0, Result.Elapsed,
                SearchEquivalence.Bytes(Lines).Length, SearchEquivalence.Digest(Lines));
            Measured.Record();
            var Line = Reference.Where(R => R.Scenario == Measured.Scenario).ToList();
            string Now = "(\"" + Measured.Scenario + "\", " + Measured.Bytes.ToString(CultureInfo.InvariantCulture) + ", \"" + Measured.Digest + "\"),";
            Assert.Multiple(() =>
            {
                Assert.That(Line, Has.Count.EqualTo(1), Now);
                if (Line.Count == 1)
                {
                    Assert.That((Measured.Bytes, Measured.Digest), Is.EqualTo((Line[0].Bytes, Line[0].Sha256)), "the run's typed results and streams are the reference's; now:\n            " + Now);
                }
                Assert.That(Result.Status, Is.EqualTo(SearchRunStatus.Completed));
                Assert.That(Asked, Is.EqualTo(new[] { Url(Three.Id, SearchScale.July) }), "one request for the month the five searches share");
                Assert.That((Result.RequestsPlanned, Result.RequestsCompleted, Result.RequestsFailed), Is.EqualTo((1, 1, 0)));
                Assert.That(Result.Searches.Select(S => S.Openings.Count), Is.EqualTo(RunSearches.Select(S => S.Openings)), "each search's own openings");
                Assert.That(Reads.Equipment, Is.EqualTo(360), "each campsite's equipment once for the run");
                Assert.That(Reads.Attributes, Is.EqualTo(360), "each campsite's attributes once for the run");
                Assert.That(Reads.DetailPaths.GroupBy(P => P, StringComparer.Ordinal).Max(G => G.Count()), Is.EqualTo(1), "no campsite's file twice");
                //the campground's name once for the run, and its two files once for each search
                Assert.That(Reads.Campground, Is.EqualTo(1 + 2 * RunSearches.Length));
                Assert.That(Reads.Other, Is.Zero);
            });
        }

        // ---- stays over three months, with gaps, with campsites listed twice ----

        private static readonly DateTime RaggedFirst = new DateTime(2027, 6, 20);
        private static readonly DateTime RaggedLast = new DateTime(2027, 8, 10);
        private static readonly Func<int, bool> ListedTwice = Index => Index % 50 == 7;

        private static IEnumerable<DateTime> RaggedNights() => Enumerable.Range(0, (RaggedLast - RaggedFirst).Days + 1).Select(Day => RaggedFirst.AddDays(Day));

        // runs of one to five nights at each campsite, over two months' ends, four campsites listed twice in every month:
        // a stay at one campsite is a run of three nights or more of that campsite, whole, and a campsite listed twice
        // has each of its nights twice (the console's and the monitoring's call repeats them, as before)
        [Test]
        public void StaysAtOneCampsite_WithGapsAndCampsitesListedTwice_OverThreeMonths_AreTheReferences()
        {
            int Expected = 0;
            for (int Index = 0; Index < Two.Sites; Index++)
            {
                int Run = 0;
                foreach (DateTime Each in RaggedNights().Append(DateTime.MaxValue))
                {
                    if (Each != DateTime.MaxValue && SearchScale.Ragged(Index, Each))
                    {
                        Run++;
                        continue;
                    }
                    Expected += Run >= 3 ? Run * (ListedTwice(Index) ? 2 : 1) : 0;
                    Run = 0;
                }
            }

            ScaleMeasurement Measured = SearchScale.Measure("200-ragged-stays-at-one-campsite",
                SearchScale.SearchText("RaggedStaying", Two, SearchScale.Range(RaggedFirst, RaggedLast), 3, OneCampsite: true),
                SearchScale.RunWith(Two, SearchScale.Ragged, ListedTwice), ConfigPath, CachePath);

            AssertIs(Measured, Hits: Expected, Equipment: 200, Attributes: 200);
        }

        // the same nights as stays across campsites: some campsite is open every night, so every opening is part of the
        // one stay, a campsite listed twice once
        [Test]
        public void StaysAcrossCampsites_WithGapsAndCampsitesListedTwice_OverThreeMonths_AreTheReferences()
        {
            int Expected = Enumerable.Range(0, Two.Sites).Sum(Index => RaggedNights().Count(Each => SearchScale.Ragged(Index, Each)));

            ScaleMeasurement Measured = SearchScale.Measure("200-ragged-moving-stays",
                SearchScale.SearchText("RaggedMoving", Two, SearchScale.Range(RaggedFirst, RaggedLast), 3),
                SearchScale.RunWith(Two, SearchScale.Ragged, ListedTwice), ConfigPath, CachePath);

            AssertIs(Measured, Hits: Expected, Equipment: 200, Attributes: 200);
        }

        // the stays at one campsite index a campsite's nights once (SA-11). Before, every opening of the search was
        // enumerated again for each campsite and night, which for 11,160 openings allocated about a gigabyte more than
        // the same month's single nights. What the calling thread allocates is counted, not timed; the bound is wide
        [Test]
        public void StaysAtOneCampsite_CostAboutWhatTheMonthsNightsCost_NotTheirSquare()
        {
            ScaleMeasurement Nights = Search("360-month", Three, SearchScale.FullyOpen, SearchScale.SearchText("Month", Three, SearchScale.WholeJuly));
            ScaleMeasurement Staying = Search("360-month-stays-at-one-campsite", Three, SearchScale.FullyOpen, SearchScale.SearchText("Staying", Three, SearchScale.WholeJuly, 3, OneCampsite: true));

            Assert.That(Staying.AllocatedBytes, Is.LessThan(3 * Nights.AllocatedBytes),
                "allocated for the stays: " + Staying.AllocatedBytes.ToString(CultureInfo.InvariantCulture) + " bytes; for the month's nights: " + Nights.AllocatedBytes.ToString(CultureInfo.InvariantCulture));
        }

        // ---- a run's searches and their copies ----

        private static List<string> LinesOf(IEnumerable<ConsoleConfig.ConsoleConfigValue> Values) => Values.Select(SearchEquivalence.Line).ToList();

        [Test]
        public void WhatOneSearchDoesToItsResults_IsNotSeenByAnotherSearchOfTheRun_WhichReadsNoCampsiteFileAgain()
        {
            RunningData Run = SearchScale.RunWith(Two, SearchScale.FullyOpen);
            string Text = SearchScale.SearchText("Night", Two, SearchScale.OneDate(Night));

            ScaleMeasurement First = SearchScale.Measure("one-night-first", Text, Run, ConfigPath, CachePath);
            List<string> FirstLines = LinesOf(First.Values);
            List<AvailableData> Mine = Run.FilteredAvailableData.ToList();
            //the first search's results are spoiled: everything a result of it carries of its campsite
            foreach (AvailableData Hit in Mine)
            {
                Hit.AvailablityObj!.PermittedEquipmentList!.Clear();
                Hit.AvailablityObj.PermittedEquipmentList.Add("SPOILED");
                Hit.AvailablityObj.CampsiteAttributeLists!.AttValuePair!.ForEach(Pair => { Pair.AttributeName = "SPOILED"; Pair.AttributeValue = "SPOILED"; });
                Hit.AvailablityObj.CampsiteAttributeLists.AttValuePairStr!.Clear();
            }
            ScaleMeasurement Second = SearchScale.Measure("one-night-second", Text, Run, ConfigPath, CachePath);
            ScaleMeasurement Tents = SearchScale.Measure("one-night-tents", SearchScale.SearchText("Tents", Two, SearchScale.OneDate(Night), Extra: "includeEquipment:\n- Tent\n"), Run, ConfigPath, CachePath);
            ScaleMeasurement NoPets = SearchScale.Measure("one-night-no-pets",
                SearchScale.SearchText("NoPets", Two, SearchScale.OneDate(Night), Extra: "filterMatching: Exact\nincludeAttributes:\n- Pets Allowed:No\n"), Run, ConfigPath, CachePath);
            var Theirs = Run.FilteredAvailableData.Except(Mine).ToList();

            Assert.Multiple(() =>
            {
                Assert.That(Mine, Has.Count.EqualTo(200));
                Assert.That(LinesOf(Second.Values), Is.EqualTo(FirstLines), "the second search's output is the first's, value for value");
                Assert.That((Second.Hits, Tents.Hits, NoPets.Hits), Is.EqualTo((200, 150, 67)), "each search's own openings, by the campsites' own equipment and attributes");
                Assert.That(LinesOf(Second.Values).Concat(LinesOf(Tents.Values)).Concat(LinesOf(NoPets.Values)).Any(Line => Line.Contains("SPOILED")), Is.False);
                Assert.That((First.Reads.Equipment, First.Reads.Attributes), Is.EqualTo((200, 200)), "the run's first search read each campsite's files");
                Assert.That(Second.Reads.Details + Tents.Reads.Details + NoPets.Reads.Details, Is.Zero, "the later searches of the run read no campsite's file again");
                Assert.That((Second.Reads.Campground, Tents.Reads.Campground, NoPets.Reads.Campground), Is.EqualTo((2, 2, 2)), "each search reads the campground's own two files, as before");
                //no list and no attribute of one search's result is another search's object
                var MyLists = new HashSet<object>(ReferenceEqualityComparer.Instance);
                foreach (AvailableData Hit in Mine)
                {
                    MyLists.Add(Hit.AvailablityObj!.PermittedEquipmentList!);
                    MyLists.Add(Hit.AvailablityObj.CampsiteAttributeLists!);
                    MyLists.Add(Hit.AvailablityObj.CampsiteAttributeLists!.AttValuePair!);
                    MyLists.Add(Hit.AvailablityObj.CampsiteAttributeLists.AttValuePairStr!);
                    Hit.AvailablityObj.CampsiteAttributeLists.AttValuePair!.ForEach(Pair => MyLists.Add(Pair));
                }
                Assert.That(Theirs, Has.Count.EqualTo(200 + 150 + 67));
                Assert.That(Theirs.All(Hit => Hit.AvailablityObj!.PermittedEquipmentList!.Count > 0 && !Hit.AvailablityObj.PermittedEquipmentList.Contains("SPOILED")), Is.True);
                Assert.That(Theirs.All(Hit => Hit.AvailablityObj!.CampsiteAttributeLists!.AttValuePair!.Count == SearchScale.AttributesPerSite
                    && Hit.AvailablityObj.CampsiteAttributeLists.AttValuePairStr!.Count == SearchScale.AttributesPerSite
                    && Hit.AvailablityObj.CampsiteAttributeLists.AttValuePair.All(Pair => Pair.AttributeName != "SPOILED")), Is.True);
                Assert.That(Theirs.Any(Hit => MyLists.Contains(Hit.AvailablityObj!.PermittedEquipmentList!) || MyLists.Contains(Hit.AvailablityObj.CampsiteAttributeLists!)
                    || MyLists.Contains(Hit.AvailablityObj.CampsiteAttributeLists!.AttValuePair!) || MyLists.Contains(Hit.AvailablityObj.CampsiteAttributeLists.AttValuePairStr!)
                    || Hit.AvailablityObj.CampsiteAttributeLists.AttValuePair!.Any(Pair => MyLists.Contains(Pair))), Is.False, "nothing of the first search's results is shared with another search");
            });
        }

        // nothing is kept beyond a run: the next run reads the files again, and what a run read goes with the run
        [Test]
        public void ALaterRun_ReadsTheFilesAgain_AndWhatARunReadGoesWithIt()
        {
            string Text = SearchScale.SearchText("Night", Two, SearchScale.OneDate(Night));

            RunningData FirstRun = SearchScale.RunWith(Two, SearchScale.FullyOpen);
            ScaleMeasurement First = SearchScale.Measure("first-run", Text, FirstRun, ConfigPath, CachePath);
            RunningData SecondRun = SearchScale.RunWith(Two, SearchScale.FullyOpen);
            int HeldBefore = SecondRun.CampsiteDetails.Count;
            ScaleMeasurement Second = SearchScale.Measure("second-run", Text, SecondRun, ConfigPath, CachePath);

            Assert.Multiple(() =>
            {
                Assert.That((First.Reads.Equipment, First.Reads.Attributes), Is.EqualTo((200, 200)));
                Assert.That((Second.Reads.Equipment, Second.Reads.Attributes), Is.EqualTo((200, 200)), "a new run reads for itself");
                Assert.That((HeldBefore, FirstRun.CampsiteDetails.Count, SecondRun.CampsiteDetails.Count), Is.EqualTo((0, 200, 200)), "a run holds what it read, and a new run nothing");
                Assert.That(FirstRun.CampsiteDetails, Is.Not.SameAs(SecondRun.CampsiteDetails));
            });
        }

        // what holds a run's details is the run's: no static field of the two types can keep anything for the process
        [Test]
        public void TheDetailTypes_HaveNoStaticState()
        {
            //(the compiler's own nested types hold the types' lambdas, which capture nothing, and no data)
            foreach (Type Each in new[] { typeof(CampsiteDetailSet), typeof(SearchCampsiteDetails) }.SelectMany(T => T.GetNestedTypes(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).Append(T))
                .Where(T => !T.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false)))
            {
                Assert.That(Each.GetFields(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
                    .Where(F => !F.IsLiteral).Select(F => Each.Name + "." + F.Name), Is.Empty);
            }
        }

        // ---- the lists, read in stages ----

        // FilterData asks the name lists first, then reads the equipment for an equipment list and the attributes for an
        // attribute list. Whatever the six lists are, that keeps exactly the campsites the six conditions keep when all
        // of a campsite's values are at hand (the search's rule before v0.5.0's PR 4, written out here), and reads nothing
        // a search without the list needs
        [Test]
        public void TheListsReadInStages_KeepExactlyTheCampsitesTheSixConditionsKeep_AndReadOnlyWhatTheListsNeed()
        {
            List<string>?[] Names = { null, new() { "S002" }, new() { "S001", "S004", "S9" } };
            List<string>?[] Equipment = { null, new() { "Tent" }, new() { "RV/Trailer", "Fifth Wheel" } };
            List<string>?[] Attributes = { null, new() { "Pets Allowed:No" }, new() { "Checkin Time:2:00 PM, Pets Allowed:Yes", "Value 3-02" } };
            var Run = new CampsiteDetailSet();
            int Compared = 0;
            int Kept = 0;
            using var Reads = new CacheReads(CachePath);
            foreach (FilterMatchMode? Mode in new FilterMatchMode?[] { null, FilterMatchMode.Exact, FilterMatchMode.Contains })
            foreach (List<string>? IncludeSites in Names) foreach (List<string>? ExcludeSites in Names)
            foreach (List<string>? IncludeEquipment in Equipment) foreach (List<string>? ExcludeEquipment in Equipment)
            foreach (List<string>? IncludeAttributes in Attributes) foreach (List<string>? ExcludeAttributes in Attributes)
            {
                var Search = new CampertronConfig
                {
                    FilterMatching = Mode, IncludeSites = IncludeSites, ExcludeSites = ExcludeSites, IncludeEquipment = IncludeEquipment, ExcludeEquipment = ExcludeEquipment,
                    IncludeAttributes = IncludeAttributes, ExcludeAttributes = ExcludeAttributes
                };
                FilterMatchMode Matching = Search.EffectiveFilterMatching;
                SearchCampsiteDetails Details = Run.ForSearch(CachePath);
                for (int Index = 0; Index < 12; Index++)
                {
                    string Id = SearchScale.SiteId(Two, Index);
                    List<string> ItsEquipment = SearchScale.Equipment(Index).ToList();
                    List<string> ItsAttributes = SearchScale.Attributes(Index).Select(Pair => Pair.AttributeName + ":" + Pair.AttributeValue).ToList();
                    string?[] Name = { SearchScale.SiteName(Index) };
                    //the six conditions, as the search had them
                    bool Expected = SearchFilters.Includes(IncludeEquipment, FilterField.Equipment, Matching, ItsEquipment)
                        && !SearchFilters.Excludes(ExcludeEquipment, FilterField.Equipment, Matching, ItsEquipment)
                        && SearchFilters.Includes(IncludeSites, FilterField.Sites, Matching, Name)
                        && !SearchFilters.Excludes(ExcludeSites, FilterField.Sites, Matching, Name)
                        && SearchFilters.Includes(IncludeAttributes, FilterField.Attributes, Matching, ItsAttributes)
                        && !SearchFilters.Excludes(ExcludeAttributes, FilterField.Attributes, Matching, ItsAttributes);
                    var Candidate = new AvailabilityData { CampsiteID = Id, CampsiteName = SearchScale.SiteName(Index) };
                    var Carrying = new AvailabilityData
                    {
                        CampsiteID = Id, CampsiteName = SearchScale.SiteName(Index), PermittedEquipmentList = ItsEquipment,
                        CampsiteAttributeLists = new AttributeValueLists { AttValuePair = SearchScale.Attributes(Index), AttValuePairStr = ItsAttributes }
                    };

                    bool Staged = SearchFilters.KeepsCampsite(Search, Candidate, Details);

                    if (Staged != Expected || SearchFilters.KeepsCampsite(Search, Carrying) != Expected
                        || (IncludeEquipment == null && ExcludeEquipment == null && Candidate.PermittedEquipmentList != null)
                        || (IncludeAttributes == null && ExcludeAttributes == null && Candidate.CampsiteAttributeLists != null))
                    {
                        Assert.Fail("campsite " + Index + " with " + JsonSerializer.Serialize(new { Mode, IncludeSites, ExcludeSites, IncludeEquipment, ExcludeEquipment, IncludeAttributes, ExcludeAttributes }) +
                            ": kept " + Staged + ", expected " + Expected + "; equipment read " + (Candidate.PermittedEquipmentList != null) + ", attributes read " + (Candidate.CampsiteAttributeLists != null));
                    }
                    Compared++;
                    Kept += Expected ? 1 : 0;
                }
            }
            ReadCounts Read = Reads.Snapshot();

            Assert.Multiple(() =>
            {
                Assert.That(Compared, Is.EqualTo(3 * 729 * 12));
                Assert.That(Kept, Is.InRange(1, Compared - 1), "the lists keep some campsites and drop others");
                Assert.That((Read.Equipment, Read.Attributes, Read.Campground, Read.Other), Is.EqualTo((12, 12, 0, 0)), "each campsite's files once for the run's 2,187 searches");
            });
        }

        // ---- the cache's own rules ----

        private string SmallCache()
        {
            string Folder = Path.Join(ConfigPath, "small-cache");
            SearchScale.WriteCache(Folder, SearchScale.Small);
            return Folder;
        }

        // A campsite's file that is missing or unreadable fails the search that needs the campsite, with the reader's own
        // exception, as before; nothing is kept of the failure, so the next search that needs the file reads it again.
        // A search that does not need the campsite no longer reads its files, so it no longer fails with them: before
        // v0.5.0's PR 4 every search of the campground read every open campsite's files and failed
        [Test]
        public void ACampsiteFileThatIsMissingOrUnreadable_FailsTheSearchThatNeedsIt_AsBefore_AndNoSearchThatDoesNot()
        {
            ScaleCampground Small = SearchScale.Small;
            string Folder = SmallCache();
            string Attributes = Path.Join(Folder, SearchScale.SiteId(Small, 3) + "-Attributes.json");
            string Kept = File.ReadAllText(Attributes);
            File.Delete(Attributes);
            string All = SearchScale.SearchText("All", Small, SearchScale.OneDate(Night));
            string Other = SearchScale.SearchText("Other", Small, SearchScale.OneDate(Night), Extra: "includeSites:\n- " + SearchScale.SiteName(1) + "\n");
            RunningData Run = SearchScale.RunWith(Small, SearchScale.FullyOpen);

            using (var Reads = new CacheReads(Folder))
            {
                Assert.That(() => SearchScale.Search(All, Run, ConfigPath, Folder), Throws.InstanceOf<FileNotFoundException>(), "the reader's own exception");
                Assert.That(() => SearchScale.Search(All, Run, ConfigPath, Folder), Throws.InstanceOf<FileNotFoundException>(), "and again: a failure is not kept");
                Assert.That(Reads.Snapshot().Paths.Count(P => P == Attributes), Is.EqualTo(2), "the missing file was asked for by each search");
                Assert.That(Run.FilteredAvailableData, Is.Empty, "a search that failed hands nothing on");
            }
            ScaleMeasurement Unaffected = SearchScale.Measure("small-other", Other, Run, ConfigPath, Folder);
            Assert.That((Unaffected.Hits, Unaffected.Reads.Paths.Contains(Attributes)), Is.EqualTo((1, false)), "a search of another campsite does not read the file and finds its opening");

            File.WriteAllText(Attributes, "{ this is not a list");
            Assert.That(() => SearchScale.Search(All, Run, ConfigPath, Folder), Throws.InstanceOf<JsonException>(), "an unreadable file: the reader's own exception");

            File.WriteAllText(Attributes, Kept);
            ScaleMeasurement Whole = SearchScale.Measure("small-all", All, Run, ConfigPath, Folder);
            Assert.That((Whole.Hits, Whole.Reads.Paths.Count(P => P == Attributes)), Is.EqualTo((6, 1)), "with the file back, the same run's next search reads it and finds every opening");
        }

        // a campsite's files are named only by the IDs of the campground's own cache (the search's join): what an answer
        // names beyond them, whatever it is spelled like, is no candidate and names no file
        [Test]
        public void ACampsiteOfAnAnswerThatTheCampgroundsCacheDoesNotHave_NamesNoFile()
        {
            string[] Strangers = { "7999999", "../../" + SearchScale.SiteId(Two, 0), "..\\" + SearchScale.SiteId(Two, 1), "/etc/hostname", SearchScale.SiteId(Two, 2) + "/../" + SearchScale.SiteId(Two, 3), " " };
            RunningData Run = SearchScale.RunWith(Two, SearchScale.FullyOpen, Strangers: Strangers);
            ScaleMeasurement Measured;
            ReadCounts Everything;
            using (CacheReads All = CacheReads.Everywhere())
            {
                SearchScale.Search(SearchScale.SearchText("Night", Two, SearchScale.OneDate(Night)), Run, ConfigPath, CachePath);
                Everything = All.Snapshot();
            }
            Measured = Search("200-one-night", Two, SearchScale.FullyOpen, SearchScale.SearchText("Night", Two, SearchScale.OneDate(Night)), SearchScale.RunWith(Two, SearchScale.FullyOpen, Strangers: Strangers));
            var Own = Enumerable.Range(0, Two.Sites).SelectMany(Index => new[] { SearchScale.SiteId(Two, Index) + "-Equipment.json", SearchScale.SiteId(Two, Index) + "-Attributes.json" })
                .Append(Two.Id + "-CampInfo.json").Append(Two.Id + "-Campsites.json").Select(Name => Path.Join(CachePath, Name)).ToHashSet(StringComparer.Ordinal);

            AssertIs(Measured, Hits: 200, Equipment: 200, Attributes: 200);
            Assert.That(Everything.Paths, Has.Count.EqualTo(402));
            Assert.That(Everything.Paths.Where(P => !Own.Contains(P)), Is.Empty, "every file read is one of the campground's own, in the cache folder");
        }

        // a campgroundID that names no campground reads nothing at all (Cache.CantBeAnId, Cache.HasNoId): no campground
        // file, no campsite file
        [TestCase("../770200")]
        [TestCase("770200/../770360")]
        [TestCase("")]
        [TestCase("   ")]
        public void ACampgroundIdThatNamesNoCampground_ReadsNoFile(string Id)
        {
            RunningData Run = SearchScale.RunWith(Two, SearchScale.FullyOpen);
            using CacheReads All = CacheReads.Everywhere();

            List<ConsoleConfig.ConsoleConfigValue> Values = SearchScale.Search(SearchScale.SearchText("Night", Two with { Id = Id }, SearchScale.OneDate(Night)), Run, ConfigPath, CachePath);

            Assert.That((All.Snapshot().Paths, Run.FilteredAvailableData.Count, Run.CampsiteDetails.Count), Is.EqualTo((new List<string>(), 0, 0)));
            Assert.That(Values.Where(V => V.Kind == ConsoleConfig.OutputKind.Availability), Is.Empty);
        }

        // the cache's marker is written last, and a campground without it is not searched: a manual search says that its
        // campsite details are missing and reads neither its campsites nor a campsite's file (it never builds a cache;
        // the campground's name, which the run shows, is read wherever it is, as before)
        [Test]
        public void ACampgroundWithoutItsMarker_IsNotRead()
        {
            string Folder = SmallCache();
            File.Delete(Path.Join(Folder, SearchScale.Small.Id + "-Cached.json"));
            File.WriteAllText(Path.Join(ConfigPath, "Small.yaml"), SearchScale.SearchText("Small", SearchScale.Small, SearchScale.OneDate(Night)));
            SearchRunPlan Plan = CampsiteSearch.Plan(new SearchRunRequest(ConfigPath, Folder, new[] { "Small.yaml" }), SearchScale.Clock);
            var Asked = new ConcurrentQueue<string>();
            using var Reads = new CacheReads(Folder);

            SearchRunResult Result = RunOf(Plan, new SearchHostOptions
            {
                Transport = (Request, Token) =>
                {
                    Asked.Enqueue(Request.Url);
                    return new SearchResponse(200, SearchScale.Month(SearchScale.Small, Request.Month, SearchScale.FullyOpen));
                },
                Now = () => SearchScale.Clock
            });

            Assert.Multiple(() =>
            {
                Assert.That(Result.Searches.Single().Openings, Is.Empty);
                Assert.That(Result.Searches.Single().Issues.Select(I => I.Code).Concat(Result.Issues.Select(I => I.Code)), Does.Contain(SearchIssueCode.CampsiteDataMissing).Or.Contain(SearchIssueCode.CampsiteDetailsUnavailable));
                Assert.That(Reads.Snapshot().Paths.Where(P => !P.EndsWith("-CampInfo.json", StringComparison.Ordinal)), Is.Empty, "no campsite of a campground without its marker is read");
                Assert.That(Asked, Is.Empty, "and nothing is asked for it");
            });
        }

        // ---- a cancel while the search works ----

        // the search asks at every candidate night whether the run was canceled, before it reads anything for it: a cancel
        // that comes while it works ends it at the next candidate, with nothing more read
        [Test]
        public void ACancelWhileTheSearchWorks_EndsItAtTheNextCandidate_WithNothingMoreRead()
        {
            File.WriteAllText(Path.Join(ConfigPath, "Month.yaml"), RunSearches[0].Text);
            SearchRunPlan Plan = CampsiteSearch.Plan(new SearchRunRequest(ConfigPath, CachePath, new[] { "Month.yaml" }), SearchScale.Clock);
            using var Cancel = new CancellationTokenSource();
            Action<string>? Before = Cache.FileRead;
            int Seen = 0;
            SearchRunResult Result;
            ReadCounts Read;
            using (var Reads = new CacheReads(CachePath, Path =>
            {
                //the tenth campsite file: the fifth candidate's attributes
                if ((Path.EndsWith("-Equipment.json", StringComparison.Ordinal) || Path.EndsWith("-Attributes.json", StringComparison.Ordinal)) && Interlocked.Increment(ref Seen) == 10)
                {
                    Cancel.Cancel();
                }
            }))
            {
                Result = RunOf(Plan, new SearchHostOptions
                {
                    Transport = (Request, Token) => new SearchResponse(200, SearchScale.Month(Three, Request.Month, SearchScale.FullyOpen)),
                    Now = () => SearchScale.Clock
                }, Cancel.Token);
                Read = Reads.Snapshot();
            }

            Assert.Multiple(() =>
            {
                Assert.That(Result.Status, Is.EqualTo(SearchRunStatus.Canceled));
                Assert.That(Result.Searches.Single().State, Is.EqualTo(SearchState.Canceled));
                Assert.That(Result.Searches.Single().Openings, Is.Empty, "a canceled search shows nothing");
                Assert.That(Read.Details, Is.EqualTo(10), "nothing was read after the cancel");
                Assert.That(Cache.FileRead, Is.SameAs(Before), "the test's observer is gone");
            });
        }
    }
}
