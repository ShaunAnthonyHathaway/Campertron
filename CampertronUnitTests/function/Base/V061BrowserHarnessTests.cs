using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // TD-89 and record §GW, read as files of the repository: Release dry run #244, on PR #246's head, failed one browser-guard test
    // of the web suite at attempt 1: a killed browser's NetLog, cut in its end by the harness's own stop of its network service,
    // which the reader could not read. It was not rerun. TD-89 is open, names no product defect and blocks a new candidate's
    // dispatch until its tests-only correction is merged and its own post-merge CI passes in both jobs at attempt 1; record §GW
    // holds PR #246's completion, #244's failure, the investigation, the correction, its controls and the text it moved out of the
    // core; the harness reads a log cut in its end and keeps TD-83's rule; the current state, the readiness and the plans say so and
    // claim nothing gated; and the core keeps its headroom. Since record §GX TD-89 is resolved and its record history: what this
    // class read as current until §GX it reads where §GX moved it (`PublicationTests.MovedGX`, `history/technical-debt.md`), and
    // "TD-89 is resolved" is a false claim only of the text written before §GX. Read-only; nothing is run, fetched or written.
    public class V061BrowserHarnessTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Multiline;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Debt() => Read("docs", "ai-context", "technical-debt.md");
        private static string Record() => PublicationTests.RecordGW();

        // the text of a second-level section of a document, without its heading
        private static string Part(string Document, string Heading)
        {
            Match Found = Regex.Match(Document + "\n## ", "\n## " + Regex.Escape(Heading) + "\n(.*?)(?=\n## )", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, "the section \"" + Heading + "\" exists");
            return Found.Groups[1].Value;
        }

        private static List<string[]> Rows(string Text, string FirstCell) =>
            Regex.Matches(Text, @"^\| *(" + FirstCell + @") *\|([^\n]*)\|[ \t]*$", RegexOptions.Multiline)
                .Select(M => new[] { M.Groups[1].Value.Trim() }.Concat(M.Groups[2].Value.Split('|').Select(C => C.Trim())).ToArray()).ToList();

        // what no current document or record of TD-89 may claim, each by a rule a sentence that says it is seen by
        internal static readonly (string What, string Pattern)[] FalseClaims =
        {
            ("Release dry run #244 passed", @"(?:\bRelease (dry )?run )?#244 (passed|succeeded|is green|was green)\b|#244\b[^.\n]*\bits verify job (passed|succeeded)\b"),
            ("TD-89 is a product defect", @"\bTD-89 (is|was) a (product|library|web UI|browser) (defect|bug)\b|(#244|\bTD-89)\b[^.\n]*(?<!\bno )\bproduct defect (is|was) (proven|found|shown)\b"),
            ("TD-89 is resolved", @"\bTD-89 (is|was|has been) (now )?(resolved|closed|fixed)\b|^\| TD-89 \|[^\n]*\| (resolved|closed) \|"),
            ("#244 was rerun", @"(?:\bRelease dry run )?#244 (was|has been|is) (now )?(re-?run|retried|re-?attempted|run again)\b|\b(reran|re-ran|retried) (Release dry run )?#244\b|#244\b[^.\n]*\battempt 2\b"),
            ("#244's environment is shown resolved", @"(#244's|\bthe runner's) (failure|environment|race) (is|was|has been) (now )?(resolved|fixed|shown resolved|proven resolved)\b|\bproves? (that )?(#244|the runner)\b[^.\n]* (is|was) (resolved|fixed)\b"),
            ("the guard was weakened", @"\b(an unreadable|a not observed|an empty) log (is|was) (now )?(accepted|excused|let through)\b|\bthe (failing |original )?(test|assertion) (was|is) (now )?(skipped|ignored|weakened|disabled|removed|deleted)\b"),
        };

        private static List<string> Claims(string Text) =>
            FalseClaims.Where(C => Regex.IsMatch(Text, C.Pattern, Loose)).Select(C => C.What).ToList();

        // the same rules for a text written since §GX, where TD-89 is resolved
        private static List<string> ClaimsSinceGX(string Text) => Claims(Text).Where(W => W != "TD-89 is resolved").ToList();

        private static IEnumerable<(string Name, string Text)> State() => new[]
        {
            ("current-state.md", Current()), ("technical-debt.md", Debt()), ("v0.6.1-plan.md", Read("docs", "ai-context", "v0.6.1-plan.md")),
            ("v0.6.1-readiness.md", Read("docs", "ai-context", "v0.6.1-readiness.md")), ("v0.6.1-candidate-testing.md", Read("docs", "ai-context", "v0.6.1-candidate-testing.md")),
            ("unraid-ca-plan.md", Read("docs", "ai-context", "unraid-ca-plan.md")), ("§GW", Record()),
        };

        // ---- TD-89 ----

        [Test]
        public void TechnicalDebt89_WasAHarnessGap_NoProductDefect_AndSinceGXIsResolved_WithItsRecordHistory()
        {
            string Debt_ = Debt();
            Assert.That(Debt_, Does.Contain("the current authority for the technical debt TD-01 to TD-92:").And.Contain("a new item takes TD-93"));
            string[] Row = Rows(Debt_, "TD-89").Single();
            Assert.That(Row[1], Does.Contain("`BrowserGuardTests.AChromeKilledAtOnce_LeavesNothing_AndItsLogIsStillRead_WholeOrCut`").And.Contain("Release dry run #244's verify job failed")
                .And.Contain("which the reader (`ChromeNetLog`) did not read").And.Contain("the same test passed in CI #571 and #572"));
            // until §GX: open, a trigger, blocking a new candidate's dispatch, its record current; since §GX resolved (V061Candidate245Tests)
            Assert.That(Row[2], Does.StartWith("resolved (§GX, 2026-12-11; tests only): PR #247 merged as `ae11feb`;").And.Contain("TD-83's rule kept")
                .And.Contain("#244 stays a failure, never rerun").And.Contain("no product, workflow or release-policy file changed; not TD-79"));
            Assert.That(string.Join("|", Row).Length, Is.LessThanOrEqualTo(1_000), "the index row fits a line");
            Assert.That(Row[3], Is.EqualTo("resolved"), "the status");
            Assert.That(Row[5], Is.EqualTo("no"), "it blocks nothing since §GX");
            Assert.That(Row[8], Is.EqualTo("[TD-89](history/technical-debt.md#td-89)"), "its record is history since §GX");
            Assert.That(Part(Debt_, "Found by Release dry run #244 on PR #246 (2026-12-11, §GW)").Trim(), Is.EqualTo("Resolved or closed items of this section: TD-89 (`history/technical-debt.md`)."));
            // the record as §GW wrote it, moved unchanged to the history with its disposition after it
            string Moved = Regex.Match(Read("docs", "ai-context", "history", "technical-debt.md"), @"\n### TD-89\n(.*?)(?=\n## |\n### |$)", RegexOptions.Singleline).Groups[1].Value;
            int Disposition = Moved.IndexOf("**Disposition:** resolved (§GX", StringComparison.Ordinal);
            Assert.That(Disposition, Is.GreaterThan(0));
            string Section = Moved[..Disposition];
            foreach (string Fact in new[] { "Release dry run #244 (48839074433, `pull_request`, on PR #246's tested merge of `b2d3ccf`, attempt 1) failed its verify job (150173748990)",
                "`< \"the browser's NetLog could not be read, so its network was not observed\" >`", "\"Failed: 1, Passed: 947, Skipped: 9, Total: 957\"",
                "CI #571 (48839074006) had passed the same test on the same tree, contained, and post-merge CI #572 (48842929596) passed it again.",
                "of the 2,690 lengths of a real log's end, 2,685 were not observed and 2 were read without the last event", "reproduced #244's exact sentence in 1 of 20 idle runs",
                "[I] #244's log, not kept, was such a cut", "No product defect", "Release dry run #244 was not rerun", "The correction is tests only (PR #247, §GW)",
                "Disposition: open, blocking a new candidate's dispatch until PR #247 is merged and its post-merge CI passes in both jobs at attempt 1." })
            {
                Assert.That(Section, Does.Contain(Fact), Fact);
            }
            Assert.That(Claims(Section), Is.Empty, "the record as it was open");
            Assert.That(Moved[Disposition..], Does.Contain("Release dry run #245 (48883179149, `workflow_dispatch`, on `ae11feb`, attempt 1) is the corrected reader's first run in a Release dry run's verify job")
                .And.Contain("#244 stays a failure, never rerun; the failing test is unchanged, every assertion kept"));
            Assert.That(ClaimsSinceGX(Moved[Disposition..] + "\n" + string.Join("|", Row)), Is.Empty, "its disposition and row since §GX");
            Assert.That(Section.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "TD-89's record");
        }

        // ---- record §GW ----

        [Test]
        public void RecordGW_HoldsPr246sCompletion_Release244sFailure_AndTheInvestigation_NoRerunOrDispatch()
        {
            string Record_ = Record();
            foreach (string Identity in new[] { "036893949559b9621ceb43d42b70d4ea12ffc5de", "a32e3569239d1ef1d82e54a9f3dfca81f9cae131", "b2d3ccfbdb6b75dbd1640b219ab0b5d113512b11",
                "62abeec4ee2a21ae088353bc112c5ea9857641d2", "789f199ad7856c5e7a4c574669425a758846ea4b", "eceffff13724931bc5e719623eb860fdbd14f696", "CI #571 (48839074006,",
                "150173747343", "150173746672", "Release dry run #244 (48839074433,", "150173748990", "Post-merge CI #572 (48842929596,", "150187481874", "150187482310" })
            {
                Assert.That(Record_, Does.Contain(Identity), Identity);
            }
            // #244: the one test, its exact message and place, the fixture's failure on the same log, the suites' totals
            Assert.That(Record_, Does.Contain("\"Failed: 1, Passed: 947, Skipped: 9, Total: 957\"").And.Contain("`AChromeKilledAtOnce_LeavesNothing_AndItsLogIsStillRead_WholeOrCut [886 ms]`")
                .And.Contain("expected `<empty>` but was `< \"the browser's NetLog could not be read, so its network was not observed\" >`")
                .And.Contain("(`BrowserGuardTests.cs` line 276), called from the test's first half (line 386)")
                .And.Contain("`CampertronChrome-8cfdf4f399a64c42be4fff780ffcaf8a/netlog-0.json: the browser's NetLog could not be read, so its network was not observed`")
                .And.Contain("the three suites at once and outside the containment").And.Contain("It was not rerun."));
            // the investigation answers each question, the inferences marked
            foreach (string Answer in new[] { "- **What the test does:**", "- **How Chrome ends its log** [V] observed, [I] the overwrite:", "- **Who ends it after a kill** [V]:",
                "- **What the harness does** [V]:", "- **What the reader read** [V]:", "- **The reproduction of #244's sentence** [V]:", "- **#244's log** [I]:",
                "- **Why CI #571 passed and #244 failed** [I]:", "- **The other kills** [V]", "- **Not a product defect, not TD-79, not TD-83's cause** [V]:" })
            {
                Assert.That(Record_, Does.Contain(Answer), Answer);
            }
            Assert.That(Record_, Does.Contain("In its end (the 2,690 lengths from the events' `]` to the log's last `}`), with the reader before TD-89: 2,685 not observed (\"could not be read\"), 2 read without the last event")
                .And.Contain("With the corrected reader: all 2,690 read with every event, still cut.").And.Contain("It is the established mechanism, reproduced; it is not proven for that runner's log."));
            Assert.That(Record_, Does.Contain("No product, library, workflow, release-policy, Dockerfile, README or site file changed."));
            Assert.That(Record_, Does.Contain("No workflow was dispatched by hand and none was rerun. Release dry run #244 was not rerun."));
            // nothing a session must not keep: no pairing or setup code, no address but the documentation range the synthetic test uses
            Assert.That(Regex.IsMatch(Record_, "[A-Z2-9]{4}-[A-Z2-9]{4}-[A-Z2-9]{4}"), Is.False, "no code");
            Assert.That(Regex.Matches(Record_, @"(?<![\d.])(\d{1,3}\.){3}\d{1,3}(?![\d.])").Select(M => M.Value).Distinct(), Is.SubsetOf(new[] { "127.0.0.1" }), "no address but loopback's");
            Assert.That(Claims(Record_), Is.Empty);
            Assert.That(Regex.Matches(Record_, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty);
        }

        [Test]
        public void RecordGW_TheCorrectionTheRegressionTestsAndTheControls_EachDetectedAndRestored()
        {
            string Record_ = Record();
            Assert.That(Record_, Does.Contain("- `BrowserNetworkTests.ALogCutInItsEnd_IsReadWithEveryEvent_AndWhatItHoldsBeyondLoopbackStaysFound`")
                .And.Contain("- `BrowserNetworkTests.WhatOnlyLooksLikeTheEventsEnd_IsNotTakenForIt_AndALogWithoutEventsStaysNotObserved`")
                .And.Contain("- `BrowserGuardTests.AClosedChromesLog_EndsAsItsReaderKnows_AndIsReadWithEveryEvent_WhereverAKillCutsItsEnd`")
                .And.Contain("The failing test itself is unchanged, every assertion kept;").And.Contain("No test was removed, skipped, ignored, made explicit or given a longer bound."));
            List<string[]> Controls = Rows(Record_, @"TB\d{2}");
            Assert.That(Controls.Select(Row => Row[0]), Is.EqualTo(Enumerable.Range(1, 7).Select(N => "TB" + N.ToString("00", System.Globalization.CultureInfo.InvariantCulture))));
            Assert.That(Controls.Select(Row => Row[3]), Is.All.StartWith("detected"));
            Assert.That(Controls[0][3], Does.Contain("the synthetic cut right after the events' `]` read 2 of 3 events, the connect beyond loopback lost"), "TB01: the reader before TD-89 fails the new tests");
            Assert.That(Record_, Does.Contain("then restored from the copy taken before it and the file's SHA-256 checked against the branch's; none was committed"));
        }

        // ---- the harness as files: the correction is where it says, TD-83's rule kept, nothing weakened ----

        [Test]
        public void TheHarness_ReadsALogCutInItsEnd_KeepsTd83sRule_AndTheFailingTestKeepsEveryAssertion()
        {
            string Reader = Read("CampertronWebTests", "ChromeNetLog.cs");
            Assert.That(Reader, Does.Contain("internal const string EventsEnd = \"}],\\n\\\"polledData\\\": \";"));
            Assert.That(Reader, Does.Contain("Repaired(Text) ?? EventsClosed(Text) ?? Repaired(Text[..Math.Max(0, Text.LastIndexOf(\",\\n\", StringComparison.Ordinal))]);"),
                "a log cut in its end is tried after the one repair and before the fallback");
            Assert.That(Reader, Does.Contain("return JsonDocument.Parse(Text[..(At + 2)] + \"}\");"), "the events up to their own \"]\", and the log's \"}\"");
            Assert.That(Regex.Matches(Reader, @"Report\.Complete = true").Count, Is.EqualTo(1), "only a whole log is complete");
            Assert.That(Reader, Does.Contain("so its network was not observed"));
            string Guard = Read("CampertronWebTests", "BrowserGuardTests.cs");
            // TD-83's rule: a kill takes back only a documented residual its cut left open, in the killed browser's own log, with its evidence
            Assert.That(Guard, Does.Contain("!(Kill.Events > 0 && string.Equals(Instance, Kill.Instance, StringComparison.Ordinal)\n              && One.StartsWith(\"the documented residual \", StringComparison.Ordinal)\n              && One.EndsWith(\"out of its rule: the log was cut short before its outcome: no evidence of its refusal or of its cancellation at the close\", StringComparison.Ordinal))"));
            Assert.That(Guard, Does.Not.Contain("could not be read\", StringComparison"), "no unreadable log excused");
            Assert.That(Guard, Does.Contain("Assert.That(NotLeftByAKill(Kill, Kill.Instance, BrowserNetwork.Of(Kill.Instance)), Is.Empty, \"the killed browser's log held nothing but a residual the kill left open\");"));
            // the failing test and the new ones run, on every run of the suite: none skipped, ignored or explicit
            foreach (string Test in new[] { "AChromeKilledAtOnce_LeavesNothing_AndItsLogIsStillRead_WholeOrCut", "AClosedChromesLog_EndsAsItsReaderKnows_AndIsReadWithEveryEvent_WhereverAKillCutsItsEnd",
                "AnAttemptBeyondLoopback_FailsTheTest_EvenWhenTheBrowserRefusedItAtOnce" })
            {
                Match Head = Regex.Match(Guard, @"\n((?:[ \t]*(?://[^\n]*|\[[^\n]*\])\n)*)[ \t]*public async Task " + Test + @"\(\)");
                Assert.That(Head.Success, Is.True, Test);
                Assert.That(Regex.IsMatch(Head.Groups[1].Value, @"\[(Ignore|Explicit|Platform|Category)\b"), Is.False, Test + ": not skipped");
                Assert.That(Head.Groups[1].Value, Does.Contain("[Test]"), Test);
            }
            string Killed = Regex.Match(Guard, @"public async Task AChromeKilledAtOnce_LeavesNothing_AndItsLogIsStillRead_WholeOrCut\(\)\n(.*?)\n        }\n", RegexOptions.Singleline).Groups[1].Value;
            Assert.That(Killed, Does.Contain("Main.Kill(entireProcessTree: false)").And.Contain("Main.Kill(entireProcessTree: true)").And.Contain("KilledOnPurpose("), "both halves kept");
            string Synthetic = Read("CampertronWebTests", "BrowserNetworkTests.cs");
            foreach (string Test in new[] { "ALogCutInItsEnd_IsReadWithEveryEvent_AndWhatItHoldsBeyondLoopbackStaysFound", "WhatOnlyLooksLikeTheEventsEnd_IsNotTakenForIt_AndALogWithoutEventsStaysNotObserved",
                "ALogWithoutAWholeEvent_IsNotObserved_WhereverItEnded_AndNoKillExplainsIt" })
            {
                Assert.That(Synthetic, Does.Match(@"\[Test\]\n[ \t]*public void " + Test + @"\(\)"), Test);
            }
            Assert.That(Synthetic, Does.Contain("Assert.That(Of.Violations, Is.EqualTo(Beyond), What);"), "what a cut log holds beyond loopback stays found");
        }

        // ---- the current state, the readiness and the plans ----

        [Test]
        public void TheCurrentStateUntilGX_AuthorizedTd89sCorrectionAlone_Td89BlockedTheDispatch_AndNothingGatedIsClaimed()
        {
            // the current state as §GW wrote it, which §GX moved unchanged out of the core (V061Candidate245Tests reads it since §GX)
            string[] Authorized = PublicationTests.MovedGX("Roadmap position: authorized now").Split('\n');
            Assert.That(Authorized[0], Is.EqualTo("- Authorized now (the maintainer's instruction of 2026-12-11 UTC): TD-89's tests-only correction alone (the NetLog reader, its tests, record §GW, the status corrections), with its checks, merge, post-merge check and cleanup; then stop for Microsoft 365 Copilot's review."));
            Assert.That(Regex.IsMatch(Authorized[0], @"\b(tag|publication|publish|GHCR|candidate|dispatch|deploy\w*|rerun)\b", Loose), Is.False, "the authorized line named nothing gated");
            Assert.That(Authorized[1], Does.StartWith("  Not authorized and not begun:"));
            foreach (string Closed in new[] { "a manual dispatch", "another candidate", "the pre-tag dry run", "a rerun", "a tag", "a release", "a publication", "a GHCR tag's move", "a site change or deployment",
                "a Dockerfile, workflow, release-policy or README change", "a change of `campertron-unraid`", "a submission", "an announcement" })
            {
                Assert.That(Authorized[1], Does.Contain(Closed), Closed);
            }
            Assert.That(PublicationTests.MovedGX("Release blockers: `v0.6.1`"), Does.Contain("TD-89 (§GW) blocks a new candidate's dispatch until PR #247's post-merge CI passes in both jobs at attempt 1."));
            Assert.That(PublicationTests.MovedGX("Open risks: the tests and the network"), Does.Contain("TD-89 (§GW): a NetLog cut in its end, read since its tests-only correction, not yet run by a Release dry run."));
            string Changes = PublicationTests.MovedGX("§Changes on `master` since `v0.6.0`: the line of PR #247 and the merges line");
            Assert.That(Changes, Does.StartWith("- **TD-89's correction: a browser's NetLog cut in its end** (no new decision; PR #246's completion; tests and documents): PR #247; §GW.")
                .And.Contain("PR #245's in §GV; PR #246's in §GW; PR #247's is owed to the next record."));
            Assert.That(PublicationTests.MovedGX("The top: Last verified"), Does.StartWith("Last verified: 2026-12-11 UTC (after TD-89's correction, §GW;"));
            // since §GX: PR #246's line keeps its commits; PR #247's names its own (V061Candidate245Tests)
            string Now = Current();
            Assert.That(PublicationTests.ChangesSinceV060UntilHB(), Does.Contain("PR #246 (`b2d3ccf`, merged as `789f199`); §GV.").And.Contain("PR #247 (`42a3616`, merged as `ae11feb`); §GW."));
            // (until §HB, which moved the section at `v0.6.1`'s publication; V061PublicationTests reads it since)
            Assert.That(PublicationTests.StateUntilHB(), Does.Contain("- **`v0.6.0`, Latest and immutable:**").And.Not.Contain("`v0.6.1`, Latest").And.Not.Contain("v0.6.1` is published").And.Not.Contain("Tag `v0.6.1`"));
            foreach ((string Name, string Text) in State())
            {
                Assert.That(Name == "§GW" ? Claims(Text) : ClaimsSinceGX(Text), Is.Empty, Name);
                if (Name != "§GW")
                {
                    // (since §HF the Unraid milestone's gates are done: what they made true is not checked here, UnraidMilestoneCompleteTests)
                    Assert.That(UnraidMilestoneCompleteTests.StillFalse(Name, V061RevalidationTests.FalseClaims.Where(C => Regex.IsMatch(Text, C.Pattern, Loose)).Select(C => C.What)), Is.Empty, Name);
                }
            }
            // the lines as the current state said them until §GW, moved unchanged to it
            Assert.That(PublicationTests.MovedGW("Roadmap position: authorized now"), Does.StartWith("- Authorized now (the maintainer's instruction of 2026-12-11 UTC, D192): this wording correction's pull request alone"));
            Assert.That(PublicationTests.MovedGW("§Changes on `master` since `v0.6.0`: the line of PR #246 and the merges line"), Does.Contain("): PR #246; §GV.").And.Contain("PR #244's in §GU; PR #245's in §GV; PR #246's is owed to the next record."));
            Assert.That(PublicationTests.MovedGW("Release blockers: `v0.6.1`"), Does.EndWith("Former text: §GQ, §GS, §GT, then §GU."));
        }

        [Test]
        public void TheReadinessAndThePlans_ClassifyTheMergeOnce_AndKeepTheCandidateGated()
        {
            string Assessment = Read("docs", "ai-context", "v0.6.1-readiness.md");
            string Section = Part(Assessment, "Release dry run #244 and TD-89");
            Assert.That(Regex.Matches(Section, @"\*\*Classification of `789f199`: ([^*]+)\.\*\*").Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "requires another focused correction" }));
            string[] Others = { "ready for separately approved new candidate dispatch", "blocked by a product defect", "blocked by release infrastructure", "unresolved" };
            Assert.That(Others.Where(C => Section.Split('\n').Take(4).Any(L => L.Contains(C, StringComparison.OrdinalIgnoreCase))), Is.Empty, "one classification for the commit");
            Assert.That(Section, Does.Contain("- **The cause** (record §GW): a test harness's gap, no product defect.").And.Contain("- **What is not shown:**")
                .And.Contain("once its own post-merge CI has passed in both jobs at attempt 1 (CB02), it is ready for a separately approved new candidate dispatch."));
            Assert.That(Assessment.IndexOf("## Release dry run #244 and TD-89", StringComparison.Ordinal), Is.LessThan(Assessment.IndexOf("## The desktop GUI's and the web UI's words and the release state", StringComparison.Ordinal)), "read first");
            Assert.That(Assessment, Does.Contain("**Superseded in part a sixth time** (2026-12-11, TD-89, record §GW)"));
            string Plan = Read("docs", "ai-context", "v0.6.1-candidate-testing.md");
            Assert.That(Part(Plan, "After candidate #242"), Does.Contain("Since §GW (TD-89) it is a Release dry run on `master`'s commit after PR #247, once that commit's own post-merge CI has passed in both jobs at attempt 1"));
            List<string[]> Gates = Rows(Part(Plan, "The gates, in order"), @"G\d{1,2}");
            Assert.That(Gates[0][1], Does.Contain("since §GW of TD-89's correction's report"));
            // (until §GX: §GT's to §GW's pending, and G2 again not approved; since §GX candidate #245's, V061Candidate245Tests)
            // (since §GY to §GY's; since §GZ to §GZ's)
            Assert.That(Gates[0][2], Does.Contain("§GT's to §HB's pending"), "G1 (until §HA to §GZ's)");
            Assert.That(Gates[1][2], Does.StartWith("**done for candidate #245**"), "G2: candidate #245, after PR #247");
            Assert.That(Part(Read("docs", "ai-context", "v0.6.1-plan.md"), "Where it stands"), Does.Contain("- **Release dry run #244 found TD-89, a test harness's gap** (2026-12-11, §GW; inside step 4):")
                .And.Contain("Since §GW (TD-89) the dispatch is on `master` after PR #247, once its post-merge CI has passed in both jobs at attempt 1"));
            Assert.That(Part(Read("docs", "ai-context", "unraid-ca-plan.md"), "Where it stands"), Does.Contain("Since §GW the dispatch also waits for TD-89's tests-only correction (PR #247) and its post-merge CI."));
            Assert.That(Read(".github", "release-notes", "v0.6.1.md"), Does.Not.Contain("TD-89").And.Not.Contain("NetLog"), "the curated notes are unchanged: nothing a user sees changed");
            foreach (string Text in new[] { Assessment, Plan })
            {
                Assert.That(Regex.Matches(V061ReadinessTests.WithoutG8(Text), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty);
            }
        }

        // ---- the routes and the labels ----

        [Test]
        public void TheRoutesAndLabels_NameRecordGW_Td89_AndTheNextFreeLabels()
        {
            string Router = Read("docs", "ai-context", "README.md");
            Assert.That(Router, Does.Contain("`technical-debt.md` (TD-01 to TD-92;").And.Contain("§GS (TD-88, a Windows Beam test's race), §GW (TD-89, a killed browser's NetLog)")
                .And.Contain("TD-88 (resolved, §GT); TD-89 (resolved, §GX); D191 (§GU)"));
            // (from §HB until §HM the release operation's route named these records, moved unchanged to §HM; since §HM they are its earlier ones)
            Assert.That(PublicationTests.MovedHM("The router's routes: release notes and release operation"), Does.Contain("records §GT (D190), §GU (D191), §GV (D192), §GW (TD-89),"));
            // the rows as §GW wrote them, which §GX replaced and moved unchanged out of the core (V061Candidate245Tests reads them since §GX)
            Assert.That(PublicationTests.MovedGX("The router's authority map: `v0.6.1`"), Does.Contain("D191, D192, TD-89; its evidence: records §GM to §GW |"));
            Assert.That(PublicationTests.MovedGX("The router's task routing: the test suites and the network"), Does.Contain("| records §EU, §EV, §EX, §FC, §FR (TD-83), §GW (TD-89);"));
            Assert.That(PublicationTests.MovedGX("The router's task routing: Release operation"), Does.Contain("records §GT (D190), §GU (D191), §GV (D192), §GW (TD-89);"));
            Assert.That(PublicationTests.MovedGX("The router's task routing: Release blocking"), Does.Contain("TD-88 (resolved, §GT); TD-89 (open, §GW); D191 (§GU)"));
            Assert.That(PublicationTests.MovedGX("The router's task routing: `v0.6.1`"), Does.Contain("D191; D192; TD-89) |").And.Contain("records §GM to §GW (each named in `v0.6.1-plan.md` §Where it stands)"));
            Assert.That(PublicationTests.MovedGX("The router's maintenance: the next labels"), Does.Contain("New records take the next free label: decisions D193, technical debt TD-90, open questions #68, validation records §GX, §GY and so on"));
            string History = Read("docs", "ai-context", "history", "README.md");
            // (until §GX: §BA to §GW and the next free label §GX)
            Assert.That(History, Does.Contain("§BA to §HO in `validation/`").And.Contain("TD-01 to TD-92; open questions").And.Contain("A new record takes the next free label: §HP, §HQ and so on; D202; R9; TD-93;")
                .And.Contain("| TD-01 to TD-92 | the index and the open items")
                .And.Contain("| §GW, with the text moved from `../current-state.md` and the rows replaced in `../README.md` (the router) on 2026-12-11 UTC at its end")
                .And.Contain("and §GW (TD-89's correction, with PR #246's completion and Release dry run #244, 2026-12-11) follows §GV"));
            Assert.That(Read("docs", "ai-context", "history", "validation", "gu_v0.6.1.md"), Does.Contain("\n### GX."), "since §GX the next record follows §GW");
            Assert.That(Read("docs", "ai-context", "decisions.md"), Does.Contain("A new decision takes the next free ID, D202").And.Not.Contain("| D202 |"), "the correction takes no decision");
            Assert.That(Read("docs", "ai-context", "engineering-rules.md"), Does.Contain("  Since TD-89 (§GW) a log cut in its end, after the events' `]`"));
            Assert.That(Read("docs", "ai-context", "build-and-test.md"), Does.Contain("Since TD-89 a change of `ChromeNetLog`'s reading of a cut log also gets the controls TB01 to TB07"));
        }

        // ---- the core ----

        [Test]
        public void TheCore_KeepsItsHeadroom_AndRecordGWHoldsTheTextItMovedFirst()
        {
            string[] Core = { Read("CLAUDE.md"), Read("docs", "ai-context", "README.md"), Read("docs", "ai-context", "current-state.md") };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_850), "at least the margin §GS left (3,850)");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            string Record_ = Record();
            string First = Record_.Split('\n').Single(L => L.StartsWith("**The core's headroom, first** [V]:", StringComparison.Ordinal));
            Assert.That(First, Does.Contain("At `789f199` the core was 122,093 characters (`CLAUDE.md` 44,915, the router 49,991, `current-state.md` 27,187): 3,907 below the tests' cap of 126,000"));
            // (until §GX the core as it stood then; §GX changed it, V061Candidate245Tests)
            string After = Record_.Split('\n').Single(L => L.StartsWith("**The core's headroom, after** [V]:", StringComparison.Ordinal));
            Assert.That(After, Does.Contain("is 122,131 after it (44,915, 50,103 and 27,113)")
                .And.Contain("3,869 below the tests' cap of 126,000, 7,869 below the policy's warning at 130,000 and 17,869 below its limit of 140,000"));
            // the blocks it moved first are the text it says, each with its line, bytes and SHA-256 as it stood at 789f199
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record_), Is.EqualTo(15), "§GW holds seven blocks of the current state and eight rows of the router");
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(7));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(8));
            Assert.That(PublicationTests.MovedGW("Open risks: the Unraid milestone and container Beam"), Does.Contain("By hand (§GT): the Send step in a container's web UI passed;").And.Contain("The GitHub App stays installed for `campertron-unraid` only."));
            Assert.That(PublicationTests.MovedGW("Repository: the validation baseline"), Does.StartWith("- The .NET validation baseline since §GV: 7,768 tests (5,931 unit, 880 GUI, 957 web;"));
            Assert.That(PublicationTests.MovedGW("The router's maintenance: the next labels"), Does.Contain("technical debt TD-89, open questions #68, validation records §GW, §GX"));
            // (since §GX some name a range to §GW and then §GX instead)
            // (since §HH a place it rewrote names §HH alone, and §HH keeps the line it replaced, with the records that line named)
            Assert.That(Regex.Matches(Current() + "\n" + PublicationTests.StateUntilHH(), @"(Former (text|lines|line)|former text|The full text|this line's former text): [^\n]*§G[W-Z]\b", Loose).Count, Is.GreaterThanOrEqualTo(5), "each rewritten place names §GW or, since, a later record");
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(Read("docs", "ai-context", "history", "validation", "gu_v0.6.1.md")), Is.LessThan(250_000));
            foreach (string Document in new[] { "v0.6.1-readiness.md", "v0.6.1-candidate-testing.md", "v0.6.1-plan.md", "unraid-ca-plan.md" })
            {
                Assert.That(Read("docs", "ai-context", Document).Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), Document);
            }
            Assert.That(Record_.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "§GW's lines");
        }

        // ---- the rules see what they are for ----

        [TestCase("Release dry run #244 passed.", "Release dry run #244 passed")]
        [TestCase("In the end #244 passed after all.", "Release dry run #244 passed")]
        [TestCase("TD-89 is a product defect in the web UI.", "TD-89 is a product defect")]
        [TestCase("Since #244 a product defect is proven in the browser's start.", "TD-89 is a product defect")]
        [TestCase("TD-89 is resolved.", "TD-89 is resolved")]
        [TestCase("| TD-89 | A gap | resolved (§GX) | resolved | — | no | — | §GW | [TD-89](history/technical-debt.md#td-89) |", "TD-89 is resolved")]
        [TestCase("Release dry run #244 was rerun and passed at attempt 2.", "#244 was rerun")]
        [TestCase("The local runs prove that the runner's failure is resolved.", "#244's environment is shown resolved")]
        [TestCase("Since TD-89 an unreadable log is accepted after a kill.", "the guard was weakened")]
        [TestCase("The failing test was skipped on the runner.", "the guard was weakened")]
        public void TheRules_SeeWhatTheyAreFor(string Sentence, string What)
        {
            Assert.That(Claims(Sentence), Does.Contain(What));
        }

        [TestCase("Release dry run #244 was not rerun.")]
        [TestCase("No product defect: no product code runs in the test, and every log of the probes stayed on loopback.")]
        [TestCase("Disposition: open, blocking a new candidate's dispatch until PR #247 is merged and its post-merge CI passes in both jobs at attempt 1.")]
        [TestCase("No local run is taken as proof for #244's environment.")]
        [TestCase("D188 supersedes them, because a container product defect is proven and `v0.6.1` is required.")]
        [TestCase("A log without a whole event, empty, missing or unreadable stays not observed, and no kill explains it.")]
        [TestCase("The failing test itself is unchanged, every assertion kept.")]
        public void TheRules_LetWhatTheRecordsTrulySayPass(string Sentence)
        {
            Assert.That(Claims(Sentence), Is.Empty);
        }
    }
}
