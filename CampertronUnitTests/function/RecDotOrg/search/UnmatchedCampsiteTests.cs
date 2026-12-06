using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.RecDotOrg.api;
using CampertronLibrary.function.RecDotOrg.data;
using CampertronLibrary.function.RecDotOrg.search;

namespace CampertronUnitTests.function.RecDotOrg.search
{
    // v0.5.0's PR 5 (SA-09, V050-D8): campsites that recreation.gov's answers name and Campertron's campground data does
    // not have. The search joins a month's campsites with the campground's own campsite list, so such a campsite is no
    // candidate and nothing of it is found, shown, sent or recorded; that is unchanged (TD-50). What these tests pin is
    // that it is no longer silent: the run counts them, each campsite once, and every host says one sentence about them.
    //
    // Everything is invented: SearchScale's campgrounds in a cache folder of the tests' own, months built in memory with
    // campsite IDs the cache does not have ("strangers"), answered by a transport of the test. No request leaves the
    // process, no database is opened, and nothing here is a recreation.gov answer.
    public class UnmatchedCampsiteTests : SearchTestBase
    {
        private static readonly ScaleCampground Two = SearchScale.Two;
        private static readonly ScaleCampground Three = SearchScale.Three;
        private static readonly DateTime Night = new DateTime(2027, 7, 15);
        private static readonly DateTime August = new DateTime(2027, 8, 1);
        // a campground the campground data does not have: its cache is the one a search builds for it (no name, no campsite)
        private const string Unknown = "770999";
        private static readonly string[] Strangers = { "7999001", "7999002", "7999003" };

        internal static string CachePath => Path.Join(SearchFixture.Root, "unmatched-cache");

        [OneTimeSetUp]
        public void WriteTheCaches()
        {
            SearchScale.WriteCache(CachePath, Two);
            SearchScale.WriteCache(CachePath, Three);
            File.WriteAllText(Path.Join(CachePath, Unknown + "-CampInfo.json"), JsonSerializer.Serialize(new ReturnParkCampground { ParkName = "", CampsiteName = "" }));
            File.WriteAllText(Path.Join(CachePath, Unknown + "-Campsites.json"), "[]");
            File.WriteAllText(Path.Join(CachePath, Unknown + "-Cached.json"), "\"2027-06-01\"");
        }

        private static string Sentence(string Campsites, string For, bool One = false) =>
            Campsites + " in recreation.gov's answers for " + For + " could not be matched to Campertron's campground data, so " +
            (One ? "its availability is not shown. Refreshing the campground data may add it." : "their availability is not shown. Refreshing the campground data may add them.");

        private static List<CampsitesRecdata> SitesOf(ScaleCampground Campground) =>
            JsonSerializer.Deserialize<List<CampsitesRecdata>>(File.ReadAllText(Path.Join(CachePath, Campground.Id + "-Campsites.json")))!;

        private static AvailabilityEntries MonthOf(ScaleCampground Campground, DateTime Month, IEnumerable<string>? With = null, Func<int, bool>? Twice = null)
        {
            bool Heavy = false;
            bool Received = false;
            return Data.DynamicDeserialize(SearchScale.Month(Campground, Month, SearchScale.FullyOpen, Twice, With), ref Heavy, ref Received);
        }

        // ---- the count ----

        // a campsite is counted once: however many nights it is open (31 here), in however many months, and when a month
        // lists it twice. A campsite the campground has is never counted, listed twice or not
        [Test]
        public void TheSet_CountsCampsites_NotNightsNorMonthsNorRepeats()
        {
            var Set = new UnmatchedCampsiteSet();
            List<CampsitesRecdata> Sites = SitesOf(Two);
            AvailabilityEntries July = MonthOf(Two, SearchScale.July, Strangers, Index => Index % 50 == 7);
            AvailabilityEntries Next = MonthOf(Two, August, Strangers.Take(2));

            Set.Note(Url(Two.Id, SearchScale.July), Two.Id, July, Sites);
            Set.Note(Url(Two.Id, August), Two.Id, Next, Sites);

            Assert.Multiple(() =>
            {
                Assert.That(July.campsites!.Count, Is.EqualTo(200 + 4 + 3), "the month lists every campsite, four of them twice, and the three strangers");
                Assert.That(July.campsites.Where(C => Strangers.Contains(C.campsite_id)).Sum(C => C.availabilities!.Count), Is.EqualTo(3 * 31), "each stranger under every night of the month");
                Assert.That(Set.Counts(), Is.EqualTo(new[] { new UnmatchedCampground(Two.Id, 3) }), "three campsites: not 93 campsite-nights, and not five for the two months");
                Assert.That(Set.Months, Is.EqualTo(2));
            });
        }

        // a month is judged once for the run, by whoever reads it first: the searches that share it add nothing, also when
        // they read it at the same moment (a run's searches are parallel)
        [Test]
        public void TheSet_JudgesAMonthOnce_AlsoWhenManySearchesReadItAtOnce()
        {
            var Set = new UnmatchedCampsiteSet();
            List<CampsitesRecdata> Sites = SitesOf(Two);
            string Month = Url(Two.Id, SearchScale.July);
            //each caller's month names two strangers of its own: were every call judged, 32 campsites would be counted
            const int Callers = 16;
            AvailabilityEntries[] Months = Enumerable.Range(0, Callers).Select(Caller => MonthOf(Two, SearchScale.July, new[] { "79" + Caller + "01", "79" + Caller + "02" })).ToArray();
            using var Together = new Barrier(Callers);
            int Arrived = 0;
            //threads of the test's own, so that all of them are at the call before any makes it
            List<Thread> Threads = Enumerable.Range(0, Callers).Select(Caller => new Thread(() =>
            {
                if (Together.SignalAndWait(TimeSpan.FromSeconds(30)))
                {
                    Interlocked.Increment(ref Arrived);
                }
                Set.Note(Month, Two.Id, Months[Caller], Sites);
            })).ToList();

            Threads.ForEach(Each => Each.Start());
            Assert.That(Threads.All(Each => Each.Join(TimeSpan.FromSeconds(60))), Is.True, "every caller returned");

            Assert.That(Arrived, Is.EqualTo(Callers), "every caller was at the call together");
            Assert.That(Set.Counts(), Is.EqualTo(new[] { new UnmatchedCampground(Two.Id, 2) }));
            Assert.That(Set.Months, Is.EqualTo(1));
        }

        // what does not match: an ID the campground does not have, whatever it is spelled like, and no ID at all (the
        // search's join leaves both out). IDs are compared as the join compares them: exactly
        [Test]
        public void TheSet_CountsWhatTheSearchsJoinLeavesOut()
        {
            var Set = new UnmatchedCampsiteSet();
            var Sites = new List<CampsitesRecdata> { new() { CampsiteID = "100" }, new() { CampsiteID = "200" }, new() { CampsiteID = null } };
            var Month = new AvailabilityEntries
            {
                campsites = new List<CampsitesDataEntry>
                {
                    new() { campsite_id = "100" }, new() { campsite_id = "200" }, new() { campsite_id = "200" },
                    new() { campsite_id = null }, new() { campsite_id = null }, new() { campsite_id = "" }, new() { campsite_id = " 100" }, new() { campsite_id = "0100" }, new() { campsite_id = "300" }
                }
            };

            Set.Note("month", "9", Month, Sites);
            //a month without a campsite list, and no month at all, are nothing to judge; a campground without a campsite
            //list has none of the answer's campsites
            Set.Note("empty", "9", new AvailabilityEntries(), Sites);
            Set.Note("none", "9", null, Sites);
            Set.Note("other", "8", new AvailabilityEntries { campsites = new List<CampsitesDataEntry> { new() { campsite_id = "100" } } }, null);

            Assert.That(Set.Counts(), Is.EqualTo(new[] { new UnmatchedCampground("8", 1), new UnmatchedCampground("9", 4) }),
                "no ID (null or empty, once), \" 100\", \"0100\" and \"300\"; by campground, in the order of their IDs");
            Assert.That(Set.Months, Is.EqualTo(2), "only a month with a campsite list is judged");
        }

        // what holds a run's count is the run's: no static field can keep anything for the process, and a new set is empty
        [Test]
        public void TheCountsTypes_HaveNoStaticState_AndANewSetIsEmpty()
        {
            foreach (Type Each in new[] { typeof(UnmatchedCampsiteSet), typeof(UnmatchedCampground) }.SelectMany(T => T.GetNestedTypes(BindingFlags.NonPublic | BindingFlags.Public).Append(T))
                .Where(T => !T.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false)))
            {
                Assert.That(Each.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Where(F => !F.IsLiteral).Select(F => Each.Name + "." + F.Name), Is.Empty);
            }
            Assert.That(typeof(UnmatchedCampsiteWording).GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Where(F => !F.IsLiteral), Is.Empty, "the wording keeps nothing");
            var Set = new UnmatchedCampsiteSet();
            Assert.That((Set.Counts().Count, Set.Months), Is.EqualTo((0, 0)));
            Assert.That(new RunningData().UnmatchedCampsites.Counts(), Is.Empty, "a run's data begins with an empty count of its own");
            UnmatchedCampsiteSet OneRuns = new RunningData().UnmatchedCampsites, AnotherRuns = new RunningData().UnmatchedCampsites;
            Assert.That(OneRuns, Is.Not.SameAs(AnotherRuns));
        }

        // ---- the sentence ----

        [Test]
        public void TheSentence_IsOne_WithACountAndTheCampgroundsName()
        {
            const string Named = "990951";
            const string Other = "990952";
            Cache.KnownCampgroundNames[Named] = "FIXTURE CAMPGROUND";
            try
            {
                Assert.Multiple(() =>
                {
                    Assert.That(UnmatchedCampsiteWording.Text(null), Is.Null);
                    Assert.That(UnmatchedCampsiteWording.Text(Array.Empty<UnmatchedCampground>()), Is.Null);
                    Assert.That(UnmatchedCampsiteWording.Text(new[] { new UnmatchedCampground(Named, 0) }), Is.Null, "nothing unmatched is nothing to say");
                    Assert.That(UnmatchedCampsiteWording.Text(new[] { new UnmatchedCampground(Named, 1) }), Is.EqualTo(Sentence("1 campsite", "FIXTURE CAMPGROUND", One: true)));
                    Assert.That(UnmatchedCampsiteWording.Text(new[] { new UnmatchedCampground(Named, 3) }), Is.EqualTo(Sentence("3 campsites", "FIXTURE CAMPGROUND")));
                    Assert.That(UnmatchedCampsiteWording.Text(new[] { new UnmatchedCampground(Other, 12) }), Is.EqualTo(Sentence("12 campsites", "campground 990952")),
                        "a campground the campground data does not name is named by its ID, as a request's warning names it");
                    Assert.That(UnmatchedCampsiteWording.Text(new[] { new UnmatchedCampground(Other, 2), new UnmatchedCampground(Named, 1234) }),
                        Is.EqualTo(Sentence("1,236 campsites", "2 campgrounds (FIXTURE CAMPGROUND, campground 990952)")), "the campgrounds by their IDs, the count as the console writes a count");
                });
            }
            finally
            {
                Cache.KnownCampgroundNames.TryRemove(Named, out _);
            }
        }

        // whatever was not matched, the sentence stays one sentence of a bounded length: three campgrounds are named and
        // the others counted, and no campsite is named at all
        [Test]
        public void TheSentence_StaysBounded_AndNamesNoCampsite()
        {
            List<UnmatchedCampground> Many = Enumerable.Range(0, 5000).Select(Index => new UnmatchedCampground("98" + Index.ToString("0000", CultureInfo.InvariantCulture), 1000)).ToList();

            string Five = UnmatchedCampsiteWording.Text(Many.Take(5).Reverse().ToList())!;
            string All = UnmatchedCampsiteWording.Text(Many)!;
            string Most = UnmatchedCampsiteWording.Text(Enumerable.Repeat(new UnmatchedCampground("980000", int.MaxValue), 3).ToList())!;

            Assert.Multiple(() =>
            {
                Assert.That(UnmatchedCampsiteWording.NamedCampgrounds, Is.EqualTo(3));
                Assert.That(Five, Is.EqualTo(Sentence("5,000 campsites", "5 campgrounds (campground 980000, campground 980001, campground 980002 and 2 others)")));
                Assert.That(All, Is.EqualTo(Sentence("5,000,000 campsites", "5,000 campgrounds (campground 980000, campground 980001, campground 980002 and 4,997 others)")));
                Assert.That(UnmatchedCampsiteWording.Text(Many.Take(4).ToList()), Does.Contain("campground 980002 and 1 other)"));
                Assert.That(All.Length, Is.LessThan(330), "five thousand campgrounds are no longer a sentence than five");
                Assert.That(All.Count(Character => Character == '\n'), Is.Zero);
                Assert.That(Most, Does.StartWith("2,147,483,647 campsites in "), "a count beyond what a number holds is the largest number, never an overflow");
            });
        }

        // ---- a manual run ----

        private sealed record Ran(SearchRunResult Result, List<string> Asked, ReadCounts Reads);

        private Ran RunSearches(IEnumerable<(string File, string Text)> Searches, Func<SearchRequest, SearchResponse> Answer, CancellationToken Token = default, Action<string>? OnRead = null)
        {
            var Files = new List<string>();
            foreach ((string Name, string Text) in Searches)
            {
                File.WriteAllText(Path.Join(ConfigPath, Name), Text);
                Files.Add(Name);
            }
            var Asked = new ConcurrentQueue<string>();
            SearchRunPlan Plan = CampsiteSearch.Plan(new SearchRunRequest(ConfigPath, CachePath, Files), SearchScale.Clock);
            using var Reads = new CacheReads(Path.GetPathRoot(Path.GetTempPath())!, OnRead);
            SearchRunResult Result = RunOf(Plan, new SearchHostOptions
            {
                Transport = (Request, RequestToken) =>
                {
                    Asked.Enqueue(Request.Url);
                    return Answer(Request);
                },
                RetryDelay = TimeSpan.Zero,
                HeavyTrafficDelay = TimeSpan.Zero,
                Now = () => SearchScale.Clock,
                KeepOutputValues = true
            }, Token);
            return new Ran(Result, Asked.OrderBy(Each => Each, StringComparer.Ordinal).ToList(), Reads.Snapshot());
        }

        private static ScaleCampground CampgroundOf(string Id) => Id == Two.Id ? Two : Id == Three.Id ? Three : throw new InvalidOperationException("no campground " + Id);

        private static SearchResponse Month(SearchRequest Request, IEnumerable<string>? With) =>
            new SearchResponse(200, SearchScale.Month(CampgroundOf(Request.CampgroundId), Request.Month, SearchScale.FullyOpen, null, With));

        // five searches of one campground and month, of which three name every campsite's every night: the three
        // campsites the campground data does not have are counted once for the run, and said once
        private static readonly (string File, string Text)[] Five =
        {
            ("Month.yaml", SearchScale.SearchText("Month", Three, SearchScale.WholeJuly)),
            ("One.yaml", SearchScale.SearchText("One", Three, SearchScale.WholeJuly, Extra: "includeSites:\n- " + SearchScale.SiteName(200) + "\n")),
            ("Crowd.yaml", SearchScale.SearchText("Crowd", Three, SearchScale.WholeJuly, Humans: 40)),
            ("Moving.yaml", SearchScale.SearchText("Moving", Three, SearchScale.WholeJuly, 3)),
            ("Staying.yaml", SearchScale.SearchText("Staying", Three, SearchScale.WholeJuly, 3, OneCampsite: true))
        };

        private static List<string> Everything(SearchRunResult Result)
        {
            var Lines = new List<string>(SearchEquivalence.Typed(Result));
            foreach (SearchResult Each in Result.Searches)
            {
                Lines.Add("## values " + Each.FileName);
                Lines.AddRange(Each.OutputValues!.Select(SearchEquivalence.Line));
            }
            return Lines;
        }

        [Test]
        public void ARun_CountsTheCampsitesOnce_SaysThemOnce_AndFindsWhatItFoundWithoutThem()
        {
            Ran Without = RunSearches(Five, Request => Month(Request, null));
            Ran With = RunSearches(Five, Request => Month(Request, Strangers));
            var Outcome = new ResultsOutcome(With.Result, Five.Select(Each => Each.File).ToList());
            string Line = "Warning: " + Sentence("3 campsites", Three.Name);

            Assert.Multiple(() =>
            {
                Assert.That(Without.Result.UnmatchedCampsites, Is.Empty);
                Assert.That(new ResultsOutcome(Without.Result, Five.Select(Each => Each.File).ToList()).IssueLines, Is.Empty, "nothing unmatched, nothing said");
                Assert.That(With.Result.UnmatchedCampsites, Is.EqualTo(new[] { new UnmatchedCampground(Three.Id, 3) }),
                    "three campsites: not one for each of their 93 nights, nor for each of the five searches");
                Assert.That(Outcome.IssueLines, Is.EqualTo(new[] { Line }), "one line for the run, as a warning of the run is written");
                Assert.That(Outcome.Searches.SelectMany(Search => Search.IssueLines), Is.Empty, "and none for a search");
                //what the run found is what it found without them: every typed result and every search's stream, value for value
                Assert.That(SearchEquivalence.Digest(Everything(With.Result)), Is.EqualTo(SearchEquivalence.Digest(Everything(Without.Result))));
                Assert.That(With.Result.Searches.Sum(Search => Search.Openings.Count), Is.EqualTo(360 * 31 * 3 + 31));
                Assert.That((With.Result.Status, With.Result.Issues.Count, With.Result.Defects.Count), Is.EqualTo((SearchRunStatus.Completed, 0, 0)),
                    "the run completed: the warning is no problem of the run and changes no search's state");
                Assert.That(With.Result.Searches.Select(Search => Search.State).Distinct(), Is.EqualTo(new[] { SearchState.Complete }));
                Assert.That(Outcome.HadProblems, Is.False);
                //nothing more is asked or read for it
                Assert.That(With.Asked, Is.EqualTo(new[] { Url(Three.Id, SearchScale.July) }), "one request for the month the five searches share, as without them");
                Assert.That(With.Reads.Paths.OrderBy(P => P, StringComparer.Ordinal), Is.EqualTo(Without.Reads.Paths.OrderBy(P => P, StringComparer.Ordinal)), "the same files read");
                Assert.That(With.Reads.Paths.Where(P => Strangers.Any(P.Contains)), Is.Empty, "no file is named by a campsite the campground does not have");
            });
        }

        // the count does not grow with the searches that share a month: one, ten and fifty searches of it say the same
        [TestCase(1)]
        [TestCase(10)]
        [TestCase(50)]
        public void TheSearchesOfARun_ShareTheCount(int Searches)
        {
            Ran Run = RunSearches(Enumerable.Range(0, Searches).Select(Index => ("Night" + Index + ".yaml", SearchScale.SearchText("Night " + Index, Two, SearchScale.OneDate(Night)))),
                Request => Month(Request, Strangers.Take(2)));

            Assert.Multiple(() =>
            {
                Assert.That(Run.Result.UnmatchedCampsites, Is.EqualTo(new[] { new UnmatchedCampground(Two.Id, 2) }));
                Assert.That(new ResultsOutcome(Run.Result, Array.Empty<string>()).IssueLines, Is.EqualTo(new[] { "Warning: " + Sentence("2 campsites", Two.Name) }));
                Assert.That(Run.Asked, Is.EqualTo(new[] { Url(Two.Id, SearchScale.July) }));
                Assert.That(Run.Result.Searches.Select(Search => Search.Openings.Count), Is.EqualTo(Enumerable.Repeat(200, Searches)));
            });
        }

        // two campgrounds and two months: a campsite that both months of a campground name is one campsite, and the
        // campgrounds are said in one sentence
        [Test]
        public void SeveralCampgroundsAndMonths_AreOneSentence()
        {
            Ran Run = RunSearches(new[]
            {
                ("Summer.yaml", SearchScale.SearchText("Summer", Two, SearchScale.Range(SearchScale.July, new DateTime(2027, 8, 31)))),
                ("Night.yaml", SearchScale.SearchText("Night", Three, SearchScale.OneDate(Night)))
            }, Request => Month(Request, Request.CampgroundId == Two.Id ? (Request.Month == August ? Strangers.Skip(1) : Strangers.Take(2)) : Strangers.Take(1)));

            Assert.Multiple(() =>
            {
                Assert.That(Run.Asked, Is.EqualTo(new[] { Url(Two.Id, SearchScale.July), Url(Two.Id, August), Url(Three.Id, SearchScale.July) }.OrderBy(Each => Each, StringComparer.Ordinal)));
                Assert.That(Run.Result.UnmatchedCampsites, Is.EqualTo(new[] { new UnmatchedCampground(Two.Id, 3), new UnmatchedCampground(Three.Id, 1) }),
                    "July names two and August two of which one is July's: three campsites of the first campground");
                Assert.That(new ResultsOutcome(Run.Result, Array.Empty<string>()).IssueLines,
                    Is.EqualTo(new[] { "Warning: " + Sentence("4 campsites", "2 campgrounds (" + Two.Name + ", " + Three.Name + ")") }));
                Assert.That(Run.Result.Status, Is.EqualTo(SearchRunStatus.Completed));
            });
        }

        // a month that could not be checked is said as before, by its own problem; the campsites of the months that were
        // checked are counted, and neither is said to be without availability
        [Test]
        public void AMonthThatWasNotChecked_KeepsItsOwnProblem_AndTheCheckedMonthsCampsitesAreCounted()
        {
            Ran Run = RunSearches(new[] { ("Summer.yaml", SearchScale.SearchText("Summer", Two, SearchScale.Range(SearchScale.July, new DateTime(2027, 8, 31)))) },
                Request => Request.Month == August ? new SearchResponse(503, "unavailable") : Month(Request, Strangers.Take(2)));
            var Outcome = new ResultsOutcome(Run.Result, Array.Empty<string>());

            Assert.Multiple(() =>
            {
                Assert.That(Run.Result.Status, Is.EqualTo(SearchRunStatus.CompletedWithProblems));
                Assert.That(Run.Result.Searches.Single().State, Is.EqualTo(SearchState.Incomplete));
                Assert.That(Run.Result.Searches.Single().Openings, Has.Count.EqualTo(200 * 31), "the checked month's openings");
                Assert.That(Run.Result.UnmatchedCampsites, Is.EqualTo(new[] { new UnmatchedCampground(Two.Id, 2) }));
                Assert.That(Outcome.IssueLines, Is.EqualTo(new[] { "Warning: " + Sentence("2 campsites", Two.Name) }));
                Assert.That(Outcome.Searches.Single().IssueLines.Single(), Does.StartWith("Error: recreation.gov answered with an error, so this month was not checked."));
                Assert.That(Run.Asked.Count(Each => Each == Url(Two.Id, August)), Is.EqualTo(SearchHostOptions.MaxAttempts), "the failing month's three requests, as before");
                Assert.That(string.Join(" ", Outcome.IssueLines), Does.Not.Contain("no availability").And.Not.Contain("No availability"));
            });
        }

        // a campground the campground data does not have at all: its search finds nothing and says so as before, and the
        // campsites recreation.gov lists for it are counted like any other (the campground is named by its ID)
        [Test]
        public void ACampgroundTheDataDoesNotHave_KeepsItsWarning_AndItsCampsitesAreCounted()
        {
            string Text = SearchScale.SearchText("Elsewhere", Two with { Id = Unknown }, SearchScale.OneDate(Night));
            Ran Run = RunSearches(new[] { ("Elsewhere.yaml", Text) },
                Request => new SearchResponse(200, SearchTestBase.MonthJson(Request.Month, new[] { "8000001", "8000002", "8000003", "8000004" }, (Id, Day) => true)));
            var Outcome = new ResultsOutcome(Run.Result, Array.Empty<string>());

            Assert.Multiple(() =>
            {
                Assert.That(Run.Result.Searches.Single().Openings, Is.Empty);
                Assert.That(Outcome.Searches.Single().IssueLines, Is.EqualTo(new[] { "Warning: " + CampsiteSearch.Message(SearchIssueCode.CampgroundNotFound) }));
                Assert.That(Run.Result.UnmatchedCampsites, Is.EqualTo(new[] { new UnmatchedCampground(Unknown, 4) }));
                Assert.That(Outcome.IssueLines, Is.EqualTo(new[] { "Warning: " + Sentence("4 campsites", "campground " + Unknown) }));
                Assert.That(Run.Result.Status, Is.EqualTo(SearchRunStatus.Completed));
            });
        }

        // a canceled run shows nothing, and says nothing of what it had counted
        [Test]
        public void ACanceledRun_SaysNothingOfThem()
        {
            using var Cancel = new CancellationTokenSource();
            int Seen = 0;
            //the cancel comes while the month's campsites are read: the month was judged before
            Ran Run = RunSearches(new[] { ("Month.yaml", SearchScale.SearchText("Month", Two, SearchScale.WholeJuly)) }, Request => Month(Request, Strangers), Cancel.Token, Path =>
            {
                if (Path.EndsWith("-Equipment.json", StringComparison.Ordinal) && Interlocked.Increment(ref Seen) == 5)
                {
                    Cancel.Cancel();
                }
            });

            Assert.Multiple(() =>
            {
                Assert.That(Run.Result.Status, Is.EqualTo(SearchRunStatus.Canceled));
                Assert.That(Run.Result.UnmatchedCampsites, Is.Empty);
                Assert.That(new ResultsOutcome(Run.Result, Array.Empty<string>()).IssueLines, Is.EqualTo(new[] { "Warning: " + CampsiteSearch.Message(SearchIssueCode.Canceled) }));
            });
        }

        // the console's and a monitoring's own call (no search host): the run's data counts as a manual run's does, for
        // whoever reports it
        [Test]
        public void TheEnginesOwnCall_CountsIntoTheRunsData()
        {
            RunningData Run = SearchScale.RunWith(Two, SearchScale.FullyOpen, Strangers: Strangers);
            string Text = SearchScale.SearchText("Night", Two, SearchScale.OneDate(Night));

            ScaleMeasurement First = SearchScale.Measure("unmatched-first", Text, Run, ConfigPath, CachePath);
            int MonthsAfterOne = Run.UnmatchedCampsites.Months;
            ScaleMeasurement Second = SearchScale.Measure("unmatched-second", Text, Run, ConfigPath, CachePath);

            Assert.Multiple(() =>
            {
                Assert.That((First.Hits, Second.Hits), Is.EqualTo((200, 200)));
                Assert.That(Run.UnmatchedCampsites.Counts(), Is.EqualTo(new[] { new UnmatchedCampground(Two.Id, 3) }));
                Assert.That((MonthsAfterOne, Run.UnmatchedCampsites.Months), Is.EqualTo((1, 1)), "the month the search read, judged once for both searches");
            });
        }
    }

    // The no-argument console's Search (the classic menu's and, through the shared results, the interactive console's):
    // the run's one warning on standard error, in the shared words, and its results as without it
    [NonParallelizable]
    public class ConsoleSearchUnmatchedCampsiteTests : ConsoleSearchTestBase
    {
        private (string Out, string Err) Search()
        {
            Assert.That(Load.RunConsoleSearch(Settings(OutputType.UnitTest), true), Is.True);
            return Take();
        }

        [Test]
        public void TheConsolesSearch_WritesOneWarning_AndTheResultsItWroteWithoutIt()
        {
            WriteSearch("First.yaml", SearchFixture.Watchman, MonthA, MonthB.AddDays(10), DisplayName: "First");
            WriteSearch("Second.yaml", SearchFixture.Watchman, MonthA.AddDays(5), MonthA.AddDays(25), DisplayName: "Second");
            var Without = Search();
            Gov = new GovStandIn();
            List<string> Sites = SearchFixture.SiteIds(SearchFixture.Watchman, 8);
            foreach (DateTime Month in new[] { MonthA, MonthB })
            {
                //the default month's campsites and availability, and two campsites the campground data does not have, open every night
                string Body = SearchTestBase.MonthJson(Month, Sites.Concat(new[] { "7999001", "7999002" }), (Id, Day) => Id.StartsWith("7999", StringComparison.Ordinal) || (Sites.IndexOf(Id) + Day) % 3 == 0);
                Gov.Script(Url(SearchFixture.Watchman, Month), (R, T) => new SearchResponse(200, Body));
            }

            var With = Search();

            string Name = Cache.KnownCampgroundNames[SearchFixture.Watchman];
            Assert.Multiple(() =>
            {
                Assert.That(Without.Err, Is.Empty);
                Assert.That(With.Err, Is.EqualTo("Warning: 2 campsites in recreation.gov's answers for " + Name +
                    " could not be matched to Campertron's campground data, so their availability is not shown. Refreshing the campground data may add them.\n"),
                    "one warning for the run: not one for each search, month or night");
                Assert.That(Normalized(With.Out), Is.EqualTo(Normalized(Without.Out)), "the results are those of the campsites the campground has");
                Assert.That(With.Out, Does.Not.Contain("7999"));
                Assert.That(Steps, Is.Empty);
                Assert.That(Gov.Requests.Select(R => R.Url).Distinct().Count(), Is.EqualTo(Gov.Requests.Count), "each month asked for once");
            });
        }
    }
}
