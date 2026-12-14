using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // v0.6.1's Send settings by Beam correction (D189, record §GQ), read as files of the repository: D189 is recorded, indexed and
    // routed and refines the Send step only; record §GQ holds PR #240's completion, candidate #240's identities and validation, the
    // personal test's corrected classification (the container's receive form passed, the Send step failed its usability review,
    // PT02 onward not run), the characterization of This computer, the 28 negative controls and the text it moved out of the core;
    // the current state authorizes the correction alone and says that a new candidate is required; the guides and the notes'
    // draft say where the receiving Campertron is and claim nothing more; and the core keeps its headroom. Read-only.
    public class V061SendDestinationTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Record() => PublicationTests.RecordGQ();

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

        // the documents that say where v0.6.1 stands, with the record
        private static IEnumerable<(string Name, string Text)> State() => new[]
        {
            ("current-state.md", Current()), ("v0.6.1-plan.md", Read("docs", "ai-context", "v0.6.1-plan.md")), ("unraid-ca-plan.md", Read("docs", "ai-context", "unraid-ca-plan.md")),
            ("v0.6.1-readiness.md", Read("docs", "ai-context", "v0.6.1-readiness.md")), ("v0.6.1-candidate-testing.md", Read("docs", "ai-context", "v0.6.1-candidate-testing.md")),
            ("roadmap-plans.md", Read("docs", "ai-context", "roadmap-plans.md")), ("§GQ", Record()),
        };

        private static List<string> Claims(IEnumerable<(string Name, string Text)> Texts, string Pattern) =>
            Texts.SelectMany(T => Regex.Matches(T.Text, Pattern, Loose).Select(M => T.Name + ": " + M.Value)).ToList();

        // ---- D189 ----

        [Test]
        public void D189_IsRecordedIndexedAndRouted_AndRefinesTheSendStepOnly()
        {
            string Index = Read("docs", "ai-context", "decisions.md");
            string Row = Index.Split('\n').Single(L => L.StartsWith("| D189 |", StringComparison.Ordinal));
            // (its status until §HF "current (implemented, §GQ; unpublished; refines …)", as record §HF keeps it)
            Assert.That(Row, Does.Contain("`v0.6.1`'s Send settings by Beam asks \"Where is the receiving Campertron?\"")
                .And.Contain("| 2026-12-10 | current (implemented, §GQ; published in `v0.6.1`, §HB; refines the Send step of D188, D150, D151 and D154) | — |")
                .And.Contain("[D189](history/decision-log-d181.md#d189)"));
            foreach (string Id in new[] { "D150", "D151", "D154", "D188" })
            {
                Assert.That(Index.Split('\n').Single(L => L.StartsWith("| " + Id + " |", StringComparison.Ordinal)).Split(" | ")[^3], Does.Contain(Id == "D188" ? "D189 (the Send step)" : "D189"), Id + " is changed by D189 for the Send step");
            }
            Assert.That(Index, Does.Contain("| refined (ER-50; D188, D189) | D156 (F-03, F-05); D188; D189 |"), "D154 is refined by D188's container scope and D189's Send step");
            Assert.That(Index, Does.Contain("A new decision takes the next free ID, D200").And.Not.Contain("| D200 |"), "since §GV D192 is the last");
            string Log = Read("docs", "ai-context", "history", "decision-log-d181.md");
            string D189 = Regex.Match(Log, @"\n### D189\n(.*)$", RegexOptions.Singleline).Groups[1].Value;
            Assert.That(D189, Does.Contain("**Evidence:**").And.Contain("**Stated rationale:**").And.Contain("This computer").And.Contain("Another computer"));
            Assert.That(Regex.Match(Log, @"\n### D188\n(.*?)(?=\n### D189\n)", RegexOptions.Singleline).Groups[1].Value, Does.Not.Contain("D189"), "D188's record is as it was written");
            // the rule, the index line, the routes and the history index
            string Rules = Read("docs", "ai-context", "engineering-rules.md");
            Assert.That(Rules, Does.Contain("Since D189").And.Contain("SD01 to SD28"));
            string Er50 = Read("CLAUDE.md").Split('\n').Single(L => L.StartsWith("- ER-50 ", StringComparison.Ordinal));
            Assert.That(Er50, Does.EndWith(" D189 (§GQ): Send asks where the receiver is; nothing listed or saved."));
            Assert.That(Er50.Length, Is.LessThanOrEqualTo(1_000));
            string Router = Read("docs", "ai-context", "README.md");
            Assert.That(Router, Does.Contain("`decisions.md` (the index of D1 to D199 and R1 to R8;"), "since D192");
            // the two rows as this pull request wrote them, moved unchanged to §GR when the revalidation replaced them; the labels
            // after §GR's
            Assert.That(PublicationTests.MovedGR("The router's authority map: `v0.6.1`"), Does.Contain("candidate plan; its evidence: records §GM to §GQ |"));
            Assert.That(PublicationTests.MovedGR("The router's task routing: `v0.6.1`"), Does.Contain("its library, its adapters, its readiness; D189's Send step)").And.Contain("§GQ (the Send step); decisions D148, D150, D151, D154, D184, D187 to D189;"));
            Assert.That(Router, Does.Contain("New records take the next free label: decisions D200, technical debt TD-92, open questions #68, validation records §HM, §HN and so on"));
            string History = Read("docs", "ai-context", "history", "README.md");
            Assert.That(History, Does.Contain("§BA to §HL in `validation/`").And.Contain("decisions D1 to D199 and recommendations R1 to R8").And.Contain("A new record takes the next free label: §HM, §HN and so on; D200;")
                .And.Contain("| §GQ, with the text moved from `../current-state.md` and `../README.md` (the router) and the `CLAUDE.md` line it replaced on 2026-12-10 UTC at its end"));
            Assert.That(Read("docs", "ai-context", "history", "validation", "gp_v0.6.1.md"), Does.Contain("\n### GQ. `v0.6.1`'s Send settings by Beam correction: where the receiving Campertron is (D189), with PR #240's completion and candidate #240\n"));
            // the business rules and the plan say the Send step only: the receive and protocol 1 are unchanged
            Assert.That(Read("docs", "ai-context", "business-rules-settings.md"), Does.Contain("**The send's destination** (D189, `v0.6.1`, §GQ; `BeamSendDestination`, `BeamSendDestinations`)"));
            string Plan = Read("docs", "ai-context", "v0.6.1-plan.md");
            Assert.That(Part(Plan, "The release's scope"), Does.Contain("Added by D189").And.Contain("not a suggested, discovered or saved receiver for a send, and no name resolution."));
        }

        // ---- record §GQ ----

        [Test]
        public void RecordGQ_HoldsPr240sCompletion_Candidate240_AndTheCorrectedClassification()
        {
            string Record_ = Record();
            foreach (string Fact in new[]
            {
                // PR #240's completion
                "`a4adb07a079cfe80bccca97c92aa0c141689e9c0`", "`0e73def83339b3228ad756e8299ba8d13393eed3`", "`0278f13e22097d0b50b3610b05a9d9b7491715b9`", "CI #558 (48550863556, `pull_request`",
                "`6cd86e5c758259d6571d0228bd52b51ded8ccd57`", "merged on 2026-12-10 at 13:08:07 UTC as `fcb4e912baaee7ef818b80c17294712fa4449f37`", "CI #559 (48552930590, `push`",
                // candidate #240
                "Release run #240 (48557788929), `workflow_dispatch`, attempt 1, from 2026-12-10 13:34:28 to 13:50:05 UTC, **success**", "Of its 30 jobs 28 succeeded",
                "`0.0.0-dryrun.240+fcb4e912baaee7ef818b80c17294712fa4449f37`", "`sha256:f314e12a6a74679c094848c4a3586759f06546c5c185e60725d4b9565a06f863`",
                "`631dc49c8d6b8f0d9daef988f73b89d16d51d439dae034dea90625df75861f5d`", "`sha256:ce0d0650af61cda9b1452ca0af155d802d1092955a4e072aee4ffd980ba3c21c`",
                "`d1f2057f775a10188c94c4c984880f8ca59f571744838e3736ec4d4d4a8d97b4`", "the tree `298dbe4b7dd29df26c6ce7b3bb9654426fb008ff`",
                "**The maintainer accepted candidate #240** on 2026-12-10, recorded outside the repository; the acceptance waived no personal test",
                // the corrected classification
                "**The misclassification and its correction:**", "That was wrong.", "The defect is the Send step's.",
                "**PT01's result, as recorded now:** the container's receive form **passed**; the Send destination step **failed** the maintainer's usability review; PT02 to PT05 were **not run**.",
                "Candidate #240 is superseded because of the Send step's usability, not because of the receive's derivation of its address.",
                "candidate #240 is accepted but superseded for release purposes; `v0.6.1` is not ready for a tag or a publication; a corrective pull request (this one) and a new candidate are required",
            })
            {
                Assert.That(Record_, Does.Contain(Fact), Fact);
            }
            // the characterization: This computer only where it was proven
            Assert.That(Record_, Does.Contain("**One Campertron can't send to itself:**").And.Contain("**A separate program on this computer can:**").And.Contain("**A container's 127.0.0.1 is its own:**")
                .And.Contain("**No test claims what is not supported:**"));
            // nothing of the test's private data
            Assert.That(Record_, Does.Not.Match(@"\b192\.168\.(?!1\.20\b)\d+\.\d+\b").And.Not.Match(@"\b10\.\d+\.\d+\.\d+\b"), "no private address of a real network");
            Assert.That(Record_, Does.Not.Match(@"\b[A-HJ-NP-Z2-9]{4}-[A-HJ-NP-Z2-9]{4}-[A-HJ-NP-Z2-9]{4}\b"), "no pairing code");
            Assert.That(Record_, Does.Contain("no address, code, password, cookie or settings content of it is recorded here"));
            // the owed parts and the next record
            Assert.That(Record_, Does.Contain("what happened to this pull request afterwards is owed to the next record (§GR)").And.Contain("to the next record (§GR); Microsoft 365 Copilot's review;"));
        }

        [Test]
        public void NothingCalls240AReceiveFailure_PT02APass_OrItReleaseReady()
        {
            const string ReceiveFailed = @"\b(the )?(container's )?receive (form|step|page) (failed|fails|did not work|was rejected)\b|\bsuperseded because of (the|its) receive\b|\bPT01[^.\n]{0,40}\bfailed (for|on) the receive\b";
            Assert.That(Claims(State(), ReceiveFailed), Is.Empty);
            Assert.That(Regex.IsMatch("The container's receive form failed.", ReceiveFailed, Loose), Is.True);
            const string LaterPassed = @"\bPT0[2-5]\b[^.\n|]{0,40}\b(passed|accepted|done|complete)\b";
            // (candidate #240's; since D190 the lines of candidate #242's tests say a reported pass, V061CandidateAcceptanceTests)
            Assert.That(Claims(State().Select(T => (T.Name, string.Join("\n", T.Text.Split('\n').Where(L => !L.Contains("D190", StringComparison.Ordinal) && !L.Contains("#242", StringComparison.Ordinal))))), LaterPassed), Is.Empty);
            Assert.That(Regex.IsMatch("PT02 to PT05 passed.", LaterPassed, Loose), Is.True);
            const string Ready = @"\bcandidate #240\b[^.\n]{0,60}\b(is|was) (ready|release-ready|releasable|to be (tagged|published))\b|\b#240\b[^.\n]{0,40}\bready for (the |a )?(tag|publication|release)\b";
            Assert.That(Claims(State(), Ready), Is.Empty);
            Assert.That(Regex.IsMatch("Candidate #240 is ready for the tag.", Ready, Loose), Is.True);
            // (since §HB the current state records the maintainer's G8 approval of the tag and its publication, done: V061PublicationTests)
            Assert.That(Claims(State().Select(T => (T.Name, string.Join("\n", T.Text.Split('\n').Where(L => !L.Contains("G8 instruction", StringComparison.Ordinal))))), V061ReadinessTests.GrantsOrClaims), Is.Empty, "nothing grants or claims a gated action");
            const string NewCandidate = @"\b(a |the )?new candidate\b[^.\n;]{0,40}\b(is|was|has been) (now )?(approved|authorized|created|dispatched)\b";
            Assert.That(Claims(State(), NewCandidate), Is.Empty);
            Assert.That(Regex.IsMatch("A new candidate is authorized.", NewCandidate, Loose), Is.True);
        }

        [Test]
        public void TheNegativeControls_SD01ToSD28_WereEachDetected_AndNoneCommitted()
        {
            string Record_ = Record();
            List<string[]> Controls = Rows(Record_, @"SD\d{2}");
            Assert.That(Controls.Select(Row => Row[0]), Is.EqualTo(Enumerable.Range(1, 28).Select(N => "SD" + N.ToString("00", System.Globalization.CultureInfo.InvariantCulture))));
            Assert.That(Controls.Select(Row => Row[3]), Is.All.Not.Empty.And.All.Not.EqualTo("not detected"));
            Assert.That(Record_, Does.Contain("each was detected, each was put back, and none was committed"));
        }

        // ---- the current state ----

        [Test]
        public void TheCurrentState_AuthorizesTheSendCorrectionAlone_AndSaysANewCandidateIsRequired()
        {
            string Now = Current();
            string Position = Part(Now, "Roadmap position");
            // the lines as this pull request wrote them, moved unchanged to §GR when the revalidation replaced them
            string[] Lines = PublicationTests.MovedGR("Roadmap position: authorized now").Split('\n');
            string Authorized = Lines.Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal));
            Assert.That(Authorized, Is.EqualTo("- Authorized now (the maintainer's instruction of 2026-12-10 UTC, after candidate #240's personal test): `v0.6.1`'s Send settings by Beam correction alone (D189), with its tests, documents, record §GQ, checks, merge, post-merge check and cleanup; then stop."));
            Assert.That(Regex.IsMatch(Authorized, @"\b(tag|publication|publish|GHCR|release candidate|dispatch|new candidate)\b", Loose), Is.False, "the authorized line names the correction only");
            foreach (string NotAuthorized in new[] { Lines.Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal)), PublicationTests.MovedHA("Roadmap position: authorized now").Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal)) })
            {
                // ("a candidate," until §GT; since it "another candidate,", beside candidate #242 accepted)
                foreach (string Closed in new[] { "candidate,", "a manual dispatch", "a rerun", "a tag", "a release", "a publication", "a GHCR tag's move", "a site change or deployment", "a change of `campertron-unraid`",
                    "of the Unraid server, of the portal or of the GitHub App", "Validate or Scan", "a submission", "a forum post", "discovery, a saved receiver, name resolution", "`v0.7.0` or later work and an announcement" })
                {
                    Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
                }
            }
            Assert.That(PublicationTests.MovedGR("Roadmap position: candidate #240 superseded"), Does.Contain("  **Its candidate #240 is superseded** (D189, §GQ):").And.Contain("in its personal test the container's receive form passed and the Send settings by Beam step failed its usability review, which stopped the test (PT02 onward not run). D189 corrects that step in all three interfaces; a new candidate is required."));
            Assert.That(PublicationTests.MovedGR("Roadmap position: next"), Does.Contain("- Next: Microsoft 365 Copilot's review of this pull request's report; then the readiness revalidated and the maintainer's separate approval of a new candidate's dispatch"));
            Assert.That(Regex.Matches(string.Join("\n", Position.Split('\n').Where(L => !L.Contains("G8 instruction", StringComparison.Ordinal))), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "but G8's, since §HB");
            // (until §GT the release blocker of `v0.6.1` said so, moved unchanged there; since it candidate #242 is accepted in its place)
            Assert.That(PublicationTests.MovedGT("Release blockers: `v0.6.1`"), Does.Contain("- `v0.6.1`'s candidate #240 is superseded by D189's Send correction (§GQ): a new candidate is required."));
            // (from §GT until §GU, moved unchanged to §GU; since it the console's defect and a new candidate)
            Assert.That(PublicationTests.MovedGU("Release blockers: `v0.6.1`"), Does.Contain("candidate #242 is accepted (D190) in place of the superseded #240 (D189, §GQ)"));
            Assert.That(Part(Now, "Release blockers"), Does.Contain("a later candidate needs the maintainer's personal tests unless they are waived again, explicitly and for it."));
            // (until §HB, which moved the section at `v0.6.1`'s publication; V061PublicationTests reads it since)
            Assert.That(PublicationTests.StateUntilHB(), Does.Contain("- **`v0.6.0`, Latest and immutable:**").And.Not.Contain("`v0.6.1`, Latest").And.Not.Contain("v0.6.1` is published").And.Not.Contain("Tag `v0.6.1`"));
            Assert.That(PublicationTests.MovedGR("Roadmap boundaries: `v0.6.1`"), Does.Contain("and D189's Send correction (§GQ) merged, its readiness assessed (§GP), its candidate #240 superseded, nothing of it published;"));
            Assert.That(PublicationTests.MovedGR("Open risks: the Unraid milestone and container Beam"), Does.Contain("D189's This computer: proven natively, refused in a container by a namespace probe, not tried in a bridge container; no person has used the corrected Send step."));
        }

        [Test]
        public void TheCore_KeepsItsHeadroom_AndRecordGQHoldsTheTextItMovedFirst()
        {
            string[] Core = { Read("CLAUDE.md"), Read("docs", "ai-context", "README.md"), Read("docs", "ai-context", "current-state.md") };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_600), "at least the margin §GP left (3,667), less a little for the line this pull request adds to the list");
            Assert.That(Total, Is.LessThanOrEqualTo(122_333), "the Send correction's state added to a core no larger than §GP left it");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            string Record_ = Record();
            string Headroom = Record_.Split('\n').Single(L => L.StartsWith("**The core's headroom** [V]:", StringComparison.Ordinal));
            Assert.That(Headroom, Does.Contain("the always-loaded core was 122,333 characters before this pull request (`CLAUDE.md` 44,789, the router 49,829, `current-state.md` 27,715)")
                // (as the core was after this pull request; since §GR the core is the revalidation's, which V061RevalidationTests reads)
                .And.Contain("is 122,305 after it (44,790, 49,896 and 27,619)")
                .And.Contain("3,695 below the tests' cap of 126,000, 7,695 below the policy's warning at 130,000 and 17,695 below its limit of 140,000"));
            // the blocks it moved or replaced are the text it says, each with its line, bytes and SHA-256 as it stood at fcb4e91
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record_), Is.EqualTo(14), "§GQ holds eleven blocks of the current state, two rows of the router and one line of CLAUDE.md");
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(11));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(2));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./\.\./CLAUDE\.md`\*\* \(").Count, Is.EqualTo(1));
            // (since §GR a place may name a range that holds §GQ, such as "§GM to §GQ")
            // (since §HH a place it rewrote names §HH alone, and §HH keeps the line it replaced, with the records that line named)
            Assert.That(Regex.Matches(Current() + "\n" + PublicationTests.StateUntilHH(), @"(Former (text|lines|line)|former text|this line's|this section's former text): [^\n]*(§GQ\b|§G[A-P] to §G[Q-Z]\b)", Loose).Count, Is.GreaterThanOrEqualTo(6), "each rewritten place names §GQ (since §HB six: the list of the changes since v0.6.0 moved)");
            // (the eighth, the top's Last verified, names §GR since it, and §GR keeps it as it named §GQ)
            Assert.That(PublicationTests.MovedGR("The top: Last verified"), Does.Contain("former text: §GQ)."));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(Read("docs", "ai-context", "history", "validation", "gp_v0.6.1.md")), Is.LessThan(250_000));
        }

        // ---- the guides and the notes ----

        [Test]
        public void TheGuidesAndTheNotesDraft_SayWhereTheReceiverIs_AndClaimNoDiscoveryHistoryOrSelfSend()
        {
            string Transfer = Read("docs", "transfer.md");
            Assert.That(Transfer, Does.Contain("2. Answer **Where is the receiving Campertron?**")
                .And.Contain("- **This computer**: another Campertron program on the same computer, receiving with **This computer only**. Type the port it shows; this Campertron connects to `127.0.0.1`. A Campertron can't send to itself, and in Campertron's container this choice is not available")
                .And.Contain("- **Another computer**: a Campertron on another computer, or in a container. On the receiving Campertron, open **Receive settings by Beam**, then type the **address** (an IP address, never a name) and the **port** shown there: 8791 unless it shows another.")
                .And.Contain("Nothing is announced on your network, no address is suggested to the sender, and nothing about a receiver is remembered"));
            Assert.That(Read("docs", "docker.md"), Does.Contain("At the sender, choose **Another computer** under **Where is the receiving Campertron?**"));
            Assert.That(Read("docs", "security.md"), Does.Contain("A sender goes only to the address and port you typed from the receiving Campertron's screen (or, for one on this computer, its port), and nothing about a receiver is remembered."));
            // what no user text says: that Campertron finds, suggests or remembers a receiver, or can send to itself
            var UserTexts = new List<(string Name, string Text)> { ("README.md", Read("README.md")) };
            UserTexts.AddRange(Directory.GetFiles(DocumentationTests.Repo("docs"), "*.md", SearchOption.TopDirectoryOnly).Select(F => (Path.GetFileName(F), File.ReadAllText(F))));
            const string Found = @"\b(Campertron|Beam|the sender|it) (finds|discovers|lists|suggests|remembers|saves) (the |a |each )?(receiver|receivers|receiving Campertron|destination|address you used)\b|\bsend(s|ing)? (settings )?to itself\b(?<!can't send to itself)";
            Assert.That(Claims(UserTexts, Found).Where(C => !C.Contains("can't send to itself", StringComparison.Ordinal)), Is.Empty);
            Assert.That(Regex.IsMatch("Beam remembers the receiver.", Found, Loose), Is.True);
            // the notes' draft: the Send step in a user's words, no internal name
            string Draft = Read("docs", "ai-context", "v0.6.1-release-notes-draft.md");
            string Sending = Regex.Match(Draft, @"\n### Sending by Beam\n(.*?)(?=\n### )", RegexOptions.Singleline).Groups[1].Value;
            Assert.That(Sending, Does.Contain("- **Send settings by Beam asks where the receiving Campertron is:** **This computer** or **Another computer**, before any address.")
                .And.Contain("Campertron doesn't search your network for receivers and remembers none."));
            Assert.That(Regex.IsMatch(Sending, @"\bD1\d\d\b|\bPR #\d+|\bER-\d+|\bTD-\d+|§G[A-Z]\b|\bdry run\b|\bcandidate\b", Loose), Is.False, "no internal name in the notes");
        }
    }
}
