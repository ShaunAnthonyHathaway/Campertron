using System.Collections.Concurrent;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.RecDotOrg.data;
using CampertronLibrary.function.RecDotOrg.search;

namespace CampertronUnitTests.function.RecDotOrg.search
{
    // D174's rule, as a whole run meets it (v0.5.0's PR 5 records and tests it; PR 4 made it): a campsite's file of the
    // search cache that is missing or cannot be read fails only a search that needs that campsite. A search of the same
    // campground that does not need it goes on, because the lists that need no file are asked before a file is read:
    // the two are one rule. Nothing is repaired, rebuilt or skipped over: the file stays as it was found, the failed
    // search says the fixed words of an unexpected problem, and what a campground itself needs (its own campsite list)
    // still fails every search of that campground, as before.
    //
    // A campground of six campsites in a cache folder of the test's own, each open on the night searched; the fourth
    // campsite's file is the broken one.
    public class CampsiteCacheFailureScopeTests : SearchTestBase
    {
        private static readonly ScaleCampground Small = SearchScale.Small;
        private static readonly ScaleCampground Two = SearchScale.Two;
        private static readonly DateTime Night = new DateTime(2027, 7, 15);
        private const int Broken = 3;

        private string CachePath => Path.Join(ConfigPath, "cache");

        [SetUp]
        public void WriteTheCaches()
        {
            SearchScale.WriteCache(CachePath, Small);
            SearchScale.WriteCache(CachePath, Two);
        }

        // the searches of one run: which need the fourth campsite, and which do not
        private static readonly (string File, string Text, bool NeedsIt, int Openings)[] Searches =
        {
            ("All.yaml", SearchScale.SearchText("All", Small, SearchScale.OneDate(Night)), true, 6),
            ("Named.yaml", SearchScale.SearchText("Named", Small, SearchScale.OneDate(Night), Extra: "includeSites:\n- " + SearchScale.SiteName(Broken) + "\n"), true, 1),
            ("Other.yaml", SearchScale.SearchText("Other", Small, SearchScale.OneDate(Night), Extra: "includeSites:\n- " + SearchScale.SiteName(1) + "\n"), false, 1),
            ("Without.yaml", SearchScale.SearchText("Without", Small, SearchScale.OneDate(Night), Extra: "excludeSites:\n- " + SearchScale.SiteName(Broken) + "\n"), false, 5),
            ("Crowd.yaml", SearchScale.SearchText("Crowd", Small, SearchScale.OneDate(Night), Humans: 40), false, 0),
            ("AnotherNight.yaml", SearchScale.SearchText("AnotherNight", Small, SearchScale.OneDate(Night.AddDays(1)), Extra: "excludeSites:\n- " + SearchScale.SiteName(Broken) + "\n"), false, 5),
            ("Elsewhere.yaml", SearchScale.SearchText("Elsewhere", Two, SearchScale.OneDate(Night), Extra: "includeSites:\n- " + SearchScale.SiteName(1) + "\n"), false, 1)
        };

        private (SearchRunResult Result, List<string> Asked, ReadCounts Reads) Run()
        {
            foreach ((string Name, string Text, _, _) in Searches)
            {
                File.WriteAllText(Path.Join(ConfigPath, Name), Text);
            }
            var Asked = new ConcurrentQueue<string>();
            SearchRunPlan Plan = CampsiteSearch.Plan(new SearchRunRequest(ConfigPath, CachePath, Searches.Select(S => S.File).ToArray()), SearchScale.Clock);
            using var Reads = new CacheReads(CachePath);
            SearchRunResult Result = RunOf(Plan, new SearchHostOptions
            {
                Transport = (Request, Token) =>
                {
                    Asked.Enqueue(Request.Url);
                    return new SearchResponse(200, SearchScale.Month(Request.CampgroundId == Small.Id ? Small : Two, Request.Month, SearchScale.FullyOpen));
                },
                RetryDelay = TimeSpan.Zero,
                HeavyTrafficDelay = TimeSpan.Zero,
                Now = () => SearchScale.Clock
            });
            return (Result, Asked.OrderBy(Each => Each, StringComparer.Ordinal).ToList(), Reads.Snapshot());
        }

        private string FileOf(string Kind) => Path.Join(CachePath, SearchScale.SiteId(Small, Broken) + "-" + Kind + ".json");

        // every way a campsite's file is broken: gone, not a list, and each of its two files
        public static IEnumerable<TestCaseData> BrokenFiles() =>
            from Kind in new[] { "Attributes", "Equipment" }
            from Content in new string?[] { null, "{ this is not a list", "" }
            select new TestCaseData(Kind, Content).SetArgDisplayNames(Kind, Content == null ? "missing" : Content.Length == 0 ? "empty" : "unreadable");

        [TestCaseSource(nameof(BrokenFiles))]
        public void ABrokenCampsiteFile_FailsTheSearchesThatNeedTheCampsite_AndNoOtherSearchOfTheRun(string Kind, string? Content)
        {
            string Path_ = FileOf(Kind);
            if (Content == null)
            {
                File.Delete(Path_);
            }
            else
            {
                File.WriteAllText(Path_, Content);
            }
            List<string> Before = Fingerprint(CachePath);

            (SearchRunResult Result, List<string> Asked, ReadCounts Reads) = Run();

            var Outcome = new ResultsOutcome(Result, Searches.Select(S => S.File).ToList());
            Assert.Multiple(() =>
            {
                foreach ((string Name, _, bool NeedsIt, int Openings) in Searches)
                {
                    SearchResult Search = Result.Searches.Single(S => S.FileName == Name);
                    if (NeedsIt)
                    {
                        Assert.That((Search.State, Search.Openings.Count), Is.EqualTo((SearchState.Failed, 0)), Name + " needs the campsite: it fails, and shows nothing");
                        Assert.That(Search.Issues.Select(I => (I.Code, I.Severity, I.Message)), Is.EqualTo(new[]
                        {
                            (SearchIssueCode.InternalError, SearchIssueSeverity.Error, "The search stopped because of an unexpected problem in Campertron.")
                        }), Name + ": the fixed words of an unexpected problem, never the file's name or the reader's message");
                    }
                    else
                    {
                        Assert.That((Search.State, Search.Openings.Count, Search.Issues.Count), Is.EqualTo((SearchState.Complete, Openings, 0)), Name + " does not need the campsite: it completes");
                    }
                }
                Assert.That(Result.Status, Is.EqualTo(SearchRunStatus.CompletedWithProblems));
                Assert.That(Result.Defects.Select(Defect => Defect.GetType()), Has.Exactly(2).Items.And.All.Matches<Type>(T => T == typeof(FileNotFoundException) || T == typeof(System.Text.Json.JsonException)),
                    "the reader's own exception for each search that needed the file, kept for diagnostics only");
                Assert.That(Asked, Is.EqualTo(new[] { Url(Small.Id, SearchScale.July), Url(Two.Id, SearchScale.July) }), "one request for each campground's month, as without the broken file");
                Assert.That(Reads.Paths.Count(P => P == Path_), Is.EqualTo(2), "the file was asked for by the two searches that need it, and by no other");
                //nothing is repaired, rebuilt or removed: the cache is as it was found
                Assert.That(Fingerprint(CachePath), Is.EqualTo(Before));
                Assert.That(string.Join(" ", Outcome.IssueLines.Concat(Outcome.Searches.SelectMany(S => S.IssueLines))), Does.Not.Contain(SearchScale.SiteId(Small, Broken)).And.Not.Contain(".json"));
            });
        }

        // with every file whole the same run completes: the scenario above fails for the broken file alone
        [Test]
        public void WithEveryFileWhole_TheSameRunCompletes()
        {
            (SearchRunResult Result, _, _) = Run();

            Assert.That(Result.Status, Is.EqualTo(SearchRunStatus.Completed));
            Assert.That(Result.Searches.Select(S => (S.FileName, S.Openings.Count)), Is.EqualTo(Searches.Select(S => (S.File, S.Openings))));
            Assert.That(Result.Defects, Is.Empty);
        }

        // what a campground itself needs is another matter, and unchanged: its own campsite list is read by every search
        // of the campground, so one that cannot be read fails them all, also the search of one other campsite and the one
        // nobody fits. The other campground's search goes on
        [TestCase("{ this is not a list")]
        [TestCase("")]
        public void ACampgroundsOwnCampsiteListThatCannotBeRead_FailsEverySearchOfThatCampground_AsBefore(string Content)
        {
            File.WriteAllText(Path.Join(CachePath, Small.Id + "-Campsites.json"), Content);

            (SearchRunResult Result, List<string> Asked, _) = Run();

            Assert.Multiple(() =>
            {
                Assert.That(Result.Searches.Where(S => S.FileName != "Elsewhere.yaml").Select(S => (S.State, S.Openings.Count)).Distinct(), Is.EqualTo(new[] { (SearchState.Failed, 0) }),
                    "every search of the campground, whichever campsites it asks for");
                Assert.That(Result.Searches.Where(S => S.FileName != "Elsewhere.yaml").SelectMany(S => S.Issues).Select(I => I.Code).Distinct(), Is.EqualTo(new[] { SearchIssueCode.InternalError }));
                SearchResult Elsewhere = Result.Searches.Single(S => S.FileName == "Elsewhere.yaml");
                Assert.That((Elsewhere.State, Elsewhere.Openings.Count), Is.EqualTo((SearchState.Complete, 1)), "a search of another campground is not touched");
                Assert.That(Result.Status, Is.EqualTo(SearchRunStatus.CompletedWithProblems));
                Assert.That(Asked, Is.EqualTo(new[] { Url(Two.Id, SearchScale.July) }), "no month is asked for a campground whose campsite list could not be read");
            });
        }

        // a campground without its completion marker is not searched at all, whichever campsites its searches ask for:
        // the cache's own rule (the marker is written last), unchanged
        [Test]
        public void ACampgroundWithoutItsMarker_IsNotSearched_WhicheverCampsitesAreAskedFor()
        {
            File.Delete(Path.Join(CachePath, Small.Id + "-Cached.json"));

            (SearchRunResult Result, List<string> Asked, ReadCounts Reads) = Run();

            Assert.Multiple(() =>
            {
                Assert.That(Result.Searches.Where(S => S.FileName != "Elsewhere.yaml").Select(S => S.State).Distinct(), Is.EqualTo(new[] { SearchState.Failed }));
                Assert.That(Result.Searches.Where(S => S.FileName != "Elsewhere.yaml").SelectMany(S => S.Issues).Select(I => I.Code).Distinct(),
                    Is.EqualTo(new[] { SearchIssueCode.CampsiteDataMissing }), "the campsite details are missing: the cache is never taken as complete, and never built without the campground data");
                Assert.That(Result.Searches.Single(S => S.FileName == "Elsewhere.yaml").State, Is.EqualTo(SearchState.Complete));
                Assert.That(Asked, Is.EqualTo(new[] { Url(Two.Id, SearchScale.July) }));
                Assert.That(Reads.Paths.Where(P => Path.GetFileName(P).StartsWith(Small.FirstSiteId.ToString()[..3], StringComparison.Ordinal)), Is.Empty, "no campsite's file of it is read");
                Assert.That(File.Exists(Path.Join(CachePath, Small.Id + "-Cached.json")), Is.False, "and no marker is written for it");
            });
        }
    }
}
