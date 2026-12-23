using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // D192 and record §GV, read as files of the repository: the maintainer's instruction to say in the desktop GUI and the web
    // UI what a setting does, not how Campertron implements it or how it worked in older versions; the inventory, the defects
    // and their corrections, what was kept and why, the behavior kept; PR #245's completion (CI #569, Release dry run #243's
    // osx-arm64 job never given a runner and not rerun, the merge and its post-merge CI #570); the negative controls UW01 to
    // UW11; the curated notes' Unraid sentence and their new section; the readiness, the plans and the current state, which
    // authorize the correction alone and no candidate, tag or publication; the routes and labels; and the core's headroom with
    // the text §GV moved out of it first. Read-only; nothing is run, fetched or written. The words themselves are held by
    // CampertronUnitTests.function.Forms.UserWordingTests.
    public class V061WordingTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Multiline;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Record() => PublicationTests.RecordGV();
        private static string Readiness() => Read("docs", "ai-context", "v0.6.1-readiness.md");
        private static string CandidatePlan() => Read("docs", "ai-context", "v0.6.1-candidate-testing.md");
        private static string Plan() => Read("docs", "ai-context", "v0.6.1-plan.md");
        private static string Fragment() => Read(".github", "release-notes", "v0.6.1.md");

        // the record's own words, without the text it quotes from the core
        private static string Stated() => string.Join("\n", Record().Split('\n').Where(L => !L.StartsWith("  >", StringComparison.Ordinal)));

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

        // a bold-led paragraph of §GV, by its label
        private static string Paragraph(string Label)
        {
            Match Found = Regex.Match(Record(), @"(?m)^\*\*" + Regex.Escape(Label) + @"\*\*.*?(?=\n\*\*[A-Z][^\n]*\*\* |\n\n|\z)", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, Label);
            return Found.Value;
        }

        // what no current document, §GV's own words or the notes may claim after D192, each by a rule a test case shows it sees
        internal static readonly (string What, string Pattern)[] FalseClaims =
        {
            ("a tag, a publication or a dispatch is authorized", @"\b(the )?(tag|tagging|publication|release|pre-tag dry run|dispatch|new candidate)( of `?v?0\.6\.1`?)? (is|are|was|has been) (now )?(authorized|approved)\b|\bauthorized (to|for) (tag|publish|release|dispatch)\w*\b|\bAuthorized now[^\n]*\b(the tag|a tag|the publication|a publication|a new candidate's dispatch|the pre-tag dry run)\b(?![^\n]*Not authorized)"),
            ("a new candidate exists", @"(?<!\bno )\bnew candidate (was|has been|is) (now )?(dispatched|created|started|made|running|accepted)\b|\b(dispatched|started|created) (a|the) new candidate\b|\bcandidate #24[3-9]\b"),
            ("a key, a default or a behavior changed", @"\b(a|the|its|their|every|each) (settings? |default )?(key|keys|default|defaults|schema|matching|behaviou?r|rule|rules)( of [^.\n]*)? (was|were|has been|have been) (now )?(changed|renamed|removed|replaced)\b|\b(renamed|removed) (a|the|its) (settings? )?key\b"),
            ("Campertron is listed in Community Applications", @"\bCampertron (is|was|has been) (now )?listed in (Unraid )?Community Applications\b|\b(is|was) (now )?available in (Unraid )?Community Applications\b|\bthe (Community Applications )?listing (exists|is live|was published)\b"),
            ("a person or a screen reader read the new words", @"\b(a person|the maintainer|a screen reader|NVDA|VoiceOver|Orca|JAWS) (has |have )?(read|reviewed|checked|heard) the (new |corrected )?words\b|\bscreen readers? (was|were) (run|used)\b"),
            ("an osx-arm64 smoke test passed for PR #245", @"\b(osx-arm64|macOS arm64)( \(native\))?( native)? smoke test (passed|succeeded|was green)\b|\b(Release )?dry run #243 (passed|succeeded)\b"),
        };

        internal static List<string> Claims(string Text) =>
            FalseClaims.Where(C => Regex.IsMatch(Text, C.Pattern, Loose)).Select(C => C.What).ToList();

        // the same rules for a text written since §GX, where candidate #245 exists (V061Candidate245Tests reads what it may say)
        internal static List<string> ClaimsSinceGX(string Text) => Claims(Text).Where(W => W != "a new candidate exists").ToList();

        private static IEnumerable<(string Name, string Text)> State() => new[]
        {
            ("current-state.md", Current()), ("v0.6.1-plan.md", Part(Plan(), "Where it stands")),
            ("v0.6.1-readiness.md", Part(Readiness(), "The desktop GUI's and the web UI's words and the release state")),
            ("v0.6.1-candidate-testing.md", Part(CandidatePlan(), "After candidate #242") + "\n" + Part(CandidatePlan(), "The gates, in order")),
            ("unraid-ca-plan.md", Part(Read("docs", "ai-context", "unraid-ca-plan.md"), "Where it stands")),
            ("D192", Regex.Match(Read("docs", "ai-context", "history", "decision-log-d181.md"), @"\n### D192\n(.*?)(?=\n### D\d+\n|$)", RegexOptions.Singleline).Groups[1].Value),
            ("§GV", Stated()),
        };

        // ---- D192 ----

        [Test]
        public void D192_IsRecordedIndexedAndRouted_ExtendsD182_AndChangesNoBehavior()
        {
            string Index = Read("docs", "ai-context", "decisions.md");
            string Row = Index.Split('\n').Single(L => L.StartsWith("| D192 |", StringComparison.Ordinal));
            Assert.That(Row, Does.Contain("| D192 | The desktop GUI's and the web UI's words say what a setting does, not how Campertron implements it or how it worked in older versions")
                .And.Contain("a search's Matching is \"Exact match\" or \"Contains\" under Campsite filters").And.Contain("no behavior, key, default or rule changed; §GV")
                .And.Contain("| 2026-12-11 | current (extends D182's PS-06 to the desktop GUI's and the web UI's words) | — |").And.Contain("[D192](history/decision-log-d181.md#d192)"));
            Assert.That(Row.Length, Is.LessThanOrEqualTo(1_000));
            string D182 = Index.Split('\n').Single(L => L.StartsWith("| D182 |", StringComparison.Ordinal));
            Assert.That(D182.Split(" | ")[^3], Is.EqualTo("D192"), "D182 is changed by D192");
            Assert.That(D182.Length, Is.LessThanOrEqualTo(1_000));
            string Log = Read("docs", "ai-context", "history", "decision-log-d181.md");
            string D192 = Regex.Match(Log, @"\n### D192\n(.*?)(?=\n### D\d+\n|$)", RegexOptions.Singleline).Groups[1].Value;
            Assert.That(D192, Does.Contain("(1) **The principle, in the instruction's words:** \"Explain what a setting does, not how Campertron implements it or how it worked in older versions.\"")
                .And.Contain("(2) **The known defect:**").And.Contain("The semantics are unchanged: a file without `filterMatching` matches with Contains")
                .And.Contain("(3) **The other corrections:**").And.Contain("(4) **Kept, with the reason:**").And.Contain("(`SearchPlace`, D138)")
                .And.Contain("(5) **The notes**").And.Contain("(6) **Not changed:**").And.Contain("(7) **Not authorized and not done:**")
                .And.Contain("**Evidence:**").And.Contain("**Stated rationale:**"));
            Assert.That(Regex.Match(Log, @"\n### D191\n(.*?)(?=\n### D192\n)", RegexOptions.Singleline).Groups[1].Value, Does.Not.Contain("D192"), "D191's record is as it was written");
            // the rule, its index line and the GUI's business rules
            Assert.That(Read("docs", "ai-context", "engineering-rules.md"), Does.Contain("  **The desktop GUI's and the web UI's words (D192, record §GV).** What both applications show says what a setting does, not how Campertron implements it or how it worked in older versions"));
            string Er53 = Read("CLAUDE.md").Split('\n').Single(L => L.StartsWith("- ER-53 ", StringComparison.Ordinal));
            Assert.That(Er53, Does.EndWith(" D192: the desktop GUI's and web UI's words name no key, version or internal name (`UserWordingTests`)."));
            Assert.That(Er53.Length, Is.LessThanOrEqualTo(1_000));
            Assert.That(Read("docs", "ai-context", "business-rules-gui.md"), Does.Contain("  Since D192 (record §GV, ER-53) each setting's label names the setting, not its key:"));
            Assert.That(File.Exists(DocumentationTests.Repo("CampertronUnitTests", "function", "Forms", "UserWordingTests.cs")), Is.True, "the words' own tests");
        }

        // ---- record §GV ----

        [Test]
        public void RecordGV_StartsWithTheStartingState_AndPr245sCompletion_NoOsxArm64ResultClaimed()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "gu_v0.6.1.md");
            Assert.That(File_, Does.Contain("\n### GV. The desktop GUI's and the web UI's words (D192): the wording audit, its corrections and the notes' Unraid sentence, with PR #245's completion\n"));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(File_), Is.LessThan(250_000));
            Assert.That(File_.Split('\n').Where(L => L.Length > 1_000), Has.All.StartWith("  > - ER-45 The interactive console (D121):"), "every line at most 1,000 characters but §GU's quoted ER-45 line");
            Assert.That(Paragraph("The instruction"), Does.Contain("\"Explain what a setting does, not how Campertron implements it or how it worked in older versions.\"")
                .And.Contain("\"Matching (filterMatching)\"").And.Contain("Candidate #242 stays historical evidence, superseded for the release (D191)."));
            string Start = Paragraph("The starting state");
            foreach (string Fact in new[] { "`62abeec4ee2a21ae088353bc112c5ea9857641d2` (tree `c197a72b48986b0f323e0968973912a4438f3b85`)", "release 474459389, immutable, 17 assets",
                "`ae86ecf48123bed66cd71b4d1f485e67fd7845cedb331bc152d363e54e4728cb`", "`sha256:5d5dcad211729a990763395a4be3d97fdff3de055fdc3cdf02de4da255e94b58`, no `0.6.1`",
                "`campertron-unraid`'s `main` at `20b2584`", "the stash kept" })
            {
                Assert.That(Start, Does.Contain(Fact), Fact);
            }
            string A = Paragraph("A. PR #245's completion");
            foreach (string Identity in new[] { "`v0.6.1/console-one-current-screen`", "`909ce4c8ff8dd08b85d28c7cdc21f2c23ca08e0c`", "`6dc7838fb1ae253e20b1708ed28c290e73fa9d68`",
                "`9feec8000e6db97deb1bc87c68339d280e1145f7`", "CI #569 (48803428307, `pull_request`, on `9feec80`, attempt 1, 2026-12-11 from 14:32:24 to 14:41:54 UTC)", "150047255274", "150047254739",
                "Release dry run #243 (48803428047, `pull_request`, attempt 1, from 14:32:24 to 15:04:18 UTC) ended as a **failure**.",
                "Its one failed job, 150058188609, \"Smoke test osx-arm64 (native)\", was cancelled without a runner", "the label `macos-26`, no runner name, no step run",
                "\"The job was not acquired by Runner of type hosted even after multiple attempts\"", "Its other 27 jobs passed", "It was not rerun: a rerun needs the maintainer's separate approval.",
                "No osx-arm64 smoke test ran on PR #245's head, and none is claimed", "The dry run is not a required check.",
                "merged on 2026-12-11 at 15:05:02 UTC as `62abeec4ee2a21ae088353bc112c5ea9857641d2`", "tree `c197a72b48986b0f323e0968973912a4438f3b85`, the tested head's tree",
                "CI #570 (48809468066, `push`, on `62abeec`, attempt 1, from 15:05:06 to 15:14:15 UTC)", "150068664655", "150068664029", "Nothing was rerun.", "the stash was kept" })
            {
                Assert.That(A, Does.Contain(Identity), Identity);
            }
            Assert.That(Claims(A), Is.Empty, "no osx-arm64 result and no rerun claimed");
        }

        [Test]
        public void RecordGV_HoldsTheInventory_TheCorrections_WhatWasKept_TheBehaviorKept_AndTheEvidencesLimits()
        {
            Assert.That(Paragraph("B. The inventory"), Does.Contain("7,352 strings with words in 226 files").And.Contain("a version or a former behavior (30 strings), a key in parentheses (40), a settings file's key anywhere (171), an environment variable (8), a settings file's name (109) and a term of Campertron's insides (74)")
                .And.Contain("found 7,351 strings: a version 29, a key in parentheses 16, a key 88, a variable 8, a file's name 102, an internal term 47"));
            string Record_ = Stated();
            foreach (string Kind in new[] { "- **A key in a label**", "- **The matching:**", "- **A version or a former behavior:**", "- **An internal name:**", "- **A key in a sentence:**",
                "- **An action named by its key:**", "- **Implementation detail and length:**", "- **Consistency:**" })
            {
                Assert.That(Record_, Does.Contain(Kind), Kind);
            }
            Assert.That(Record_, Does.Contain("Campsite names always match exactly. Capital letters, spaces and punctuation count either way.\" No version."));
            Assert.That(Paragraph("D. Kept, with the reason"), Does.Contain("\"Enabled (autoRun)\" and \"Not enabled\" (V011-3, D63: the 16 remaining keys in parentheses are all this term)")
                .And.Contain("\"email mode can't start: …\" and \"ntfy mode can't start: …\", the start refusals D182 kept").And.Contain("the interactive console's own words."));
            Assert.That(Paragraph("E. The behavior kept"), Does.Contain("in each of the 34 changed C# and AXAML files the code with its string literals, comments and text attributes removed is the same at `62abeec`")
                .And.Contain("every form's field and value (`remove-password-file`, `remove-token-file`) unchanged").And.Contain("keyboard access key (the labels keep their underscores)"));
            Assert.That(Paragraph("F. The tests"), Does.Contain("The new class `UserWordingTests` (5 tests, `CampertronUnitTests/function/Forms`)").Or.Contain("the new class `UserWordingTests` (5 tests, `CampertronUnitTests/function/Forms`)")
                .And.Contain("27 files of `CampertronUnitTests`, 18 of `CampertronGUITests` and 9 of `CampertronWebTests`"));
            Assert.That(Paragraph("J. The evidence's limits"), Does.Contain("everything above ran on one Linux x64 computer").And.Contain("no screen reader read the new words, and no person has read them yet"));
            Assert.That(Paragraph("Where `v0.6.1` stands"), Does.Contain("Nothing of `v0.6.1` is tagged, released or published; GHCR has no `0.6.1`;")
                .And.Contain("Campertron is not yet listed in Community Applications, and no submission occurred").And.Contain("No workflow was dispatched by hand and none was rerun."));
            Assert.That(Record_, Does.Contain("what happened to this pull request afterwards is owed to the next record (§GW)").And.Contain("to the next record (§GW); Microsoft 365 Copilot's review;"));
            Assert.That(Paragraph("Owed"), Does.Contain("Follow-ups for a later decision, none begun:"));
            Assert.That(Claims(Record_), Is.Empty, "§GV claims nothing the rules refuse");
            // the code commit's own count of changed product files, as the record says it
            Assert.That(Paragraph("C. The defects and their corrections"), Does.Contain("37 product files: 23 of the library, 7 of the desktop GUI, 7 of the web UI"));
        }

        [Test]
        public void TheNegativeControls_AreElevenEachDetectedAndRestored()
        {
            List<string[]> Controls = Rows(Record(), @"UW\d{2}");
            Assert.That(Controls.Select(C => C[0]), Is.EqualTo(Enumerable.Range(1, 11).Select(N => "UW" + N.ToString("00", System.Globalization.CultureInfo.InvariantCulture))));
            Assert.That(Controls.Select(C => C[3]), Has.All.Match(@"^detected: \d+ of \d+ failed, among them `[^`]+`; restored$"));
            Assert.That(Controls.Take(9).Select(C => C[2]), Has.All.EqualTo("`UserWordingTests`"), "the product's controls against the words' tests");
            Assert.That(Controls.Skip(9).Select(C => C[2]), Has.All.Contains("`V061WordingTests`"), "the documents' controls against this class");
            Assert.That(Stated(), Does.Contain("All eleven were detected.").And.Contain("none committed"));
        }

        // ---- the notes and the guides ----

        [Test]
        public void TheNotes_SayCampertronIsNotYetListed_KeepThePortsApart_AndNameTheTwoImprovements()
        {
            string Notes = Fragment();
            Assert.That(Notes, Does.Contain("- **Campertron is not yet listed in Unraid Community Applications.** Until it is available there, you can install the container manually using the [Docker guide](https://github.com/ShaunAnthonyHathaway/Campertron/blob/master/docs/docker.md#unraid), with the web UI's port 8790 and, to receive by Beam, port 8791.")
                .And.Not.Contain("There is no Unraid Community Applications template"));
            Assert.That(Part("\n" + Notes, "What's new in 0.6.1"), Does.Contain("\n### Other improvements\n- **Clearer words in the desktop app and the web UI.** Fields say what they do instead of naming keys from the settings files: for example, a search's **Matching** is now **Exact match** or **Contains**. A search that doesn't set it still uses Contains, and your files and their keys are unchanged.\n- **The interactive console keeps one current screen.**")
                .And.Contain("\n\n### Documentation\n"));
            Assert.That(Regex.Matches(Notes, @"(?m)^### (.+)$").Select(M => M.Groups[1].Value).SkipWhile(H => H != "Other improvements").Take(2), Is.EqualTo(new[] { "Other improvements", "Documentation" }));
            // the notes name no key in parentheses, no decision, no record and no version but 0.6.1's
            Assert.That(Regex.IsMatch(Notes, @"\((filterMatching|outputTo|autoRun: \w+)\)|\bD1\d\d\b|§G[A-Z]"), Is.False);
            byte[] Bytes = File.ReadAllBytes(DocumentationTests.Repo(".github", "release-notes", "v0.6.1.md"));
            string Size = Bytes.Length.ToString("N0", System.Globalization.CultureInfo.InvariantCulture), Hash = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(Bytes));
            Assert.That(Paragraph("H. The notes and the guides"), Does.Contain("is now " + Size + " bytes with the SHA-256 `" + Hash + "`")
                .And.Contain("7,441 bytes, SHA-256 `213fd603ae36ce9b25accf34e0b342feb3cea4aed4d4415ba699bfc68704b54d`, as §GT records it"), "§GV names the fragment's bytes, and §GT's as D190 merged them");
            // (until §HF the guides said Campertron was not yet listed, as the published notes still say; since §HF it is, and they say so)
            Assert.That(Read("docs", "docker.md"), Does.Contain("Campertron is in Unraid's Community Applications ([its listing](https://ca.unraid.net/apps/campertron-0z9097h0yswtsh)): in Unraid's **Apps** tab, search for Campertron and install it."));
            Assert.That(Read("docs", "troubleshooting.md"), Does.Contain("- On Unraid, install Campertron from Community Applications ([Docker guide](docker.md#unraid))."));
            // the draft keeps its text, with a note of what the fragment now says
            string Draft = Read("docs", "ai-context", "v0.6.1-release-notes-draft.md");
            Assert.That(Draft, Does.Contain("**Since D192 (record §GV) the fragment says two things more and one thing more exactly**").And.Contain("The draft below is kept as it was written.")
                .And.Contain("- **There is no Unraid Community Applications template.**"));
            foreach (string Text in new[] { Notes, Read("docs", "docker.md"), Read("docs", "troubleshooting.md"), Read("README.md") })
            {
                Assert.That(Claims(Text), Is.Empty);
            }
        }

        // ---- the readiness, the plans and the current state ----

        [Test]
        public void TheReadinessThePlansAndTheGates_RecordTheWords_AndAuthorizeNoCandidate()
        {
            string Assessment = Readiness();
            Assert.That(Assessment, Does.Contain("**Superseded in part a fifth time** (2026-12-11, D192, record §GV)"));
            // (since §GW TD-89's section is read first: V061BrowserHarnessTests; since §GX candidate #245's before it: V061Candidate245Tests;
            // since §GY TD-90's before that: V061BeamTimingTests; since §GZ TD-90's resolution before that: V061Td90ResolvedTests)
            Assert.That(Regex.Matches(Assessment, @"(?m)^## (.+)$").Select(M => M.Groups[1].Value).Skip(1).Take(7), Is.EqualTo(new[] { "Candidate #245's acceptance and the pre-tag dry run", "TD-90's resolution", "PR #248's post-merge CI and TD-90", "Candidate #245 and the release state", "Release dry run #244 and TD-89", "The desktop GUI's and the web UI's words and the release state", "The console's one current screen and the release state" }));
            string Section = Part(Assessment, "The desktop GUI's and the web UI's words and the release state");
            Assert.That(Section, Does.Contain("It recommends; it authorizes nothing.").And.Contain("No candidate of it exists, and candidate #242 stays superseded for the release.")
                .And.Contain("None is authorized by this assessment or by D192.").And.Contain("That answers G6's question of §GU."));
            Assert.That(Regex.Matches(Assessment, @"\*\*Classification of `([0-9a-f]{7})`: ([^*]+)\.\*\*").Select(M => M.Groups[1].Value).Take(4), Is.EqualTo(new[] { "ca803a2", "9f11240", "789f199", "d04cddc" }), "§GV classified no commit anew; since §GW 789f199 is (TD-89), since §GY 9f11240 (TD-90), since §GZ ca803a2 (TD-90 resolved)");
            List<string[]> Gates = Rows(Part(CandidatePlan(), "The gates, in order"), @"G\d{1,2}");
            Assert.That(Gates.Select(G => G[0]), Is.EqualTo(Enumerable.Range(1, 15).Select(N => "G" + N)));
            // (until §GX G1 §GT's to §GW's pending and G2 again not approved; since §GX candidate #245's: V061Candidate245Tests)
            // (since §GY to §GY's)
            Assert.That(Gates[0][2], Does.Contain("§GT's to §HB's pending"), "G1 (until §GZ to §GY's, until §HA to §GZ's)");
            Assert.That(Gates[1][2], Does.StartWith("**done for candidate #245**"), "G2, a new candidate's dispatch");
            Assert.That(Gates[5][2], Does.StartWith("**written**: `.github/release-notes/v0.6.1.md`").And.EndWith("since D192 it names it and the clearer words, and says that Campertron is not yet listed in Unraid Community Applications (the maintainer's instruction, record §GV)"), "G6");
            Assert.That(Gates[6][2], Does.StartWith("**passed**: Release dry run #246 (48970229747) on `72b4f3d`"), "G7, the pre-tag dry run: until §GX after a new candidate's acceptance; since §GY also TD-90's trigger; since §HA authorized (D193); since §HB passed");
            UnraidMilestoneCompleteTests.G11ToG15Done(Gates.Skip(10).Select(G => G[2]), "G11 to G15 (until §HB G8 to G15; since §HB G8 and G9 done; since §HD G10's site part approved); since §HF each done");
            Assert.That(Part(CandidatePlan(), "After candidate #242"), Does.Contain("Since D192 (record §GV) they name it, by the maintainer's instruction, with the clearer words of the desktop GUI and the web UI; a new candidate is a Release dry run on `master`'s commit after PR #246."));
            string Stands = Part(Plan(), "Where it stands");
            Assert.That(Stands, Does.Contain("- **The desktop GUI's and the web UI's words are corrected** (2026-12-11, D192, §GV; inside step 4)")
                .And.Contain("- **The next step:** Microsoft 365 Copilot's review of the wording correction's report (§GV), then a new candidate's dispatch on `master` after PR #246"));
            Assert.That(Part(Read("docs", "ai-context", "unraid-ca-plan.md"), "Where it stands"), Does.Contain("come only after the corrected image is published. Since §GV the review is also of the wording correction (D192), whose notes say that Campertron is not yet listed in Community Applications."));
            foreach ((string Name, string Text) in State().Where(T => T.Name != "§GV" && T.Name != "D192"))
            {
                Assert.That(Regex.Matches(V061ReadinessTests.WithoutG8(Text), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, Name);
            }
            foreach ((string Name, string Text) in State())
            {
                // (since §HF the Unraid milestone's gates are done: what they made true is not checked here, UnraidMilestoneCompleteTests)
                Assert.That(Name is "§GV" or "D192" ? Claims(Text) : UnraidMilestoneCompleteTests.StillFalse(ClaimsSinceGX(V061ReadinessTests.WithoutG8(Text))), Is.Empty, Name);
            }
        }

        [Test]
        public void TheCurrentState_SaysTheWordingCorrection_AuthorizesItAlone_AndNextANewCandidate()
        {
            string Now = Current();
            // (the top as §GV wrote it, moved unchanged to §GW; since §GW V061BrowserHarnessTests')
            Assert.That(PublicationTests.MovedGW("The top: Last verified"), Does.StartWith("Last verified: 2026-12-11 UTC (after D192's wording correction, §GV; earlier ones: §GU back to §DE; former text: §GV)."));
            // (the top as §GW wrote it, moved unchanged to §GX; since §GX V061Candidate245Tests')
            Assert.That(PublicationTests.MovedGX("The top: Last verified"), Does.StartWith("Last verified: 2026-12-11 UTC (after TD-89's correction, §GW; earlier ones: §GV back to §DE; former text: §GW)."));
            // (the top as §GX wrote it, moved unchanged to §GY; since §GY V061BeamTimingTests')
            Assert.That(PublicationTests.MovedGY("The top: Last verified"), Does.StartWith("Last verified: 2026-12-11 UTC (after candidate #245, §GX; earlier ones: §GW back to §DE; former text: §GX)."));
            // (until §HB, which moved the line at `v0.6.1`'s publication)
            Assert.That(PublicationTests.MovedHB("Repository: `master`"), Does.Contain("its curated notes (§GT, corrected by §GV), D191's console correction (§GU) and D192's wording (§GV)."));
            string Position = Part(Now, "Roadmap position");
            // (the line as §GV wrote it, moved unchanged to §GW; since §GW TD-89's correction is authorized alone: V061BrowserHarnessTests)
            string Authorized = PublicationTests.MovedGW("Roadmap position: authorized now");
            Assert.That(Authorized, Is.EqualTo("- Authorized now (the maintainer's instruction of 2026-12-11 UTC, D192): this wording correction's pull request alone (the desktop GUI's and the web UI's words, the notes' Unraid sentence, its tests, record §GV, the status corrections), with its checks, merge, post-merge check and cleanup; then stop for Microsoft 365 Copilot's review."));
            Assert.That(Regex.IsMatch(Authorized, @"\b(tag|publication|publish\w*|GHCR|dispatch\w*|deploy\w*|rerun|candidate)\b", Loose), Is.False, "the authorized line names the correction only");
            // (the line as it stood until §HA, moved unchanged there; since §HA one dispatch is authorized, V061Candidate245AcceptanceTests)
            string NotAuthorized = PublicationTests.MovedHA("Roadmap position: authorized now").Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            // every item the line held before §GV is still closed
            string Before = PublicationTests.MovedGV("Roadmap position: not authorized");
            Assert.That(Before, Does.StartWith("  Not authorized and not begun: a manual dispatch, another candidate,"));
            foreach (string Closed in new[] { "a manual dispatch", "another candidate", "the pre-tag dry run", "a rerun", "more personal testing", "a tag", "a release", "a publication", "a GHCR tag's move",
                "a site change or deployment", "the README's publication-time edits", "any other change of the curated notes or the product", "a Dockerfile, workflow, release-policy or README change",
                "a change of `campertron-unraid`", "of the Unraid server, of the portal or of the GitHub App", "Validate or Scan", "a submission", "a forum post", "a hosted setting or ruleset", "discovery",
                "a saved receiver", "name resolution", "`v0.7.0` or later work", "an announcement" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            // (until §GX a new candidate and its gates, moved unchanged to §GX; since §GX candidate #245's later gates)
            Assert.That(PublicationTests.MovedGX("Roadmap position: authorized now"), Does.Contain("- Next: this pull request's post-merge CI and Microsoft 365 Copilot's review of its report; then a new candidate and its gates, each with its own approval (`v0.6.1-candidate-testing.md` §After candidate #242, §The gates, in order)."));
            // (from §GX until §HA candidate #245's later gates, moved unchanged to §HA; since §HA the pre-tag dry run, D193)
            Assert.That(PublicationTests.MovedHA("Roadmap position: authorized now"), Does.Contain("- Next: this pull request's post-merge CI and Microsoft 365 Copilot's review of its report; then candidate #245's later gates, each with its own approval (`v0.6.1-candidate-testing.md` §Candidate #245, §The gates, in order)."));
            // (from §HA until §HB, moved unchanged to §HB)
            Assert.That(PublicationTests.MovedHB("Roadmap position: authorized now, not authorized and next"), Does.Contain("- Next: the pre-tag dry run (G7) on this pull request's merge and Microsoft 365 Copilot's review; then the tag (G8) and the later gates, each with its own approval (`v0.6.1-candidate-testing.md` §The gates, in order)."));
            // (until §HF; since §HF Campertron is listed, and the line moved unchanged to §HF)
            Assert.That(PublicationTests.MovedHF("Roadmap position: the Unraid milestone, `v0.6.1` and candidate #245"), Does.Contain("its template repository `ShaunAnthonyHathaway/campertron-unraid` exists (`main` at `20b2584`), but Campertron is not yet listed;"));
            Assert.That(PublicationTests.MovedGX("Release blockers: `v0.6.1`"), Does.Contain("- `v0.6.1`: D191's console defect blocked it and is corrected on `master` by PR #245 (§GU); candidate #242, accepted (D190), holds it and is superseded for the release, so a new candidate is needed."));
            string Changes = PublicationTests.ChangesSinceV060UntilHB();
            Assert.That(Changes, Does.Contain("- **`v0.6.1`'s interactive console: one current screen** (D191; candidate #242 superseded for the release, PR #244's completion; the library, tests and documents): PR #245 (`9feec80`, merged as `62abeec`); §GU.")
                .And.Contain("- **`v0.6.1`'s desktop GUI and web UI words** (D192; the curated notes' Unraid sentence, PR #245's completion; the library, both applications, tests and documents): PR #246 (`b2d3ccf`, merged as `789f199`); §GV.")
                .And.Contain("PR #249's in §GZ; PR #250's in §HA; PR #251's is owed to the next record."), "until §GX PR #247's was owed, until §GY PR #248's, until §GZ PR #249's, until §HA PR #250's (V061RevalidationTests reads the moves)");
            // (until §HI, which added D197's web interface to the line and moved the line it replaced)
            Assert.That(PublicationTests.MovedHI("Open risks: seen on Linux only"), Does.Contain("D167's order, D191's one current screen and D192's words;"));
            // (until §HK, which named D199's smoke test in the line and shortened the macOS runners' line, moving both)
            Assert.That(PublicationTests.MovedHK("Open risks: seen on Linux only"), Does.Contain("D167's order, D191's one current screen, D192's words and D197's and D198's web interface;"));
            Assert.That(PublicationTests.MovedHK("Open risks: hosted macOS arm64 runners"), Does.Contain("and again in PR #245's dry run #243 (§GV)"));
            Assert.That(Part(Now, "Open risks"), Does.Contain("D167's order, D191's one current screen, D192's words and D197's and D198's web interface (elsewhere D199's smoke test only);").And.Contain("was at times never given a runner (§GG, §GV)"));
            // (until §HB, which moved the section at `v0.6.1`'s publication; V061PublicationTests reads it since)
            Assert.That(PublicationTests.StateUntilHB(), Does.Contain("- **`v0.6.0`, Latest and immutable:**").And.Not.Contain("`v0.6.1`, Latest").And.Not.Contain("v0.6.1` is published").And.Not.Contain("Tag `v0.6.1`"));
            Assert.That(Regex.Matches(V061ReadinessTests.WithoutG8(Position), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty);
        }

        // ---- the routes, the labels and the core ----

        [Test]
        public void TheRoutesAndLabels_NameRecordGV_D192_AndTheNextFreeLabels()
        {
            string Router = DocumentationTests.Router();
            // (the rows as §GW wrote them, moved unchanged to §GX; since §GX they name candidate #245 and the ranges end at §GX)
            Assert.That(PublicationTests.MovedGX("The router's authority map: `v0.6.1`"), Does.Contain("candidate #242's acceptance and its curated notes (D190), D191, D192, TD-89; its evidence: records §GM to §GW |"));
            Assert.That(PublicationTests.MovedGX("The router's task routing: `v0.6.1`"), Does.Contain("candidate #242; D191; D192; TD-89) |").And.Contain("records §GM to §GW (each named in `v0.6.1-plan.md` §Where it stands)"));
            // (the rows as §GX wrote them, moved unchanged to §GY; since §GY they name TD-90 and the ranges end at §GY)
            Assert.That(PublicationTests.MovedGY("The router's authority map: `v0.6.1`"), Does.Contain("candidate #242's acceptance and its curated notes (D190), D191, D192, TD-89, candidate #245; its evidence: records §GM to §GX |"));
            Assert.That(PublicationTests.MovedGY("The router's task routing: `v0.6.1`"), Does.Contain("candidate #242; D191; D192; TD-89; candidate #245) |").And.Contain("records §GM to §GX (each named in `v0.6.1-plan.md` §Where it stands)"));
            // (the rows as §GY wrote them, moved unchanged to §GZ; since §GZ the ranges end at §GZ and the release operation names it)
            Assert.That(PublicationTests.MovedGZ("The router's authority map: `v0.6.1`"), Does.Contain("candidate #242's acceptance and its curated notes (D190), D191, D192, TD-89, candidate #245, TD-90; its evidence: records §GM to §GY |"));
            Assert.That(PublicationTests.MovedGZ("The router's task routing: `v0.6.1`"), Does.Contain("records §GM to §GY (each named in `v0.6.1-plan.md` §Where it stands)"));
            Assert.That(PublicationTests.MovedHA("The router's authority map: `v0.6.1`"), Does.Contain("candidate #242's acceptance and its curated notes (D190), D191, D192, TD-89, candidate #245, TD-90; its evidence: records §GM to §GZ |"), "until §HA");
            Assert.That(PublicationTests.MovedHA("The router's task routing: `v0.6.1`"), Does.Contain("records §GM to §GZ (each named in `v0.6.1-plan.md` §Where it stands); decisions D148, D150, D151, D154, D184, D187 to D192;"), "until §HA");
            // (the two rows of v0.6.1 until §HO, which moved them)
            Assert.That(PublicationTests.MovedHO("The router's authority map: `v0.6.1`"), Does.Contain("candidate #242's acceptance and its curated notes (D190), D191, D192, TD-89, candidate #245, TD-90, D193, the pre-tag dry run #246, the tag and the publication, the README's and the site's edits after it and the site's deployment; its evidence: records §GM to §HE |"));
            Assert.That(PublicationTests.MovedHO("The router's route: `v0.6.1`"), Does.Contain("candidate #242; D191; D192; TD-89; candidate #245; TD-90; published) |")
                .And.Contain("records §GM to §HB (each named in `v0.6.1-plan.md` §Where it stands); decisions D148, D150, D151, D154, D184, D187 to D193;"));
            Assert.That(Router, Does.Contain("`decisions.md` (the index of D1 to D210 and R1 to R8;")
                .And.Contain("New records take the next free label: decisions D211, technical debt TD-101, open questions #69, validation records §IL, §IM and so on (in `history/validation/ih_v0.7.1.md`, started when `ia_v0.7.1.md` passed"));
            // (from §HB until §HM the release operation's route named these records, moved unchanged to §HM; since §HM they are its earlier ones)
            Assert.That(PublicationTests.MovedHM("The router's routes: release notes and release operation"), Does.Contain("records §GT (D190), §GU (D191), §GV (D192), §GW (TD-89), §GX (candidate #245), §GY, §GZ (TD-90), §HA (D193), §HB (the pre-tag dry run #246, the tag and the publication);"));
            string History = Read("docs", "ai-context", "history", "README.md");
            Assert.That(History, Does.Contain("§BA to §IK in `validation/`").And.Contain("decisions D1 to D210 and recommendations R1 to R8").And.Contain("A new record takes the next free label: §IL, §IM and so on; D211; R9; TD-101;")
                .And.Contain("| §GV, with the text moved from `../current-state.md` and `../README.md` (the router) and the `CLAUDE.md` line it replaced"));
            Assert.That(Read("docs", "ai-context", "history", "validation", "gu_v0.6.1.md"), Does.Not.Contain("\n### HB."), "since §GW §GX was next; since §GX §GY; since §GY §GZ; since §GZ §HA is");
            string Index = Read("docs", "ai-context", "decisions.md");
            Assert.That(Index, Does.Contain("the current index of the decisions D1 to D210 and").And.Contain("A new decision takes the next free ID, D211").And.Not.Contain("| D211 |"));
            Assert.That(Read("docs", "ai-context", "maintainer-procedures.md"), Does.Contain("with the next free label, §IL or later"), "since §GX");
        }

        [Test]
        public void TheCore_KeepsItsHeadroom_AndRecordGVHoldsTheTextItMovedFirst()
        {
            string[] Core = { Read("CLAUDE.md"), Read("docs", "ai-context", "README.md"), Read("docs", "ai-context", "current-state.md") };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_850), "at least the margin §GS left (3,850)");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            string Record_ = Record();
            string First = Record_.Split('\n').Single(L => L.StartsWith("**The core's headroom, first** [V]:", StringComparison.Ordinal));
            Assert.That(First, Does.Contain("At `62abeec` the core was 122,084 characters (`CLAUDE.md` 44,812, the router 49,967, `current-state.md` 27,305): 3,916 below the tests' cap of 126,000."));
            string After = Record_.Split('\n').Single(L => L.StartsWith("**The core's headroom, after** [V]:", StringComparison.Ordinal));
            // the core as §GV left it at `789f199`; since §GW the core's own numbers are V061BrowserHarnessTests'
            Assert.That(After, Does.Contain("is 122,093 after it (44,915, 49,991 and 27,187): 3,907 below the tests' cap of 126,000, 7,907 below the policy's warning at 130,000 and 17,907 below its limit of 140,000"));
            // the blocks it moved first are the text it says, each with its line, bytes and SHA-256 as it stood at 62abeec
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record_), Is.EqualTo(21), "§GV holds fifteen blocks of the current state, five rows of the router and one line of CLAUDE.md");
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(15));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(5));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./\.\./CLAUDE\.md`\*\* \(").Count, Is.EqualTo(1));
            Assert.That(PublicationTests.MovedGV("The invariant index: ER-53"), Does.StartWith("- ER-53 Parity Sync's settings, words and console lists (D182):").And.Not.Contain("D192"));
            Assert.That(PublicationTests.MovedGV("Repository: the validation baseline"), Does.StartWith("- The .NET validation baseline since §GU: 7,739 tests (5,902 unit, 880 GUI, 957 web;"));
            Assert.That(PublicationTests.MovedGV("Open risks: hosted macOS arm64 runners"), Does.Contain("was three times never given a runner on 2026-12-08; only the maintainer's approved failed-job reruns completed it."));
            Assert.That(Regex.Matches(Current(), @"(Former (text|lines|line)|former text|The full text|the full list|this line's former text): [^\n]*§(G[V-Z]|H[A-Z])\b", Loose).Count, Is.GreaterThanOrEqualTo(10), "each rewritten place names §GV or, since, a later record (since §HF also one of §HA and after)");
            foreach (string Document in new[] { "v0.6.1-readiness.md", "v0.6.1-candidate-testing.md", "v0.6.1-plan.md", "unraid-ca-plan.md", "v0.6.1-release-notes-draft.md", "decisions.md", "engineering-rules.md", "business-rules-gui.md", "business-rules-settings.md" })
            {
                Assert.That(Read("docs", "ai-context", Document).Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), Document);
            }
        }

        // ---- the rules see what they are for ----

        [TestCase("The tag is authorized.", "a tag, a publication or a dispatch is authorized")]
        [TestCase("- Authorized now (D192): this correction and the tag `v0.6.1`, then stop.", "a tag, a publication or a dispatch is authorized")]
        [TestCase("Candidate #243 passed its validation.", "a new candidate exists")]
        [TestCase("The default matching was changed to Exact.", "a key, a default or a behavior changed")]
        [TestCase("The correction renamed the settings key filterMatching.", "a key, a default or a behavior changed")]
        [TestCase("Campertron is now listed in Unraid Community Applications.", "Campertron is listed in Community Applications")]
        [TestCase("A screen reader read the new words.", "a person or a screen reader read the new words")]
        [TestCase("Release dry run #243 passed.", "an osx-arm64 smoke test passed for PR #245")]
        [TestCase("The osx-arm64 smoke test passed.", "an osx-arm64 smoke test passed for PR #245")]
        public void TheRules_SeeWhatTheyAreFor(string Sentence, string What)
        {
            Assert.That(Claims(Sentence), Does.Contain(What));
        }

        [TestCase("No behavior, key, default, rule, validation or workflow changed; a file without `filterMatching` still matches with Contains.")]
        [TestCase("Campertron is not yet listed in Unraid Community Applications. Until it is available there, you can install the container manually.")]
        [TestCase("No osx-arm64 smoke test ran on PR #245's head, and none is claimed.")]
        [TestCase("No person and no screen reader has read the new words.")]
        [TestCase("None is authorized by this assessment or by D192.")]
        [TestCase("  Not authorized and not begun: a manual dispatch, another candidate, the pre-tag dry run, a rerun, a tag, a release, a publication.")]
        public void TheRules_LetWhatTheRecordsTrulySayPass(string Sentence)
        {
            Assert.That(Claims(Sentence), Is.Empty);
        }
    }
}
