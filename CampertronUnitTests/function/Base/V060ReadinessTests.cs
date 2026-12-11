using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // v0.6.0's final records (PR 4, D183 and D184, record §GD), read as files of the repository: the parity record gives every
    // finding of the audit one final disposition and says what no person and no screen reader has done; the readiness
    // assessment recommends and authorizes nothing; the notes' draft is a fragment that says what v0.6.0 changes, with no
    // internal name, no publication and no test that did not run; the candidate plan is a plan in which nothing is passed, and
    // neither it nor anything else creates a candidate, a tag or a publication or sets the maintainer's personal tests aside;
    // the roadmap places the Unraid Community Applications milestone, without a version and not begun, right after v0.6.0;
    // record §GD holds PR #229's completion; and the core the tools always load keeps its headroom. Since D185 (record §GE)
    // the candidate exists, Release dry run #234: the assessment, the draft and the plan say so and that the maintainer's
    // personal tests are pending, without claiming any of them, and §GE holds PR #230's completion. Since D186 (record §GF)
    // the candidate is accepted after the maintainer's personal tests, said narrowly; the curated fragment is the draft's text;
    // the console guide and the notes say that the lists of campgrounds are chosen by number; nothing authorizes the pre-tag
    // dry run, a tag or a publication; and §GF holds PR #231's completion. Read-only; nothing is run, fetched or written.
    public class V060ReadinessTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Record() => Read("docs", "ai-context", "v0.6.0-parity-record.md");
        private static string Assessment() => Read("docs", "ai-context", "v0.6.0-readiness.md");
        private static string Draft() => Read("docs", "ai-context", "v0.6.0-release-notes-draft.md");
        private static string Plan() => Read("docs", "ai-context", "v0.6.0-candidate-testing.md");
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Later() => Read("docs", "ai-context", "roadmap-plans.md");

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

        // what would grant or claim a gated action: a candidate, a tag, a release or a publication as done or approved
        private const string GrantsOrClaims =
            @"\b(candidate|tag|release|publication) (is|was|has been) (now )?(created|approved|authorized|pushed|published|accepted)\b" +
            @"|\b(is|are) (hereby )?(approved|authorized) (to|for) (create|tag|publish|release|dispatch)\w*\b" +
            @"|\bmay (now )?(be )?(tag|tagged|publish|published|release|released|dispatch|dispatched)\b" +
            @"|\b(personal tests?|the maintainer's tests?) (is|are|were) (waived|skipped|not (needed|required))\b";

        // ---- the parity record ----

        [Test]
        public void TheParityRecord_GivesEveryFindingOneFinalDisposition_AndClosesNoDebtSilently()
        {
            string Record_ = Record();
            Assert.That(Record_, Does.Contain("Authority: current."));
            List<string[]> Findings = Rows(Part(Record_, "Every finding's final disposition"), @"PS-\d{2}");
            Assert.That(Findings.Select(Row => Row[0]), Is.EqualTo(Enumerable.Range(1, 22).Select(N => "PS-" + N.ToString("00", System.Globalization.CultureInfo.InvariantCulture))),
                "PS-01 to PS-22, each once, in order");
            string[] Dispositions = { "Completed in PR 1", "Completed in PR 2", "Completed in PR 3", "Completed in PR 2 and PR 3", "Evidence in PR 4", "Documentation in PR 4", "Deferred", "Not a defect" };
            foreach (string[] Row in Findings)
            {
                Assert.That(Dispositions.Count(D => Row[2].StartsWith("**" + D + "**", StringComparison.Ordinal)), Is.EqualTo(1), Row[0] + " has one of the dispositions: " + Row[2]);
                Assert.That(Row[3], Is.Not.Empty.And.Not.EqualTo("—"), Row[0] + " says where its evidence or its later place is");
            }
            // the plan's findings and the record's are the same 22, and the plan no longer leaves PS-16 and PS-17 open
            string PlanText = Read("docs", "ai-context", "v0.6.0-plan.md");
            Assert.That(Rows(PlanText, @"PS-\d{2}").Select(Row => Row[0]).Distinct(), Is.EquivalentTo(Findings.Select(Row => Row[0])));
            // what is deferred stays deferred, by name, each with its later place; TD-77 stays open
            string[] Deferred = Findings.Where(Row => Row[2].StartsWith("**Deferred**", StringComparison.Ordinal)).Select(Row => Row[0]).ToArray();
            Assert.That(Deferred, Is.EqualTo(new[] { "PS-07", "PS-10", "PS-15", "PS-18", "PS-19", "PS-20", "PS-21" }));
            Assert.That(Findings.Single(Row => Row[0] == "PS-22")[2], Does.StartWith("**Not a defect**"));
            Assert.That(Findings.Single(Row => Row[0] == "PS-16")[2], Does.StartWith("**Evidence in PR 4**"));
            Assert.That(Findings.Single(Row => Row[0] == "PS-17")[2], Does.StartWith("**Documentation in PR 4**"));
            Assert.That(Part(Record_, "Deferred findings and open debt"), Does.Contain("TD-77").And.Contain("open").And.Contain("TD-79").And.Contain("Nothing here is closed by being left out"));
            Assert.That(Regex.IsMatch(Read("docs", "ai-context", "technical-debt.md"), @"^\| TD-77 \|[^\n]*\| open", RegexOptions.Multiline), Is.True, "TD-77 is still open in the index");
            // the kinds of statement are kept apart, and the limits are said
            foreach (string Heading in new[] { "Verified current behavior", "Deliberate host differences", "PS-16's evidence", "PS-17's corrections", "Measurements", "Accepted limitations",
                "Platform evidence", "What no person and no screen reader has done", "The version's size" })
            {
                Part(Record_, Heading);
            }
            string Missing = Part(Record_, "What no person and no screen reader has done");
            Assert.That(Missing, Does.Contain("No screen reader ran").And.Contain("No person"));
            Assert.That(Regex.Matches(Record_, @"\bscreen reader (passed|verified|confirmed|announced|read)\b|\b(tested|verified) with a screen reader\b|\bon macOS (passed|verified)\b", Loose).Select(M => M.Value), Is.Empty,
                "no screen-reader or macOS result is claimed");
            Assert.That(Regex.Matches(Record_, GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty);
        }

        // ---- the readiness assessment ----

        [Test]
        public void TheReadinessAssessment_Recommends_AndAuthorizesNothing()
        {
            string Assessment_ = Assessment();
            Assert.That(Assessment_, Does.Contain("Authority: current.").And.Contain("It recommends; it authorizes nothing."));
            string Outcome = Part(Assessment_, "Outcome");
            string[] Recommendations = { "ready for release-readiness review", "ready for candidate creation after explicit approval", "not ready", "requires a material decision" };
            Assert.That(Recommendations.Count(R => Outcome.Contains("**Recommendation: " + R, StringComparison.Ordinal)), Is.EqualTo(1), "one of the four recommendations, in its words");
            Assert.That(Outcome, Does.Contain("No candidate exists").And.Contain("its own explicit approval"));
            // the state it describes: nothing of v0.6.0 is tagged, published or deployed, and v0.5.0 stays the latest release
            string State = Part(Assessment_, "The release state");
            Assert.That(State, Does.Contain("`v0.5.0`").And.Contain("Latest").And.Contain("no tag").And.Contain("no candidate"));
            // the checklist: every item has a result, and none claims a candidate's or a person's test
            List<string[]> Items = Rows(Part(Assessment_, "The checklist"), @"RP\d{2}");
            Assert.That(Items.Count, Is.GreaterThanOrEqualTo(12));
            Assert.That(Items.Select(Row => Row[0]), Is.Unique);
            Assert.That(Items.Select(Row => Row[2]), Has.All.Match(@"^\*\*(Yes|None|Written|Owed|Not run|Recorded|Corrected)\b"));
            Assert.That(Items.Where(Row => Regex.IsMatch(Row[1], "personal test", Loose)).Select(Row => Row[2]), Has.All.StartWith("**Not run").Or.StartWith("**Owed"));
            // after the assessment (D185, §GE): the candidate exists and its automated validation is said; the personal tests
            // are pending; the observation is the review's; nothing later is claimed
            string After = Part(Assessment_, "After the assessment: candidate #234");
            Assert.That(After, Does.Contain("Added by D185's pull request (record §GE); the assessment's own text below is unchanged")
                .And.Contain("Release dry run #234").And.Contain("`0.0.0-dryrun.234`").And.Contain("456a23f99496ec1e8490ec12fe72c4771ffd2e5f")
                .And.Contain("**The maintainer's personal tests are pending:**").And.Contain("**One observation for the review**")
                .And.Contain("No tag, release, GHCR tag, site change, Pages deployment or announcement of `v0.6.0` exists"));
            Assert.That(Regex.Matches(After, @"personal tests? (were |was |are |is )?(passed|accepted)|\bv0\.6\.0\b[^.\n]*\b(is|was) (published|released|tagged)\b", Loose).Select(M => M.Value), Is.Empty,
                "no personal test is claimed and nothing is published");
            Assert.That(Items.Single(Row => Row[0] == "RP16")[2], Does.StartWith("**Owed**").And.EndWith("(since D185: Release dry run #234, passed)"));
            Assert.That(Items.Single(Row => Row[0] == "RP17")[2], Does.StartWith("**Not run**").And.Contain("pending for candidate #234 (D185)")
                .And.EndWith("since D186 done by the maintainer, candidate #234 accepted"));
            Assert.That(Items.Single(Row => Row[0] == "RP18")[2], Does.StartWith("**Owed**").And.EndWith("(since D186: written, `.github/release-notes/v0.6.0.md`, by D186's records pull request, ER-25's exception)"));
            // after the personal tests (D186, §GF): the acceptance said narrowly, the fragment's bytes and body, the observation
            // settled in the documents, and the later steps each still its own approval
            string Accepted = Part(Assessment_, "After the personal tests: candidate #234 accepted");
            Assert.That(Accepted, Does.Contain("Added by D186's pull request (record §GF)")
                .And.Contain("the maintainer completed the required personal testing of it (the four required checks, `v0.6.0-candidate-testing.md` §The candidate) and reported that it looked good and was approved; Microsoft 365 Copilot accepted that result. No check's own result, observation or time is recorded.")
                .And.Contain("`.github/release-notes/v0.6.0.md` (7,611 bytes, SHA-256 `ce8a48db1229249ad470a70f4fde38d76e51011bf33bf304ce6c6d5fca9b3b69`)")
                .And.Contain("a body of 13,490 bytes, SHA-256 `ae86ecf48123bed66cd71b4d1f485e67fd7845cedb331bc152d363e54e4728cb`")
                .And.Contain("the lists of campgrounds show no mark and are chosen by number").And.Contain("D141's single-width rule is unchanged; no product code changed and no debt item was opened")
                .And.Contain("**Still each its own approval, none given:** the pre-tag dry run on the release's commit, the tag `v0.6.0` and the publication")
                .And.Contain("No tag, release, GHCR tag, site change, Pages deployment or announcement of `v0.6.0` exists"));
            Assert.That(Assessment_.IndexOf("## After the personal tests: candidate #234 accepted", StringComparison.Ordinal), Is.LessThan(Assessment_.IndexOf("## After the assessment: candidate #234", StringComparison.Ordinal)),
                "the later section comes first, and the earlier one keeps its text");
            Assert.That(Regex.Matches(Accepted, PersonalDetail, Loose).Select(M => M.Value), Is.Empty, "no detail of the personal tests is invented");
            Assert.That(Part(Assessment_, "Open items"), Does.Contain("TD-77").And.Contain("TD-79").And.Contain("TD-49"));
            Assert.That(Regex.Matches(Assessment_, GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty);
        }

        // ---- the notes' draft ----

        [Test]
        public void TheNotesDraft_IsAFragment_ThatSaysWhatChanged_AndClaimsNothingItCannot()
        {
            string Draft_ = Draft();
            Assert.That(Draft_, Does.Contain("Authority: current, a **draft**.").And.Contain("`v0.6.0` is not released; its candidate, Release dry run #234 (D185), is accepted after the maintainer's personal tests (D186)")
                .And.Contain("is added by D186's records pull request instead of a pull request of its own (ER-25's exception; `.github/release-notes/README.md`). That merge, not this file, approves its bytes.")
                .And.Contain("Since D186 (record §GF) the fragment exists: `.github/release-notes/v0.6.0.md` holds exactly the lines between the two marker lines below")
                .And.Contain("This file stays the draft's record and is still not what is published."));
            string Fragment_ = Fragment();
            string[] Lines = Fragment_.Split('\n');
            Assert.That(Lines[0], Is.EqualTo("## What's new in 0.6.0"));
            foreach (string Heading in new[] { "### The desktop app's automatic refresh of the campground data", "### The restart after a refresh waits for Beam", "### The Monitoring's notices in every interface",
                "### Settings that say and mean the same everywhere", "### The interactive console", "### Documentation", "## How this version was checked", "## Known limitations", "## Questions and problems" })
            {
                Assert.That(Lines, Does.Contain(Heading), "the draft has " + Heading);
            }
            // what it must say: the highlights, in a user's words
            Assert.That(Fragment_, Does.Contain("says that the campground data is being refreshed automatically").And.Contain("with **Cancel**")
                .And.Contain("**A refresh that fails or is cancelled no longer stops the app from starting.**")
                .And.Contain("The interactive console and the web UI never refresh at their start.")
                .And.Contain("It now waits while Beam is receiving or sending, or while received settings are not imported yet")
                .And.Contain("**Search dates:**").And.Contain("**Trying again:**").And.Contain("**A notification-history marker that could not be removed,**")
                .And.Contain("**Yes** or **No**, never the value")
                .And.Contain("**The interactive console takes a settings answer as you typed it**")
                .And.Contain("**Revert is offered for an entry the form refused,**")
                .And.Contain("**Status** also shows the cache folder, the operating system and the .NET version.")
                .And.Contain("**A long list the arrow keys can mark is shown in parts that fit the terminal's height,** so the arrows work on a 24-row terminal too: a search's results, the states in **Campgrounds** and the search files of an export or import.")
                .And.Contain("The lists of campgrounds show no mark and are chosen by number, as before. Typing a number and pressing Enter works in every list."));
            // (since D186 no list of campgrounds is said to be marked: the console never marks them, D141's rule)
            Assert.That(Regex.Matches(Fragment_, AllListsMarked, Loose).Select(M => M.Value), Is.Empty, "no claim that every list, or a list of campgrounds, is marked");
            // the sentences the product itself shows are the product's own
            Assert.That(CampertronLibrary.function.Forms.MonitoringWording.StartNotesLabel, Is.EqualTo("Search dates"));
            Assert.That(CampertronLibrary.function.Forms.MonitoringWording.RetryingLabel, Is.EqualTo("Trying again"));
            Assert.That((CampertronLibrary.function.Forms.SecretVariableWording.Yes, CampertronLibrary.function.Forms.SecretVariableWording.No), Is.EqualTo(("Yes", "No")));
            // what it must not: a fragment's rules, an internal name, a narrative for upgrading, an incident, a publication,
            // a test that did not run
            Assert.That(Lines.Where(L => L.StartsWith("# ", StringComparison.Ordinal) || new[] { "## Downloads", "## Docker", "## Verify your download",
                "## Compatibility with older versions" }.Contains(L)), Is.Empty, "nothing the workflow generates");
            Assert.That(Lines.Where(L => Regex.IsMatch(L, @"^#+ .*(Upgrading|Going back)")), Is.Empty, "no upgrade or way back");
            Assert.That(Regex.Matches(Fragment_, InternalNames).Select(M => M.Value), Is.Empty, "no internal name");
            Assert.That(Regex.Matches(Fragment_, @"\b(upgrad\w*|downgrad\w*|roll(ing|ed)? ?back|migrat\w*)\b", Loose).Select(M => M.Value), Is.Empty, "no narrative for upgrading or going back");
            Assert.That(Regex.Matches(Fragment_, PublicationClaims, Loose).Select(M => M.Value), Is.Empty, "no claim that the version is published");
            Assert.That(Regex.Matches(Fragment_, @"Campertron(Console|GUI)-\S+\.(zip|tar\.gz)|campertron-(console|gui)-\S+\.(zip|tar\.gz)|\*\*(Pre-release version|Stable release)\.\*\*").Select(M => M.Value), Is.Empty);
            Assert.That(Regex.Matches(Fragment_, @"\b(race|flak\w+|out of memory|OOM|scratch\w*|worktree|negative control|stale (run|page)|rerun)\b", Loose).Select(M => M.Value), Is.Empty,
                "no incident of the work");
            string Checked = Part(Fragment_, "How this version was checked");
            Assert.That(Checked, Does.Contain("They ran on Linux only.").And.Contain("No screen reader was run").And.Contain("only as local stand-ins")
                .And.Contain("no real download of the campground data ran at a start"));
            // since D186 one sentence says what was tried by hand: the four required checks of the candidate, by name, on Linux,
            // with test settings and a stand-in; no result, observation, platform or screen reader beyond it
            Assert.That(Checked.Split('\n').Where(L => Regex.IsMatch(L, @"\b(a person|the maintainer|by hand|personally)\b", Loose)),
                Is.EqualTo(new[] { HandSentence }), "the one sentence about the checks by hand, and no other person's test");
            Assert.That(Regex.Matches(Fragment_, PersonalDetail, Loose).Select(M => M.Value), Is.Empty, "no detail of the personal tests is invented");
            Assert.That(Regex.Matches(Fragment_, @"\b(tested|verified|checked) on (macOS|Windows arm64|a Mac)\b|\bscreen reader (passed|verified|tested)\b", Loose).Select(M => M.Value), Is.Empty,
                "no native test that did not run");
            Assert.That(Regex.IsMatch(Fragment_, "[^\n]\n$"), Is.True, "the fragment ends with one newline");
            Assert.That(Fragment_, Does.EndWith("Campertron is not affiliated with or endorsed by Recreation.gov. It finds openings; you book them on recreation.gov.\n"));
            // every heading of the changes has its row in the assessment's claims
            List<string[]> Claims = Rows(Part(Assessment(), "The release notes' claims"), "[A-Z`][^|]*").Where(Row => Row[0] != "The draft says").ToList();
            Assert.That(Claims.Count, Is.GreaterThanOrEqualTo(10));
            Assert.That(Claims.Select(Row => Row[1]), Has.All.Match(@"^(D18[0-6]|PS-\d{2})"), "each claim names its decision or finding and the tests that hold it");
            Assert.That(Claims.Single(Row => Row[0].StartsWith("A test build tried by hand on Linux", StringComparison.Ordinal))[1], Does.StartWith("D186; the maintainer's four required checks of candidate #234"));
        }

        // an internal name a user's text must not hold
        private const string InternalNames = @"\bD\d{2,3}\b|\bTD-\d+\b|\bPS-\d+\b|\bPR ?\d\b|\bPR ?#\d+|#\d{2,3}\b|\bphase \d+\w?\b|§[A-Z]{1,2}\b|\bER-\d+\b|\bV060\b|\b(RP|PT|CA|PK|PW|PN|PD)\d{2}\b|\bNetLog\b|\bCI\b|\bParity Sync\b";

        // the notes' one sentence about the maintainer's checks by hand (D186)
        private const string HandSentence = "- A test build of the same program code was also tried by hand on Linux, with test settings and a local stand-in for the download: " +
            "the desktop app's automatic refresh at its start, failed and cancelled, the restart that waits for Beam, the interactive console on a 24-row terminal and the desktop app's smallest window.";

        // a detail of the personal tests nothing supports (D186: only that they were done and looked good): a time, a result
        // of one check, a screenshot, a screen reader, another platform, a real refresh or notification
        // (a negation before the claim, "no real refresh", is none: the words between may not deny)
        private const string PersonalDetail = @"\b(PT0\d|CV\d{2})\b[^|\n]*\b(passed|failed|ok)\b|\bscreenshots? (of|from) the (personal|maintainer)" +
            @"|\b(by hand|personally)\b(?:(?!\b(no|not|without|never|nor|only)\b)[^.\n])*\b(Windows|macOS|a Mac|screen reader|NVDA|VoiceOver|Orca)\b" +
            @"|\b(personal tests?|by hand)(?:(?!\b(no|not|without|never|nor)\b)[^.\n])*\b(real (refresh|download|email|ntfy|notification)|recreation\.gov)\b|\b\d{1,2}:\d{2}(:\d{2})? ?UTC\b[^.\n]*\bpersonal";

        // a claim that every list, or a list of campgrounds, is marked or walked by the arrow keys
        private const string AllListsMarked = @"\b(every|all|each) (list|menu|choice)s?\b[^.\n]*\b(marked|arrow keys mark|arrows work)\b|\bcampgrounds?\b[^.\n]*\b(arrow keys mark|arrows work|is marked|are marked)\b";

        // a claim that the version is out
        private const string PublicationClaims = @"\b0\.6\.0 (is|was) (now )?(published|released|available|out)\b|\bnow available\b|\bdownload (it|0\.6\.0) (now|today)\b|\bhas been (published|released)\b";

        [Test]
        public void TheDraftsOwnRules_RefuseAPublicationClaim_AnInternalNameAndAPersonsTest()
        {
            // the patterns above find what they are for (so a draft that passes is not passing by a pattern that finds nothing)
            Assert.That(Regex.IsMatch("Campertron 0.6.0 is now available.", PublicationClaims, Loose), Is.True);
            Assert.That(Regex.IsMatch("0.6.0 was published today.", PublicationClaims, Loose), Is.True);
            foreach (string Name in new[] { "D183", "TD-79", "PS-16", "PR 4", "PR #230", "§GD", "ER-53", "Parity Sync" })
            {
                Assert.That(Regex.IsMatch("See " + Name + " for more.", InternalNames), Is.True, Name);
            }
            Assert.That(Regex.IsMatch("The candidate was approved for publication.", GrantsOrClaims, Loose) || Regex.IsMatch("The candidate is approved.", GrantsOrClaims, Loose), Is.True);
            Assert.That(Regex.IsMatch("The personal tests are waived.", GrantsOrClaims, Loose), Is.True);
            Assert.That(Regex.IsMatch("The release may now be tagged.", GrantsOrClaims, Loose), Is.True);
            // (since D186) and a detail of the personal tests, and a list of campgrounds said to be marked
            Assert.That(Regex.IsMatch("PT03 passed on the maintainer's computer.", PersonalDetail, Loose), Is.True);
            Assert.That(Regex.IsMatch("It was also tried by hand on Windows.", PersonalDetail, Loose), Is.True);
            Assert.That(Regex.IsMatch("The maintainer's personal tests ran a real refresh of the campground data.", PersonalDetail, Loose), Is.True);
            Assert.That(Regex.IsMatch(HandSentence, PersonalDetail, Loose), Is.False, "the one sentence the notes hold is none");
            Assert.That(Regex.IsMatch("Nothing more of the personal tests is recorded: no screen reader, real refresh or real notification.", PersonalDetail, Loose), Is.False, "a denial is none");
            Assert.That(Regex.IsMatch("The arrow keys now work in every list: each list is marked.", AllListsMarked, Loose), Is.True);
            Assert.That(Regex.IsMatch("The lists of campgrounds are marked too.", AllListsMarked, Loose), Is.True);
            Assert.That(Regex.IsMatch("The lists of campgrounds show no mark and are chosen by number, as before.", AllListsMarked, Loose), Is.False);
        }

        // ---- the candidate plan ----

        [Test]
        public void TheCandidatePlan_IsAPlan_InWhichNothingIsPassed_AndEveryGateIsTheMaintainers()
        {
            string Plan_ = Plan();
            Assert.That(Plan_, Does.Contain("Authority: current, a **plan**.").And.Contain("No item of it is passed, and the plan authorizes nothing")
                .And.Contain("when it was written no candidate of `v0.6.0` existed")
                .And.Contain("Since D185 (record §GE) the candidate is Release dry run #234 (§The candidate), and since D186 (record §GF) it is accepted after the maintainer's personal tests.")
                .And.Contain("The tables below mark nothing passed; what ran is in §The candidate and §The publication."));
            // the gates: each its own approval, none granted, the candidate not created, the tag not approved
            string Gates = Part(Plan_, "The gates, in order");
            Assert.That(Gates, Does.Contain("Each gate is a separate explicit approval of the maintainer's").And.Contain("none carries over to the next, and this plan grants none"));
            List<string[]> Gate = Rows(Gates, @"G\d");
            Assert.That(Gate.Select(Row => Row[0]), Is.EqualTo(Enumerable.Range(1, 9).Select(N => "G" + N)));
            foreach (string[] Row in Gate)
            {
                Assert.That(Regex.IsMatch(Row[2], @"^\**(pending|not approved|not run|not written|not created)", Loose), Is.True, Row[0] + " is not passed: " + Row[2]);
            }
            // (the plan's own states kept; since D185 each cell says what changed after it)
            Assert.That(Gate.Single(Row => Row[0] == "G2")[2], Does.StartWith("**not approved, not created** (at the plan;").And.Contain("Release dry run #234, D185"));
            Assert.That(Gate.Single(Row => Row[0] == "G4")[2], Does.StartWith("**not run; required**").And.Contain("unless the maintainer waives them explicitly and for that candidate"));
            Assert.That(Gate.Single(Row => Row[0] == "G8")[2], Does.StartWith("**not approved** (at the plan;"));
            // (since D186 the personal tests, the acceptance and the fragment are done, each cell's own state kept; the pre-tag
            // dry run, the tag and the publication are not approved)
            Assert.That(Gate.Single(Row => Row[0] == "G4")[2], Does.EndWith("(at the plan; done since by the maintainer on candidate #234, D186: §The candidate)"));
            Assert.That(Gate.Single(Row => Row[0] == "G5")[2], Is.EqualTo("not approved (at the plan; candidate #234 accepted since, D186: §The candidate)"));
            Assert.That(Gate.Single(Row => Row[0] == "G6")[2], Does.StartWith("not written;").And.EndWith("(at the plan; written since, `.github/release-notes/v0.6.0.md`, by D186's records pull request, ER-25's exception)"));
            // (since §GG the pre-tag dry run, the tag and the publication are each approved and made, each cell's own state kept;
            // the README's edits and the site's update are not approved; since §GH the README's edits are approved and done, the
            // site's update not approved; since §GJ the site's update is approved and made, its deployment its merge's)
            Assert.That(Gate.Single(Row => Row[0] == "G7")[2], Is.EqualTo("not approved (at the plan; approved since and made, Release dry run #235, a success at its attempt 3: §The publication)"));
            Assert.That(Gate.Single(Row => Row[0] == "G8")[2], Is.EqualTo("**not approved** (at the plan; approved since, created and pushed once: §The publication)"));
            Assert.That(Gate.Single(Row => Row[0] == "G9")[2], Is.EqualTo("not approved (at the plan; the publication, its approved recovery, verification and records done since: §The publication; the README's edits done since, §GH; the site's update since, §GJ)"));
            string Published = Part(Plan_, "The publication");
            Assert.That(Published, Does.Contain("Added by the records pull request after the publication (record §GG).").And.Contain("Release dry run #235 (run 48151191452)")
                .And.Contain("object `977474d1…`").And.Contain("Release run #236 (48177454681)").And.Contain("published release 474459389 (Latest, immutable, 17 assets)")
                .And.Contain("The README's publication-time edits and the site's update stay owed")
                .And.Contain("- **After G9:** the README's publication-time edits, separately approved, are done (record §GH, PR #234)").And.Contain("The site's update, separately approved, followed (record §GJ, PR #235): the site names `0.6.0` and its copy of `ss18` is the README's, published by its merge. Nothing is announced."));
            // the order: the candidate before the personal tests, the tests before the acceptance, the acceptance before the tag
            Assert.That(Gate.Single(Row => Row[0] == "G2")[1], Does.Contain("candidate").And.Contain("manual dispatch"));
            Assert.That(Gate.Single(Row => Row[0] == "G4")[1], Does.Contain("personal tests"));
            Assert.That(Gate.Single(Row => Row[0] == "G8")[1], Does.Contain("tag"));
            // the two standing rules are said, and neither is set aside
            Assert.That(Gates, Does.Contain("**Local test before candidate**").And.Contain("user-facing changes are tested locally from the merged `master` before any release candidate")
                .And.Contain("`v0.5.0`'s waiver was for candidate #223 only").And.Contain("A test run before the candidate exists is not a test of the candidate"));
            // the automated validation and the personal tests are apart, and each item is not run
            List<string[]> Automated = Rows(Part(Plan_, "Automated candidate validation"), @"CA\d{2}");
            Assert.That(Automated.Count, Is.EqualTo(12));
            Assert.That(Automated.Select(Row => Row[2]), Has.All.EqualTo("not run"));
            Assert.That(string.Join(" ", Automated.Select(Row => Row[1])), Does.Contain("contained full suites").And.Contain("Required CI").And.Contain("Release dry run").And.Contain("16 archives")
                .And.Contain("container image").And.Contain("release assembly").And.Contain("native and compatibility smoke").And.Contain("artifacts' identity").And.Contain("version identity").And.Contain("No publication"));
            string Personal = Part(Plan_, "The personal tests");
            List<string[]> Tests = Rows(Personal, @"PT\d{2}");
            Assert.That(Tests.Count, Is.InRange(5, 8), "short and specific");
            Assert.That(Tests.Select(Row => Row[3]), Has.All.EqualTo("not run"));
            Assert.That(Personal, Does.Contain("never the maintainer's real settings folder, searches, history or secrets").And.Contain("**No real refresh of the campground data**")
                .And.Contain("**No real email or ntfy notification** is sent").And.Contain("No macOS result is claimed without a real Mac, and no screen-reader result without a screen reader."));
            Assert.That(Regex.Matches(Plan_, GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the plan grants and claims nothing");
            Assert.That(Part(Plan_, "After the tests"), Does.Contain("are each a separate approval").And.Contain("nothing of `v0.6.0` is tagged, published, deployed or announced"));
            // since D185 the candidate the plan is for: its run, version and commit, the archives the maintainer has, each with its
            // SHA-256; the automated validation item by item; the personal tests pending, four required checks and two optional
            string Candidate = Part(Plan_, "The candidate");
            Assert.That(Candidate, Does.Contain("Release dry run #234").And.Contain("48116028351").And.Contain("`0.0.0-dryrun.234`").And.Contain("456a23f99496ec1e8490ec12fe72c4771ffd2e5f")
                .And.Contain("Added by D185's pull request (record §GE), when the personal tests were pending.").And.Not.Contain("**Personal testing is pending.**"));
            // since D186 the acceptance, said narrowly: done, looked good and approved, accepted by Microsoft 365 Copilot; no
            // detail; the later gates each their own approval
            Assert.That(Candidate, Does.Contain("**Since D186 (record §GF) the maintainer's personal tests are done and candidate #234 is accepted:** the maintainer completed the required personal testing of candidate #234 (the four required checks below) and reported that it looked good and was approved, and Microsoft 365 Copilot accepted that result.")
                .And.Contain("Nothing more of the tests is recorded: no check's own result, observation or time.")
                .And.Contain("The pre-tag dry run (G7), the tag (G8) and the publication (G9) are each still a separate approval, and none is given."));
            Assert.That(Regex.Matches(Candidate, PersonalDetail, Loose).Select(M => M.Value), Is.Empty, "no detail of the personal tests is invented");
            foreach (string Archive in new[] { "campertron-console-0.0.0-dryrun.234-linux-x64.tar.gz", "campertron-gui-0.0.0-dryrun.234-linux-x64.tar.gz",
                "campertron-console-0.0.0-dryrun.234-win-x64.zip", "campertron-gui-0.0.0-dryrun.234-win-x64.zip" })
            {
                Assert.That(Regex.IsMatch(Candidate, @"`" + Regex.Escape(Archive) + @"`[^\n]*`[0-9a-f]{64}`"), Is.True, Archive + " is named with its SHA-256");
            }
            List<string[]> Done = Rows(Candidate, @"CA\d{2}");
            Assert.That(Done.Select(Row => Row[0]), Is.EqualTo(Automated.Select(Row => Row[0])), "each item of the automated validation has its result");
            Assert.That(Done.Select(Row => Row[1]), Has.All.StartWith("passed"));
            Assert.That(Candidate, Does.Contain("**four required checks**").And.Contain("(PT01, PT02)").And.Contain("(PT03, without a real refresh)").And.Contain("(PT06)").And.Contain("(PT07)")
                .And.Contain("an observation for the review, §GE"));
            Assert.That(Regex.Matches(Candidate, @"\b(passed|accepted) (by|in) (the maintainer|a person)|personal tests? (passed|accepted)", Loose).Select(M => M.Value), Is.Empty,
                "no personal test is claimed");
        }

        // ---- nothing of v0.6.0 exists as a release ----

        [Test]
        public void NoProjectFileNamesV060_ItsOnlyNotesFileIsTheFragment_AndTheUserDocumentsNameItOnlyAsPublished()
        {
            // (since D186 the curated fragment exists, and it is the only file of 0.6.0 there; since D190 0.6.1's is beside it)
            Assert.That(Directory.GetFiles(DocumentationTests.Repo(".github", "release-notes")).Select(Path.GetFileName).Where(N => N!.Contains("0.6.0")), Is.EqualTo(new[] { "v0.6.0.md" }), "the curated fragment of 0.6.0 only");
            Assert.That(Directory.GetFiles(DocumentationTests.Repo(".github", "release-notes")).Select(Path.GetFileName).Where(N => N!.Contains("0.6")).Order(StringComparer.Ordinal), Is.EqualTo(new[] { "v0.6.0.md", "v0.6.1.md" }));
            var Named = new List<string>();
            foreach (string Pattern in new[] { "*.csproj", "*.props", "*.targets", "*.yml", "Dockerfile", "global.json" })
            {
                foreach (string File_ in Directory.GetFiles(DocumentationTests.Repo(), Pattern, SearchOption.AllDirectories)
                    .Where(F => !Regex.IsMatch(F.Replace('\\', '/'), "/(bin|obj|node_modules|\\.git|\\.claude)/")))
                {
                    //(a comment may name the pull request series a line was written for)
                    Named.AddRange(File.ReadAllLines(File_).Where(L => Regex.IsMatch(L, @"\b0\.6\.0\b") && !L.TrimStart().StartsWith("<!--", StringComparison.Ordinal) && !L.TrimStart().StartsWith("#", StringComparison.Ordinal))
                        .Select(L => Path.GetFileName(File_) + ": " + L.Trim()));
                }
            }
            Assert.That(Named, Is.Empty, "no project file, workflow or Dockerfile names 0.6.0");
            // since the README's publication-time edits (§GH) the README names 0.6.0 only as the published release (its note and
            // its Docker command) and a guide only as the example of a published version; the examples page names it nowhere, and
            // the site, since its own update (§GJ; D87, D170), only in its current-release line, its download buttons and its link
            // to the current release (WebsiteTests reads them); nothing a user reads names the internal name Parity Sync
            var Allowed = new Dictionary<string, string[]>
            {
                ["README.md"] = new[]
                {
                    "> **Current release:** [Campertron 0.6.0](https://github.com/ShaunAnthonyHathaway/Campertron/releases/tag/v0.6.0), the [latest release](https://github.com/ShaunAnthonyHathaway/Campertron/releases/latest).",
                    "ghcr.io/shaunanthonyhathaway/campertronconsole:0.6.0 --web",
                },
                ["examples/notifications/README.md"] = new[] { "- `<version>` in `compose.yaml`: the image's version, such as `0.6.0`." },
                ["site/index.html"] = new[]
                {
                    "<p class=\"release\">Current release: <a href=\"https://github.com/ShaunAnthonyHathaway/Campertron/releases/tag/v0.6.0\">Campertron 0.6.0</a></p>",
                    "<a class=\"button button-primary\" href=\"https://github.com/ShaunAnthonyHathaway/Campertron/releases/tag/v0.6.0\">Download Campertron 0.6.0</a>",
                    "<p>Open the <a href=\"https://github.com/ShaunAnthonyHathaway/Campertron/releases/tag/v0.6.0\">current release on GitHub</a>, download the archive for your computer and extract it. Then start <code>CampertronGUI</code>, the desktop app, or <code>CampertronConsole</code> in a terminal for the interactive console, or with <code class=\"nowrap\">--web</code> for the web UI. You don't need to install anything else, and the guided setup takes you from there.</p>",
                    "<a class=\"button button-primary\" href=\"https://github.com/ShaunAnthonyHathaway/Campertron/releases/tag/v0.6.0\">Download Campertron 0.6.0</a>",
                },
            };
            var Texts = new List<(string Name, string Text)> { ("README.md", Read("README.md")), ("examples/0.1/README.md", Read("examples", "0.1", "README.md")),
                ("examples/notifications/README.md", Read("examples", "notifications", "README.md")), ("site/index.html", File.ReadAllText(DocumentationTests.Repo("site", "index.html"))) };
            Texts.AddRange(Directory.GetFiles(DocumentationTests.Repo("docs"), "*.md", SearchOption.TopDirectoryOnly).Select(F => ("docs/" + Path.GetFileName(F), File.ReadAllText(F).Replace("\r\n", "\n"))));
            foreach ((string Name, string Text) in Texts)
            {
                List<string> Lines = Regex.Matches(Text, @"[^\n]*\bv?0\.6(\.0)?\b[^\n]*").Select(M => M.Value.Trim()).ToList();
                if (Name == "docs/docker.md")
                {
                    Assert.That(Lines, Has.Count.EqualTo(1).And.All.Contain("replace `<version>` with a published version, such as `0.6.0`."), Name + " names 0.6.0 only as the example of a published version");
                }
                else
                {
                    Assert.That(Lines, Is.EqualTo(Allowed.TryGetValue(Name, out string[]? Kept) ? Kept : Array.Empty<string>()), Name + " names 0.6.0 only as the published release");
                }
                Assert.That(Regex.Matches(Text, @"\bParity Sync\b").Select(M => M.Value), Is.Empty, Name + " names no internal name");
            }
            Assert.That(Regex.Matches(Read("README.md"), @"\b0\.6\.0\b").Count, Is.EqualTo(2), "the README's note and its Docker command");
        }

        // ---- the curated fragment (D186) ----

        [Test]
        public void TheCuratedFragment_IsTheDraftsText_AndHoldsNothingAUserShouldNotRead()
        {
            // since D186 (§GF) the fragment exists, added by D186's records pull request (ER-25's third exception): exactly the
            // text between the draft's two marker lines, LF only, one final line end, its bytes the ones the records name
            byte[] Bytes = File.ReadAllBytes(DocumentationTests.Repo(".github", "release-notes", "v0.6.0.md"));
            Assert.That(Bytes.Take(3), Is.Not.EqualTo(new byte[] { 0xEF, 0xBB, 0xBF }), "no byte-order mark");
            string Text = System.Text.Encoding.UTF8.GetString(Bytes);
            Assert.That(Text, Does.Not.Contain("\r"), "LF line ends only");
            Assert.That(Text, Is.EqualTo(Fragment()), "the fragment is the draft's text, byte for byte");
            Assert.That(Text, Does.StartWith("## What's new in 0.6.0\n").And.EndWith(".\n").And.Not.EndWith("\n\n"));
            Assert.That((Bytes.Length, Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Bytes)).ToLowerInvariant()),
                Is.EqualTo((7611, "ce8a48db1229249ad470a70f4fde38d76e51011bf33bf304ce6c6d5fca9b3b69")), "the bytes §GF and the readiness assessment name");
            // nothing a user should not read: no internal name, publication, synthetic version, candidate or dry run, placeholder
            // or status the workflow writes; no version but its own; no list of campgrounds said to be marked
            Assert.That(Regex.Matches(Text, InternalNames).Select(M => M.Value), Is.Empty, "no internal name");
            Assert.That(Regex.Matches(Text, PublicationClaims, Loose).Select(M => M.Value), Is.Empty, "no claim that the version is published");
            Assert.That(Regex.Matches(Text, @"\b0\.0\.0\b|dry ?run|\bcandidate\b|\bdraft\b|\bunreleased\b|\bnot (yet )?(published|released)\b|\bTODO\b|\bTBD\b|\bXXX\b|\{\{|\}\}|<!--|-->|\bmarked latest\b|\bprerelease\b", Loose)
                .Select(M => M.Value), Is.Empty, "no synthetic version, candidate, placeholder or status wording");
            Assert.That(Regex.Matches(Text, @"\b\d+\.\d+\.\d+\b").Select(M => M.Value).Distinct(), Is.EqualTo(new[] { "0.6.0" }), "no version but its own");
            Assert.That(Regex.Matches(Text, AllListsMarked, Loose).Select(M => M.Value), Is.Empty, "no claim that every list, or a list of campgrounds, is marked");
            // its links: this repository's issues, or a file of it on master that exists, at a heading the file has
            const string Blob = "https://github.com/ShaunAnthonyHathaway/Campertron/blob/master/";
            List<string> Links = Regex.Matches(Text, @"\]\(([^)]*)\)").Select(M => M.Groups[1].Value).ToList();
            Assert.That(Links, Is.Not.Empty);
            foreach (string Link in Links.Where(L => L != "https://github.com/ShaunAnthonyHathaway/Campertron/issues"))
            {
                Assert.That(Link, Does.StartWith(Blob), Link);
                string[] Target = Link.Substring(Blob.Length).Split('#');
                string Path_ = DocumentationTests.Repo(Target[0].Split('/'));
                Assert.That(File.Exists(Path_), Is.True, Link);
                if (Target.Length > 1)
                {
                    IEnumerable<string> Anchors = File.ReadAllLines(Path_).Where(L => Regex.IsMatch(L, "^#{1,6} "))
                        .Select(L => Regex.Replace(Regex.Replace(L.TrimStart('#').Trim().ToLowerInvariant(), "[^a-z0-9 _-]", string.Empty), " ", "-"));
                    Assert.That(Anchors, Does.Contain(Target[1]), Link);
                }
            }
        }

        // ---- the console guide's lists of campgrounds (D186) ----

        [Test]
        public void TheConsoleGuide_SaysTheListsOfCampgroundsAreChosenByNumber_AsTheConsoleDoes()
        {
            string Choosing = Regex.Match(Read("docs", "console.md"), "\n### Choosing and answering\n(.*?)(?=\n#)", RegexOptions.Singleline).Groups[1].Value;
            Assert.That(Choosing, Does.Contain("- **Numbers always work:** type the number of a choice and press Enter.")
                .And.Contain("a list whose entries hold characters the console does not mark, such as the dash `—` in each entry of a list of campgrounds. The lists of campgrounds (a lookup's campgrounds, by name or in a state, and a campground for a search) are chosen by number.")
                .And.Contain("Where its choices can be marked, each part is short enough for the terminal's height, so the arrows work on a short terminal too; a list of campgrounds is shown 25 at a time."));
            Assert.That(Regex.Matches(Choosing, AllListsMarked, Loose).Select(M => M.Value), Is.Empty, "no list of campgrounds said to be marked");
            // a list of campgrounds is never marked, so it is no longer among the lists left unmarked until an arrow is pressed
            string NothingMarked = Choosing.Split('\n').Single(L => L.StartsWith("- **Where Enter alone would change something at once", StringComparison.Ordinal));
            Assert.That(NothingMarked, Does.Not.Contain("campground"));
            // what the guide says is what the console does (D141, unchanged): each entry of a list of campgrounds holds the dash,
            // which the marker never marks, with or without its place and park; a state's name is plain; a part is 25 entries
            var Placed = new CampgroundChoice("232445", "WATCHMAN CAMPGROUND", "SPRINGDALE", "UT");
            var Unplaced = new CampgroundChoice("232445", "WATCHMAN CAMPGROUND", null, null);
            foreach (string Entry in new[] { Placed.Label, Unplaced.Label, new CampgroundPickerEntry(Placed, "Zion National Park").AccessibleName, new CampgroundPickerEntry(Unplaced, null).AccessibleName })
            {
                Assert.That(Entry, Does.Contain("—"), Entry);
                Assert.That(CampertronLibrary.function.Interactive.InteractiveChoiceMarker.SingleWidth(Entry), Is.False, Entry + " is never marked");
            }
            Assert.That(CampertronLibrary.function.Interactive.InteractiveChoiceMarker.SingleWidth("Utah"), Is.True, "a state's name is marked");
            Assert.That((CampertronLibrary.function.Interactive.Campgrounds.InteractiveCampgroundsWording.PageSize, CampertronLibrary.function.Interactive.Searches.InteractiveSearchesWording.ListedCampgrounds),
                Is.EqualTo((25, 25)), "a part of a list of campgrounds is 25 entries");
        }

        // ---- the roadmap: the Unraid milestone right after v0.6.0, without a version, not begun ----

        private static readonly string[] Order =
        {
            "`v0.6.0` Parity Sync", "The Unraid Community Applications milestone", "`v0.7.0` Desktop-managed Web interface", "`v0.8.0` Installer and distribution foundations",
            "`v0.9.0` Operational resilience", "`v0.10.0` Stabilization and formal 1.0 readiness", "`v1.0.0` the stable milestone", "The public announcement has no version assigned",
        };

        // where each item of the order stands in a text, or what is wrong with the order
        private static string? OrderProblem(string Boundaries)
        {
            int Last = -1;
            foreach (string Item in Order)
            {
                int At = Boundaries.IndexOf(Item, StringComparison.Ordinal);
                if (At < 0)
                {
                    return Item + " is missing";
                }
                if (At <= Last)
                {
                    return Item + " does not follow the item before it";
                }
                Last = At;
            }
            return null;
        }

        // a version given to the milestone
        private const string MilestoneVersion = @"Unraid[^.\n]{0,80}\b(milestone|Community Applications)\b[^.\n]{0,40}\(`?v?\d+\.\d+(\.\d+)?`?\)|`v\d+\.\d+\.\d+` ([Tt]he )?Unraid|Unraid Community Applications milestone,? `?v\d+\.\d+";

        [Test]
        public void TheRoadmap_PlacesTheUnraidMilestoneRightAfterV060_WithoutAVersion_ItsScopeLockedAndItsTemplateNotBegun()
        {
            // (since §GO the completed items are one short line; the line as it was is in §GO)
            string Boundaries = PublicationTests.BoundariesInFull();
            Assert.That(OrderProblem(Boundaries), Is.Null);
            Assert.That(Boundaries, Does.Contain("The Unraid Community Applications milestone (D184").And.Contain("with no version of its own").And.Contain("immediately after `v0.6.0` and before `v0.7.0`")
                .And.Contain("it is paused since its Phases D and E proved a container Beam defect (§GM)"));
            Assert.That(PublicationTests.MovedGM("Roadmap boundaries: the Unraid milestone"), Does.Contain("the template repository, the template and its tests are not begun"), "as D187 left it, until D188");
            Assert.That(Boundaries, Does.Not.Contain("After it, with no version of its own: the Unraid Community Applications milestone"), "no longer after v0.9.0");
            Assert.That(Regex.Matches(Boundaries, MilestoneVersion).Select(M => M.Value), Is.Empty, "the milestone has no version");
            // the plan of it: high level only, with its rules; since D187 (§GL) its scope, decisions and gates are the milestone's
            // own plan's, `unraid-ca-plan.md` (UnraidMilestoneTests reads it)
            string Milestone = Part(Later(), "The Unraid Community Applications milestone");
            Assert.That(Milestone, Does.Contain("immediately after `v0.6.0` and before `v0.7.0`").And.Contain("It has no version of its own.")
                .And.Contain("D187 locks its scope, decisions and gates in `unraid-ca-plan.md`, the authority of its plan. Since then (record §GM) its template repository exists and its Phases A to C passed; its Phases D and E stopped on a proven container Beam defect, so the milestone is paused until the patch release `v0.6.1` corrects it (D188;")
                .And.Contain("Nothing is submitted, and each later gate needs its own approval.")
                .And.Contain("does not appear to add value that listing and operating the existing Campertron container through Unraid Community Applications requires")
                .And.Contain("no application version is invented for it")
                .And.Contain("its exact scope and its prerequisites were defined after `v0.6.0` was complete, by D187 (`unraid-ca-plan.md`)")
                .And.Contain("its submission and its publication each need their own explicit approval")
                .And.Contain("the smallest appropriate product fix or a patch release")
                .And.Contain("only with evidence that they are genuine prerequisites"));
            foreach (string Step in new[] { "an audit of the current container's suitability and of Community Applications' current requirements", "the template", "the installation",
                "the configuration and its persistence", "the networking", "the update behavior", "normal operation", "preparation and its submission" })
            {
                Assert.That(Milestone, Does.Contain(Step), Step);
            }
            Assert.That(Regex.Matches(Milestone, MilestoneVersion).Select(M => M.Value), Is.Empty);
            // the checks find what they are for: the former order, and a version given to the milestone
            string Former = Boundaries.Replace("The Unraid Community Applications milestone", "(moved)").Replace("`v0.10.0` Stabilization", "The Unraid Community Applications milestone; `v0.10.0` Stabilization");
            Assert.That(OrderProblem(Former), Is.Not.Null, "the milestone after v0.9.0 is refused");
            Assert.That(Regex.IsMatch("The Unraid Community Applications milestone (`v0.6.1`) follows.", MilestoneVersion), Is.True);
            Assert.That(Regex.IsMatch("`v0.6.5` Unraid Community Applications", MilestoneVersion), Is.True);
            Assert.That(Regex.IsMatch("`v0.6.5` The Unraid Community Applications milestone", MilestoneVersion), Is.True);
            // no template and nothing of Unraid's in this repository but the milestone's plan (D187): the template is the template
            // repository's (`campertron-unraid`, §GM)
            Assert.That(Directory.GetFiles(DocumentationTests.Repo(), "*", SearchOption.AllDirectories).Where(F => !Regex.IsMatch(F.Replace('\\', '/'), "/(bin|obj|node_modules|\\.git|\\.claude)/"))
                .Select(F => Path.GetRelativePath(DocumentationTests.Repo(), F).Replace('\\', '/')).Where(N => Regex.IsMatch(Path.GetFileName(N), "unraid|community-?applications", Loose)),
                Is.EquivalentTo(new[] { "docs/ai-context/unraid-ca-plan.md", "CampertronUnitTests/function/Base/UnraidMilestoneTests.cs" }), "no Unraid template or file but the plan and its tests");
            Assert.That(Read("docs", "troubleshooting.md"), Does.Contain("Campertron is not yet listed in Unraid Community Applications."));
            // the decision is indexed, and the site says nothing of it
            Assert.That(Read("docs", "ai-context", "decisions.md"), Does.Contain("| D184 | The Unraid Community Applications milestone comes immediately after `v0.6.0`, before `v0.7.0`"));
            Assert.That(File.ReadAllText(DocumentationTests.Repo("site", "index.html")), Does.Not.Contain("Unraid"));
        }

        // ---- records §GD and §GE: PR #229's and PR #230's completion, and the candidate ----

        [Test]
        public void RecordsGDAndGE_HoldPr229sAndPr230sCompletion_AndTheCandidate()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "gc_v0.6.0.md");
            int At = File_.IndexOf("\n### GD. ", StringComparison.Ordinal);
            int AtGE = File_.IndexOf("\n### GE. ", StringComparison.Ordinal);
            Assert.That(At, Is.GreaterThan(0), "§GD exists");
            Assert.That(AtGE, Is.GreaterThan(At), "§GE follows it");
            string GD = File_.Substring(At, AtGE - At);
            Assert.That(MissingOfPr229(GD), Is.Empty);
            // the check finds a record without one of them
            Assert.That(MissingOfPr229(GD.Replace("d57cedd58e58f7b74724023eed43b1a81f9f0b69", "(the merge)")), Is.Not.Empty);
            Assert.That(MissingOfPr229(GD.Replace("CI #535", "the post-merge CI")), Is.Not.Empty);
            // and what did not happen is said
            Assert.That(GD, Does.Contain("Nothing was dispatched by hand and nothing was rerun").And.Contain("no `v0.6` tag").And.Contain("TD-79 did not occur"));

            // §GE (D185): PR #230's completion with its identities, and the candidate, Release dry run #234, made by the one
            // approved dispatch and validated, its personal tests pending, nothing tagged, released or published
            int AtGF = File_.IndexOf("\n### GF. ", StringComparison.Ordinal);
            Assert.That(AtGF, Is.GreaterThan(AtGE), "§GF follows it");
            string GE = File_.Substring(AtGE, AtGF - AtGE);
            Assert.That(MissingOfPr230(GE), Is.Empty);
            Assert.That(MissingOfPr230(GE.Replace("ccab322c77fc164c35c8c70146b7305ce92f5f74", "(the tested merge)")), Is.Not.Empty);
            Assert.That(MissingOfPr230(GE.Replace("CI #538", "the post-merge CI")), Is.Not.Empty);
            Assert.That(GE, Does.Contain("**Release dry run #234**, run 48116028351, attempt 1, `workflow_dispatch`").And.Contain("`0.0.0-dryrun.234`").And.Contain("issued once")
                .And.Contain("The maintainer's personal tests are pending.").And.Contain("No tag, release or publication of `v0.6.0` exists").And.Contain("**An observation for the review**")
                .And.Contain("neither run was rerun").And.Contain("Nothing was dispatched by hand and nothing was rerun during PR #230"));
            Assert.That(Regex.IsMatch(GE, @"PR #231\b[^.\n]*\b(was merged|merged as|passed CI|passed its checks)\b"), Is.False, "§GE cannot know its own pull request's checks or merge");
            Assert.That(GE.Split('\n').Single(L => L.StartsWith("**Owed**", StringComparison.Ordinal)), Does.Contain("this pull request's checks, merge, post-merge check and cleanup").And.Contain("§GF"));
        }

        // ---- record §GF: PR #231's completion and the candidate's acceptance (D186) ----

        [Test]
        public void RecordGF_HoldsPr231sCompletion_AndTheAcceptance_AndAuthorizesNoLaterStep()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "gc_v0.6.0.md");
            int AtGF = File_.IndexOf("\n### GF. ", StringComparison.Ordinal);
            Assert.That(AtGF, Is.GreaterThan(File_.IndexOf("\n### GE. ", StringComparison.Ordinal)), "§GF follows §GE");
            // (since §GG the record after it follows in the same file: §GF is read up to it)
            int AtGG = File_.IndexOf("\n### GG. ", StringComparison.Ordinal);
            string GF = AtGG > AtGF ? File_.Substring(AtGF, AtGG - AtGF) : File_.Substring(AtGF);
            Assert.That(MissingOfPr231(GF), Is.Empty);
            // the check finds a record without one of them
            Assert.That(MissingOfPr231(GF.Replace("a5ff75af2c94abceba6e60424c6d881153e3f073", "(the merge)")), Is.Not.Empty);
            Assert.That(MissingOfPr231(GF.Replace("CI #540", "the post-merge CI")), Is.Not.Empty);
            Assert.That(MissingOfPr231(GF.Replace("CI #539", "the CI")), Is.Not.Empty);
            // the acceptance, said narrowly, and the fragment with its composed body
            Assert.That(GF, Does.Contain("Shaun completed the required personal candidate testing for candidate #234 and reported that it looked good and was approved.")
                .And.Contain("Nothing more of the personal tests is recorded")
                .And.Contain("`.github/release-notes/v0.6.0.md`").And.Contain("7,611 bytes").And.Contain("ce8a48db1229249ad470a70f4fde38d76e51011bf33bf304ce6c6d5fca9b3b69")
                .And.Contain("13,490 bytes").And.Contain("ae86ecf48123bed66cd71b4d1f485e67fd7845cedb331bc152d363e54e4728cb")
                .And.Contain("Candidate acceptance does not authorize tagging or publication."));
            // the controls, and what did not happen
            foreach (string Control in Enumerable.Range(1, 15).Select(N => "CR" + N.ToString("00", System.Globalization.CultureInfo.InvariantCulture)))
            {
                Assert.That(GF, Does.Contain(Control), Control);
            }
            Assert.That(GF, Does.Contain("Nothing was dispatched by hand and nothing was rerun").And.Contain("TD-79 did not occur").And.Contain("No tag, release or publication of `v0.6.0` exists"));
            Assert.That(Regex.IsMatch(GF, @"PR #232\b[^.\n]*\b(was merged|merged as|passed CI|passed its checks)\b"), Is.False, "§GF cannot know its own pull request's checks or merge");
            Assert.That(GF.Split('\n').Single(L => L.StartsWith("**Owed**", StringComparison.Ordinal)), Does.Contain("this pull request's checks, merge, post-merge check and cleanup").And.Contain("§GG")
                .And.Contain("the pre-tag dry run"));
            Assert.That(Regex.Matches(GF, GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "§GF grants and claims no gated step");
            Assert.That(Regex.Matches(GF, PersonalDetail, Loose).Select(M => M.Value), Is.Empty, "no detail of the personal tests is invented");
        }

        // the identities of PR #231's completion a record of it must hold: the branch, its two commits, the tested merge and
        // tree, the automatic run, the merge and its time, the post-merge run and the counts
        private static List<string> MissingOfPr231(string Text) => new[]
        {
            "PR #231", "`v0.6.0/candidate-234-records`", "6034c1137a325718e5ce1cf83509e7b8639e846c", "c09ade3811984d07f0377ff76329df53248028dd",
            "985ef6ea9eaea72f97200a87a7a64badb8615e0a", "07fbffbd0a7e32dc2b1abf6afcfa396eda06420f", "CI #539", "48130004204",
            "a5ff75af2c94abceba6e60424c6d881153e3f073", "2026-12-08T18:35:59Z", "CI #540", "48132140466", "7,084 tests", "release 471572897",
        }.Where(Identity => !Text.Contains(Identity, StringComparison.Ordinal)).ToList();

        // the identities of PR #230's completion a record of it must hold: the branch, its eight commits, the first checks'
        // tested merge and tree and their two runs, the final tested merge and tree, the final checks, the merge and its time,
        // the post-merge run and the counts
        private static List<string> MissingOfPr230(string Text) => new[]
        {
            "PR #230", "`v0.6.0/evidence-documents-readiness`",
            "ad38efc086c8a722b605e1daa38b5ddd4db3a0d9", "3ef39c8d20cf436e9a26c8925a1e30930f772c4f", "741882a657714b25ce9c8b8e02cc0fd5d0bfe6ae", "759a7a6222348238bbbdc67463de5532f748a986",
            "0488c8357c3fe8ab2b44de2e579e9e1c8575051e", "08ee1d62030d78e0cd22c28f42971f36cb02d046", "7a43902465e2145cc5afa90ac2cf775db8906644", "452cf2f410650baabb537d9fadcf888710c276f6",
            "f7667a7f3228172f9400a56eaae738d01817858b", "8646f7b60b58885ee1a600afb68d8e79ed0ba77a", "CI #536", "48089237989", "Release dry run #232", "48089237821",
            "ccab322c77fc164c35c8c70146b7305ce92f5f74", "4b1313457ebc04c4fae01157de6c20604fff7acf", "CI #537", "48096317048", "Release dry run #233", "48096317035",
            "456a23f99496ec1e8490ec12fe72c4771ffd2e5f", "2026-12-08T16:01:57Z", "CI #538", "48100836490", "7,084 tests", "release 471572897",
        }.Where(Identity => !Text.Contains(Identity, StringComparison.Ordinal)).ToList();

        // the identities of PR #229's completion a record of it must hold: the branch, its seven commits, the tested merge and
        // tree, the four automatic runs, the merge, the post-merge run and the counts
        private static List<string> MissingOfPr229(string Text) => new[]
        {
            "PR #229", "`v0.6.0/settings-wording-parity`",
            "0727798a2b4d16ee5d638bb3673180ee0c0b3fd0", "c1d80c9f25b08a1986fda8fc43c3c1dc129f4cfb", "211a501801eeca73bd9b77ca9181643485002df5", "0640213b3cbafe7da519e00ef2bf5be2ca12f75e",
            "e69f3634abe92f3aeb57d4fd016fc2e0d149e3c5", "9721316bfd7d43b6833ff5566edf338b18309821", "1e851de71b2804c69db65f0d2f521cd968dff531",
            "b978e4b4a499d330ec3d576ee257b43c523a8f96", "5af91a6a3a66d04e91015d3cdb9441bb141b30f8", "d57cedd58e58f7b74724023eed43b1a81f9f0b69",
            "CI #533", "Release dry run #230", "CI #534", "Release dry run #231", "CI #535", "48061694225", "48061694138", "48065911988", "48065911952", "48069149697",
            "28 succeeded", "two publication jobs", "2026-12-08T13:20:50Z", "7,015 tests", "TD-78", "TD-87", "release 471572897",
        }.Where(Identity => !Text.Contains(Identity, StringComparison.Ordinal)).ToList();

        // ---- PS-17's corrections ----

        // The documents PS-17 named say what the programs do, and the sentences that were wrong are gone. Each fact was checked
        // against the code when it was corrected (v0.6.0-parity-record.md §PS-17's corrections names the code)
        [Test]
        public void TheDocumentsPs17Named_SayWhatTheProgramsDo_AndTheirFormerSentencesAreGone()
        {
            string Examples = Read("examples", "0.1", "README.md");
            Assert.That(Examples, Does.Contain("at a start of the desktop app, the classic console or `CampertronConsole --monitor`, also in a container")
                .And.Contain("The interactive console and the web UI never refresh it at their start.").And.Contain("A fraction such as `7.5` is allowed")
                .And.Not.Contain("| whole number | With `autoRefresh: true`").And.Not.Contain("The web UI and the container never refresh by themselves."));
            string Transfer = Read("docs", "transfer.md");
            Assert.That(Transfer, Does.Contain("at most 256 files and secrets together, each file of at most 65,536 bytes")
                .And.Contain("its ntfy topic and where its password and token come from")
                .And.Contain("differs from a file in the settings folder only in upper and lower case stops the import")
                .And.Not.Contain("holds at most 256 files of at most 65,536 bytes each"));
            Assert.That(Read("docs", "security.md"), Does.Contain("| Beam pairing code | the receiver's memory, until a sender pairs or the receiver stops | on the receiver's screen while it waits for a sender |")
                .And.Contain("or an automatic refresh is due (`autoRefresh`)"));
            // what PR 2 and PR 3 made untrue in the guides
            Assert.That(Read("docs", "notifications.md"), Does.Contain("The desktop app, the web UI and the interactive console say whether `CAMPERTRON_EMAIL_PASSWORD` is set where they run, yes or no, never its value.")
                .And.Not.Contain("The desktop app doesn't show that"));
            Assert.That(Read("docs", "desktop.md"), Does.Contain("say whether the environment variables `CAMPERTRON_EMAIL_PASSWORD` and `CAMPERTRON_NTFY_TOKEN` are set where the app runs, yes or no, never their values")
                .And.Contain("a start first shows that the campground data is being refreshed automatically, with **Cancel**").And.Not.Contain("The app doesn't say whether the environment variables"));
            Assert.That(Read("docs", "troubleshooting.md"), Does.Not.Contain("The desktop app doesn't say whether"));
            foreach (string Guide in new[] { "notifications.md", "searches.md" })
            {
                Assert.That(Regex.Matches(Read("docs", Guide), @"(?<!classic )console's \*\*Search\*\*").Select(M => M.Value), Is.Empty, Guide + ": the Search that runs the enabled searches is the classic console's");
            }
            // the two internal documents
            Assert.That(Read("docs", "ai-context", "v0.4.0-parity-audit.md"), Does.Contain("the last refresh (an editable UTC date and time;"));
            Assert.That(Read("docs", "ai-context", "console-to-gui-map.md"), Does.Contain("**How the console starts, and which console a row means** (D121, D166;")
                .And.Contain("opens the interactive console (F14; also `--interactive`)"));
            // and the parity record lists each
            string Corrections = Part(Record(), "PS-17's corrections");
            foreach (string Named in new[] { "`examples/0.1/README.md`", "`docs/transfer.md`", "`docs/security.md`", "`v0.4.0-parity-audit.md`", "`console-to-gui-map.md`" })
            {
                Assert.That(Corrections, Does.Contain(Named), Named);
            }
        }

        // ---- the core's headroom ----

        [Test]
        public void TheAlwaysLoadedCore_KeepsItsHeadroom_AndTheMovedRoutesAreInTheRecord()
        {
            // the three files every session loads, in characters, as the documentation policy counts them
            int Core = new[] { Read("CLAUDE.md"), Read("docs", "ai-context", "README.md"), Current() }.Sum(Text => Text.Length);
            Assert.That(Core, Is.LessThanOrEqualTo(126_000), "at least 4,000 characters below the policy's warning at 130,000 (§GD: it was 1,017 below before PR #230; §GF: 262 under this limit before PR #232; §GJ: 118,867, from 119,983; §GO: 573 under it before PR #239, which moved text out first)");
            // the completed versions' routes left the router for the record, unchanged, and the router points there
            string Router = Read("docs", "ai-context", "README.md");
            Assert.That(Router, Does.Contain("| A completed version's planning and implementation routes (`v0.1.1`, `v0.3.0`, `v0.4.0`, `v0.5.0`, `v0.6.0`: published, their work closed) |").And.Contain("record §GD")
                .And.Contain("`v0.6.0`'s route: record §GJ (moved on 2026-12-09)"));
            string GD = Read("docs", "ai-context", "history", "validation", "gc_v0.6.0.md");
            foreach (string Row in new[] { "| `v0.1.1` planning | current-state (§Roadmap position, V011-1 to V011-3, §Release blockers);", "| `v0.3.0` web UI, guided path and icon (planning and implementation) |",
                "| `v0.4.0` application parity and settings mobility (planning and implementation; D114 to D128, D132) |", "| `v0.5.0` Search Correctness and Efficiency (D171: five pull requests) |",
                "| `v0.5.0`'s release readiness: the review, the notes' draft and fragment, the candidate's plan (PR 5, D175)", "| `v0.1.1` Settings > System (V011-1, V011-2) |" })
            {
                Assert.That(GD, Does.Contain(Row), "the record keeps the route: " + Row);
                Assert.That(Router, Does.Not.Contain(Row), "the router no longer holds it");
            }
            // since §GJ v0.6.0's own route is in that row too: its former row is in §GJ, unchanged, and the router keeps no route of it
            string GJ = Read("docs", "ai-context", "history", "validation", "gi_v0.6.0.md");
            const string V060Route = "| `v0.6.0` Parity Sync (D180 to D183: four pull requests) |";
            Assert.That(GJ, Does.Contain("  > " + V060Route), "the record keeps v0.6.0's route");
            Assert.That(Router, Does.Not.Contain(V060Route), "the router no longer holds it");
            Assert.That(Regex.Matches(Router, @"(?m)^\| `v0\.6\.0`[^|]*\|").Select(M => M.Value), Is.EquivalentTo(new[] { "| `v0.6.0` Parity Sync (D180 to D186; this row's former text: record §GO) |" }),
                "v0.6.0 keeps only its authority row in the router");
            // since §GO that row's first cell is short; the row as it was is in §GO, unchanged
            Assert.That(PublicationTests.MovedGO("The router's authority map: `v0.6.0`"), Does.StartWith("| `v0.6.0` Parity Sync (D180 to D186): the accepted audit's findings PS-01 to PS-22 with their dispositions, the decisions D-A to D-C and PS-08's (D181), the scope lock and the four pull requests; PR 4's final dispositions, readiness assessment, notes' draft and candidate's plan; candidate #234 (D185), accepted, the notes fragment (D186), the publication (§GG), the README's edits (§GH) and the site's update (§GJ); this row's former text: record §GJ |"));
        }
    }
}
