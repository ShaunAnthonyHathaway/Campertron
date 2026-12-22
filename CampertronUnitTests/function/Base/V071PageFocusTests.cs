using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §HW and TD-95, read as files of the repository: PR #272's completion; its post-merge CI #626, which failed in one web
    // test and is never rerun; the cause, a scroll made before the page's own focus; and the correction, in TransferBrowserTests'
    // source: the focus first, nothing sleeping, every assertion as it was. The test itself and its regression test run in
    // CampertronWebTests. Read-only; nothing is run, fetched or written.
    public class V071PageFocusTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Context(string Name) => Read("docs", "ai-context", Name);
        private static string Current() => Context("current-state.md");
        private static string Record() => PublicationTests.RecordHW();
        private static string Source() => Read("CampertronWebTests", "TransferBrowserTests.cs").Replace("\r\n", "\n");

        // §HW without the text it moved, and without its controls' tables, which name the defects
        private static string Written() => Record()[..Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)];
        private static string Stated() => Regex.Replace(Written(), @"(?m)^\| T[FG]\d{2} \|[^\n]*\n", string.Empty);

        private static string Paragraph(string Lead)
        {
            string Text = Written();
            int From = Text.IndexOf("\n" + Lead, StringComparison.Ordinal);
            Assert.That(From, Is.GreaterThan(0), Lead);
            int To = Text.IndexOf("\n\n", From, StringComparison.Ordinal);
            return To < 0 ? Text[From..] : Text[From..To];
        }

        private static string Part(string Document, string Heading)
        {
            Match Found = Regex.Match(Document, "\n## " + Regex.Escape(Heading) + "\n(.*?)(?=\n## |$)", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, Heading);
            return Found.Groups[1].Value;
        }

        [Test]
        public void RecordHW_FollowsHV_NamesItsApprovalAndItsLimits_AndHasNoPlaceholderOrPrivateValue()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "hq_v0.7.0.md");
            Assert.That(Regex.Matches(File_, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value).Take(7), Is.EqualTo(new[] { "HQ", "HR", "HS", "HT", "HU", "HV", "HW" }));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(File_), Is.LessThan(250_000));
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(Record(), Does.Not.Match("@[A-Z0-9]+@").And.Not.Contain("/home/").And.Not.Match(@"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").And.Not.Match(@"[\w.+-]+@[\w-]+\.[a-z]{2,}"), "no placeholder, home folder, address or e-mail address");
            string Approval = Paragraph("**The approval** [V]");
            foreach (string Quoted in new[] { "Shaun authorizes this focused correction by choosing to execute this prompt.", "Do not begin PR 3.", "Do not fix TD-94 in this PR.", "Implement the smallest deterministic test fix." })
            {
                Assert.That(Approval, Does.Contain("\"" + Quoted + "\""));
            }
            foreach (string Set in new[] { "TF", "TG" })
            {
                string[] Controls = Regex.Matches(Record(), @"(?m)^\| (" + Set + @"\d{2}) \| [^|\n]+ \| \d+ failed[^|\n]* \|$").Select(M => M.Groups[1].Value).ToArray();
                Assert.That(Controls, Is.EqualTo(Enumerable.Range(1, Controls.Length).Select(I => $"{Set}{I:00}")).And.Length.GreaterThanOrEqualTo(8), "each control seen");
                Assert.That(Context("history/README.md"), Does.Contain($"{Set}01 to {Set}{Controls.Length:00}"), "the index's number of them");
            }
            Assert.That(Context("history/README.md"), Does.Contain("\n| §HW, with the text moved from `../current-state.md` and `../README.md` (the router) on "));
            Assert.That(PublicationTests.RecordHV(), Does.Contain("this pull request's checks, merge, post-merge CI and cleanup, to the next record (§HW)"), "what §HV owed");
        }

        [Test]
        public void PR272sCompletion_IsRecorded_WithCI626_AFailureNeverRerun()
        {
            Assert.That(Paragraph("**PR #272's checks and merge** [V]"), Does.Contain("72 files, 2,116 lines added and 434 removed").And.Contain("the head `afcd4b14274b8c0989f45670132d92e13579e7d4`")
                .And.Contain("CI #625 (49834693960, `pull_request`, attempt 1,").And.Contain("Release dry run #256 (49834693801, `pull_request`, attempt 1,").And.Contain("its two publishing jobs skipped")
                .And.Contain("as `782fc5d2616964a887d3f3415554706b734fa4a8` (parents `71a6a8c` and `afcd4b1`), a merge commit whose tree is the head's exactly (`091c8c26c01ba62404e12c22c3d9960a2245e319`)"));
            string Failed = Paragraph("**Post-merge CI #626 failed** [V]");
            Assert.That(Failed, Does.Contain("run 49840402984 (`push`, on `782fc5d`, attempt 1,").And.Contain("its required job (153572150405) failed in one of the 1,011 web tests").And.Contain("\"Apply is reached by scrolling, never cut off\", \"Expected: True\", \"But was: False\"")
                .And.Contain("CI #626 stays a failure: it was never rerun."));
            Assert.That(PublicationTests.MovedHX("§Changes on `master` since `v0.7.0`: the merges"), Does.StartWith("PR #272's merge and its failed post-merge CI #626, never rerun, are recorded in §HW; PR #273's merge is owed to the next record."));
            Assert.That(Regex.Matches(Current() + Stated(), @"CI #626 (passed|succeeded|was green|is green)", Loose).Select(M => M.Value), Is.Empty);
        }

        // what was proven and what is only likely are kept apart
        [Test]
        public void TheCause_IsProvenInACopy_AndCI626sOwnMomentIsCalledAnInference()
        {
            Assert.That(Paragraph("**The cause** ["), Does.Contain("[I] That this order is what CI #626 met is an inference:").And.Contain("No product defect:").And.Contain("PR #272 changed neither the page nor the test."));
            Assert.That(Paragraph("**The controlled reproduction** [V]"), Does.Contain("20 of 20 cases failed").And.Contain("20 of 20 passed").And.Contain("40 of 40 passed").And.Contain("the race did not show itself there"));
        }

        // the wait stands directly before the scroll, the held focus is released by an event, and nothing sleeps, repeats or is skipped
        [Test]
        public void TheLayoutTest_WaitsForThePagesFocus_AndOnlyThenScrolls_AndNothingSleepsRetriesOrIsSkipped()
        {
            string Text = Source(), Steps = Text[Text.IndexOf("private static async Task FitsAndScrolls(", StringComparison.Ordinal)..];
            const string Scroll = "await B.Evaluate(\"document.getElementById('apply').scrollIntoView()\");";
            Assert.That(Regex.Matches(Text, Regex.Escape(Scroll)), Has.Count.EqualTo(1), "one scroll");
            Assert.That(Steps, Does.Contain("await Focused(B, \"step-heading\");\n            " + Scroll));
            Assert.That(Text, Does.Contain("AndALongListAndPreviewScroll(int Width, int Height) => FitsAndScrolls(Width, Height);").And.Contain("HoweverLateThePagesOwnFocusComes(int Width, int Height) => FitsAndScrolls(Width, Height, HeldFocus);"));
            foreach (string Name in new[] { "TheTransferPage_FitsNarrowAndWide_AndALongListAndPreviewScroll", "TheTransferPage_ReachesApply_HoweverLateThePagesOwnFocusComes" })
            {
                Assert.That(Text, Does.Contain("        [TestCase(320, 640)]\n        [TestCase(1280, 800)]\n        public Task " + Name + "("), "both widths");
            }
            string Held = Text[Text.IndexOf("private const string HeldFocus =", StringComparison.Ordinal)..Text.IndexOf("private static async Task FitsAndScrolls(", StringComparison.Ordinal)];
            Assert.That(Held, Does.Contain("put('when asked')").And.Contain("put('after the scroll')").And.Not.Contain("setTimeout").And.Not.Contain("requestAnimationFrame").And.Not.Contain("Date"), "an event, never a time");
            Assert.That(Regex.Matches(Steps, @"Task\.Delay\(").Count, Is.EqualTo(1), "only the wait for the browser's download, as it was");
            Assert.That(Text, Does.Not.Match(@"\[(Retry|Repeat|Ignore|Explicit)\b").And.Not.Contain("Assert.Ignore").And.Not.Contain("Assert.Inconclusive").And.Not.Contain("Thread.Sleep"));
        }

        // the layout test's assertions as they were before the correction, none gone or weaker, and the one it gained
        [TestCase("Is.LessThanOrEqualTo(Width), What + \": nothing sideways\");")]
        [TestCase("Is.Empty, What + \": no control cut off\");")]
        [TestCase("Is.Empty, What + \": no text wider than its box\");")]
        [TestCase("Is.GreaterThan(Height), \"the long preview scrolls with the page\");")]
        [TestCase("return r.top >= 0 && r.bottom <= window.innerHeight && r.left >= 0 && r.right <= window.innerWidth; })()\"),\n                Is.True, \"Apply is reached by scrolling, never cut off\");")]
        [TestCase("Does.Not.Contain(SmtpCanary).And.Not.Contain(Passphrase), \"no secret or passphrase on the page\");")]
        [TestCase("return /hidden|clip/.test(getComputedStyle(e).overflowY); })\"), Is.False, \"a person can scroll it too\");")]
        public void TheLayoutTest_KeepsItsAssertions(string Assertion)
        {
            Assert.That(Source(), Does.Contain(Assertion));
        }

        [Test]
        public void TD95_IsResolved_IndexedAndRecorded_AndTD94StayedOpenThen()
        {
            string Debt = Context("technical-debt.md"), Row = Debt.Split('\n').Single(L => L.StartsWith("| TD-95 |", StringComparison.Ordinal));
            Assert.That(Row, Does.Contain("| resolved (§HW, 2026-12-16; tests only):").And.Contain("CI #626 stays a failure, never rerun | resolved | — | no | — |").And.EndWith("| [TD-95](history/technical-debt.md#td-95) |"));
            Assert.That(Debt, Does.Contain("\nResolved or closed items of this section: TD-95 (`history/technical-debt.md`).\n").And.Contain("a new item takes TD-101 ("));
            Assert.That(Context("history/technical-debt.md"), Does.Contain("\n### TD-95\n**Issue:** **A web test scrolled before the page had placed its own focus.**").And.Contain("that it was the same order is likely, and not proven."));
            // (TD-94 was outside that correction, its code as it was; §HX corrected it since: V071TimeLimitTests)
            Assert.That(PublicationTests.MovedHX("Open risks: TD-94"), Does.StartWith("- **TD-94, unresolved (§HV; since `v0.2.0`):**"));
            Assert.That(Paragraph("**TD-94, outside this correction** [V]"), Does.Contain("stays open"));
        }

        // (as the current state said it from §HW until §HX, which moved each line it rewrote; V071TimeLimitTests reads it since)
        [Test]
        public void TheCurrentState_AuthorizedTheCorrectionAlone_AndGrantedNoGatedStep()
        {
            string Now = PublicationTests.MovedHX("The top: Last verified") + "\n" + PublicationTests.MovedHX("Repository: `master`") + "\n" + PublicationTests.MovedHX("Repository: the validation baseline");
            string Position = PublicationTests.MovedHX("Roadmap position: authorized now, not authorized and what is next");
            Assert.That(Now, Does.Contain("Last verified: 2026-12-16 UTC (after a web test's race corrected, TD-95, §HW;").And.Contain("which changes nothing a user can see. After it a web test's correction (TD-95, §HW)."));
            Assert.That(Part(Current(), "Changes on `master` since `v0.7.0`"), Does.Contain("- **A web test's race, which failed post-merge CI #626, corrected: TD-95 (a test alone, no product code):** PR #273; §HW.\n"));
            Assert.That(Position.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal)), Is.EqualTo(
                "- Authorized now (the maintainer's approval, by the instruction of 2026-12-16 UTC, after Microsoft 365 Copilot's review and acceptance of PR 2): the correction of the web test's race that failed post-merge CI #626 (TD-95, a test alone), its regression test and its records (§HW), its pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            string NotAuthorized = Position.Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "`v0.7.1`'s PR 3 and every later one", "Pushover", "TD-94's correction", "a change of the settings transfer or of its format", "any product code", "a rerun", "another dispatch", "a moved or recreated tag", "a candidate, another version", "a workflow change", "a site change", "a hosted setting or ruleset", "installer work" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(Position, Does.Contain("- Next: Microsoft 365 Copilot's review of this correction's report; then, each with the maintainer's own approval, TD-94's investigation and correction,"));
            Assert.That(Regex.Matches(Position, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
            Assert.That(V070PublicationTests.Claims(Current()).Concat(V070PublicationTests.Claims(Stated())), Is.Empty);
            Assert.That(V071PlanTests.Found(Now).Concat(V071PlanTests.Found(Stated())), Is.Empty);
            Match Baseline = Regex.Match(Now, @"- The \.NET validation baseline since §HW: ([\d,]+) tests \(([\d,]+) unit, ([\d,]+) GUI, ([\d,]+) web;");
            Assert.That(Baseline.Success, Is.True);
            Assert.That(Context("test-coverage.md"), Does.Contain("counted the same way: " + Baseline.Groups[2].Value + ", " + Baseline.Groups[3].Value + " and " + Baseline.Groups[4].Value + " cases in 250, 52 and 69 classes; nine new test methods (16 cases)"), "test-coverage's account of §HW");
        }

        [Test]
        public void TheLabelsAndTheRoutes_NameRecordHWAndTD95_AndTheMovedTextIsKept()
        {
            Assert.That(Context("README.md"), Does.Contain("decisions D211, technical debt TD-101, open questions #69, validation records §IJ, §IK and so on").And.Contain("`technical-debt.md` (TD-01 to TD-100;"));
            Assert.That(Context("history/README.md"), Does.Contain("§BA to §II in `validation/`").And.Contain("A new record takes the next free label: §IJ, §IK and so on; D211; R9; TD-101; #69; ER-56; business rule §56."));
            Assert.That(Context("task-routing.md").Split('\n').Single(L => L.StartsWith("| Testing |", StringComparison.Ordinal)), Does.Contain("§HW (TD-95, a web test's scroll before the page's focus)"));
            Assert.That(Context("maintainer-procedures.md"), Does.Contain("with the next free label, §IJ or later"));
            Assert.That(Read("CLAUDE.md").Length + Context("README.md").Length + Current().Length, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record()), Is.EqualTo(7), "§HW holds five blocks of the current state and two of the router");
            Assert.That(PublicationTests.MovedHW("The router's maintenance: the next labels"), Does.Contain("validation records §HW, §HX and so on (in `history/validation/hq_v0.7.0.md`,"));
        }
    }
}
