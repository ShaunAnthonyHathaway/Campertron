using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §HR and TD-93, read as files of the repository: PR #267's completion; its post-merge CI #616, which failed in one GUI
    // test and is never rerun; the cause, the test's own stand-in web server counting an answer after it had sent it; and the
    // correction, in SmokeTestTests' source: counted before it is sent, nothing waiting, every assertion as it was. The test itself
    // and its regression tests run in CampertronGUITests. Read-only; nothing is run, fetched or written.
    public class V070StandInCountTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Context(string Name) => Read("docs", "ai-context", Name);
        private static string Current() => Context("current-state.md");
        private static string Record() => PublicationTests.RecordHR();
        private static string Source() => Read("CampertronGUITests", "SmokeTestTests.cs").Replace("\r\n", "\n");

        // §HR without the blocks it moved out of the core, which keep the former text as it was
        private static string Written() => Record()[..Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)];

        // a paragraph of §HR from its bold lead to the next bold lead at a line's start
        private static string Paragraph(string Lead)
        {
            int Start = Written().IndexOf("\n" + Lead, StringComparison.Ordinal);
            Assert.That(Start, Is.GreaterThan(0), Lead);
            string From = Written()[(Start + 1)..];
            Match Next = Regex.Match(From, @"\n\*\*[^\n]*\*\*");
            return Next.Success ? From[..Next.Index] : From;
        }

        private static string Part(string Document, string Heading)
        {
            Match Found = Regex.Match(Document + "\n## ", "\n## " + Regex.Escape(Heading) + "\n(.*?)(?=\n## )", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, "the section \"" + Heading + "\" exists");
            return Found.Groups[1].Value;
        }

        // a test method or the stand-in's class of SmokeTestTests, from its first line to its closing brace
        private static string Member(string FirstLine)
        {
            Match Found = Regex.Match(Source(), @"(?ms)^        " + Regex.Escape(FirstLine) + @".*?^        \}$");
            Assert.That(Found.Success, Is.True, FirstLine);
            return Found.Value;
        }

        // what no document may say of CI #616 and its cause
        private static readonly (string What, string Pattern)[] FalseClaims =
        {
            ("CI #616 passed", @"\bCI #616\b( \([^)]*\))? (passed|succeeded|is green|was green)\b"),
            ("CI #616 was rerun", @"\bCI #616\b( \([^)]*\))? (was|has been) (rerun|repeated|run again)\b|\breran CI #616\b"),
            ("a product defect failed it", @"\b(product|application|web hosting|desktop GUI)('s)? (defect|bug|fault) (failed|caused|broke) CI #616\b"),
        };

        private static List<string> Claims(string Text) => FalseClaims.Where(C => Regex.IsMatch(Text, C.Pattern, Loose)).Select(C => C.What).ToList();

        // ---- the rule the tests use ----

        [TestCase("Post-merge CI #616 (49646399982, `push`) passed in both jobs.", "CI #616 passed")]
        [TestCase("CI #616 was rerun and passed.", "CI #616 was rerun")]
        [TestCase("A product defect caused CI #616.", "a product defect failed it")]
        [TestCase("CI #616 stays a failure, never rerun.", null)]
        [TestCase("CI #616 was not rerun.", null)]
        [TestCase("No product defect: CI #616 failed in a GUI test.", null)]
        public void TheRule_SeesAFalseSentenceOfCI616_AndAcceptsATrueOne(string Sentence, string? Expected) =>
            Assert.That(Claims(Sentence), Expected == null ? Is.Empty : Does.Contain(Expected));

        // ---- the record ----

        [Test]
        public void RecordHR_FollowsHQ_NamesItsApproval_AndHasNoPlaceholderOrPrivateValue()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "hq_v0.7.0.md");
            Assert.That(Regex.Matches(File_, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value).Take(2), Is.EqualTo(new[] { "HQ", "HR" }));
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(Record(), Does.Not.Match("@[A-Z0-9]+@").And.Not.Contain("/home/").And.Not.Match(@"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").And.Not.Match(@"[\w.+-]+@[\w-]+\.[a-z]{2,}"), "no placeholder, home folder, address or e-mail address");
            Assert.That(Paragraph("**The approval** [V]"), Does.Contain("\"Shaun authorizes this focused correction by choosing to execute this prompt.\"").And.Contain("\"Do not rerun CI #616.\"").And.Contain("\"Do not begin the README update.\""));
            string[] Controls = Regex.Matches(Record(), @"(?m)^\| (TR\d{2}) \| [^|\n]+ \| [^|\n]+ \|$").Select(M => M.Groups[1].Value).ToArray();
            Assert.That(Controls, Is.EqualTo(Enumerable.Range(1, Controls.Length).Select(I => $"TR{I:00}")).And.Length.GreaterThanOrEqualTo(8));
            Assert.That(Context("history/README.md"), Does.Contain("\n| §HR, with the text moved from `../current-state.md` and `../README.md` (the router) on 2026-12-15 UTC").And.Contain($"the negative controls TR01 to TR{Controls.Length:00} | `validation/hq_v0.7.0.md` |"));
        }

        [Test]
        public void PR267sChecks_MergeAndCleanup_AreRecorded()
        {
            Assert.That(Paragraph("**PR #267's checks and merge** [V]"), Does.Contain("the head `676f4f1dbb24a201750513a05b639be063cbd8ad` (the record)")
                .And.Contain("CI #615 (49644215989, `pull_request`, attempt 1, 20:50:16 to 21:00:39 UTC)").And.Contain("passed in both jobs").And.Contain("`CampertronGUITests` 946 of 946")
                .And.Contain("It was merged on 2026-12-15 at 21:01:20 UTC as `02491f80e1cca8a11d58a938cd894913a87c41f2` (parents `d3a5d87` and `676f4f1`), a merge commit whose tree is the head's exactly (`842a2322edcc09a8783edeb25e5846f17ce5cc21`).")
                .And.Contain("the one stash of 2026-11-28 (`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`) was kept"));
            Assert.That(PublicationTests.MovedHR("§Changes on `master` since `v0.7.0`: the merges"), Does.Contain("PR #267's is owed to the next record."), "what §HQ owed");
        }

        [Test]
        public void CI616sFailure_IsRecordedExactly_WithItsCause_AndStaysAFailure()
        {
            Assert.That(Paragraph("**Post-merge CI #616 failed** [V]"), Does.Contain("run 49646399982 (`push`, on `02491f8`, attempt 1, 21:01:24 to 21:12:19 UTC)").And.Contain("its required job (152906940683) failed in one of the 946 GUI tests")
                .And.Contain("\"Expected: 3\", \"But was: 2\"").And.Contain("The vulnerability scan, the job's last step, was skipped").And.Contain("CI #616 stays a failure: it was never rerun."));
            Assert.That(Paragraph("**The cause** [V by the source and by the controlled runs]"), Does.Contain("For each of the probe's requests it sent its answer and only then added one to its count.").And.Contain("(`56aadad`, PR #261, D199)")
                .And.Contain("PR #267 changed no GUI file").And.Contain("the moment itself was not observed there").And.Contain("No product defect:").And.Contain("Not TD-79"));
            Assert.That(Paragraph("**The controlled reproduction** [V]"), Does.Contain("3 of 3 failed").And.Contain("with the former order of the two lines alone put back"));
            Assert.That(Paragraph("**Owed** [V]"), Does.Contain("To the next record (§HS): this pull request's checks, merge, post-merge CI and cleanup.").And.Contain("TD-79, TD-91, TD-92 and open question #68 stay open."));
            foreach (string Name in new[] { "current-state.md", "README.md", "technical-debt.md", "history/technical-debt.md", "history/README.md", "build-and-test.md", "test-coverage.md", "v0.7.0-plan.md", "v0.7.0-candidate-testing.md" })
            {
                Assert.That(Claims(Context(Name)), Is.Empty, Name);
            }
            Assert.That(Claims(Written()), Is.Empty, "§HR");
        }

        // ---- the correction, in the test's source ----

        [Test]
        public void TheStandIn_CountsAnAnswer_BeforeItSendsIt_AndNothingWaitsRetriesOrIsSkipped()
        {
            string Server = Member("private sealed class StandInServer : IDisposable");
            string Count = "Interlocked.Increment(ref _Answered);", Send = "await Send(Stream, Answer, Number);";
            Assert.That(new[] { Count, Send }.Select(L => Regex.Matches(Server, Regex.Escape(L)).Count), Is.All.EqualTo(1), "each once");
            Assert.That(Server.IndexOf(Count, StringComparison.Ordinal), Is.LessThan(Server.IndexOf(Send, StringComparison.Ordinal)), "counted before it is sent");
            string[] Tests = { "public void Answers_AskEachLoopbackAddressOnItsOwn_AndSayASessionCookie(", "public void TheStandInsCount_IsCertain_AsSoonAsItsLastAnswerArrived(", "public void AnAnswerCutShort_IsSaidInTheLine(", "public void AnAnswerThatNeverCame_IsSeenInTheLineOrInTheCount(" };
            foreach (string One in Tests.Select(Member).Append(Server))
            {
                Assert.That(One, Does.Not.Match(@"\b(Sleep|Delay|SpinWait|SpinUntil|Yield|Retry|Until)\b|\.After\(|Assert\.(Ignore|Inconclusive|Pass)"), One.Split('\n')[0].Trim());
            }
            Assert.That(Source(), Does.Not.Match(@"\[(Ignore|Explicit|Retry|Repeat)\b"), "no test of the class is skipped or repeated");
        }

        [Test]
        public void TheTest_KeepsItsLinesAndItsCounts_OfThreeAndOne()
        {
            string Test = Member("public void Answers_AskEachLoopbackAddressOnItsOwn_AndSayASessionCookie(");
            Assert.That(Regex.Matches(Test, @"Assert\.That\([^\n]*\);").Select(M => M.Value), Is.EqualTo(new[]
            {
                "Assert.That(Passed, Is.False);", "Assert.That(Line, Is.EqualTo(Expected));",
                "Assert.That(Server.Answered, Is.EqualTo(Address == \"127.0.0.1\" ? 3 : 1), \"the stand-in answered only the requests for its own address\");"
            }));
            Assert.That(Source(), Does.Contain("[TestCase(\"127.0.0.1\", \"failed ipv4=200 ipv6=unreachable body=other pages=open-200 host-check=200 session-cookies=set\")]")
                .And.Contain("[TestCase(\"::1\", \"failed ipv4=unreachable ipv6=200 body=other pages=open-unreachable host-check=unreachable session-cookies=set\")]"), "the lines of both addresses");
            // the held test: the last answer sent, the stand-in stopped there until the count was read
            Assert.That(Member("public void TheStandInsCount_IsCertain_AsSoonAsItsLastAnswerArrived("), Does.Contain("await CountRead.Task;").And.Contain("Assert.That(Server.Answered, Is.EqualTo(Expected));").And.Contain("CountRead.SetResult();"));
        }

        // ---- the current documents ----

        [Test]
        public void TD93_IsResolved_ByATestsOnlyCorrection_AndOpensNothing()
        {
            string Row = Context("technical-debt.md").Split('\n').Single(L => L.StartsWith("| TD-93 |", StringComparison.Ordinal));
            Assert.That(Row, Does.Contain("| resolved (§HR, 2026-12-15; tests only): the stand-in counts before it sends; no assertion changed, nothing waits;").And.Contain("CI #616 stays a failure, never rerun; no product, workflow or release-policy file changed; not TD-79 | resolved |")
                .And.EndWith("| [TD-93](history/technical-debt.md#td-93) |"));
            Assert.That(Context("technical-debt.md"), Does.Contain("\nResolved or closed items of this section: TD-93 (`history/technical-debt.md`).\n").And.Not.Contain("\n| TD-101 |"));
            string Debt = Context("history/technical-debt.md");
            Debt = Debt[Debt.IndexOf("\n### TD-93\n", StringComparison.Ordinal)..];
            Assert.That(Debt, Does.Contain("its required job (152906940683) in one GUI test").And.Contain("**Disposition:** resolved (§HR, 2026-12-15; tests only, PR #268, the branch `tests/td93-stand-in-answer-count`)"));
        }

        [Test]
        public void TheCurrentState_AuthorizesTheCorrectionAlone_AndNamesTheReadmeNext()
        {
            // (as the current state said it from §HR until §HS, which moved each line it rewrote; V070ReadmeTests reads it since)
            string Now = Current();
            string Position = PublicationTests.MovedHS("Roadmap position: authorized now, not authorized and what is next");
            Assert.That(PublicationTests.MovedHS("The top: Last verified") + PublicationTests.MovedHS("Repository: `master`"), Does.Contain("Last verified: 2026-12-15 UTC (after the correction of a GUI test, TD-93, §HR;").And.Contain("plus its publication's records (§HQ) and a GUI test's correction (TD-93, §HR): documents and tests only."));
            Assert.That(Part(Now, "Changes on `master` since `v0.7.0`"), Does.Contain("corrected: TD-93 (a test alone, no product code):** PR #268; §HR.\n"));
            Assert.That(PublicationTests.MovedHS("§Changes on `master` since `v0.7.0`: the merges, README and site"), Does.Contain("PR #267's merge and its post-merge CI #616, a failure and never rerun, are recorded in §HR; PR #268's merge is owed to the next record."));
            Assert.That(Position.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal)), Is.EqualTo(
                "- Authorized now (the maintainer's approval, by the instruction of 2026-12-15 UTC, after Microsoft 365 Copilot's review of PR #267's report and of CI #616): TD-93's correction alone, a GUI test with its regression tests and records (§HR), its pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            Assert.That(Position, Does.Contain("  Not authorized and not begun: the README's or the site's edits or a deployment (G10), a rerun,").And.Contain("- Next: Microsoft 365 Copilot's review of this report; then the README's publication-time edits"));
            Assert.That(Regex.Matches(Position, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
            Assert.That(V070PublicationTests.Claims(Now).Concat(V070PublicationTests.Claims(Written())), Is.Empty);
            Match Baseline = Regex.Match(PublicationTests.MovedHS("Repository: the validation baseline"), @"- The \.NET validation baseline since §HR: ([\d,]+) tests \(([\d,]+) unit, ([\d,]+) GUI, ([\d,]+) web;");
            Assert.That(Baseline.Success, Is.True);
            Assert.That(Context("test-coverage.md"), Does.Contain("counted the same way: " + Baseline.Groups[2].Value + ", " + Baseline.Groups[3].Value + " and " + Baseline.Groups[4].Value + " cases in 241, 52 and 69 classes; 12 new test methods (24 cases)"), "test-coverage's account of §HR");
        }

        [Test]
        public void TheLabelsAndTheRoutes_NameRecordHR_AndItHoldsTheTextItMoved()
        {
            Assert.That(Context("README.md"), Does.Contain("technical debt TD-101, open questions #69, validation records §II, §IJ and so on").And.Contain("`technical-debt.md` (TD-01 to TD-100;"));
            Assert.That(Context("history/README.md"), Does.Contain("§BA to §IH in `validation/`").And.Contain("A new record takes the next free label: §II, §IJ and so on; D210; R9; TD-101; #69; ER-56; business rule §56."));
            Assert.That(Context("task-routing.md"), Does.Contain("§GY (TD-90, a Beam test's timing), §HR (TD-93, a GUI test's stand-in server), §HW (TD-95, a web test's scroll before the page's focus) |"));
            Assert.That(Context("maintainer-procedures.md"), Does.Contain("with the next free label, §II or later"));
            int Core = Read("CLAUDE.md").Length + Context("README.md").Length + Current().Length;
            Assert.That(Core, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record()), Is.EqualTo(7), "§HR holds five blocks of the current state and two of the router");
            Assert.That(PublicationTests.MovedHR("The router's maintenance: the next labels"), Does.Contain("technical debt TD-93, open questions #69, validation records §HR, §HS and so on (in `history/validation/hq_v0.7.0.md`,"));
        }
    }
}
