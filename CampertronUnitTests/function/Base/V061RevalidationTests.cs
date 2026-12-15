using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // v0.6.1's readiness revalidated after D189 (record §GR), read as files of the repository: the readiness assessment's new
    // section classifies the release once and checks D188's receive and D189's Send point by point, every finding with one
    // class; the release notes' draft says the final Send step in a user's words and names no candidate; the candidate plan
    // keeps five focused personal tests and asks a person to repeat no automated check; the current state authorizes the
    // revalidation alone and claims nothing gated (no site deployment, no current candidate #240, no new candidate dispatched,
    // no tag or publication authorized, no corrected template, no Unraid result, no submission); record §GR holds PR #241's
    // completion, the README table's correction and the validation with its controls; and the always-loaded core keeps its
    // headroom. Read-only; nothing is run, fetched or written.
    public class V061RevalidationTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Assessment() => Read("docs", "ai-context", "v0.6.1-readiness.md");
        private static string Draft() => Read("docs", "ai-context", "v0.6.1-release-notes-draft.md");
        private static string Plan() => Read("docs", "ai-context", "v0.6.1-candidate-testing.md");
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Record() => PublicationTests.RecordGR();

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

        private static IEnumerable<string> Numbered(string Prefix, int Count) =>
            Enumerable.Range(1, Count).Select(N => Prefix + N.ToString("00", System.Globalization.CultureInfo.InvariantCulture));

        // what no current document or record of the revalidation may claim (the instruction's controls 24 to 30), each by a rule
        // a sentence that says it is seen by
        internal static readonly (string What, string Pattern)[] FalseClaims =
        {
            ("the site's deployment is complete", @"\bsite(['’]s)? (deployment|update|change) (is|was|has been) (now )?(complete|completed|done|deployed|published|live)\b|\bthe site (is|was|has been) (now )?(deployed|redeployed|updated|published) for `?v?0\.6\.1"),
            ("candidate #240 is current", @"\bcandidate #240 (is|stays|remains) (the )?(current|valid|releasable|ready|the candidate)\b|\bcandidate #240 (can|may|will) (now )?be (released|published|tagged)\b"),
            ("a new candidate was dispatched", @"(?<!\bno )\bnew candidate (was|has been) (now )?(dispatched|created|started|made)\b|\b(dispatched|started|created) (a|the) new candidate\b"),
            ("a tag or a publication is authorized", @"\b(the )?(tag|tagging|publication|release) (of `?v0\.6\.1`? )?(is|are) (now )?(authorized|approved)\b|\bauthorized (to|for) (tag|publish|release)\w*\b"),
            ("campertron-unraid is corrected", @"\bcampertron-unraid`? (is|was|has been) (now )?(corrected|changed|updated|fixed)\b|\btemplate now (has|publishes) (a|its|the) Beam (receive )?port\b"),
            ("the Unraid validation passed", @"\bUnraid (private )?(validation|test|tests|testing) (has )?(passed|succeeded|is complete|was completed)\b|\bPhases D and E (passed|succeeded|are complete)\b|\b(passed|validated) on Unraid\b"),
            ("a Community Applications submission happened", @"\b(was|has been|is now) submitted to Community Applications\b|\bCommunity Applications submission (is|was|has been) (made|done|completed|sent)\b|(?<!no Community Applications )\bsubmission (occurred|was made)\b")
        };

        private static List<string> Claims(string Text) =>
            FalseClaims.Where(C => Regex.IsMatch(Text, C.Pattern, Loose)).Select(C => C.What).ToList();

        // ---- the readiness assessment's revalidation ----

        [Test]
        public void TheRevalidation_ClassifiesOnce_ChecksD188AndD189PointByPoint_AndAuthorizesNothing()
        {
            string Assessment_ = Assessment();
            Assert.That(Assessment_, Does.Contain("Its classification is not carried over to the corrected `master`: the readiness is revalidated there (§The revalidation after D189, record §GR)."));
            string Section = Part(Assessment_, "The revalidation after D189");
            // exactly one of the instruction's five classifications, and no other
            string[] Classes = { "ready for separately approved new candidate dispatch", "requires another focused correction", "blocked by a product defect", "blocked by release infrastructure", "unresolved" };
            Assert.That(Regex.Matches(Section, @"\*\*Revalidation: ([^*]+)\.\*\*").Select(M => M.Groups[1].Value), Is.EqualTo(new[] { Classes[0] }));
            Assert.That(Classes.Skip(1).Where(C => Section.Contains(C, StringComparison.OrdinalIgnoreCase)), Is.Empty, "no second classification");
            Assert.That(Section, Does.Contain("this pull request changed no product file (the README's table, documents and tests); no release blocker, no product defect and no security or data-loss defect is open.")
                .And.Contain("A new candidate is a Release dry run started by hand, with the maintainer's own approval; none exists, and none is created by this revalidation.")
                .And.Contain("- **It does not rest on** a person's test, a sender or a receiver on another physical computer, the Unraid server, the template or a start of the locally built `linux/arm64` image: none happened."));
            // D188's receive and D189's Send, point by point, each held
            List<string[]> Points = Rows(Section, @"RS\d{2}");
            Assert.That(Points.Select(Row => Row[0]), Is.EqualTo(Numbered("RS", 16)));
            Assert.That(Points.Select(Row => Row[2]), Is.All.EqualTo("**Yes**"));
            Assert.That(Points.Select(Row => Row[3]), Is.All.Not.Empty);
            Assert.That(Points.Count(Row => Row[1].StartsWith("D188: ", StringComparison.Ordinal)), Is.EqualTo(4), "D188's receive");
            Assert.That(Points.Count(Row => Row[1].StartsWith("D189: ", StringComparison.Ordinal)), Is.EqualTo(5), "D189's Send");
            foreach (string Point in new[] { "in the web UI, the interactive console and the desktop GUI", "one Campertron can't send to itself", "in a container This computer is unavailable and says why",
                "No discovery, no saved destination, no name resolution", "Protocol 1 unchanged", "The receive unchanged by D189", "The image exposes exactly `8790/tcp` and `8791/tcp`",
                "The release smoke test receives by Beam in a container and sends with Another computer" })
            {
                Assert.That(Points.Count(Row => Row[1].Contains(Point, StringComparison.Ordinal)), Is.EqualTo(1), Point);
            }
            // every finding has one of the instruction's seven classes, and none blocks
            string[] FindingClasses = { "release blocker", "required correction", "documentation correction", "evidence gap", "later Unraid-template work", "later personal testing", "out of scope" };
            List<string[]> Findings = Rows(Section, @"RG\d{2}");
            Assert.That(Findings.Select(Row => Row[0]), Is.EqualTo(Numbered("RG", 9)));
            Assert.That(Findings.Select(Row => Row[2]), Is.All.AnyOf(FindingClasses));
            Assert.That(Findings.Select(Row => Row[2]), Has.None.EqualTo("release blocker"));
            Assert.That(Findings.Where(Row => Row[2] == "required correction").Select(Row => Row[3]), Is.All.StartWith("Corrected in this pull request"), "a required correction is made before the classification");
            Assert.That(Findings[0][1], Does.Contain("The README's \"Choose an interface\" table wrapped `CampertronConsole --web`, `--monitor` and `--classic` at a desktop's width"));
            Assert.That(Section, Does.Contain("\nEach finding has one class. None is a release blocker or a product defect.\n"));
            Assert.That(Regex.Matches(Section, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the revalidation grants and claims nothing");
            Assert.That(Claims(Section), Is.Empty);
        }

        // ---- the release notes' draft ----

        [Test]
        public void TheNotesDraft_SaysTheFinalSendStep_AndNamesNoCandidate()
        {
            string Notes = Regex.Match(Draft(), "<!-- fragment:start -->\n(.*?)<!-- fragment:end -->", RegexOptions.Singleline).Groups[1].Value;
            string Sending = Regex.Match(Notes, @"\n### Sending by Beam\n(.*?)(?=\n### )", RegexOptions.Singleline).Groups[1].Value;
            Assert.That(Sending, Does.Contain("- **Send settings by Beam asks where the receiving Campertron is:** **This computer** or **Another computer**, before any address.")
                .And.Contain("- **Another computer:** open **Receive settings by Beam** on the receiving Campertron, then type the address and the port it shows (8791 unless it shows another). This is also the choice for a Campertron in a container.")
                .And.Contain("- **This computer:** a separate Campertron program on the same computer, receiving with **This computer only**. You type only the port it shows. A Campertron can't send to itself. In a container this choice is unavailable, and the step says why: there this computer's own address reaches only the container.")
                .And.Contain("- Campertron doesn't search your network for receivers and remembers none.")
                .And.Contain("nothing is sent until you confirm."));
            Assert.That(Sending, Does.Not.Contain("not offered"), "This computer is shown unavailable, not hidden");
            // the container's receive as the notes said it before the Send correction
            Assert.That(Notes, Does.Contain("**A container's receiver is reached through a port you publish.**").And.Contain("Sending by Beam from a container needs no port, as before."));
            // no candidate, no run and no internal name in what users read
            Assert.That(Regex.Matches(Notes, @"\bcandidates?\b|#\d{3}\b|\bdispatch\w*|\bD1\d\d\b|§G[A-Z]\b|\bPR #", Loose).Select(M => M.Value), Is.Empty);
        }

        // ---- the candidate plan ----

        [Test]
        public void TheCandidatePlan_HasFiveFocusedPersonalTests_AndAsksNoAutomatedCheckByHand()
        {
            string Plan_ = Plan();
            string Section = Part(Plan_, "The personal tests");
            List<string[]> Tests = Rows(Section, @"PT\d{2}");
            Assert.That(Tests.Select(Row => Row[0]), Is.EqualTo(Numbered("PT", 5)));
            // until D190 each "not run"; since it (§GT) the tests as obtained: PT01 passed, PT02 reported and not itemized, the rest not run
            Assert.That(Tests.Select(Row => Regex.Match(Row[3], @"^\*\*([^*]+)\*\*").Groups[1].Value), Is.EqualTo(new[] { "passed", "reported passed by the maintainer, not itemized", "not run", "not run", "not run" }));
            string[] Titles = { "**The Send step's choice, reviewed:**", "**Container Receive from another physical computer** (no automation ran it)", "**Container Send to another physical computer** (no automation ran it)",
                "**A changed mapped host port:**", "**A quick native regression:**" };
            for (int I = 0; I < Titles.Length; I++)
            {
                Assert.That(Tests[I][1], Does.StartWith(Titles[I]), Tests[I][0]);
            }
            Assert.That(Tests[0][2], Does.Contain("in the container **This computer** is unavailable and says why"));
            Assert.That(Tests[3][1], Does.Contain("`--publish 9000:8791`"));
            // what automation proves is not a person's chore
            const string Automated = @"dotnet test|\bsuite\b|check-docs|test-release-policy|self-test|ten minutes|10 minutes|\btimeout\b|wrong (pairing )?code|99:100|IPv6|one-transfer|a second transfer|\bss\b|/proc/";
            Assert.That(Tests.SelectMany(Row => Regex.Matches(Row[1] + " " + Row[2], Automated, Loose).Select(M => Row[0] + ": " + M.Value)), Is.Empty);
            string NotIncluded = Regex.Match(Plan_, @"\n### What the personal tests don't include\n(.*?)(?=\n## )", RegexOptions.Singleline).Groups[1].Value;
            Assert.That(NotIncluded, Does.Contain("the ten-minute timeout, the one-transfer limit, a wrong pairing code").And.Contain("the image's user and 99:100").And.Contain("the IPv6 path").And.Contain("a send from one Campertron to itself"));
            Assert.That(Part(Plan_, "Candidate #240"), Does.Contain("the personal tests became the five focused tests below, in place of the earlier eight; what automation proves is not asked of a person again."));
            // the gates: until D190 none passed, the candidate's dispatch not approved; since D190 (§GT) G2 to G6 done for #242
            List<string[]> Gates = Rows(Part(Plan_, "The gates, in order"), @"G\d{1,2}");
            // (since D191, §GU, G2 is again not approved for a new candidate, candidate #242's dispatch kept beside it)
            Assert.That(Gates[1][2], Does.EndWith("for candidate #242 done: Release dry run #242 on `8b251f5`"));
            Assert.That(Gates[0][1], Does.Contain("since §GR of the revalidation's report"));
            Assert.That(Gates[7][2], Does.StartWith("**done**: approved by the maintainer's instruction of 2026-12-12;"), "G8, the tag");
            // (until §HF not approved; since §HF done, submission 1133: UnraidMilestoneCompleteTests)
            Assert.That(Gates[14][2], Does.StartWith("**done** (record §HF): approved by the maintainer; made once"), "G15, the submission");
            string Cb12 = Rows(Part(Plan_, "Automated candidate validation"), @"CB12").Single()[1];
            Assert.That(Cb12, Does.Contain("since §GR also the container's Send (This computer unavailable with its reason, Another computer delivered from the host's network and from a bridge container)"));
            Assert.That(Regex.Matches(Plan_, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty);
            Assert.That(Claims(Plan_), Is.Empty);
        }

        // ---- the current state and the routes ----

        [Test]
        public void TheCurrentState_AuthorizesTheRevalidationAlone_AndClaimsNothingGated()
        {
            string Now = Current();
            string Position = Part(Now, "Roadmap position");
            // the revalidation's authorized line, as the current state said it from §GR until TD-88 (moved to §GS)
            string Authorized = PublicationTests.MovedGS("Roadmap position: authorized now").Split('\n')[0];
            Assert.That(Authorized, Is.EqualTo("- Authorized now (the maintainer's instruction of 2026-12-10 UTC, after Microsoft 365 Copilot accepted PR #241): the README's table of interfaces and `v0.6.1`'s readiness revalidation alone, with their tests, documents, record §GR, checks, merge, post-merge check and cleanup; then stop before a new candidate's dispatch."));
            Assert.That(Regex.IsMatch(Authorized.Replace("then stop before a new candidate's dispatch.", string.Empty, StringComparison.Ordinal), @"\b(tag|publication|publish|GHCR|candidate|dispatch|deploy\w*)\b", Loose), Is.False, "the authorized line names the revalidation only");
            // (the line as it stood until §HA, moved unchanged there; since §HA one dispatch is authorized, V061Candidate245AcceptanceTests)
            string NotAuthorized = PublicationTests.MovedHA("Roadmap position: authorized now").Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            // ("a candidate," until §GT; since it "another candidate,", beside candidate #242 accepted)
            foreach (string Closed in new[] { "another candidate,", "a manual dispatch", "a rerun", "a tag", "a release", "a publication", "a GHCR tag's move", "a site change or deployment", "a change of `campertron-unraid`",
                "of the Unraid server, of the portal or of the GitHub App", "Validate or Scan", "a submission", "a forum post", "`v0.7.0` or later work and an announcement" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            // the revalidation's classification and next step, as the current state said them from §GR until TD-88 (moved to §GS);
            // since §GS the readiness waits for TD-88's correction (V061WindowsHarnessTests)
            Assert.That(PublicationTests.MovedGS("Roadmap position: the readiness revalidated"), Does.StartWith("  **Its readiness is revalidated after D189** (§GR; `v0.6.1-readiness.md`): ready for a separately approved new candidate dispatch, on one Linux x64 computer's evidence. Candidate #240 stays superseded (D189, §GQ); a new candidate is required."));
            Assert.That(PublicationTests.MovedGS("Roadmap position: next"), Does.StartWith("- Next: Microsoft 365 Copilot's review of this pull request's report; then the maintainer's separate approval of a new candidate's dispatch, the one next step (`v0.6.1-candidate-testing.md` §The gates, in order: G2;"));
            Assert.That(PublicationTests.MovedGT("Roadmap position: the readiness waits for TD-88"), Does.StartWith("  **Its readiness waits for TD-88's correction** (§GR, §GS; `v0.6.1-readiness.md`)"), "from §GS until §GT");
            Assert.That(Position, Does.Not.Contain("**Its readiness is revalidated after D189**").And.Not.Contain("**Its readiness waits for TD-88's correction**"));
            string Changes = PublicationTests.ChangesSinceV060UntilHB();
            Assert.That(Changes, Does.Contain("PR #241 (`facffbb`, merged as `1ab5632`); §GQ.")
                .And.Contain("- **`v0.6.1`'s readiness revalidated after D189** (no new decision; the README's table of interfaces, the readiness, the notes' draft and the candidate plan, PR #241's completion; documents and tests): PR #242 (`d973994`, merged as `403966f`); §GR.")
                .And.Contain("PR #249's in §GZ; PR #250's in §HA; PR #251's is owed to the next record."));
            Assert.That(PublicationTests.MovedHA("§Changes on `master` since `v0.6.0`: the line of PR #250 and the merges line"), Does.Contain("PR #248's in §GY; PR #249's in §GZ; PR #250's is owed to the next record."), "until §HA");
            Assert.That(PublicationTests.MovedGY("§Changes on `master` since `v0.6.0`: the line of PR #248 and the merges line"), Does.Contain("PR #246's in §GW; PR #247's in §GX; PR #248's is owed to the next record."));
            Assert.That(PublicationTests.MovedGZ("§Changes on `master` since `v0.6.0`: the line of PR #249 and the merges line"), Does.Contain("PR #247's in §GX; PR #248's in §GY; PR #249's is owed to the next record."), "until §GZ");
            Assert.That(PublicationTests.MovedGX("§Changes on `master` since `v0.6.0`: the line of PR #247 and the merges line"), Does.Contain("PR #245's in §GV; PR #246's in §GW; PR #247's is owed to the next record."));
            Assert.That(PublicationTests.MovedGV("§Changes on `master` since `v0.6.0`: the merges line"), Does.Contain("PR #243's in §GT; PR #244's in §GU; PR #245's is owed to the next record."));
            Assert.That(PublicationTests.MovedGU("§Changes on `master` since `v0.6.0`: the merges line"), Does.Contain("PR #242's in §GS; PR #243's in §GT; PR #244's is owed to the next record."));
            Assert.That(PublicationTests.MovedGT("§Changes on `master` since `v0.6.0`: the merges line"), Does.Contain("PR #241's in §GR; PR #242's in §GS; PR #243's is owed to the next record."));
            Assert.That(PublicationTests.MovedGS("§Changes on `master` since `v0.6.0`: the merges line"), Does.Contain("PR #240's in §GQ; PR #241's in §GR; PR #242's is owed to the next record."));
            Assert.That(PublicationTests.MovedGT("Release blockers: `v0.6.1`"), Does.Contain("- `v0.6.1`'s candidate #240 is superseded by D189's Send correction (§GQ): a new candidate is required."), "until §GT");
            // (from §GT until §GU, moved unchanged to §GU; since it the console's defect and a new candidate)
            Assert.That(PublicationTests.MovedGU("Release blockers: `v0.6.1`"), Does.Contain("in place of the superseded #240 (D189, §GQ)"));
            // (until §HB, which moved the section at `v0.6.1`'s publication; V061PublicationTests reads it since)
            Assert.That(PublicationTests.StateUntilHB(), Does.Contain("- **`v0.6.0`, Latest and immutable:**").And.Not.Contain("`v0.6.1`, Latest").And.Not.Contain("v0.6.1` is published").And.Not.Contain("Tag `v0.6.1`"));
            // nothing gated is claimed anywhere a session reads first (the instruction's controls 24 to 30)
            Assert.That(Regex.Matches(V061ReadinessTests.WithoutG8(Position), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty);
            foreach ((string Name, string Text) in new[] { ("current-state.md", Now), ("v0.6.1-plan.md", Read("docs", "ai-context", "v0.6.1-plan.md")), ("unraid-ca-plan.md", Read("docs", "ai-context", "unraid-ca-plan.md")) })
            {
                // (since §HF the Unraid milestone's gates are done: what they made true is not checked here, UnraidMilestoneCompleteTests)
                Assert.That(UnraidMilestoneCompleteTests.StillFalse(Name, Claims(Text)), Is.Empty, Name);
            }
            // the routes and the labels
            string Router = Read("docs", "ai-context", "README.md");
            Assert.That(PublicationTests.MovedGT("The router's authority map: `v0.6.1`"), Does.Contain("candidate plan; its evidence: records §GM to §GS |"), "until §GT");
            Assert.That(PublicationTests.MovedGT("The router's task routing: `v0.6.1`"), Does.Contain("§GQ (the Send step), §GR (revalidated); decisions"), "until §GT");
            Assert.That(PublicationTests.MovedGU("The router's authority map: `v0.6.1`"), Does.Contain("its evidence: records §GM to §GT |"), "until §GU");
            Assert.That(PublicationTests.MovedGV("The router's authority map: `v0.6.1`"), Does.Contain("its evidence: records §GM to §GU |"), "until §GV");
            Assert.That(PublicationTests.MovedGX("The router's authority map: `v0.6.1`"), Does.Contain("its evidence: records §GM to §GW |"), "until §GX");
            Assert.That(PublicationTests.MovedGZ("The router's authority map: `v0.6.1`"), Does.Contain("its evidence: records §GM to §GY |"), "until §GZ");
            Assert.That(PublicationTests.MovedHA("The router's authority map: `v0.6.1`"), Does.Contain("its evidence: records §GM to §GZ |"), "until §HA");
            Assert.That(PublicationTests.MovedHO("The router's authority map: `v0.6.1`"), Does.Contain("its evidence: records §GM to §HE |"), "until §HO");
            Assert.That(PublicationTests.MovedHO("The router's route: `v0.6.1`"), Does.Contain("its library, adapters and readiness; D189's Send step; its revalidation; candidate #242; D191; D192; TD-89; candidate #245; TD-90; published)"), "until §HO");
            Assert.That(Router, Does.Contain("New records take the next free label: decisions D202, technical debt TD-93, open questions #69, validation records §HP, §HQ and so on"));
            string History = Read("docs", "ai-context", "history", "README.md");
            Assert.That(History, Does.Contain("§BA to §HO in `validation/`").And.Contain("A new record takes the next free label: §HP, §HQ and so on; D202;")
                .And.Contain("| §GR, with the text moved from `../current-state.md` and the rows replaced in `../README.md` (the router) on 2026-12-10 UTC at its end"));
            Assert.That(Read("docs", "ai-context", "history", "validation", "gp_v0.6.1.md"), Does.Not.Contain("\n### GU."));
            Assert.That(Read("docs", "ai-context", "decisions.md"), Does.Contain("A new decision takes the next free ID, D202").And.Not.Contain("| D202 |"), "the revalidation takes no decision (since §GV D192 is the last)");
        }

        // ---- record §GR ----

        [Test]
        public void RecordGR_HoldsPr241sCompletion_TheTablesCorrection_TheValidation_AndTheControls()
        {
            string Record_ = Record();
            // PR #241, each identity in full
            foreach (string Identity in new[] { "de0d39616c72314241ca11de526dfb4dd69c888d", "47b4906792122621a9c448d9f6ce3f343f36f41f", "4aba6120dcf260a5dedf813b4ab8ceec7a8cae8c", "313ab418654821fceaa05460d3370cc50e77e853",
                "c62d24f5c3da0efae64b10e022747a1a13d60e20", "facffbb5ee8572a3733547333df2f9f9b0679566", "CI #560 (48601963658,", "16df2347a41301b61216aa4aaa2ad14d07564784", "Release dry run #241 (48601963579,",
                "1ab56323d41a4ee80b1d29682f44f7a78f08c126", "e140b3132da2979d9f9802dab19403af598e4f50", "CI #561 (48606979476," })
            {
                Assert.That(Record_, Does.Contain(Identity), Identity);
            }
            // candidate #240, classified as corrected
            Assert.That(Record_, Does.Contain("the container's receive form **passed**, the Send step **failed** the maintainer's usability review and PT02 onward were **not run**"));
            Assert.That(Record_, Does.Contain("**The revalidation** [V]: ready for separately approved new candidate dispatch.")
                .And.Contain("No new candidate exists or was made; no workflow was dispatched by hand and none was rerun."));
            // the controls: thirty-one, each detected, none committed
            List<string[]> Controls = Rows(Record_, @"RR\d{2}");
            Assert.That(Controls.Select(Row => Row[0]), Is.EqualTo(Numbered("RR", 31)));
            Assert.That(Controls.Select(Row => Row[3]), Is.All.StartWith("detected"));
            Assert.That(Record_, Does.Contain("each mutation restored and the file's SHA-256 checked against the branch's; none was committed"));
            // nothing a session must not keep: no pairing or setup code, no private address
            Assert.That(Regex.IsMatch(Record_, "[A-Z2-9]{4}-[A-Z2-9]{4}-[A-Z2-9]{4}"), Is.False, "no code");
            Assert.That(Regex.Matches(Record_, @"(?<![\d.])(\d{1,3}\.){3}\d{1,3}(?![\d.])").Select(M => M.Value).Distinct(), Is.SubsetOf(new[] { "127.0.0.1", "0.0.0.0" }), "no address but loopback's and the wildcard");
            Assert.That(Claims(Record_), Is.Empty);
            Assert.That(Regex.Matches(Record_, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty);
        }

        [Test]
        public void TheCore_KeepsItsHeadroom_AndRecordGRHoldsTheTextItMovedFirst()
        {
            string[] Core = { Read("CLAUDE.md"), Read("docs", "ai-context", "README.md"), Read("docs", "ai-context", "current-state.md") };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_695), "at least the margin §GQ left (3,695)");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            string Record_ = Record();
            string First = Record_.Split('\n').Single(L => L.StartsWith("**The core's headroom, first** [V]:", StringComparison.Ordinal));
            Assert.That(First, Does.Contain("At `1ab5632` the core was 122,305 characters (`CLAUDE.md` 44,790, the router 49,896, `current-state.md` 27,619): 3,695 below the tests' cap of 126,000, 7,695 below the policy's warning at 130,000 and 17,695 below its limit of 140,000."));
            string After = Record_.Split('\n').Single(L => L.StartsWith("**The core's headroom, after** [V]:", StringComparison.Ordinal));
            // §GR's own figures, as it wrote them at its end (since §GS the core is measured against §GS's after-line instead)
            Assert.That(After, Does.Contain("is 122,218 after it (44,790, 49,954 and 27,474)")
                .And.Contain("3,782 below the tests' cap of 126,000, 7,782 below the policy's warning at 130,000 and 17,782 below its limit of 140,000"));
            // the blocks it moved or replaced are the text it says, each with its line, bytes and SHA-256 as it stood at 1ab5632
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record_), Is.EqualTo(15), "§GR holds twelve blocks of the current state and three rows of the router");
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(12));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(3));
            Assert.That(PublicationTests.MovedGR("Roadmap position: authorized now"), Does.StartWith("- Authorized now (the maintainer's instruction of 2026-12-10 UTC, after candidate #240's personal test): `v0.6.1`'s Send settings by Beam correction alone (D189)"));
            Assert.That(PublicationTests.MovedGR("Roadmap position: steps 1 to 10"), Does.Contain("Phase 1 (PR #84), Phase 2 (PR #86), Phase 3 (PR #87), Phase 4 (PR #88) and Phase 5 (PR #89)"));
            Assert.That(PublicationTests.MovedGR("Open risks: `v0.6.0`"), Does.Contain("PS-16's evidence automated").And.Contain("The restart waits for Beam until the user ends it."));
            // (since §GS some of them name §GS after §GR, and some §GS alone: V061WindowsHarnessTests counts those; since §GU some name
            // a range to §GT and then §GU instead; since §GX some name a range to §GW and then §GX)
            // (since §HI a place it rewrote names §HI alone, and §HI keeps the line it replaced, with the records that line named)
            Assert.That(Regex.Matches(Current() + "\n" + PublicationTests.StateUntilHI() + "\n" + PublicationTests.StateUntilHJ(), @"(Former (text|lines|line)|former text|this line's|The full text): [^\n]*§G[R-Z]\b", Loose).Count, Is.GreaterThanOrEqualTo(10), "each rewritten place names §GR or, since, a later record");
            foreach (string Document in new[] { "v0.6.1-readiness.md", "v0.6.1-candidate-testing.md", "v0.6.1-release-notes-draft.md", "v0.6.1-plan.md" })
            {
                Assert.That(System.Text.Encoding.UTF8.GetByteCount(Read("docs", "ai-context", Document)), Is.LessThan(60_000), Document);
                Assert.That(Read("docs", "ai-context", Document).Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), Document);
            }
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(Read("docs", "ai-context", "history", "validation", "gp_v0.6.1.md")), Is.LessThan(250_000));
        }

        // ---- the rules see what they are for ----

        [TestCase("The site's deployment is complete.", "the site's deployment is complete")]
        [TestCase("Candidate #240 remains the current candidate.", "candidate #240 is current")]
        [TestCase("A new candidate was dispatched on the corrected master.", "a new candidate was dispatched")]
        [TestCase("The tag of `v0.6.1` is authorized.", "a tag or a publication is authorized")]
        [TestCase("`campertron-unraid` is corrected, and the template now has a Beam receive port.", "campertron-unraid is corrected")]
        [TestCase("The Unraid validation passed.", "the Unraid validation passed")]
        [TestCase("Campertron was submitted to Community Applications.", "a Community Applications submission happened")]
        public void TheFalseClaimRules_SeeTheClaimEachIsFor(string Claim, string What)
        {
            Assert.That(Claims("Some text. " + Claim + " More text."), Is.EqualTo(new[] { What }));
            Assert.That(Claims("Nothing happened: no Community Applications submission occurred, nothing is submitted to Community Applications, no new candidate was made, and a new candidate is required. No new candidate is made."), Is.Empty, "the state's own words are not a claim");
        }
    }
}
