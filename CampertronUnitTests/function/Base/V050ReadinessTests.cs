using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // v0.5.0's release-readiness review (PR 5, D175, record §FS), read as files of the repository: the review says what it
    // established and claims nothing it could not know; every finding has one of the five classes and none is a candidate
    // blocker; the notes' draft is a fragment that says what v0.5.0 changes, with no internal name, no measured speed, nothing
    // observed from recreation.gov and no publication; the candidate plan is a plan in which nothing is passed; no fragment,
    // tag or version of v0.5.0 exists in the repository; the user documents say the new sentences and name no version but the
    // published one. Since D176 (record §FT) the candidate exists, Release dry run #217: the review, the draft and the plan say
    // so, and that the maintainer's personal tests are pending, without claiming any of them. Since D179 (record §FX) candidate
    // #223 is accepted without the personal tests, a one-time waiver, and the curated fragment exists: it is the draft's text,
    // and nothing says a person tested the candidate. Read-only; nothing is run, fetched or written.
    public class V050ReadinessTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Review() => Read("docs", "ai-context", "v0.5.0-readiness.md");
        private static string Draft() => Read("docs", "ai-context", "v0.5.0-release-notes-draft.md");
        private static string Plan() => Read("docs", "ai-context", "v0.5.0-candidate-testing.md");

        // the text of a second-level section of a document, without its heading
        private static string Part(string Document, string Heading)
        {
            Match Found = Regex.Match(Document + "\n## ", "\n## " + Regex.Escape(Heading) + "\n(.*?)(?=\n## )", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, "the section \"" + Heading + "\" exists");
            return Found.Groups[1].Value;
        }

        // the cells of the rows of a table whose first cell matches a pattern
        private static List<string[]> Rows(string Text, string FirstCell) =>
            Regex.Matches(Text, @"^\| *(" + FirstCell + @") *\|([^\n]*)\|[ \t]*$", RegexOptions.Multiline)
                .Select(M => new[] { M.Groups[1].Value.Trim() }.Concat(M.Groups[2].Value.Split('|').Select(C => C.Trim())).ToArray()).ToList();

        // the draft's proposed fragment: the text between its two marker lines
        private static string Fragment()
        {
            Match Found = Regex.Match(Draft(), "<!-- fragment:start -->\n(.*?)<!-- fragment:end -->", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, "the draft has its two marker lines");
            return Found.Groups[1].Value;
        }

        // ---- the review ----

        [Test]
        public void TheReview_SaysWhatItEstablished_AndAsksForNoCandidate()
        {
            string Review_ = Review();
            string Outcome = Part(Review_, "Outcome");
            Assert.That(Outcome, Does.Contain("**The repository is ready for the review that precedes a candidate's creation.**").And.Contain("No candidate blocker was found")
                .And.Contain("a candidate needs its own approval"));
            Assert.That(Outcome, Does.Contain("this review cannot state them"), "the review cannot know its own pull request's checks");
            // the review's own text (all but what was added after it) cannot know PR #219's checks or merge
            string After = Part(Review_, "After the review: candidate #217");
            Assert.That(Regex.IsMatch(Review_.Replace(After, string.Empty), @"PR #219\b[^.\n]*\b(was merged|merged as|passed CI|passed its checks)\b"), Is.False);

            // after the review (D176, §FT): the candidate exists, its automated validation is said, the personal tests are
            // pending and nothing later is claimed
            Assert.That(After, Does.Contain("Added by D176's pull request (record §FT)").And.Contain("the review's own text below is unchanged")
                .And.Contain("Release dry run #217").And.Contain("`0.0.0-dryrun.217`").And.Contain("85c9be4fc7dd82b29e6612a411ac86be29b5bee9")
                .And.Contain("**The maintainer's personal tests are pending**").And.Contain("RF04 is resolved"));
            // since D177 (§FU): #217 failed its personal test and is rejected, only that test is recorded, TD-84 is corrected
            // by PR #221 and a replacement candidate follows its merge; D176's paragraph stays below it as it was written
            Assert.That(After, Does.Contain("Added by D177's pull request (record §FU)").And.Contain("**Candidate #217 failed its personal testing and is rejected for publication** (D177)")
                .And.Contain("Only that test was performed and recorded; no item of CV01 to CV18 is claimed passed").And.Contain("is never to be tagged or published as `v0.5.0`")
                .And.Contain("**TD-84 is corrected by PR #221**").And.Contain("**A replacement candidate** is created after PR #221's merge"));
            Assert.That(After.IndexOf("Added by D177's pull request", StringComparison.Ordinal), Is.LessThan(After.IndexOf("Added by D176's pull request", StringComparison.Ordinal)));
            // since D178 (§FV): #219, the replacement, failed its personal test and is rejected, its automated validation passed,
            // only that test is recorded, TD-85 is corrected by PR #222 and another replacement follows its merge; D177's
            // paragraph stays below it as it was written
            Assert.That(After, Does.Contain("Added by D178's pull request (record §FV)").And.Contain("**Candidate #219 failed its personal testing and is rejected for publication** (D178)")
                .And.Contain("Its automated validation passed: of its 30 jobs 28 succeeded").And.Contain("Only that test was performed and recorded; no item of CV01 to CV21 is claimed passed")
                .And.Contain("**TD-85 is corrected by PR #222**").And.Contain("**Another replacement candidate** is created after PR #222's merge"));
            Assert.That(After.IndexOf("Added by D178's pull request", StringComparison.Ordinal), Is.LessThan(After.IndexOf("Added by D177's pull request", StringComparison.Ordinal)));
            // since TD-86's correction (§FW): Release dry run #221 failed and is no candidate, not rerun, TD-86 corrected by PR #223,
            // the replacement after its merge; D178's paragraph stays below it as it was written
            Assert.That(After, Does.Contain("Added by TD-86's pull request (record §FW)").And.Contain("**Release dry run #221 is no candidate.**")
                .And.Contain("It was not rerun and no second dispatch was made").And.Contain("**TD-86 is corrected by PR #223**")
                .And.Contain("by one manual dispatch on the corrected `master` after PR #223's merge"));
            Assert.That(After.IndexOf("Added by TD-86's pull request", StringComparison.Ordinal), Is.LessThan(After.IndexOf("Added by D178's pull request", StringComparison.Ordinal)));
            // since D179 (§FX): candidate #223 accepted for release preparation without the personal tests, none of them run or
            // claimed; TD-86 resolved; the fragment written with no person's test; TD-86's paragraph stays below it as written
            Assert.That(After, Does.Contain("Added by D179's pull request (record §FX)").And.Contain("**Candidate #223 is accepted for release preparation without the personal tests** (D179, a one-time waiver for this candidate only)")
                .And.Contain("Release dry run #223 (run 47684581687, attempt 1").And.Contain("818b4d482b2caddb2d0de5e6ad8b30b02aa0f6b6").And.Contain("`0.0.0-dryrun.223`")
                .And.Contain("**The maintainer's personal tests were not run.**").And.Contain("no item of CV01 to CV24 is passed, failed or run for #223, and none is claimed")
                .And.Contain("**TD-86 is resolved** (§FX)").And.Contain("the curated fragment exists (`.github/release-notes/v0.5.0.md`, the draft's text)")
                .And.Contain("Not authorized by D179: the pre-tag dry run, the tag, the release"));
            Assert.That(After.IndexOf("Added by D179's pull request", StringComparison.Ordinal), Is.LessThan(After.IndexOf("Added by TD-86's pull request", StringComparison.Ordinal)));
            // since the publication (§FY): v0.5.0 is published from candidate #223's product, its identity said, no personal test
            // claimed, the README's edits done, the site's update owed with its own approval; D179's paragraph stays below it
            int Published = After.IndexOf("Added by the post-publication pull request (record §FY)", StringComparison.Ordinal);
            Assert.That(Published, Is.GreaterThanOrEqualTo(0).And.LessThan(After.IndexOf("Added by D179's pull request", StringComparison.Ordinal)));
            string Publication = After.Substring(Published, After.IndexOf("Added by D179's pull request", StringComparison.Ordinal) - Published);
            Assert.That(Publication, Does.Contain("**`v0.5.0` is published** (§FY): Release run #225 (run 47705752767, attempt 1").And.Contain("9bad1e75dda1418681f51726eecd5993272d8d80")
                .And.Contain("59459130ccaba12d5a2fa706d8ed4b12224b85d2").And.Contain("release 471572897, Latest and immutable, with 17 assets")
                .And.Contain("7f4797646a83da376c1a3739be9c2983c77a2a506bda15c989486bc682d04f90").And.Contain("sha256:bd97611a3d33dd7b152e58b2ddbb128c8980ddb4352b482c5743a5965b8efeab")
                .And.Contain("the separately approved pre-tag dry run #224 (run 47700404208) passed on the same commit").And.Contain("D179's one-time waiver for it only: no person's test of `v0.5.0` is claimed")
                .And.Contain("the site's update stays owed, with its own approval (D87, D170)").And.Contain("TD-79 stays open with its stop rule"));
            Assert.That(Regex.Matches(Publication, @"personal tests? (were |was |are |is )?(passed|accepted)", Loose).Select(M => M.Value), Is.Empty, "no personal test is claimed");
            // since the site's update (§FZ): its paragraph above the publication's, the site's part of RF05 done by PR #226, its
            // deployment the next record's, nothing announced
            int Site = After.IndexOf("Added by the site's update pull request (record §FZ)", StringComparison.Ordinal);
            Assert.That(Site, Is.GreaterThanOrEqualTo(0).And.LessThan(Published));
            Assert.That(After.Substring(Site, Published - Site), Does.Contain("PR #226 updates `site/` for the published `v0.5.0` (D87, D170)")
                .And.Contain("that deployment and the live site's check are the next record's").And.Contain("Nothing was announced and `v0.6.0` is not begun."));
            // the paragraphs before the publication claim no personal test and nothing published
            string Before = After.Substring(After.IndexOf("Added by D179's pull request", StringComparison.Ordinal));
            Assert.That(Regex.Matches(Before, @"personal tests? (were |was |are |is )?(passed|accepted)|\bv0\.5\.0\b[^.\n]*\b(is|was) (published|released|tagged)\b", Loose).Select(M => M.Value), Is.Empty,
                "no personal test is claimed and nothing was published before the publication");
            Assert.That(Before, Does.Contain("No tag, release, GHCR tag, site change, Pages deployment or announcement of `v0.5.0` exists"));

            List<string[]> Kinds = Rows(Part(Review_, "What this review establishes"), "[A-Z][^|]*");
            Assert.That(Kinds.Select(Row => Row[0]), Is.EquivalentTo(new[] { "Kind of readiness", "Repository readiness", "Candidate creation authorization",
                "Candidate artifact validation", "The maintainer's personal candidate testing", "The curated notes fragment", "Tag authorization", "Publication authorization" }));
            foreach (string Kind in new[] { "Candidate creation authorization", "Tag authorization", "Publication authorization" })
            {
                Assert.That(Kinds.Single(Row => Row[0] == Kind)[1], Does.StartWith("not given"), Kind);
            }
            // the table keeps what the review found, and says what changed after it (D176)
            Assert.That(Kinds.Single(Row => Row[0] == "Candidate creation authorization")[1], Does.Contain("given after it by D176"));
            Assert.That(Kinds.Single(Row => Row[0] == "Candidate artifact validation")[1], Does.StartWith("not started: no candidate exists (at the review;")
                .And.Contain("candidate #217's passed after it"));
            Assert.That(Kinds.Single(Row => Row[0] == "The maintainer's personal candidate testing")[1], Does.StartWith("not started:").And.Contain("pending since candidate #217")
                .And.Contain("#217 is rejected, D177").And.Contain("CV19 to CV21").And.Contain("#219 is rejected, D178").And.Contain("CV22 to CV24")
                .And.Contain("candidate #223's not run").And.Contain("waived them once, D179"));
            Assert.That(Kinds.Single(Row => Row[0] == "The curated notes fragment")[1], Does.StartWith("not written; drafted").And.Contain("written after it by D179's records pull request"));
            foreach (string Kind in new[] { "Tag authorization", "Publication authorization" })
            {
                Assert.That(Kinds.Single(Row => Row[0] == Kind)[1], Is.EqualTo("not given"), Kind + ": still not given");
            }

            // the checklist: eighteen items, none failed
            List<string[]> Items = Rows(Part(Review_, "The checklist: RV01 to RV18"), @"RV\d{2}");
            Assert.That(Items.Select(Row => Row[0]), Is.EqualTo(Enumerable.Range(1, 18).Select(N => "RV" + N.ToString("00"))));
            Assert.That(Items.Where(Row => Regex.IsMatch(Row[2], @"\b(fail|failed|blocker|blocked)\b", Loose)).Select(Row => Row[0]), Is.Empty, "no item failed");
            Assert.That(Items.Where(Row => Row[2].StartsWith("**Owed", StringComparison.Ordinal)).Select(Row => Row[0]), Is.EqualTo(new[] { "RV16", "RV17", "RV18" }),
                "what is owed is owed by its nature: the fragment, the edits after the publication, the candidate's own run");

            // the release state at the review: nothing of v0.5.0 existed, and the review says so (its own text, kept: the
            // publication is the later section's, above)
            string State = Part(Review_, "The release state");
            Assert.That(State, Does.Contain("No tag, draft or release of `v0.5.0` exists").And.Contain("no image of `v0.5.0` exists").And.Contain("nothing was announced")
                .And.Contain("The version comes only from the tag"));
        }

        [Test]
        public void EveryFinding_HasOneOfTheFiveClasses_AndNoneIsACandidateBlocker()
        {
            string Findings = Part(Review(), "Findings and their classes");
            Assert.That(Findings, Does.Contain("**candidate blocker**").And.Contain("**before publication**").And.Contain("**accepted limitation**").And.Contain("**deferred**")
                .And.Contain("**not a defect**").And.Contain("The review corrected none of them silently"));
            List<string[]> Rows_ = Rows(Findings, @"RF\d{2}");
            Assert.That(Rows_.Select(Row => Row[0]), Is.EqualTo(Enumerable.Range(1, Rows_.Count).Select(N => "RF" + N.ToString("00"))), "numbered without a gap");
            Assert.That(Rows_.Count, Is.EqualTo(22));
            Assert.That(Rows_[0][1], Is.EqualTo("No candidate blocker was found."));
            foreach (string[] Row in Rows_.Skip(1))
            {
                Assert.That(Regex.IsMatch(Row[2], @"^(before publication|accepted limitation|deferred|not a defect)\b"), Is.True, Row[0] + " has a class: " + Row[2]);
                Assert.That(Row[2], Does.Not.Contain("candidate blocker"), Row[0]);
                Assert.That(Row[3], Is.Not.Empty, Row[0] + " says where it is said or who owns it");
            }
            // what must stay deferred is listed as deferred, and the debt the instruction names is classified
            Assert.That(Rows_.Single(Row => Row[1].StartsWith("V050-D3, V050-D4, V050-D5", StringComparison.Ordinal))[2], Is.EqualTo("deferred"));
            Assert.That(Rows_.Single(Row => Row[1].StartsWith("D171 (6)", StringComparison.Ordinal))[2], Is.EqualTo("deferred"));
            Assert.That(Rows_.Single(Row => Row[1].StartsWith("TD-54", StringComparison.Ordinal))[2], Is.EqualTo("accepted limitation"));
            Assert.That(Rows_.Single(Row => Row[1].StartsWith("TD-79", StringComparison.Ordinal))[2], Does.StartWith("accepted limitation"));

            // the open items: TD-82 and TD-83 resolved, the others open and none blocking
            List<string[]> Open = Rows(Part(Review(), "Open items"), @"[^|]*(?:TD-\d+|D171 \(6\))[^|]*");
            Assert.That(Open.Single(Row => Row[0] == "TD-82")[1], Does.StartWith("**resolved** by D175"));
            Assert.That(Open.Single(Row => Row[0] == "TD-83")[1], Does.StartWith("**resolved**"));
            foreach (string[] Row in Open.Where(Row => Row[0] != "TD-82" && Row[0] != "TD-83"))
            {
                Assert.That(Row[1], Does.StartWith("open"), Row[0]);
                Assert.That(Row[2], Does.StartWith("no"), Row[0] + " does not block v0.5.0");
            }
            // and the debt's index agrees with each
            string Debt = Read("docs", "ai-context", "technical-debt.md");
            foreach (string Item in new[] { "TD-50", "TD-54", "TD-55", "TD-07", "TD-79", "TD-49", "TD-77" })
            {
                string Row = Debt.Split('\n').Single(L => L.StartsWith("| " + Item + " |", StringComparison.Ordinal));
                Assert.That(Row.Split('|')[4].Trim(), Does.StartWith("open"), Item + " is open in the index");
            }
            // (TD-78 was open at the review and for v0.5.0; v0.6.0's PR 3 resolved it afterwards, D182, §GC, and the review keeps its row)
            foreach (string Item in new[] { "TD-82", "TD-83", "TD-78" })
            {
                string Row = Debt.Split('\n').Single(L => L.StartsWith("| " + Item + " |", StringComparison.Ordinal));
                Assert.That(Row.Split('|')[4].Trim(), Is.EqualTo("resolved"), Item + " is resolved in the index");
            }
        }

        // ---- the notes' draft ----

        [Test]
        public void TheNotesDraft_IsAFragment_ThatSaysWhatChanged_AndClaimsNothingItCannot()
        {
            string Draft_ = Draft();
            Assert.That(Draft_, Does.Contain("Authority: current, a **draft**.").And.Contain("`v0.5.0` is not released; its candidate, Release dry run #217 (D176), failed the maintainer's personal test and is rejected (D177), and so did its replacement, Release dry run #219 (D178)"));
            // since the publication (§FY) the draft says its final disposition, and that its first paragraph is of the time before
            Assert.That(Draft_, Does.Contain("Its final disposition (record §FY): `v0.5.0` was published from `5945913` (PR #224's merge) by Release run #225 after the pre-tag dry run #224, as release 471572897, Latest and immutable;")
                .And.Contain("This file stays the draft's record; its first paragraph says what was true before the publication."));
            string Fragment_ = Fragment();
            string[] Lines = Fragment_.Split('\n');
            Assert.That(Lines[0], Is.EqualTo("## What's new in 0.5.0"));
            foreach (string Heading in new[] { "### The Monitoring's requests always end", "### Search-file values that mean what they say", "### A new search that can find campsites", "### Less repeated work",
                "### A warning when the campground data is behind", "## How this version was checked", "## Known limitations", "## Questions and problems" })
            {
                Assert.That(Lines, Does.Contain(Heading), "the draft has " + Heading);
            }
            // what it must say: the seven statements
            Assert.That(Fragment_, Does.Contain("at most three times").And.Contain("tried again every 30 seconds without end")
                .And.Contain("one failing month no longer holds back your other searches")
                .And.Contain("whose `campgroundID` is missing, empty or only spaces is skipped by the Monitoring")
                .And.Contain("missing from a search file, or below 1, is searched as 1")
                .And.Contain("is the same day on every computer").And.Contain("it is read as a date of the Gregorian calendar, also where the computer uses another calendar")
                .And.Contain("once, and only for the campsites it needs")
                .And.Contain("could not be matched").Or.Contain("doesn't have"));
            // D177 and D178: a new search is for 1 person and looks 1 day ahead, and a file a user has keeps its own values
            Assert.That(Fragment_, Does.Contain("**A new search is for 1 person and looks 1 day ahead** (**People**, `totalHumans: 1`; **Days or months ahead**, `searchValue: 1` with `DaysOut`)")
                .And.Contain("A search file you already have keeps its own values.")
                .And.Contain("It also asks for single nights (`consecutiveDays: 1`), with **Stay at one campsite without moving** off, and is **Not enabled** (`autoRun: false`) until you enable it."));
            Assert.That(Fragment_, Does.Contain("campsites that Campertron's copy of the campground list doesn't have").And.Contain("refreshing the campground data may add them")
                .And.Contain("Everything found at the campground's other campsites is shown as usual.").And.Contain("Everything found at the campground's other campsites is notified as usual."));
            // what it must not: a fragment's rules, an internal name, a measured speed, anything observed from recreation.gov,
            // a narrative for upgrading, an incident, a publication
            Assert.That(Lines.Where(L => L.StartsWith("# ", StringComparison.Ordinal) || new[] { "## Downloads", "## Docker", "## Verify your download",
                "## Compatibility with older versions" }.Contains(L)), Is.Empty, "nothing the workflow generates");
            Assert.That(Lines.Where(L => Regex.IsMatch(L, @"^#+ .*(Upgrading|Going back)")), Is.Empty, "no upgrade or way back");
            Assert.That(Regex.Matches(Fragment_, @"\bD\d{2,3}\b|\bTD-\d+\b|\bPR ?\d\b|\bPR ?#\d+|#\d{2,3}\b|\bphase \d+\w?\b|§[A-Z]{1,2}\b|\bER-\d+\b|\bS[AF]-\d{2}\b|\bV050\b|\b(DS|RV|RF|CV|LE|CN)\d{2}\b|\bNetLog\b|\bBrowserGuard\b|\bCI\b")
                .Select(M => M.Value), Is.Empty, "no internal name");
            Assert.That(Regex.Matches(Fragment_, @"\b\d+(\.\d+)? ?(%|percent|times (faster|less|fewer)|x faster)|\b(twice|half) as\b|\b\d+ ?(ms|milliseconds|MB|megabytes)\b", Loose).Select(M => M.Value), Is.Empty,
                "no measured speed or size of the improvement");
            Assert.That(Regex.Matches(Fragment_, @"\b(upgrad\w*|downgrad\w*|roll(ing|ed)? ?back|migrat\w*)\b", Loose).Select(M => M.Value), Is.Empty, "no narrative for upgrading or going back");
            Assert.That(Regex.Matches(Fragment_, @"\b0\.5\.0 (is|was) (now )?(published|released|available|out)\b|\bnow available\b|\bdownload (it|0\.5\.0) (now|today)\b", Loose).Select(M => M.Value), Is.Empty,
                "no claim that the version is published");
            Assert.That(Regex.Matches(Fragment_, @"Campertron(Console|GUI)-\S+\.(zip|tar\.gz)|\*\*(Pre-release version|Stable release)\.\*\*").Select(M => M.Value), Is.Empty);
            string Checked = Part(Fragment_, "How this version was checked");
            Assert.That(Checked, Does.Contain("only as local stand-ins").And.Contain("was invented for the test: none was observed from recreation.gov").And.Contain("No supported size and no speed is promised"));
            Assert.That(Regex.Matches(Checked, @"\b(a person|the maintainer|by hand|personally)\b", Loose).Select(M => M.Value), Is.Empty, "no person's test is claimed: none happened (D179)");
            // since D179 (§FX) what the candidate's own checks showed, said without its name or number
            Assert.That(Checked, Does.Contain("These checks show that the programs start, answer and stop.")
                .And.Contain("a new search given only a campground showed 1 day ahead, 1 person and 1 night, kept them when saved and opened again, and found the next day's openings at a local stand-in for recreation.gov"));
            // and the draft says where its text went
            Assert.That(Draft_, Does.Contain("Since D179 (record §FX) the fragment exists: `.github/release-notes/v0.5.0.md` holds exactly the lines between the two marker lines below, each with its line end.")
                .And.Contain("No person tested the candidate (D179), so that section has no sentence about a person's test."));
            Assert.That(Regex.IsMatch(Fragment_, "[^\n]\n$"), Is.True, "the fragment ends with one newline");
            Assert.That(Fragment_, Does.EndWith("Campertron is not affiliated with or endorsed by Recreation.gov. It finds openings; you book them on recreation.gov.\n"));

            // every statement of the fragment has its row in the review
            List<string[]> Claims = Rows(Part(Review(), "The release notes' claims"), "[A-Z`][^|]*").Where(Row => Row[0] != "The draft says").ToList();
            Assert.That(Claims.Count, Is.EqualTo(12));
            Assert.That(Claims.Select(Row => Row[1]), Has.All.Match(@"^D17[2-578]; "), "each claim names the decision and the tests that hold it");
        }

        // ---- the candidate plan ----

        [Test]
        public void TheCandidatePlan_IsAPlan_InWhichNothingIsPassed()
        {
            string Plan_ = Plan();
            Assert.That(Plan_, Does.Contain("Authority: current, a **plan**.").And.Contain("No item of it is passed, and the plan authorizes nothing")
                .And.Contain("The tables below mark nothing passed."));
            // since D176 the candidate the plan is for: its run, version, commit and the two archives of each platform the
            // maintainer has, each with its SHA-256; the personal tests pending; what the instruction leaves out
            string Candidate = Part(Plan_, "The candidate");
            Assert.That(Candidate, Does.Contain("Release dry run #217").And.Contain("47643867595").And.Contain("`0.0.0-dryrun.217`").And.Contain("85c9be4fc7dd82b29e6612a411ac86be29b5bee9")
                .And.Contain("**Personal testing is pending.**"));
            // since D177 (§FU): #217 rejected, only its one test recorded; the replacement created after TD-84's correction,
            // its tests beginning with a new search's People in each interface (CV19 to CV21)
            Assert.That(Candidate, Does.Contain("**Candidate #217 is rejected for publication.**").And.Contain("Only that test was performed; no item below is passed or failed for #217.")
                .And.Contain("It is never to be tagged or published as `v0.5.0`").And.Contain("**The replacement candidate** is created after TD-84's correction (PR #221)")
                .And.Contain("It begins with CV19 to CV21"));
            // since D178 (§FV): #219 rejected, only its one test recorded; another replacement created after TD-85's correction,
            // its tests beginning with a new search's window, People and nights in each interface (CV22 to CV24)
            Assert.That(Candidate, Does.Contain("**Candidate #219 is rejected for publication.**").And.Contain("Release dry run #219 (run 47660654293")
                .And.Contain("Only that test was performed; no item below is passed or failed for #219.").And.Contain("**The replacement candidate** is created after TD-85's correction (PR #222)")
                .And.Contain("It begins with CV22 to CV24"));
            Assert.That(Candidate.IndexOf("Since D178 (record §FV):", StringComparison.Ordinal), Is.LessThan(Candidate.IndexOf("Since D177 (record §FU", StringComparison.Ordinal)));
            // since TD-86's correction (§FW): #221 is no candidate and nothing of it is tested; the replacement after PR #223
            Assert.That(Candidate, Does.Contain("**Release dry run #221 is no candidate.**").And.Contain("nothing of it is to be tested")
                .And.Contain("**The replacement candidate** is created after PR #223 is merged and checked"));
            Assert.That(Candidate.IndexOf("Since TD-86's correction (record §FW):", StringComparison.Ordinal), Is.LessThan(Candidate.IndexOf("Since D178 (record §FV):", StringComparison.Ordinal)));
            // since D179 (§FX): candidate #223 is named with its archives; this plan was not run on it and nothing of it is passed;
            // the waiver is for #223 only
            Assert.That(Candidate, Does.Contain("**Candidate #223** is Release dry run #223 (run 47684581687").And.Contain("`0.0.0-dryrun.223`").And.Contain("818b4d482b2caddb2d0de5e6ad8b30b02aa0f6b6")
                .And.Contain("**This plan was not run on candidate #223.**").And.Contain("no item below is passed, failed or run for #223, and none is claimed")
                .And.Contain("a one-time waiver for this candidate only (D179)").And.Contain("A later candidate is tested as this plan says unless the maintainer waives it again"));
            Assert.That(Candidate.IndexOf("Since D179 (record §FX):", StringComparison.Ordinal), Is.LessThan(Candidate.IndexOf("Since TD-86's correction (record §FW):", StringComparison.Ordinal)));
            foreach (string Archive in new[] { "campertron-console-0.0.0-dryrun.223-linux-x64.tar.gz", "campertron-gui-0.0.0-dryrun.223-linux-x64.tar.gz",
                "campertron-console-0.0.0-dryrun.223-win-x64.zip", "campertron-gui-0.0.0-dryrun.223-win-x64.zip" })
            {
                Assert.That(Regex.IsMatch(Candidate, @"`" + Regex.Escape(Archive) + @"`[^\n]*`[0-9a-f]{64}`"), Is.True, Archive + " is named with its SHA-256");
            }
            Assert.That(Part(Plan_, "After the tests"), Does.Contain("Candidate #223 had no session: its record (§FX) says so and claims no item."));
            foreach (string Archive in new[] { "campertron-console-0.0.0-dryrun.217-linux-x64.tar.gz", "campertron-gui-0.0.0-dryrun.217-linux-x64.tar.gz",
                "campertron-console-0.0.0-dryrun.217-win-x64.zip", "campertron-gui-0.0.0-dryrun.217-win-x64.zip" })
            {
                Assert.That(Regex.IsMatch(Candidate, @"`" + Regex.Escape(Archive) + @"`[^\n]*`[0-9a-f]{64}`"), Is.True, Archive + " is named with its SHA-256");
            }
            Assert.That(Candidate, Does.Contain("Not asked without its own approval").And.Contain("CV14").And.Contain("CV18"));
            Assert.That(Regex.Matches(Candidate, @"\b(passed|accepted) (by|in) (the maintainer|a person)|personal tests? (passed|accepted)", Loose).Select(M => M.Value), Is.Empty,
                "no personal test is claimed");
            List<string[]> Items = Rows(Plan_, @"CV\d{2}");
            Assert.That(Items.Select(Row => Row[0]), Is.EqualTo(Enumerable.Range(1, 24).Select(N => "CV" + N.ToString("00"))));
            Assert.That(Items.Select(Row => Row.Length).Distinct(), Is.EqualTo(new[] { 3 }), "each item is what to do and what to look for: no column for a result yet");
            // D177: in each interface a new search's People read before any change, saved untouched, read again and run
            foreach ((string Item, string Interface) in new[] { ("CV19", "**desktop app**"), ("CV20", "**interactive console**"), ("CV21", "**web UI**") })
            {
                string[] Row = Items.Single(R => R[0] == Item);
                Assert.That(Row[1], Does.Contain(Interface).And.Contain("before changing anything").And.Contain("Run it"), Item);
                Assert.That(Row[2], Does.Contain("People"), Item);
            }
            Assert.That(Items.Single(Row => Row[0] == "CV19")[2], Does.Contain("People shows 1 before any edit").And.Contain("`totalHumans: 1`"));
            // D178: in each interface a new search's window, People and nights read before any change, saved untouched, read
            // again, the file read and the search run
            foreach ((string Item, string Interface) in new[] { ("CV22", "**desktop app**"), ("CV23", "**interactive console**"), ("CV24", "**web UI**") })
            {
                string[] Row = Items.Single(R => R[0] == Item);
                Assert.That(Row[1], Does.Contain(Interface).And.Contain("Days or months ahead").And.Contain("before changing anything").And.Contain("only").And.Contain("Run it"), Item);
            }
            Assert.That(Items.Single(Row => Row[0] == "CV22")[2], Does.Contain("Before any edit: DaysOut, 1, 1, 1").And.Contain("no warning")
                .And.Contain("`searchValue: 1`, `totalHumans: 1` and `consecutiveDays: 1`"));
            Assert.That(Regex.Matches(Plan_, @"\|\s*(passed|pass|ok|done|✓|yes)\s*\|", Loose).Select(M => M.Value), Is.Empty, "nothing is marked passed");
            // its rules: the candidate's own downloads, an empty settings folder, recreation.gov only as a user asks it, no
            // real notification without its own approval, no macOS claim without a Mac
            Assert.That(Plan_, Does.Contain("never a source build").And.Contain("A fresh, empty settings folder made for the test")
                .And.Contain("No test tries to make recreation.gov fail").And.Contain("**No real email or ntfy notification is sent** unless that is separately approved")
                .And.Contain("No macOS result is claimed without a real Mac").And.Contain("A finding does not change the candidate"));
            // what the instruction asked the plan to cover
            foreach (string Subject in new[] { "SHA256SUMS.txt", "--version", "the interactive console", "the classic console", "the web UI", "**New search**", "without a campground",
                "`consecutiveDays`", "`yyyy-MM-dd`", "Stay at one campsite without moving", "**Start** the Monitoring", "months were not checked", "**Stop**", "**Restart**",
                "could not be matched to Campertron's campground data", "Refresh the campground data", "**Export**", "**Import**", "container image", "Beam between a Linux and a Windows computer" })
            {
                Assert.That(Plan_, Does.Contain(Subject), "the plan covers " + Subject);
            }
            Assert.That(Items.Single(Row => Row[0] == "CV18")[2], Does.StartWith("**Not planned:**"), "Beam is run only if a change warrants it");
        }

        // ---- the repository: nothing of v0.5.0 is published, tagged or versioned ----

        [Test]
        public void TheCuratedFragment_IsTheDraftsText()
        {
            // since D179 (§FX) the fragment exists, added by D179's records pull request (ER-25's exception): exactly the text
            // between the draft's two marker lines, LF only, one final line end, and the only fragment of a 0.5 version
            string Notes = DocumentationTests.Repo(".github", "release-notes");
            Assert.That(Directory.GetFiles(Notes).Select(Path.GetFileName).Where(N => N!.Contains("0.5")), Is.EqualTo(new[] { "v0.5.0.md" }));
            byte[] Bytes = File.ReadAllBytes(Path.Combine(Notes, "v0.5.0.md"));
            Assert.That(Bytes.Take(3), Is.Not.EqualTo(new byte[] { 0xEF, 0xBB, 0xBF }), "no byte-order mark");
            string Text = System.Text.Encoding.UTF8.GetString(Bytes);
            Assert.That(Text, Does.Not.Contain("\r"), "LF line ends only");
            Assert.That(Text, Is.EqualTo(Fragment()), "the fragment is the draft's text, byte for byte");
            Assert.That(Text, Does.StartWith("## What's new in 0.5.0\n").And.EndWith(".\n").And.Not.EndWith("\n\n"));
        }

        [Test]
        public void NoProjectFileNamesTheVersion_AndTheUserDocumentsNameV050OnlyAsPublished()
        {
            // the version comes only from the tag: no project file or workflow names 0.5.0
            var Named = new List<string>();
            foreach (string Pattern in new[] { "*.csproj", "*.props", "*.targets", "*.yml", "Dockerfile", "global.json" })
            {
                foreach (string File_ in Directory.GetFiles(DocumentationTests.Repo(), Pattern, SearchOption.AllDirectories)
                    .Where(F => !Regex.IsMatch(F.Replace('\\', '/'), "/(bin|obj|node_modules|\\.git)/")))
                {
                    //(a comment may name the pull request series a line was written for)
                    Named.AddRange(File.ReadAllLines(File_).Where(L => Regex.IsMatch(L, @"\b0\.5\.0\b") && !L.TrimStart().StartsWith("<!--", StringComparison.Ordinal) && !L.TrimStart().StartsWith("#", StringComparison.Ordinal))
                        .Select(L => Path.GetFileName(File_) + ": " + L.Trim()));
                }
            }
            Assert.That(Named, Is.Empty, "no project file, workflow or Dockerfile names 0.5.0");
            // since the publication (§FY) the README names 0.5.0 only as the published release (its note and its Docker command),
            // and a guide only as the example of a published version; the site, since its own update (§FZ; D87, D170), names it only
            // as the current release and says nothing of the new warning
            string Readme = Read("README.md");
            Assert.That(Regex.Matches(Readme, @"[^\n]*\b0\.5(\.0)?\b[^\n]*").Select(M => M.Value.Trim()), Is.EqualTo(new[]
            {
                "> **Current release:** [Campertron 0.5.0](https://github.com/ShaunAnthonyHathaway/Campertron/releases/tag/v0.5.0), the [latest release](https://github.com/ShaunAnthonyHathaway/Campertron/releases/latest).",
                "ghcr.io/shaunanthonyhathaway/campertronconsole:0.5.0 --web",
            }), "the README names the published release only as the current one");
            foreach (string Guide in Directory.GetFiles(DocumentationTests.Repo("docs"), "*.md", SearchOption.TopDirectoryOnly))
            {
                List<string> InGuide = Regex.Matches(File.ReadAllText(Guide), @"[^\n]*\bv?0\.5(\.0)?\b[^\n]*").Select(M => M.Value.Trim()).ToList();
                Assert.That(InGuide, Is.EqualTo(Path.GetFileName(Guide) == "docker.md" ? new[] { InGuide.FirstOrDefault(L => L.Contains("replace `<version>` with a published version, such as `0.5.0`", StringComparison.Ordinal)) ?? "(missing)" } : Array.Empty<string>()),
                    Path.GetFileName(Guide) + " names 0.5.0 only as the example of a published version");
            }
            string Site = File.ReadAllText(DocumentationTests.Repo("site", "index.html"));
            // since its update (§FZ) the site names 0.5.0 only as the current release (WebsiteTests reads where), and still says
            // nothing of the new warnings (the readiness review: the site says nothing of these subjects)
            Assert.That(Regex.Matches(Site, @"could not be matched|months were not checked|campground data lacks").Select(M => M.Value), Is.Empty, "the site says nothing of the new warnings");
            Assert.That(Regex.Matches(Site, @"[^\n]*\b0\.5\.0\b[^\n]*").Select(M => M.Value.Trim()).Where(L => !L.StartsWith("<p class=\"release\">", StringComparison.Ordinal)
                && !L.StartsWith("<a class=\"button button-primary\"", StringComparison.Ordinal) && !L.StartsWith("<p>Open the <a href=\"https://github.com/ShaunAnthonyHathaway/Campertron/releases/tag/v0.5.0\">current release on GitHub</a>", StringComparison.Ordinal)),
                Is.Empty, "the site names 0.5.0 only in its current-release line, its download buttons and its link to the current release");

            // the guides say the new sentences in the product's own words
            string Fixed = CampertronLibrary.function.RecDotOrg.data.UnmatchedCampsiteWording.Text(new[] { new CampertronLibrary.function.RecDotOrg.data.UnmatchedCampground("0", 2) })!;
            string Trouble = Read("docs", "troubleshooting.md");
            Assert.That(Fixed, Does.Contain("could not be matched to Campertron's campground data"));
            Assert.That(Trouble, Does.Contain("could not be matched to Campertron's campground data").And.Contain("Refresh").And.Contain("at most three"));
            Assert.That(Read("docs", "searches.md"), Does.Contain("could not be matched"));
            Assert.That(Read("docs", "notifications.md"), Does.Contain("at most three"));
            // and none of what the guides must not hold
            foreach (string Guide in new[] { "troubleshooting.md", "searches.md", "notifications.md" })
            {
                string Text = Read("docs", Guide);
                Assert.That(Regex.Matches(Text, @"\bNetLog\b|\bBrowserGuard\b|\ballocat\w+\b|\bnegative control\b|\bCI ?#\d+|\broll(ing|ed)? ?back\b|\bupgrad\w+ from\b|\bobserved from recreation\.gov\b", Loose)
                    .Select(M => M.Value), Is.Empty, Guide);
            }
        }
    }
}
