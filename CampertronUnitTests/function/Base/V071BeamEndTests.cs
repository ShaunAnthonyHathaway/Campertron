using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §IC and TD-97, read as files of the repository: PR #278's completion, with which v0.7.1's six pull requests are complete;
    // the two causes; and the correction in the web UI's source: a page is written from one look at its Beam activity, and every page
    // of a step that goes on has its live line. The pages themselves run in CampertronWebTests (BeamPageEndTests.cs, BeamBrowserTests).
    // Read-only; nothing is run or fetched.
    public class V071BeamEndTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Context(string Name) => Read("docs", "ai-context", Name);
        private static string Current() => Context("current-state.md");
        private static string Plan() => Context("v0.7.1-plan.md");
        private static string Record() => PublicationTests.RecordIC();

        // §IC without the text it moved, and without its controls' tables, which name the defects
        private static string Written() => Record()[..Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)];
        private static string Stated() => Regex.Replace(Written(), @"(?m)^\| [BP]E\d{2} \|[^\n]*\n", string.Empty);

        // a source file's code without its comments, each run of white space one space
        private static string Code(params string[] Parts) => Regex.Replace(Regex.Replace(Read(Parts), @"(?m)^\s*//[^\n]*\n", string.Empty), @"\s+", " ");
        private static string Page() => Code("CampertronWeb", "Pages", "Transfer.cshtml.cs");
        private static string Beam() => Code("CampertronWeb", "WebBeam.cs");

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
        public void RecordIC_NamesItsApprovalItsLimitsAndItsControls_AndHasNoPlaceholderOrPrivateValue()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "ia_v0.7.1.md");
            Assert.That(Regex.Matches(File_, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value).Take(3), Is.EqualTo(new[] { "IA", "IB", "IC" }));
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(Record(), Does.Not.Match("@[A-Z0-9]+@").And.Not.Contain("/home/").And.Not.Match(@"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").And.Not.Match(@"[\w.+-]+@[\w-]+\.[a-z]{2,}"), "no placeholder, home folder, address or e-mail address");
            string Approval = Paragraph("**The approval** [V]");
            foreach (string Quoted in new[] { "Shaun explicitly approves correcting TD-97 before the separate release-readiness audit.", "Do not begin release readiness.", "Fix only the Web Beam completion-state race and the minimum supporting code and tests.",
                "Do not redesign Beam.", "Do not invent a successful result when the transfer's actual state is unknown.", "Do not fix TD-98 in this PR." })
            {
                Assert.That(Approval, Does.Contain("\"" + Quoted + "\""), Quoted);
            }
            foreach ((string Set, int AtLeast) in new[] { ("BE", 20), ("PE", 8) })
            {
                string[] Controls = Regex.Matches(Record(), @"(?m)^\| (" + Set + @"\d{2}) \| [^|\n]+ \| [1-9]\d* failed[^|\n]* \|$").Select(M => M.Groups[1].Value).ToArray();
                Assert.That(Controls, Is.EqualTo(Enumerable.Range(1, Controls.Length).Select(I => $"{Set}{I:00}")).And.Length.GreaterThanOrEqualTo(AtLeast), "each control seen");
                Assert.That(Context("history/README.md"), Does.Contain($"{Set}01 to {Set}{Controls.Length:00}"), "the index's number of them");
            }
            Assert.That(Context("history/README.md"), Does.Contain("\n| §IC, with the text moved from `../current-state.md` and `../README.md` (the router) on "));
            Assert.That(PublicationTests.RecordIB(), Does.Contain("this pull request's checks, merge, post-merge CI and cleanup, to the next record (§IC)"), "what §IB owed");
            Assert.That(Paragraph("**Owed** [V]"), Does.Contain("to the next record (§ID)").And.Contain("The release readiness starts only after Microsoft 365 Copilot's review and with its own approval"));
        }

        [Test]
        public void PR278sCompletion_IsRecorded_AndWithItTheSixPullRequestsAreComplete()
        {
            string Text = Paragraph("**PR #278's checks and merge** [V]");
            Assert.That(Text, Does.Contain("87 files, 1,260 lines added and 439 removed").And.Contain("the head `422ca7d46b0bb86e932f1fc511b65b4e00b9fec6`")
                .And.Contain("CI #639 (50112988094, `pull_request`, attempt 1,").And.Contain("Release dry run #263 (50112988144, `pull_request`, attempt 1,")
                .And.Contain("as `f2f4ccd1cd10135588d1e4b1a8c739db26ea9d84` (parents `78cb9f9` and `422ca7d`), a merge commit whose tree is the head's exactly (`cca4f96b5a5ff3db364ab327821cebede4b77a01`)")
                .And.Contain("Post-merge CI #640 (50119095223, `push`, on `f2f4ccd`, attempt 1,").And.Contain("(§IB, D206)").And.Contain("(`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`) was kept"));
            Assert.That(Text, Does.Contain("PR #271 (§HU), PR #272 (§HV), PR #275 (§HY), PR #276 (§HZ), PR #277 (§IA) and PR #278 (§IB). The release's readiness is not begun."));
            Assert.That(PublicationTests.MovedID("§Changes on `master` since `v0.7.0`: the merges"), Does.StartWith("PR #278's merge and its post-merge CI #640, which passed, are recorded in §IC; PR #279's merge is owed to the next record."));
            Assert.That(Paragraph("**The start** [V]"), Does.Contain("release 483757107, Latest, immutable, 17 assets"));
        }

        // a page asks once, in Open: what it shows and its live line are that answer's, with no condition but the activity
        [Test]
        public void ThePage_LooksOnceAtItsBeamActivity_AndAStepThatGoesOnAlwaysHasItsLiveLine()
        {
            string Text = Page();
            Assert.That(Regex.Matches(Text, @"_Beam\.(Settle|Shown|Observe)\(").Select(M => M.Value), Is.EqualTo(new[] { "_Beam.Observe(", "_Beam.Settle(" }), "the script's question and one look, in one place");
            Assert.That(Regex.Matches(Text, @"_Beam\.TakeEnd\([^;]*;").Select(M => M.Value), Is.EqualTo(new[] { "_Beam.TakeEnd(Owner, Session.BeamKey)?.Received?.Discard();" }), "elsewhere an end is only thrown away, with its step");
            Assert.That(Text, Does.Contain("(Beam, Code, WebBeamEnd? Ended) = _Beam.Settle(Owner, Key, WithCode); if (Beam != null)"));
            string Show = Text[Text.IndexOf("private void ShowBeam(", StringComparison.Ordinal)..]; Show = Show[..Show.IndexOf("} }", StringComparison.Ordinal)];
            Assert.That(Show, Does.Contain("if (Beam != null) { Live = new WebLiveView(").And.Not.Contain(".Ended").And.Not.Contain("_Beam.Shown"));
            Assert.That(Regex.Matches(Text, @"WithCode: true"), Has.Count.EqualTo(1), "the code for the page alone, never for an action");
            Assert.That(Text, Does.Contain("OnGetProgressAsync(string? key) { WebSettingsWorkspaces.Workspace Space = await Open(TakeEnd: false);"), "the script's question takes no end");
        }

        // the one look is made under the one lock, asks for the owner and the key, and gives the activity or its end, never both
        [Test]
        public void TheLook_IsOneLock_AsksForTheOwnerAndTheKey_AndNothingWaits()
        {
            string Text = Beam();
            Assert.That(Text, Does.Contain("Settle(string Owner, string? Key, bool WithCode) { lock (_Lock) { (WebBeamShown? On, string? Code) = Shown(Owner, Key, WithCode); return On != null ? (On, Code, null) : (null, null, TakeEnd(Owner, Key)); } }"));
            Assert.That(Regex.Matches(Text, @"!string\.Equals\(A\.Owner, Owner, StringComparison\.Ordinal\) \|\| !string\.Equals\(A\.Key, Key, StringComparison\.Ordinal\)"), Has.Count.GreaterThanOrEqualTo(1), "the owner and the key of what is shown");
            Assert.That(Regex.Matches(Text + Page(), @"Thread\.Sleep|Task\.Delay\([^)]*\)|new Timer\(").Select(M => M.Value), Is.EqualTo(new[] { "Task.Delay(_Settings.BeamStopWait)" }), "no pause and no poll of the web UI's own but a Stop's bounded wait, as before");
            Assert.That(Text, Does.Contain("internal Task Completion => Held ?? (Task?)Receive?.Completion ?? Send!.Completion;").And.Contain("Started.Held = _Settings.BeamCompletion?.Invoke(Started.Completion);"), "web mode watches the flow's own completion");
            Assert.That(Directory.EnumerateFiles(DocumentationTests.Repo("CampertronWeb"), "*.cs", SearchOption.AllDirectories).Where(F => !F.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar) && Regex.IsMatch(File.ReadAllText(F), @"BeamCompletion\s*=[^=]")).Select(Path.GetFileName), Is.Empty, "only a test sets the hold");
        }

        [Test]
        public void TheCauses_TheReproductionAndTheOrder_AreRecorded_AndWhatIsOnlyLikelyIsCalledAnInference()
        {
            Assert.That(Paragraph("**TD-97's cause** ["), Does.Contain("- **Between the page's two looks.**").And.Contain("- **Between the flow's end and its recorded end** (found by this work).").And.Contain("- **Not the cause:** the script (`live.js`)").And.Contain("so `v0.4.0` to `v0.7.0` have both windows"));
            Assert.That(Paragraph("**The original defect, reproduced** [V]"), Does.Contain("40 cases. 12 passed and 28 failed").And.Contain("no time is waited for"));
            Assert.That(Paragraph("**What holds now, in which order** [V]"), Does.Contain("(4) After \"ended\" no answer says a step again").And.Contain("(5) An end is taken into the session's steps once."));
            Assert.That(Paragraph("**Success, failure and cancellation** [V]"), Does.Contain("An activity that is gone without a recorded end is a stop, as before, never a success."));
            Assert.That(Paragraph("**TD-98** [V]"), Does.Contain("It is not corrected here, the containment's script is unchanged, and its stop rule stays."));
            Assert.That(Paragraph("**What stays uncertain** [I]"), Does.Contain("no other browser, no Windows or macOS, no screen reader and no second physical computer took part"));
        }

        [Test]
        public void TD97_IsResolved_IndexedAndRecorded_WithTheRulesThePlanAndTheGuide()
        {
            string Debt = Context("technical-debt.md"), Row = Debt.Split('\n').Single(L => L.StartsWith("| TD-97 |", StringComparison.Ordinal)), Kept = Context("history/technical-debt.md");
            Assert.That(Row, Does.Contain("| resolved (§IC, 2026-12-17, PR #279; unreleased): a page is written from one look,").And.Contain("| resolved | — | no | — |").And.EndWith("| [TD-97](history/technical-debt.md#td-97) |"));
            Assert.That(Debt, Does.Contain("\nResolved or closed items of this section: TD-96, TD-97 (`history/technical-debt.md`).\n").And.Not.Contain("\n### TD-97\n").And.Contain("\n### TD-98\n"));
            Assert.That(Kept, Does.Contain("\n### TD-97\n**Issue:** **The web UI's Beam page can stay at a step that is over.**").And.Contain("**Disposition:** resolved (§IC, 2026-12-17; PR #279,").And.Contain("Released versions, `v0.4.0` to `v0.7.0`, keep the defect;"));
            Assert.That(PublicationTests.MovedID("Open risks: TD-79"), Does.Not.Contain("TD-97").And.Contain("a test host that is still ending (TD-98) and, since §IC, a desktop GUI test that looks at the window's Beam before its end is published (TD-99), each classified first and never rerun without approval."));
            Assert.That(Kept, Does.Contain("\n## Found by TD-97's correction (2026-12-17, §IC)\n\n### TD-99\n**Issue:** **A desktop GUI test can look at the window's Beam before its receiver has published its end.**")
                .And.Contain("with nothing changed but the receiver's end published 300 ms later, it fails in 3 of 3 runs without that load: the race is the test's, older than TD-97's correction.")
                , "TD-99 opened (resolved since §ID, its record moved)");
            Assert.That(Debt, Does.Contain("  [V] Since §IC two more, both in the GUI suite of the second of TD-97's correction's two full contained validations"), "TD-98 met again");
            Assert.That(Context("business-rules-settings.md"), Does.Contain("- [V] **Its end always reaches the page** (TD-97, record §IC;").And.Contain("A page is written from one look at the session's activity (`WebBeam.Settle`):"));
            Assert.That(Context("engineering-rules.md"), Does.Contain("A page is written from one look at its operation: never ask \"is it still on?\" and then what to show, for an end can fall between (TD-97, record §IC)."));
            Assert.That(Read("docs", "troubleshooting.md"), Does.Not.Contain("stop updating at the moment Beam ends"), "no longer a known limitation of the main branch");
            Assert.That(Part(Plan(), "Where it stands"), Does.Contain("- **After PR 6**, none of the six: PR #279 (§IC) corrected TD-97,").And.Not.Contain("Copilot's review of PR #279, then the approval"));
            Assert.That(Part(Plan(), "What PR 6 leaves for the readiness"), Does.Contain("with the lines on the stalled answer (TD-94) and the web UI's Beam page (TD-97, §IC)").And.Contain("nothing of it is begun"));
            Assert.That(Context("decisions.md"), Does.Contain("A new decision takes the next free ID, D211").And.Not.Contain("| D211 |"), "no new decision");
        }

        // (as the current state said it from §IC until §ID, which moved each line it rewrote; V071ReadinessFixesTests reads it since)
        [Test]
        public void TheCurrentState_AuthorizedTheCorrectionAlone_AndReadinessWaitedForItsOwnApproval()
        {
            string Now = PublicationTests.MovedID("The top: Last verified") + "\n" + PublicationTests.MovedID("Repository: the validation baseline");
            string Position = PublicationTests.MovedID("Roadmap position: authorized now, not authorized and what is next");
            Assert.That(Now, Does.Contain(" UTC (after TD-97's correction, the web UI's Beam page written from one look, §IC;"));
            Assert.That(PublicationTests.ChangesSinceV070UntilIJ(), Does.Contain("- **TD-97 corrected: ").And.Contain("PR #279; §IC.\n"));
            Assert.That(Position.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal)), Is.EqualTo(
                "- Authorized now (the maintainer's approval, by the instruction of 2026-12-17 UTC, after Microsoft 365 Copilot's review and acceptance of PR #278): TD-97's correction, the web UI's Beam page written from one look, its tests and its records (§IC), its pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            string NotAuthorized = Position.Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "`v0.7.1`'s release readiness", "a further change of the settings transfer, of its format or of Beam", "another provider", "any other product code", "a rerun", "another dispatch", "publication recovery", "a replaced asset",
                "a moved or recreated tag", "a candidate, another version", "a workflow change", "a site change", "a hosted setting or ruleset", "installer work" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(Position, Does.Contain("- Next: Microsoft 365 Copilot's review of this correction's report; then, with the maintainer's own approval, `v0.7.1`'s release readiness"));
            Assert.That(Regex.Matches(Position, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
            Assert.That(V070PublicationTests.Claims(Current()).Concat(V070PublicationTests.Claims(Stated())), Is.Empty);
            Assert.That(V071PlanTests.Found(Current()).Concat(V071PlanTests.Found(Stated())).Concat(V071PlanTests.Found(Plan())), Is.Empty);
            foreach (string Open in new[] { "| TD-79 |", "| TD-91 |", "| TD-92 |", "| TD-98 |" })
            {
                Assert.That(Context("technical-debt.md").Split('\n').Single(L => L.StartsWith(Open, StringComparison.Ordinal)), Does.Match(@"\| open \|"), Open);
            }
            Assert.That(Directory.EnumerateFiles(DocumentationTests.Repo("docs", "ai-context"), "v0.7.1-*").Select(Path.GetFileName), Is.EquivalentTo(new[] { "v0.7.1-plan.md", "v0.7.1-readiness.md", "v0.7.1-release-notes-draft.md", "v0.7.1-candidate-testing.md" }), "no readiness, notes' draft or candidate plan until §IF; since §IF those three, no other");
            Match Baseline = Regex.Match(Now, @"- The \.NET validation baseline since §IC: ([\d,]+) tests \(([\d,]+) unit, ([\d,]+) GUI, ([\d,]+) web;");
            Assert.That(Baseline.Success, Is.True);
            Assert.That(Context("test-coverage.md"), Does.Contain("counted the same way: " + Baseline.Groups[2].Value + ", " + Baseline.Groups[3].Value + " and " + Baseline.Groups[4].Value + " cases in 265, 53 and 70 classes"));
            Assert.That(Baseline.Groups[1].Value, Is.EqualTo("8,909"));
        }

        [Test]
        public void TheLabelsAndTheRoutes_NameRecordIC_AndTheMovedTextIsKept()
        {
            Assert.That(Context("README.md"), Does.Contain("decisions D211, technical debt TD-101, open questions #69, validation records §IL, §IM and so on (in `history/validation/ih_v0.7.1.md`,").And.Contain("its evidence: records §HU, §HV, §HX to §IJ | `v0.7.1-plan.md`; `v0.7.1-readiness.md`; `v0.7.1-release-notes-draft.md` (a draft); `v0.7.1-candidate-testing.md` (a plan); `.github/release-notes/v0.7.1.md` (the fragment) |"));
            Assert.That(Context("history/README.md"), Does.Contain("§BA to §IK in `validation/`").And.Contain("A new record takes the next free label: §IL, §IM and so on; D211; R9; TD-101; #69; ER-56; business rule §56."));
            // (until §IJ also "PR #278's completion"; since §IJ shorter, the row within 1,000 characters: history/README's index keeps it)
            Assert.That(Context("task-routing.md").Split('\n').Single(L => L.StartsWith("| `v0.7.1`: the shared notification infrastructure and Pushover", StringComparison.Ordinal)), Does.Contain("§IC (TD-97)"));
            Assert.That(Context("maintainer-procedures.md"), Does.Contain("with the next free label, §IL or later"));
            Assert.That(Read("CLAUDE.md").Length + Context("README.md").Length + Current().Length, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Match Sizes = Regex.Match(Written(), @"has ([\d,]+) characters, 94,464 before: ([\d,]+) below the tests' cap of 126,000 and ([\d,]+) below the policy's limit of 140,000\.");
            Assert.That(Sizes.Success, Is.True);
            int[] Numbers = Sizes.Groups.Cast<Group>().Skip(1).Select(G => int.Parse(G.Value.Replace(",", ""))).ToArray();
            Assert.That(new[] { Numbers[0] + Numbers[1], Numbers[0] + Numbers[2] }, Is.EqualTo(new[] { 126_000, 140_000 }), "the record's numbers agree");
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record()), Is.EqualTo(9), "§IC holds seven blocks of the current state and two of the router");
            Assert.That(PublicationTests.MovedIC("The router's maintenance: the next labels"), Does.Contain("validation records §IC, §ID and so on (in `history/validation/ia_v0.7.1.md`,"));
        }
    }
}
