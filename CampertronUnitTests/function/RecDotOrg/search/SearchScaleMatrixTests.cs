using System.Collections.Concurrent;
using System.Globalization;
using CampertronLibrary.function.RecDotOrg.data;
using CampertronLibrary.function.RecDotOrg.search;

namespace CampertronUnitTests.function.RecDotOrg.search
{
    // v0.5.0's PR 5: the completed v0.5.0 search changes at sizes that show what they bound. What is asserted is counted
    // (requests, files read, openings) and follows from a rule of the product; nothing here is a supported limit, and no
    // elapsed time or allocated byte is a condition (they are written to the test's output, for a maintainer to read).
    // The sizes are the tests' own: 1, 10 and 50 search files, campgrounds of 200 and 360 campsites (360 is the largest
    // number of campsites the audit found for one campground in the bundled data).
    //
    // Everything is invented and in memory or in the tests' own folders (SearchScale); nothing is requested.
    public class SearchScaleMatrixTests : SearchTestBase
    {
        private static readonly ScaleCampground Two = SearchScale.Two;
        private static readonly ScaleCampground Three = SearchScale.Three;
        private static readonly DateTime August = new DateTime(2027, 8, 1);
        private static readonly DateTime September = new DateTime(2027, 9, 1);

        internal static string CachePath => Path.Join(SearchFixture.Root, "matrix-cache");

        [OneTimeSetUp]
        public void WriteTheCaches()
        {
            SearchScale.WriteCache(CachePath, Two);
            SearchScale.WriteCache(CachePath, Three);
        }

        private sealed record Ran(SearchRunResult Result, List<string> Asked, ReadCounts Reads, long Allocated);

        private Ran RunSearches(IReadOnlyList<(string File, string Text)> Searches, Func<SearchRequest, SearchResponse>? Answer = null, CancellationToken Token = default,
            Action<SearchRequest, CancellationToken>? OnRequest = null, TimeSpan? RetryDelay = null)
        {
            foreach ((string Name, string Text) in Searches)
            {
                File.WriteAllText(Path.Join(ConfigPath, Name), Text);
            }
            var Asked = new ConcurrentQueue<string>();
            SearchRunPlan Plan = CampsiteSearch.Plan(new SearchRunRequest(ConfigPath, CachePath, Searches.Select(S => S.File).ToArray()), SearchScale.Clock);
            using var Reads = new CacheReads(CachePath);
            long Allocated = GC.GetTotalAllocatedBytes(true);
            SearchRunResult Result = RunOf(Plan, new SearchHostOptions
            {
                Transport = (Request, RequestToken) =>
                {
                    Asked.Enqueue(Request.Url);
                    OnRequest?.Invoke(Request, RequestToken);
                    return Answer != null ? Answer(Request) : Open(Request);
                },
                RetryDelay = RetryDelay ?? TimeSpan.Zero,
                HeavyTrafficDelay = TimeSpan.Zero,
                Now = () => SearchScale.Clock
            }, Token);
            Allocated = GC.GetTotalAllocatedBytes(true) - Allocated;
            return new Ran(Result, Asked.ToList(), Reads.Snapshot(), Allocated);
        }

        private static SearchResponse Open(SearchRequest Request) =>
            new SearchResponse(200, SearchScale.Month(Request.CampgroundId == Two.Id ? Two : Three, Request.Month, SearchScale.OneInTen));

        // what a maintainer reads beside the counts: never a condition
        private static void Record(string Scenario, Ran Run) =>
            TestContext.Out.WriteLine(string.Join(" ", "scale-matrix", Scenario, "searches=" + Run.Result.Searches.Count, "requests=" + Run.Asked.Count,
                "openings=" + Run.Result.Searches.Sum(S => S.Openings.Count), "equipment=" + Run.Reads.Equipment, "attributes=" + Run.Reads.Attributes, "campground=" + Run.Reads.Campground,
                "allocatedBytes=" + Run.Allocated.ToString(CultureInfo.InvariantCulture), "elapsedMs=" + Run.Result.Elapsed.TotalMilliseconds.ToString("0", CultureInfo.InvariantCulture)));

        // the kinds of search a run mixes: single nights, one campsite, nobody fitting, stays across campsites, stays at one
        private static (string File, string Text) Kind(int Index)
        {
            string Dates = SearchScale.Range(new DateTime(2027, 7, 10), new DateTime(2027, 8, 20));
            string Name = "Search" + Index.ToString("00", CultureInfo.InvariantCulture);
            string Text = (Index % 5) switch
            {
                0 => SearchScale.SearchText(Name, Two, Dates),
                1 => SearchScale.SearchText(Name, Two, Dates, Extra: "includeSites:\n- " + SearchScale.SiteName(Index % 200) + "\n"),
                2 => SearchScale.SearchText(Name, Two, Dates, Humans: 40),
                3 => SearchScale.SearchText(Name, Two, Dates, 2),
                _ => SearchScale.SearchText(Name, Two, Dates, 2, OneCampsite: true)
            };
            return (Name + ".yaml", Text);
        }

        // ---- 1, 10 and 50 search files of one campground's two months ----

        // The requests are the distinct campground-month pairs (two), whatever the number of search files; each
        // campsite's two files are read at most once for the run, whichever searches need them; each search reads the
        // campground's own two files once (and the run its name once); and a search finds what it finds alone
        [TestCase(1)]
        [TestCase(10)]
        [TestCase(50)]
        public void SearchFilesThatShareACampgroundsMonths_ShareTheRequestsAndTheCampsiteFiles(int Files)
        {
            List<(string File, string Text)> Searches = Enumerable.Range(0, Files).Select(Kind).ToList();
            Ran Run = RunSearches(Searches);
            Record("shared-" + Files, Run);
            //each kind alone, in a run of its own, for what it finds
            Dictionary<int, int> Alone = Enumerable.Range(0, Math.Min(Files, 5)).ToDictionary(Index => Index, Index => RunSearches(new[] { Kind(Index) }).Result.Searches.Single().Openings.Count);

            Assert.Multiple(() =>
            {
                Assert.That(Run.Result.Status, Is.EqualTo(SearchRunStatus.Completed));
                Assert.That(Run.Asked.OrderBy(Each => Each, StringComparer.Ordinal), Is.EqualTo(new[] { Url(Two.Id, SearchScale.July), Url(Two.Id, August) }),
                    "two requests, the campground's two months: not two for each search file");
                Assert.That((Run.Result.RequestsPlanned, Run.Result.RequestsCompleted, Run.Result.RequestsFailed), Is.EqualTo((2, 2, 0)));
                Assert.That(Run.Reads.MostReadsOfOneFile, Is.EqualTo(Files + 1), "only the campground's own file is read once for each search, and once more for the run's name of it");
                Assert.That(Run.Reads.DetailPaths.GroupBy(P => P, StringComparer.Ordinal).Max(G => G.Count()), Is.EqualTo(1), "no campsite's file twice, whatever the number of searches");
                Assert.That(Run.Reads.Equipment, Is.LessThanOrEqualTo(Two.Sites));
                Assert.That(Run.Reads.Attributes, Is.LessThanOrEqualTo(Two.Sites));
                Assert.That(Run.Reads.Campground, Is.EqualTo(1 + 2 * Files), "the campground's name once for the run, its two files once for each search");
                Assert.That(Run.Reads.Other, Is.Zero);
                Assert.That(Run.Result.Searches.Select((Search, Index) => (Index % 5, Search.Openings.Count)).Distinct().OrderBy(Each => Each.Item1),
                    Is.EqualTo(Alone.OrderBy(Each => Each.Key).Select(Each => (Each.Key, Each.Value))), "each search finds what its kind finds alone, however many searches share the run");
                Assert.That(Alone.Where(Each => Each.Key != 2).Select(Each => Each.Value), Has.All.GreaterThan(0), "the kinds but the one nobody fits find openings");
                if (Alone.ContainsKey(2))
                {
                    Assert.That(Alone[2], Is.Zero);
                }
            });
        }

        // The same fifty search files, with campsites in both months' answers that the campground data does not have (three in
        // each month, two of them in both): four campsites, counted once for the run whatever the number of search files,
        // nights and months, said in one line, and every search finds what it finds without them
        [Test]
        public void FiftySearchFilesWhoseMonthsNameCampsitesTheCampgroundDataLacks_CountEachCampsiteOnce_AndFindWhatTheyFoundWithoutThem()
        {
            List<(string File, string Text)> Searches = Enumerable.Range(0, 50).Select(Kind).ToList();
            Ran Without = RunSearches(Searches);
            Ran With = RunSearches(Searches, Request => new SearchResponse(200, SearchScale.Month(Two, Request.Month, SearchScale.OneInTen, null,
                Request.Month.Month == 7 ? new[] { "7999001", "7999002", "7999003" } : new[] { "7999002", "7999003", "7999004" })));
            Record("shared-50-unmatched", With);
            var Outcome = new CampertronLibrary.function.Forms.ResultsOutcome(With.Result, Searches.Select(S => S.File).ToList());

            Assert.Multiple(() =>
            {
                Assert.That(Without.Result.UnmatchedCampsites, Is.Empty);
                Assert.That(With.Result.UnmatchedCampsites, Is.EqualTo(new[] { new UnmatchedCampground(Two.Id, 4) }), "four campsites: not their nights, their months or the fifty searches");
                Assert.That(Outcome.IssueLines, Is.EqualTo(new[] { "Warning: 4 campsites in recreation.gov's answers for " + Two.Name +
                    " could not be matched to Campertron's campground data, so their availability is not shown. Refreshing the campground data may add them." }), "one line for the run");
                Assert.That(With.Result.Status, Is.EqualTo(SearchRunStatus.Completed), "no search and no run is given a problem by it");
                Assert.That(With.Result.Searches.Select(S => (S.FileName, S.State, S.Openings.Count, S.Issues.Count)),
                    Is.EqualTo(Without.Result.Searches.Select(S => (S.FileName, S.State, S.Openings.Count, S.Issues.Count))), "every search finds what it found without them");
                Assert.That(With.Asked.OrderBy(Each => Each, StringComparer.Ordinal), Is.EqualTo(Without.Asked.OrderBy(Each => Each, StringComparer.Ordinal)), "the same two requests");
                Assert.That((With.Reads.Equipment, With.Reads.Attributes, With.Reads.Campground, With.Reads.Other), Is.EqualTo((Without.Reads.Equipment, Without.Reads.Attributes, Without.Reads.Campground, Without.Reads.Other)),
                    "no file is read for a campsite that is not matched");
            });
        }

        // ---- several campgrounds and months ----

        // Five searches over two campgrounds and three months need five campground-months. Each is asked for once; one that
        // keeps failing is asked for three times and no more, and the others are not asked again for it
        [Test]
        public void TheRequests_AreTheDistinctCampgroundMonths_PlusTheBoundedAttemptsOfOneThatFails()
        {
            var Searches = new List<(string File, string Text)>
            {
                ("A.yaml", SearchScale.SearchText("A", Two, SearchScale.Range(new DateTime(2027, 7, 5), new DateTime(2027, 7, 20)))),
                ("B.yaml", SearchScale.SearchText("B", Two, SearchScale.Range(new DateTime(2027, 7, 25), new DateTime(2027, 8, 5)))),
                ("C.yaml", SearchScale.SearchText("C", Three, SearchScale.Range(new DateTime(2027, 8, 10), new DateTime(2027, 8, 12)))),
                ("D.yaml", SearchScale.SearchText("D", Three, SearchScale.Range(new DateTime(2027, 7, 30), new DateTime(2027, 9, 2)), 2)),
                ("E.yaml", SearchScale.SearchText("E", Three, SearchScale.Range(new DateTime(2027, 7, 30), new DateTime(2027, 9, 2)), 2, OneCampsite: true))
            };
            string[] Pairs = { Url(Two.Id, SearchScale.July), Url(Two.Id, August), Url(Three.Id, SearchScale.July), Url(Three.Id, August), Url(Three.Id, September) };

            Ran Whole = RunSearches(Searches);
            Ran Failing = RunSearches(Searches, Request => Request.Url == Url(Three.Id, September) ? new SearchResponse(503, "unavailable") : Open(Request));
            Record("five-pairs", Whole);
            Record("five-pairs-one-failing", Failing);

            Assert.Multiple(() =>
            {
                Assert.That(Whole.Asked.OrderBy(Each => Each, StringComparer.Ordinal), Is.EqualTo(Pairs.OrderBy(Each => Each, StringComparer.Ordinal)), "each campground-month once");
                Assert.That((Whole.Result.RequestsPlanned, Whole.Result.RequestsCompleted, Whole.Result.RequestsFailed, Whole.Result.Status), Is.EqualTo((5, 5, 0, SearchRunStatus.Completed)));
                Assert.That(Failing.Asked.Count, Is.EqualTo(Pairs.Length + SearchHostOptions.MaxAttempts - 1), "the five campground-months, and two more attempts of the one that failed");
                Assert.That(Failing.Asked.Count(Each => Each == Url(Three.Id, September)), Is.EqualTo(SearchHostOptions.MaxAttempts));
                Assert.That(Failing.Asked.Where(Each => Each != Url(Three.Id, September)).GroupBy(Each => Each).Select(G => G.Count()), Has.All.EqualTo(1));
                Assert.That((Failing.Result.RequestsPlanned, Failing.Result.RequestsFailed, Failing.Result.Status), Is.EqualTo((5, 1, SearchRunStatus.CompletedWithProblems)));
                Assert.That(Failing.Result.Searches.Select(S => S.State), Is.EqualTo(new[] { SearchState.Complete, SearchState.Complete, SearchState.Complete, SearchState.Incomplete, SearchState.Incomplete }),
                    "the searches that did not need the failed month completed");
                Assert.That(Failing.Result.Searches.Take(3).Select(S => S.Openings.Count), Is.EqualTo(Whole.Result.Searches.Take(3).Select(S => S.Openings.Count)));
            });
        }

        // ---- long lists ----

        // Lists of a length a careful user could write (every campsite of a campground by name and more, dozens of
        // equipment names, hundreds of attributes): the search keeps exactly the campsites the lists keep, read from the
        // campground data the tests wrote, and reads each campsite's files at most once
        [Test]
        public void LongLists_KeepWhatTheListsKeep_AndReadEachCampsitesFilesAtMostOnce()
        {
            List<string> IncludeSites = Enumerable.Range(0, 360).Where(Index => Index % 3 != 0).Select(SearchScale.SiteName).Concat(Enumerable.Range(0, 300).Select(Index => "No such campsite " + Index)).ToList();
            List<string> ExcludeSites = Enumerable.Range(0, 360).Where(Index => Index % 10 == 4).Select(SearchScale.SiteName).Concat(Enumerable.Range(0, 100).Select(Index => "Z" + Index)).ToList();
            List<string> IncludeEquipment = new[] { "Tent" }.Concat(Enumerable.Range(0, 40).Select(Index => "No such equipment " + Index)).ToList();
            List<string> ExcludeAttributes = Enumerable.Range(0, 300).Select(Index => "No such attribute " + Index + ":Yes").Append("Pets Allowed:No").ToList();
            string Extra = "filterMatching: Exact\n" + List("includeSites", IncludeSites) + List("excludeSites", ExcludeSites) + List("includeEquipment", IncludeEquipment) + List("excludeAttributes", ExcludeAttributes);
            DateTime Night = new DateTime(2027, 7, 15);
            int Expected = Enumerable.Range(0, 360).Count(Index => Index % 3 != 0 && Index % 10 != 4 && SearchScale.PermitsTent(Index)
                && !SearchScale.Attributes(Index).Any(Pair => Pair.AttributeName + ":" + Pair.AttributeValue == "Pets Allowed:No"));

            Ran Run = RunSearches(new[] { ("Lists.yaml", SearchScale.SearchText("Lists", Three, SearchScale.OneDate(Night), Extra: Extra)) },
                Request => new SearchResponse(200, SearchScale.Month(Three, Request.Month, SearchScale.FullyOpen)));
            Record("long-lists", Run);

            Assert.Multiple(() =>
            {
                Assert.That(IncludeSites.Count + ExcludeSites.Count + IncludeEquipment.Count + ExcludeAttributes.Count, Is.EqualTo(540 + 136 + 41 + 301));
                Assert.That(Run.Result.Status, Is.EqualTo(SearchRunStatus.Completed));
                Assert.That(Run.Result.Searches.Single().Openings, Has.Count.EqualTo(Expected));
                Assert.That(Expected, Is.InRange(1, 359));
                Assert.That(Run.Reads.DetailPaths.GroupBy(P => P, StringComparer.Ordinal).Max(G => G.Count()), Is.EqualTo(1), "no campsite's file twice");
                //the campsite-name lists are asked first, so a campsite they reject reads nothing
                Assert.That(Run.Reads.Equipment, Is.EqualTo(Enumerable.Range(0, 360).Count(Index => Index % 3 != 0 && Index % 10 != 4)));
                Assert.That(Run.Reads.Attributes, Is.EqualTo(Enumerable.Range(0, 360).Count(Index => Index % 3 != 0 && Index % 10 != 4 && SearchScale.PermitsTent(Index))));
            });
        }

        private static string List(string Key, IEnumerable<string> Values) => Key + ":\n" + string.Concat(Values.Select(Value => "- '" + Value.Replace("'", "''") + "'\n"));

        // ---- a cancel at this size ----

        // fifty search files wait for the campground's month while its request waits before another attempt; a cancel
        // ends the wait and all fifty: one request was made, no further one follows, no campsite's file was read, and the
        // run returns (RunOf fails a run that does not)
        [Test]
        public void ACancelWhileFiftySearchesWaitForARetry_EndsThemAll_WithNoFurtherRequest()
        {
            List<(string File, string Text)> Searches = Enumerable.Range(0, 50)
                .Select(Index => ("Wait" + Index + ".yaml", SearchScale.SearchText("Wait " + Index, Two, SearchScale.OneDate(new DateTime(2027, 7, 15))))).ToList();
            using var Cancel = new CancellationTokenSource();
            Action<string>? Before = Cache.FileRead;

            Ran Run = RunSearches(Searches, Request => new SearchResponse(503, "unavailable"), Cancel.Token, (Request, Token) => Cancel.CancelAfter(TimeSpan.FromMilliseconds(200)),
                RetryDelay: TimeSpan.FromMinutes(10));
            Record("cancel-fifty", Run);

            Assert.Multiple(() =>
            {
                Assert.That(Run.Result.Status, Is.EqualTo(SearchRunStatus.Canceled));
                Assert.That(Run.Result.Searches.Select(S => S.State).Distinct(), Is.EqualTo(new[] { SearchState.Canceled }));
                Assert.That(Run.Result.Searches.Sum(S => S.Openings.Count), Is.Zero);
                Assert.That(Run.Asked, Is.EqualTo(new[] { Url(Two.Id, SearchScale.July) }), "the one request before the wait; none after the cancel");
                Assert.That(Run.Reads.Details, Is.Zero);
                Assert.That(Run.Result.Elapsed, Is.LessThan(TimeSpan.FromMinutes(5)), "the ten-minute wait was ended, not sat through");
                Assert.That(Run.Result.UnmatchedCampsites, Is.Empty);
                Assert.That(Cache.FileRead, Is.SameAs(Before), "the test's observer is gone");
            });
        }
    }
}
