using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §HO and v0.7.0's curated notes (G6, D201), read as files of the repository: PR #264's checks, merge and cleanup; the
    // fragment .github/release-notes/v0.7.0.md, in the curated format, which is the validated draft's text with exactly two
    // changes; the maintainer's sentence on testing, exactly and once, with no other claim of a person's test; what the notes must
    // cover and must not claim; D201, which authorizes no later gate; G7 next, not approved and not begun; the published state,
    // unchanged; the current documents, the routes, the labels and the core, with the blocks §HO moved out of it first. Read-only;
    // nothing is run, fetched or written.
    public class V070CuratedNotesTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Multiline;

        private const string FragmentHash = "29c3f1832d5a60b386800338521642512106d0293e333ce3d6ab4cc227da1604";
        private const string DraftHash = "626c536ed5ba41692bce18cc371345a3d54ab05b46b971db07a8d0e12dd8fc73";
        private const string Merge = "9740232f6f66821b635ee86a7d82eb4c852bafe2";

        // the sentence the maintainer approved, in the instruction's words
        internal const string Approved = "The release candidate passed automated validation and independent testing by the project maintainer.";
        private const string DraftPoint = "- The local network's choice was tested on Linux only, in isolated test networks. No automated check opened a browser or met a firewall.";
        private const string FragmentPoint = "- The automated tests of the local network's choice ran on Linux only, in isolated test networks. No automated check opened a browser or met a firewall.";

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Notes() => Read(".github", "release-notes", "v0.7.0.md");
        private static string CandidatePlan() => Read("docs", "ai-context", "v0.7.0-candidate-testing.md");
        private static string Assessment() => Read("docs", "ai-context", "v0.7.0-readiness.md");
        private static string Plan() => Read("docs", "ai-context", "v0.7.0-plan.md");
        private static string Draft() => Read("docs", "ai-context", "v0.7.0-release-notes-draft.md");
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Record() => PublicationTests.RecordHO();
        private static string File_() => Read("docs", "ai-context", "history", "validation", "hi_v0.7.0.md");

        // §HO without the blocks it moved out of the core, which keep the former text as it was
        private static string Written()
        {
            string Record_ = Record();
            int Moved = Record_.IndexOf("**The text moved from the core**", StringComparison.Ordinal);
            Assert.That(Moved, Is.GreaterThan(0));
            return Record_[..Moved];
        }

        // a paragraph of §HO from its bold lead to the next bold lead at a line's start
        private static string Paragraph(string Lead)
        {
            string Written_ = Written();
            int Start = Written_.IndexOf("\n" + Lead, StringComparison.Ordinal);
            Assert.That(Start, Is.GreaterThan(0), Lead);
            Match Next = Regex.Match(Written_[(Start + 1)..], @"\n\*\*[^\n]*\*\*");
            return Next.Success ? Written_[(Start + 1)..(Start + 1 + Next.Index)] : Written_[(Start + 1)..];
        }

        private static string Part(string Document, string Heading, string Level = "## ")
        {
            Match Found_ = Regex.Match(Document + "\n" + Level, "\n" + Regex.Escape(Level + Heading) + "\n(.*?)(?=\n" + Regex.Escape(Level) + ")", RegexOptions.Singleline);
            Assert.That(Found_.Success, Is.True, "the section \"" + Heading + "\" exists");
            return Found_.Groups[1].Value;
        }

        private static List<string[]> Rows(string Text, string FirstCell) =>
            Regex.Matches(Text, @"^\| *(" + FirstCell + @") *\|([^\n]*)\|[ \t]*$", RegexOptions.Multiline)
                .Select(M => new[] { M.Groups[1].Value.Trim() }.Concat(M.Groups[2].Value.Split('|').Select(C => C.Trim())).ToArray()).ToList();

        // the draft's proposed fragment: the text between its two marker lines
        private static string DraftFragment()
        {
            Match Found_ = Regex.Match(Draft(), "<!-- fragment:start -->\n(.*?)<!-- fragment:end -->", RegexOptions.Singleline);
            Assert.That(Found_.Success, Is.True, "the draft has its two marker lines");
            return Found_.Groups[1].Value;
        }

        private static string Sha256(byte[] Bytes) => Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(Bytes));
        private static string Sha256(string Text) => Sha256(System.Text.Encoding.UTF8.GetBytes(Text));

        private static string D201()
        {
            string Log = Read("docs", "ai-context", "history", "decision-log-d181.md");
            return Log[Log.IndexOf("\n### D201\n", StringComparison.Ordinal)..];
        }

        // what the notes must not say of a person's tests: anything but the approved sentence, which is taken out first. Who tested
        // (the maintainer, a person, a user, "we", "by hand") or what was tried (the candidate on a platform, in a browser)
        private const string TestingClaims =
            @"\b(maintainer|Shaun|a person|people|testers?|users?|we|someone)\b[^.\n]{0,40}\b(tested|tried|verified|checked|confirmed)\b" +
            @"|\b(tested|tried|verified|checked|confirmed) (by hand|manually|by (the |a )?(maintainer|person|users?|testers?))\b" +
            @"|\b(personal|manual|independent|hands-on) (tests?|testing)\b" +
            @"|\bcandidate\b[^.\n]{0,80}\b(on|with|in) (Windows|macOS|Linux|Docker|Unraid|Chrome|Firefox|Edge|Safari|a browser)\b";

        internal static List<string> OtherTestingClaims(string Text) =>
            Regex.Matches(Text.Replace(Approved, ""), TestingClaims, Loose).Select(M => M.Value).ToList();

        // what no document may say of the next gate, G7: that it is approved, begun or done. V061ReadinessTests.GrantsOrClaims knows
        // the dispatch, the tag, the release and the publication, not the pre-tag dry run by its name
        private const string NextGateClaims =
            @"\b(pre-tag dry run|G7)\b[^.;|\n]{0,40}\b(is|was|has been) (now |also )?(authorized|approved|dispatched|done|passed|begun|complete|run)\b|\bG7 has begun\b" +
            @"|\*\*Done:\*\* the pre-tag dry run\b";

        internal static List<string> GateClaims(string Text) => Regex.Matches(Text, NextGateClaims, Loose).Select(M => M.Value).ToList();

        // ---- the rules the tests use ----

        [TestCase("The pre-tag dry run is authorized.")]
        [TestCase("The pre-tag dry run (G7) has been dispatched.")]
        [TestCase("G7 has begun.")]
        [TestCase("- **Done:** the pre-tag dry run (G7).")]
        public void AClaimOfTheNextGate_IsSeen(string Sentence)
        {
            Assert.That(GateClaims(Sentence), Is.Not.Empty);
        }

        [TestCase("Not authorized by it, and not done: the pre-tag dry run (G7), a dispatch, a rerun.")]
        [TestCase("The pre-tag dry run (G7) is next, with its own approval; G7 has not begun.")]
        public void WhatIsNext_IsNoClaimOfIt(string Sentence)
        {
            Assert.That(GateClaims(Sentence), Is.Empty);
        }

        [TestCase("The maintainer tested the web interface on Windows.")]
        [TestCase("It was tested by hand on three computers.")]
        [TestCase("The release candidate passed on Unraid and in Docker.")]
        [TestCase("Independent testing covered the local network.")]
        public void AnotherClaimOfAPersonsTest_IsSeen(string Sentence)
        {
            Assert.That(OtherTestingClaims(Sentence), Is.Not.Empty);
        }

        [TestCase(Approved)]
        [TestCase("On each platform the table names as tested, the desktop app's own check now also starts its web interface on this computer.")]
        public void TheApprovedSentence_AndTheAutomatedChecks_AreNoOtherClaim(string Sentence)
        {
            Assert.That(OtherTestingClaims(Sentence), Is.Empty);
        }

        // ---- the record ----

        [Test]
        public void RecordHO_FollowsHN_InItsFile_WithItsLabel_AndHasNoPlaceholderOrPrivateValue()
        {
            string File = File_();
            Assert.That(Regex.Matches(File, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "HI", "HJ", "HK", "HL", "HM", "HN", "HO", "HP" }), "§HO follows §HN in its file");
            Assert.That(File, Does.Contain("\n### HO. PR #264's completion, and `v0.7.0`'s curated notes (G6, D201)\n"));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(File), Is.LessThan(250_000));
            Assert.That(File.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_004), "no line over 1,000 characters but a quoted core line's");
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "§HO's own lines");
            Assert.That(Record(), Does.Not.Contain("TBM-").And.Not.Contain("PENDING").And.Not.Contain("INTERIM"), "every placeholder filled");
            List<string> Controls = Regex.Matches(Record(), @"(?m)^\| (WO\d{2}) \| [^|\n]+ \| [^|\n]+ \|$").Select(M => M.Groups[1].Value).ToList();
            Assert.That(Controls, Is.EqualTo(Enumerable.Range(1, Controls.Count).Select(I => $"WO{I:00}")).And.Count.GreaterThanOrEqualTo(12));
            Assert.That(Regex.Matches(Record(), @"(?m)^\| WO\d{2} \| [^|\n]+ \| [1-9]\d* failed: `").Count, Is.EqualTo(Controls.Count), "each seen");
            Assert.That(Paragraph("**The negative controls** [V]"), Does.Contain($"(WO01 to WO{Controls.Count:00};"));
            Assert.That(Read("docs", "ai-context", "history", "README.md"), Does.Contain($"the negative controls WO01 to WO{Controls.Count:00};")
                .And.Contain("| §HO, with the text moved from `../current-state.md`, `../README.md` (the router) and `../../../CLAUDE.md` on 2026-12-15 UTC"));
            // no private value: no address but loopback's own, no e-mail address, no home folder, no code
            Assert.That(Regex.Matches(Record(), @"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").Select(M => M.Value).Where(V => V != "127.0.0.1"), Is.Empty);
            Assert.That(Regex.IsMatch(Record(), @"[\w.+-]+@[\w-]+\.[a-z]{2,}"), Is.False, "no e-mail address");
            Assert.That(Record(), Does.Not.Contain("/home/"));
            Assert.That(Regex.IsMatch(Record(), @"\b[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{4}\b"), Is.False, "no setup or pairing code");
            // nothing it claims beyond what happened
            Assert.That(V070PlanTests.Claims(Written()).Concat(GateClaims(Written())), Is.Empty);
            Assert.That(Regex.Matches(Written(), V070Candidate253Tests.PersonalClaims, Loose).Select(M => M.Value), Is.Empty);
            Assert.That(V061PublicationTests.Claims(Written()), Does.Not.Contain("an announcement happened").And.Not.Contain("a person tested the published release")
                .And.Not.Contain("something was rerun or recovered").And.Not.Contain("a submission happened"));
            Assert.That(Paragraph("**The approvals** [V]"), Does.Contain("\"Shaun has explicitly approved G6.\" \"Microsoft 365 Copilot has reviewed and accepted G5.\" \"You are authorized to complete G6 autonomously.\" \"Do not begin G7.\"")
                .And.Contain("(\"Shaun explicitly approves including this sentence\"), with: \"Do not invent individual testing scenarios.\"")
                .And.Contain("Not authorized by it, and not done: the pre-tag dry run (G7), a dispatch, a rerun, another candidate, the tag, a release, a publication,"));
        }

        [Test]
        public void PR264sChecks_MergeAndCleanup_AreRecorded_AndHNsCountsCorrectedBesideIt()
        {
            Assert.That(Paragraph("**PR #264's checks and merge** [V]"), Does.Contain("PR #264 (branch `v0.7.0/candidate-253-acceptance-records`, base `8f87d802f054a93a5ec486a535e74a6f942ff887`, opened on 2026-12-15 at 02:01:21 UTC;")
                .And.Contain("`e13d9556007df74de14c4d9fd58d3614e238b873` (the documents), `b6a79f19457f1ed75e4d4b365e362d95fffc0d44` (the tests) and `ab7307c8dfa872a14d6f3427abe40fcefe56f83f` (the records, the head)")
                .And.Contain("CI #609 (49443230013, `pull_request`, attempt 1, 02:01:25 to 02:13:56 UTC) ran on the tested merge `f48ee03b8ed0e28a0d6fca661e3691b12bec5726`")
                .And.Contain("\"Total 1986: passed 1923, failed 0, not executed 0\"")
                .And.Contain("`CampertronUnitTests` 6,226 passed and 44 skipped of 6,270, `CampertronGUITests` 946 of 946, `CampertronWebTests` 1,005 passed and 6 skipped of 1,011")
                .And.Contain("It was merged on 2026-12-15 at 02:14:25 UTC as `" + Merge + "` (parents `8f87d80` and `ab7307c`)")
                .And.Contain("the tested merge's and the head's exactly (`5941477b9b4d0a14033e7bb1dcbb02282aa9bd24`)")
                .And.Contain("Post-merge CI #610 (49445072705, `push`, attempt 1, 02:14:29 to 02:25:53 UTC) passed in both jobs")
                .And.Contain("candidate #253's acceptance (D200, G5) is complete."));
            Assert.That(Paragraph("**The cleanup** [V]"), Does.Contain("the branch `v0.7.0/candidate-253-acceptance-records`, which held no commit `master` lacked").And.Contain("the one stash of 2026-11-28 was kept"));
            // §HN said its merge was owed to the next record: this one
            Assert.That(PublicationTests.MovedHO("§Changes on `master` since `v0.6.1`: the merges"), Does.Contain("PR #264's is owed to the next record."));
            // the two corrections, beside §HN, whose words stay
            string Corrections = Paragraph("**Two corrections of §HN** [V]");
            Assert.That(Corrections, Does.Contain("It counted the lines of `git ls-remote --tags`").And.Contain("The repository has 19 tags, the same then and now."));
            Assert.That(PublicationTests.RecordHN(), Does.Contain("(36 tags in all)"), "§HN is not rewritten");
            string Coverage = Read("docs", "ai-context", "test-coverage.md");
            int HM = Coverage.IndexOf("\n`v0.7.0`'s readiness (§HM,", StringComparison.Ordinal), Lists = Coverage.IndexOf("after §HM's move of text out of the core", StringComparison.Ordinal),
                HN = Coverage.IndexOf("\n`v0.7.0`'s candidate #253 and its acceptance (§HN,", StringComparison.Ordinal), ListsHN = Coverage.IndexOf("after §HN's move of text out of the core", StringComparison.Ordinal),
                HO = Coverage.IndexOf("\n`v0.7.0`'s curated notes (§HO,", StringComparison.Ordinal);
            Assert.That(new[] { HM, Lists, HN, ListsHN, HO }, Is.Ordered.Ascending.And.All.GreaterThan(0), "each record's counts with its own lists, in order");
        }

        // ---- the fragment ----

        [Test]
        public void TheFragment_Exists_InTheCuratedFormat_AsEr25sFifthRecordedException()
        {
            byte[] Bytes = File.ReadAllBytes(DocumentationTests.Repo(".github", "release-notes", "v0.7.0.md"));
            Assert.That(Bytes.Length, Is.EqualTo(5_935));
            Assert.That(Sha256(Bytes), Is.EqualTo(FragmentHash), "the bytes D201 names; a change before the tag is its own pull request, with its record");
            Assert.That(Bytes.Take(3), Is.Not.EqualTo(new byte[] { 0xEF, 0xBB, 0xBF }), "no byte-order mark");
            string Text = System.Text.Encoding.UTF8.GetString(Bytes);
            Assert.That(Text, Does.StartWith("## What's new in 0.7.0\n").And.EndWith(".\n").And.Not.EndWith("\n\n").And.Not.Contain("\r"));
            Assert.That(Regex.Matches(Text, @"(?m)^## (.+)$").Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "What's new in 0.7.0", "How this version was checked", "Known limitations", "Questions and problems" }));
            // only curated sections: no generated one, no status line, no archive name of this version
            Assert.That(Regex.IsMatch(Text, @"(?m)^#{1,3} (Downloads|Compatibility|Docker|Verify your download)\b"), Is.False);
            Assert.That(Text, Does.Not.Contain("campertron-console-0.7.0").And.Not.Contain("campertron-gui-0.7.0").And.Not.Contain("Pre-release version").And.Not.Contain("SHA256SUMS"));
            Assert.That(Read("docs", "ai-context", "engineering-rules.md"), Does.Contain("- A fifth recorded exception (D201, §HO): `v0.7.0`'s fragment was merged by G6's records pull request")
                .And.Contain("the rule is unchanged for later versions."));
            Assert.That(Read("CLAUDE.md"), Does.Contain("`v0.6.1`'s by D190's; `v0.7.0`'s by D201's; `v0.7.1`'s by D210's; `v0.7.2`'s by D216's); never edit a published body"));
            foreach (string Place in new[] { Paragraph("**The fragment** [V]"), D201(), Part(Assessment(), "The curated notes (G6)") })
            {
                Assert.That(Place, Does.Contain("5,935 bytes, SHA-256 `" + FragmentHash + "`"));
            }
        }

        [Test]
        public void TheFragment_IsTheValidatedDraftsText_WithExactlyTheTwoRecordedChanges()
        {
            string Draft_ = DraftFragment();
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(Draft_), Is.EqualTo(5_816));
            Assert.That(Sha256(Draft_), Is.EqualTo(DraftHash), "the draft stays as §HM composed it");
            Assert.That(Regex.Matches(Draft_, Regex.Escape(DraftPoint)).Count, Is.EqualTo(1));
            Assert.That(Draft_, Does.Not.Contain(Approved));
            // the draft with the two changes is the fragment, byte for byte
            Assert.That(Draft_.Replace(DraftPoint + "\n", FragmentPoint + "\n- " + Approved + "\n", StringComparison.Ordinal), Is.EqualTo(Notes()));
            Assert.That(Part("\n" + Notes(), "How this version was checked"), Does.Contain(FragmentPoint + "\n- " + Approved + "\n"), "both in this section");
            // the record, the readiness and the draft's head name the two
            foreach (string Place in new[] { Paragraph("**The fragment** [V]"), Part(Assessment(), "The curated notes (G6)") })
            {
                Assert.That(Place, Does.Contain("\"The local network's choice was tested on Linux only, in isolated test networks.\"").And.Contain("\"The automated tests of the local network's choice ran on Linux only, in isolated test networks.\"").And.Contain("\"" + Approved + "\""));
            }
            Assert.That(Draft(), Does.Contain("**Since D201 (record §HO) the fragment exists:** `.github/release-notes/v0.7.0.md` is the text between the marker lines below with two changes, both in \"How this version was checked\"")
                .And.Contain("The fragment, not this draft, is what the release publishes;"));
        }

        [Test]
        public void TheMaintainersSentence_IsTheApprovedOne_ExactlyAndOnce_AndNoOtherClaimOfAPersonsTestIsMade()
        {
            string Notes_ = Notes();
            Assert.That(Regex.Matches(Notes_, Regex.Escape(Approved)).Count, Is.EqualTo(1));
            Assert.That(Notes_, Does.Contain("\n- " + Approved + "\n"), "a point of its own");
            Assert.That(OtherTestingClaims(Notes_), Is.Empty);
            Assert.That(V070ReadinessTests.NotesClaims(Notes_), Is.Empty);
            Assert.That(Regex.Matches(Notes_, V070Candidate253Tests.PersonalClaims, Loose).Select(M => M.Value), Is.Empty);
            // what it rests on is recorded: G3's and G4's results for candidate #253
            Assert.That(Paragraph("**The sentence on testing** [V]"), Does.Contain("the instruction's words exactly, once.").And.Contain("the fragment claims none for the maintainer.")
                .And.Contain("candidate #253's automated validation, CW01 to CW12, and the maintainer's personal tests, as they reported them (§HN, D200)."));
            Assert.That(D201(), Does.Contain("\"" + Approved + "\"").And.Contain("It names no platform, computer, browser, scenario or combination of features, and none is claimed for the candidate (D200)."));
            Assert.That(PublicationTests.RecordHN(), Does.Contain("G4 is recorded as passed, as the maintainer reported it; it was not waived (D179)."));
        }

        [Test]
        public void TheFragment_CoversTheDesktopManagedWebInterface_AndEveryDistribution()
        {
            string Notes_ = Notes();
            foreach (string Point in new[] {
                "The desktop app can now run Campertron's web UI itself, so you can use the web UI in a browser without starting `CampertronConsole --web`.",
                "**Settings > System > Web interface:** select **Start**, and your default browser opens the web UI.", "and **Stop** stops it.",
                "**On this computer only, by default:**", "**Local network** lets browsers on other devices reach the web UI at one address of this computer that you choose. It never listens on every address.",
                "The choice is for that start only and is never saved: the next start is on this computer only again.",
                "The browser asks for the web UI's password, as it does wherever the web UI runs. While no password is set, the card shows a one-time setup code",
                "The web UI's **Monitoring** page shows and controls the desktop app's own Monitoring.", "**Closing the app stops the web UI.**",
                "While the web interface is on, Campertron doesn't restart by itself after a refresh of the campground data",
                "`CampertronConsole --web`, the console and the container image work as before.", "On Unraid the container works as before",
                "the downloads and both container images are started as the table under \"Downloads\" below shows." })
            {
                Assert.That(Notes_, Does.Contain(Point), Point);
            }
            Assert.That(Regex.IsMatch(Notes_, @"\b(GUI|desktop)[- ]only\b|\bonly the desktop app\b", Loose), Is.False, "not a release of the desktop app alone");
            // each link into the guides leads to a heading that exists
            List<Match> Links = Regex.Matches(Notes_, @"https://github\.com/ShaunAnthonyHathaway/Campertron/blob/master/(docs/[a-z-]+\.md)#([a-z0-9-]+)").ToList();
            Assert.That(Links, Has.Count.EqualTo(3));
            foreach (Match Link in Links)
            {
                IEnumerable<string> Anchors = Regex.Matches(Read(Link.Groups[1].Value.Split('/')), @"(?m)^#+ (.+)$")
                    .Select(H => Regex.Replace(H.Groups[1].Value.Trim().ToLowerInvariant(), @"[^\w\- ]", "").Replace(' ', '-'));
                Assert.That(Anchors, Does.Contain(Link.Groups[2].Value), Link.Value);
            }
        }

        [Test]
        public void TheFragment_SaysNothingIsPublished_NamesNothingInternal_AndNoLaterVersionsWork()
        {
            string Notes_ = Notes();
            Assert.That(Regex.IsMatch(Notes_, @"\b(Gotify|Apprise|Discord|Telegram|Pushover|webhooks?|notification providers?|installer)\b", Loose), Is.False, "nothing of a later version");
            Assert.That(Regex.IsMatch(Notes_, @"\b(D\d{2,3}|TD-\d+|ER-\d+|G[1-9]|CW\d\d|PR #\d+|#253|dry run|dryrun|candidate #\d+)\b|§", Loose), Is.False, "nothing internal");
            Assert.That(Regex.IsMatch(Notes_, @"\b(Copilot|Shaun)\b(?!AnthonyHathaway)", Loose), Is.False, "no name of a person or reviewer");
            Assert.That(Notes_, Does.Contain("Before publishing, the downloads and both container images are started"), "of the release's run, not a claim of a publication");
            // it is validated with the policy's own functions, which this pull request leaves as they are
            string Validation = Paragraph("**The release policy's validation** [V]");
            Assert.That(Validation, Does.Contain("`validate_curated_fragment` accepts the fragment; `check_curated_notes_dir` accepts the folder, 12 fragments;")
                .And.Contain("11,814 bytes, SHA-256 `667ff33d0f3cdc7aded9b8e56dd687b34fa6d6d6d49859a3573321d8594d8a99`, and `validate_notes` accepts it;")
                .And.Contain("This is a local composition, not a release run's"));
            string Policy = Read(".github", "release-policy", "release-policy.sh");
            foreach (string Function in new[] { "validate_curated_fragment()", "check_curated_notes_dir()", "assemble_release_notes()", "validate_notes()" })
            {
                Assert.That(Policy, Does.Contain("\n" + Function), Function);
            }
            // (12 fragments until §II; since §II v0.7.1's too: V071CuratedNotesTests)
            Assert.That(Directory.GetFiles(DocumentationTests.Repo(".github", "release-notes"), "v*.md"), Has.Length.EqualTo(14));
        }

        // ---- the decision and the gates ----

        [Test]
        public void D201_IsIndexedAndRecorded_AndAuthorizesNoLaterGate()
        {
            string Index = Read("docs", "ai-context", "decisions.md");
            Assert.That(Index, Does.Contain("This file is the current index of the decisions D1 to D216 and the recommendations R1 to R8:").And.Contain("A new decision takes the next free ID, D217 ("));
            string Row = Index.Split('\n').Single(L => L.StartsWith("| D201 |", StringComparison.Ordinal));
            Assert.That(Row, Does.Contain("`v0.7.0`'s curated notes fragment (G6)").And.Contain("\"" + Approved + "\"")
                .And.Contain("the pre-tag dry run (G7) and every later gate keep their own approval; nothing published; §HO | 2026-12-15 | current | — |").And.EndWith("| [D201](history/decision-log-d181.md#d201) |"));
            string Log = Read("docs", "ai-context", "history", "decision-log-d181.md");
            Assert.That(Regex.Matches(Log, @"(?m)^### (D\d+)$").Select(M => M.Groups[1].Value).TakeLast(16), Is.EqualTo(new[] { "D201", "D202", "D203", "D204", "D205", "D206", "D207", "D208", "D209", "D210", "D211", "D212", "D213", "D214", "D215", "D216" }), "D201 was the log's last record until D202 (§HU), D202 until D203 (§HY), D203 until D204 (§HZ), D204 until D205 (§IA), D205 until D206 (§IB), D206 until D207 and D208 (§IG), D208 until D209 (§IH) and D209 until D210 (§II) and D210 until D211 and D212 (§IN) and D212 until D213 (§IQ)");
            string Record_ = D201();
            Assert.That(Record_, Does.Contain("A release step only: it publishes nothing.").And.Contain("ER-25's fifth recorded exception (after D165's, D179's, D186's and D190's)")
                .And.Contain("(5) **Not authorized and not done:** the pre-tag dry run (G7), a dispatch, a rerun, another candidate, the tag, a release, a publication, a GHCR change,"));
            Assert.That(Regex.Matches(Record_, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value).Concat(GateClaims(Record_)).Concat(GateClaims(Row)), Is.Empty, "D201 grants no later gate");
        }

        [Test]
        public void TheGates_SayG6Done_AndG7AfterItWithItsOwnApproval()
        {
            List<string[]> Gates = Rows(Part(CandidatePlan(), "The gates, in order"), @"G\d+");
            Assert.That(Gates.Select(G => G[0]), Is.EqualTo(Enumerable.Range(1, 10).Select(I => $"G{I}")));
            string State(string Gate) => Gates.Single(G => G[0] == Gate)[2];
            // (until §HQ §HP's report was pending and G7 next, not approved; since §HQ G7 to G9 are done: V070PublicationTests)
            Assert.That(State("G1"), Does.Contain("§HN's report before G6 and §HO's before the routing table's move (the instructions of 2026-12-15), §HP's before G7,"));
            Assert.That(State("G6"), Is.EqualTo("**done**: `.github/release-notes/v0.7.0.md` merged by G6's records pull request (ER-25's fifth recorded exception), approved by the maintainer's instruction of 2026-12-15 (D201, record §HO)"));
            Assert.That(State("G7"), Does.StartWith("**passed**: Release dry run #254").And.Contain("approved by the maintainer's instruction of 2026-12-15"));
            Assert.That(State("G10"), Does.EndWith("deployed by its merge and checked live (record §HU)"), "since §HS the README's part is done: V070ReadmeTests; since §HU the site's: V071PlanTests");
            Assert.That(CandidatePlan(), Does.Contain("since §HO its curated notes are merged (G6, D201); since §HQ `v0.7.0` is published (G7 to G9 done)."));
        }

        // ---- the current documents ----

        [Test]
        public void ThePlanAndTheReadiness_SayTheNotesAreWritten_AndClaimNoLaterStep()
        {
            string Stands = Part(Plan(), "Where it stands");
            Assert.That(Stands, Does.Contain("- **The curated notes** (§HO, D201): `.github/release-notes/v0.7.0.md`, the draft's fragment with two changes")
                // (until §HQ the pre-tag dry run, the tag and the publication were not begun; since §HQ: V070PublicationTests)
                .And.Contain("- **The site** (§HT, PR #270): its update (G10's site part), with its own approval:"));
            string Section = Part(Assessment(), "The curated notes (G6)");
            Assert.That(Regex.Matches(Assessment(), @"(?m)^## (.+)$").Select(M => M.Groups[1].Value).Take(4), Is.EqualTo(new[] { "The publication", "The curated notes (G6)", "Candidate #253 and its acceptance", "Outcome" }));
            Assert.That(Section, Does.Contain("**Classification of the curated notes: written and validated; the pre-tag dry run (G7) is next, with its own approval.**")
                .And.Contain("on `master` at `" + Merge + "`, PR #264's merge.")
                .And.Contain("- **Not authorized:** G7 and every later gate, each with its own approval;"));
            foreach ((string Name, string Text) in new[] { ("the plan", Plan()), ("the candidate plan", CandidatePlan()), ("the readiness", Assessment()), ("the draft", Draft()) })
            {
                Assert.That(V070PublicationTests.Claims(Text), Is.Empty, Name);
                Assert.That(Regex.Matches(Text, V070Candidate253Tests.PersonalClaims, Loose).Select(M => M.Value), Is.Empty, Name);
                Assert.That(System.Text.Encoding.UTF8.GetByteCount(Text), Is.LessThan(60_000), Name);
                Assert.That(Text.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), Name);
            }
            foreach ((string Name, string Text) in new[] { ("the plan's state", Stands), ("the readiness's section", Section) })
            {
                Assert.That(Regex.Matches(Text, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, Name);
            }
            Assert.That(V070PlanTests.Claims(Section).Concat(GateClaims(Section)), Is.Empty, "the notes' section claims no later step");
        }

        [Test]
        public void TheCurrentState_AuthorizedTheNotesAlone_AndNamedG7Next_UntilHQ()
        {
            string Now = Current();
            // (the places §HP rewrote, as they stood until it: PublicationTests.MovedHP; those §HQ rewrote: MovedHQ)
            Assert.That(PublicationTests.MovedHP("The top: Last verified"), Does.Contain("Last verified: 2026-12-15 UTC (after `v0.7.0`'s curated notes, §HO; earlier ones: §HN back to §DE; former text: §HO)."));
            Assert.That(PublicationTests.ChangesSinceV061UntilHQ(), Does.Contain("- **`v0.7.0`'s candidate #253 and its acceptance: D200:** PR #264; §HN.\n- **`v0.7.0`'s curated notes (G6): D201:** PR #265; §HO.\n"));
            Assert.That(PublicationTests.MovedHP("§Changes on `master` since `v0.6.1`: the merges"), Does.Contain("PR #264's merge is recorded in §HO; PR #265's is owed to the next record. The earlier ones: §GF to §HN."));
            string Position = PublicationTests.MovedHQ("Roadmap position: authorized now, not authorized and what is next");
            Assert.That(PublicationTests.MovedHQ("Roadmap position: `v0.7.0`, its readiness, candidate and notes"), Does.Contain("**Its curated notes** (`.github/release-notes/v0.7.0.md`, §HO) are merged (D201, G6). Former text: §HO."));
            Assert.That(PublicationTests.MovedHP("Roadmap position: authorized now, not authorized and what is next").Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal)), Is.EqualTo(
                "- Authorized now (the maintainer's approval of G6, by the instruction of 2026-12-15 UTC, after Microsoft 365 Copilot's acceptance of G5): the curated notes' fragment and its records (D201, §HO), their pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            string NotAuthorized = Position.Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "the pre-tag dry run (G7)", "the tag (G8)", "a rerun", "another dispatch", "publication recovery", "another candidate or version", "a change of the notes or the product", "a site change",
                "a change of `campertron-unraid`, its template or the listing", "a hosted setting or ruleset", "`v0.7.1`'s audit and an announcement" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(Position, Does.Contain("- Next: Microsoft 365 Copilot's review of this report, then the pre-tag dry run (G7, one manual dispatch on this pull request's merge: `v0.7.0-candidate-testing.md`), with its own approval;"));
            Assert.That(Regex.Matches(Position, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
            Assert.That(V070PublicationTests.Claims(Now), Is.Empty);
            Assert.That(PublicationTests.MovedHQ("Release blockers: none open"), Does.Contain("- No release blocker is open: `v0.6.1` is published (§HB);"));
            // the baseline the current state named is test-coverage's of §HO
            Match Baseline = Regex.Match(PublicationTests.MovedHP("Repository: the validation baseline"), @"- The \.NET validation baseline since §HO: ([\d,]+) tests \(([\d,]+) unit, ([\d,]+) GUI, ([\d,]+) web;");
            Assert.That(Baseline.Success, Is.True);
            string Totals = Read("docs", "ai-context", "test-coverage.md");
            Assert.That(Totals, Does.Contain("counted the same way: " + Baseline.Groups[2].Value + ", " + Baseline.Groups[3].Value + " and " + Baseline.Groups[4].Value + " cases in 238, 52 and 69 classes; 17 new test methods (25 cases)"));
            Assert.That(Baseline.Groups[1].Value, Is.EqualTo("8,252"));
            // the places §HO rewrote, as they stood until it
            Assert.That(PublicationTests.StateUntilHO(), Does.Contain("Last verified: 2026-12-15 UTC (after `v0.7.0`'s candidate #253's acceptance, §HN;")
                .And.Contain("then the curated notes' fragment (G6, its own pull request: `v0.7.0-candidate-testing.md`), with its own approval;"));
        }

        [Test]
        public void ThePublishedState_IsRecordedUnchanged_AndNothingOfV070IsPublished()
        {
            Assert.That(Paragraph("**The published state** [V]"), Does.Contain("19 tags, none `v0.7`; 17 releases, no draft; `v0.6.1` Latest (release 479468453, immutable, 17 assets, its body 13,934 bytes, SHA-256 `f924961cd31d716e5c082fa614b7e86be909957a65e32c1ba85a2a36bee5361b`)")
                .And.Contain("its tag object `6376b3cb0b1806cefb890b53c3c372dbaefa92be` on `72b4f3d6842d369ffdcd3ca5c4ce86cb5c614c1e`")
                .And.Contain("`latest`, `0.6` and `0.6.1` at `sha256:61f32d4afc3219bc905baef44dc281a03917ba872637655d2c87f8544274fff8`")
                .And.Contain("Unchanged since §HN."));
            Assert.That(PublicationTests.MovedHQ("Latest release: `v0.6.1`"), Does.Contain("- **`v0.6.1`, Latest and immutable:**").And.Contain("`0.6.1`, `0.6` and `latest` at `sha256:61f32d4afc3219bc905baef44dc281a03917ba872637655d2c87f8544274fff8`"));
            Assert.That(Paragraph("**Where `v0.7.0` stands** [V]"), Does.Contain("Nothing of `v0.7.0` is tagged, released or published: no tag, release or draft, no GHCR `0.7` or `0.7.0`;")
                .And.Contain("No workflow was dispatched by hand for this record, and nothing was rerun. G7 has not begun."));
            // (the README kept its note on the main branch until the publication's edits, §HS: V070ReadmeTests; the site kept its version until §HT)
            Assert.That(PublicationTests.MovedHS("§Changes on `master` since `v0.7.0`: the merges, README and site"), Does.Contain("but the README's note still says that it is being prepared"));
            Assert.That(WebsiteTests.PageOfV061(), Does.Not.Contain("0.7.0"), "the site named no version but the published release's (D170); since §HT that is 0.7.0: V070WebsiteTests");
        }

        // ---- the routes, the labels and the core ----

        [Test]
        public void TheRoutesLabelsAndCore_NameRecordHO_D201_TheNextFreeLabels_AndKeepTheHeadroom()
        {
            string Router = DocumentationTests.Router();
            Assert.That(Router, Does.Contain("`decisions.md` (the index of D1 to D216 and R1 to R8;")
                .And.Contain("its curated notes (D201, §HO); its pre-tag dry run, its tag and its publication (§HQ); its evidence: records §HG to §HQ (PR B to PR F: D196 to D199) |").And.Contain("`.github/release-notes/v0.7.0.md` (the fragment) |")
                .And.Contain("`.github/release-notes/v0.7.0.md` (`v0.7.0`'s fragment, D201) and its draft, `v0.7.0-release-notes-draft.md` (§HM);")
                // (from §HQ until §IJ the release operation's route named "records §HM, §HN (candidate #253, D200), §HO (the notes, D201), §HQ (dry run
                // #254, the tag, the publication);"; since §IJ they are its earlier ones)
                .And.Contain("the earlier ones (`v0.7.0-`, `v0.6.1-`, `v0.6.0-` and `v0.4.0-candidate-testing.md` and their `-readiness.md`; records §HM to §HQ, §GT to §HB)")
                .And.Contain("| `v0.6.1`, container-aware Beam (D188 to D193; published; this row's former text: record §HO) |")
                .And.Contain("and `v0.6.1`'s: record §HO (moved on 2026-12-15);")
                .And.Contain("New records take the next free label: decisions D217, technical debt TD-103, open questions #69, validation records §IW, §IX and so on (in `history/validation/in_v0.7.2.md`, started when `ih_v0.7.1.md` neared"));
            Assert.That(Router, Does.Not.Contain("\n| `v0.6.1`: container-aware Beam"), "its route joined the completed versions'");
            string History = Read("docs", "ai-context", "history", "README.md");
            Assert.That(History, Does.Contain("§BA to §IV in `validation/`").And.Contain("decisions D1 to D216 and recommendations R1 to R8")
                .And.Contain("A new record takes the next free label: §IW, §IX and so on; D217; R9; TD-103; #69; ER-58; business rule §60.").And.Contain("| D1 to D216, R1 to R8 |")
                .And.Contain("§HO (PR #264's completion, and `v0.7.0`'s curated notes, D201, 2026-12-15) follows §HN in `validation/hi_v0.7.0.md`"));
            Assert.That(Read("docs", "ai-context", "maintainer-procedures.md"), Does.Contain("with the next free label, §IW or later"));
            Assert.That(Read("docs", "ai-context", "technical-debt.md"), Does.Not.Contain("\n| TD-103 |"), "no new debt");
            Assert.That(Read("docs", "ai-context", "open-questions.md"), Does.Not.Contain("\n| #69 |"), "no new question");
            // the core
            string[] Core = { Read("CLAUDE.md"), Read("docs", "ai-context", "README.md"), Current() };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_850), "at least the margin §GS left (3,850)");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            // (since 2026-12-15 the routing table is a file of its own, not loaded by itself: the router keeps the pointer and no route)
            Assert.That(Core[1], Does.Contain("\n## Task routing\n").And.Contain("is in `task-routing.md`, which is not loaded by itself").And.Not.Contain("\n| Release operation |"));
            Assert.That(Read("docs", "ai-context", "task-routing.md"), Does.Contain("\n## Task routing\n").And.Contain("\n| Release operation |").And.Contain("\n| `v0.7.0`: the desktop-managed web interface (D195;"));
            Assert.That(Paragraph("**The core's headroom** [V]"), Does.Contain("At `9740232` the core was 122,113 characters (`CLAUDE.md` 45,687, the router 51,883, `current-state.md` 24,543): 3,887 below the tests' cap of 126,000")
                // (the core as §HO's pull request left it)
                .And.Contain("the core is 121,120 after it (45,709, 50,705 and 24,706)")
                .And.Contain("4,880 below the tests' cap of 126,000, 8,880 below the policy's warning at 130,000 and 18,880 below its limit of 140,000; 1,030 above the margin."));
            // the blocks §HO moved, each unchanged and named in its place
            string Moved = Record()[Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)..];
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record()), Is.EqualTo(15), "§HO holds six blocks of the current state, eight of the router and one of CLAUDE.md");
            Assert.That(Regex.Matches(Moved, @"(?m)^- \*\*[^\n]*; `\.\./\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(6));
            Assert.That(Regex.Matches(Moved, @"(?m)^- \*\*[^\n]*; `\.\./\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(8));
            Assert.That(Regex.Matches(Moved, @"(?m)^- \*\*[^\n]*; `\.\./\.\./\.\./CLAUDE\.md`\*\* \(").Count, Is.EqualTo(1));
            Assert.That(PublicationTests.MovedHO("The router's maintenance: the next labels"), Does.Contain("decisions D201, technical debt TD-93, open questions #69, validation records §HO, §HP and so on"));
            Assert.That(PublicationTests.MovedHO("Release safeguards: ER-25"), Does.Contain("`v0.6.1`'s by D190's); never edit a published body except as approved recovery."));
        }
    }
}
