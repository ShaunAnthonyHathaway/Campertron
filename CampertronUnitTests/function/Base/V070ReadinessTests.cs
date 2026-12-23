using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §HM and v0.7.0's release readiness, read as files of the repository: PR #262's checks, merge and cleanup; the readiness
    // assessment, which classifies the release once, meets D144's twelve requirements point by point, reviews the security and gives
    // every finding one class, none a blocker, and authorizes nothing; the release notes' draft, a draft that says what a user of the
    // desktop app's web interface needs and claims no publication, no person's test and nothing that didn't run; the candidate plan, a
    // plan whose gates are the maintainer's, whose procedure is exact and which asks the maintainer for no checklist; TD-92 and open
    // question #68; the plan, the current state, the routes and labels; and the core's headroom with the blocks §HM moved out of it
    // first. Read-only; nothing is run, fetched or written.
    public class V070ReadinessTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Multiline;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Assessment() => Read("docs", "ai-context", "v0.7.0-readiness.md");
        private static string Draft() => Read("docs", "ai-context", "v0.7.0-release-notes-draft.md");
        private static string CandidatePlan() => Read("docs", "ai-context", "v0.7.0-candidate-testing.md");
        private static string Plan() => Read("docs", "ai-context", "v0.7.0-plan.md");
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Record() => PublicationTests.RecordHM();
        private static string File_() => Read("docs", "ai-context", "history", "validation", "hi_v0.7.0.md");

        // §HM without the blocks it moved out of the core, which keep the former text as it was
        private static string Written()
        {
            string Record_ = Record();
            int Moved = Record_.IndexOf("**The text moved from the core**", StringComparison.Ordinal);
            Assert.That(Moved, Is.GreaterThan(0));
            return Record_[..Moved];
        }

        // a paragraph of §HM from its bold lead to the next bold lead at a line's start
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

        // the cells of the rows of a table whose first cell matches a pattern
        private static List<string[]> Rows(string Text, string FirstCell) =>
            Regex.Matches(Text, @"^\| *(" + FirstCell + @") *\|([^\n]*)\|[ \t]*$", RegexOptions.Multiline)
                .Select(M => new[] { M.Groups[1].Value.Trim() }.Concat(M.Groups[2].Value.Split('|').Select(C => C.Trim())).ToArray()).ToList();

        private static IEnumerable<string> Numbered(string Prefix, int Count) =>
            Enumerable.Range(1, Count).Select(N => Prefix + N.ToString("00", System.Globalization.CultureInfo.InvariantCulture));

        // the draft's proposed fragment: the text between its two marker lines
        private static string Fragment()
        {
            Match Found_ = Regex.Match(Draft(), "<!-- fragment:start -->\n(.*?)<!-- fragment:end -->", RegexOptions.Singleline);
            Assert.That(Found_.Success, Is.True, "the draft has its two marker lines");
            return Found_.Groups[1].Value;
        }

        // what the release notes must not claim: that the version is published, that a person tested it, that the local network,
        // a browser or a firewall was tried where it wasn't, that a later version's work is in it, or an internal name
        private static readonly (string What, string Pattern)[] ForbiddenClaims =
        {
            ("the version is published", @"\b(0\.7\.0|this version) (is|was|has been) (now )?(published|released|available)\b|\bnow available\b"),
            ("a person tested it", @"\b(the maintainer|a person|we|I|by hand|personally) (personally )?(tested|checked|tried|confirmed|verified|used)\b|\bby hand\b"),
            ("the local network, a browser or a firewall tried beyond Linux", @"\b(local network|network choice)[^.\n]*\b(tested|checked|verified) on (Windows|macOS)\b|\bopened (a|the) browser and\b|\bfirewall (prompt|question)s? (was|were) (seen|tested|checked)\b"),
            ("a later version's work", @"\b0\.7\.1\b|\b0\.[89]\.0\b|\binstaller\b|\bbackup and restore\b|\bmore notification providers\b|\bcalendar\b|\bHTTPS server\b"),
            ("an internal name", @"\bD1\d\d\b|\bPR #\d+|\bER-\d+|\bTD-\d+|§[A-H][A-Z]\b|\bWebInterfaceHost\b|\bDesktopWebHost\b|\bdry run\b|\bnetworkListening\b|\bsmoke test\b")
        };

        internal static List<string> NotesClaims(string Text) =>
            ForbiddenClaims.Where(C => Regex.IsMatch(Text, C.Pattern, Loose)).Select(C => C.What).ToList();

        // ---- the record ----

        [Test]
        public void RecordHM_FollowsHL_InItsFile_WithItsLabel_AndHasNoPlaceholderOrPrivateValue()
        {
            string File = File_();
            Assert.That(Regex.Matches(File, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "HI", "HJ", "HK", "HL", "HM", "HN", "HO", "HP" }).Or.EqualTo(new[] { "HI", "HJ", "HK", "HL", "HM", "HN" }).Or.EqualTo(new[] { "HI", "HJ", "HK", "HL", "HM" }), "§HM follows §HL in its file (since §HN, §HN follows it: V070Candidate253Tests)");
            Assert.That(File, Does.Contain("\n### HM. PR #262's completion, and `v0.7.0`'s release readiness: the assessment, the notes' draft and the candidate plan\n"));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(File), Is.LessThan(250_000));
            Assert.That(File.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_004), "no line over 1,000 characters but a quoted core line's");
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "§HM's own lines");
            string Record_ = Record();
            Assert.That(Record_, Does.Not.Contain("TBM-").And.Not.Contain("PENDING").And.Not.Contain("INTERIM"), "every placeholder filled");
            List<string> Controls = Regex.Matches(Record_, @"(?m)^\| (WK\d{2}) \| [^|\n]+ \| [^|\n]+ \|$").Select(M => M.Groups[1].Value).ToList();
            Assert.That(Controls, Is.EqualTo(Enumerable.Range(1, Controls.Count).Select(I => $"WK{I:00}")).And.Count.GreaterThanOrEqualTo(12));
            Assert.That(Regex.Matches(Record_, @"(?m)^\| WK\d{2} \| [^|\n]+ \| \d+ failed").Count, Is.EqualTo(Controls.Count), "each seen");
            Assert.That(Paragraph("**The negative controls** [V]"), Does.Contain($"(WK01 to WK{Controls.Count:00};"));
            Assert.That(Read("docs", "ai-context", "history", "README.md"), Does.Contain($"the negative controls WK01 to WK{Controls.Count:00};")
                .And.Contain("| §HM, with the text moved from `../current-state.md` and `../README.md` (the router)"));
            // no private value: no address but loopback's own, no e-mail address, no home folder, no code
            Assert.That(Regex.Matches(File, @"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").Select(M => M.Value).Where(V => V != "127.0.0.1"), Is.Empty);
            Assert.That(Regex.IsMatch(File, @"[\w.+-]+@[\w-]+\.[a-z]{2,}"), Is.False, "no e-mail address");
            Assert.That(File, Does.Not.Contain("/home/"));
            Assert.That(Regex.IsMatch(File, @"\b[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{4}\b"), Is.False, "no setup or pairing code");
            Assert.That(Paragraph("**The evidence**"), Does.Contain("`~/campertron-v070-readiness-evidence/`"));
            // nothing it claims beyond what happened: no candidate, release step, person's test or announcement
            Assert.That(V070PlanTests.Claims(Written()), Is.Empty);
            Assert.That(V061PublicationTests.Claims(Written()), Does.Not.Contain("an announcement happened").And.Not.Contain("a person tested the published release"));
            Assert.That(Paragraph("**The approval** [V]"), Does.Contain("\"Shaun has explicitly approved the v0.7.0 release-readiness review.\"")
                .And.Contain("\"Do not create a release candidate yet.\"").And.Contain("\"Do not create a candidate as part of this audit.\"")
                .And.Contain("Not authorized by it, and not done: a product change, a manual dispatch or rerun, a candidate, a tag, a release, a publication,"));
        }

        [Test]
        public void PR262sChecks_MergeAndCleanup_AndThePublishedState_AreRecorded()
        {
            string Checks = Paragraph("**PR #262's checks and merge** [V]");
            Assert.That(Checks, Does.Contain("CI #605 (49359733848, `pull_request`, attempt 1, 18:24:18 to 18:36:29 UTC) ran on the tested merge `25eed18ceb64a31d7cfd3339b656f1d362f53318`")
                .And.Contain("`CampertronUnitTests` 6,197 passed and 44 skipped of 6,241, `CampertronGUITests` 946 of 946, `CampertronWebTests` 1,005 passed and 6 skipped of 1,011")
                .And.Contain("No Release dry run ran (the path filter: documents, the README and tests only); nothing was dispatched or rerun.")
                .And.Contain("merged on 2026-12-14 at 18:54:54 UTC as `b5e88e632da8f2be7de199e294d179b91cfefcfa` (parents `6696d44` and `4593cb1`)")
                .And.Contain("(`c1814f277b257d7120c61aec86e41aed03b03a90`). The merge started no Release run and no Pages run")
                .And.Contain("Post-merge CI #606 (49366023003, `push`, attempt 1, 18:54:58 to 19:04:42 UTC) passed in both jobs")
                .And.Contain("each of the seven projects \"has no vulnerable packages\""));
            Assert.That(Paragraph("**The cleanup** [V]"), Does.Contain("the branch `v0.7.0/pr-f-user-docs`, which held no commit `master` lacked")
                .And.Contain("the one stash of 2026-11-28 was kept"));
            Assert.That(Paragraph("**The published state** [V]"), Does.Contain("the tag `v0.6.1`, object `6376b3cb0b1806cefb890b53c3c372dbaefa92be`")
                .And.Contain("release 479468453 immutable, Latest, not a draft, `prerelease: false`, 17 assets, its body 13,934 bytes, SHA-256 `f924961cd31d716e5c082fa614b7e86be909957a65e32c1ba85a2a36bee5361b`")
                .And.Contain("`sha256:61f32d4afc3219bc905baef44dc281a03917ba872637655d2c87f8544274fff8`").And.Contain("none `0.7` or `0.7.0`").And.Contain("Unchanged."));
            Assert.That(Paragraph("**The starting state** [V]"), Does.Contain("`master` and `origin/master` at `b5e88e632da8f2be7de199e294d179b91cfefcfa`")
                .And.Contain("No tag or release named `v0.7` or later, and GHCR has no `0.7` or `0.7.0` tag."));
            string Review = Paragraph("**The review** [V where said; I where marked]");
            Assert.That(Review, Does.Contain("`git diff --name-only 6696d44 b5e88e6` names only documents, the README, `CampertronUnitTests` and the documentation policy's configuration")
                .And.Contain("no `permissions` line changed").And.Contain("none in `CampertronConsole`"));
        }

        // ---- the assessment ----

        [Test]
        public void TheAssessment_ClassifiesOnce_MeetsD144PointByPoint_AndAuthorizesNothing()
        {
            string Text = Assessment();
            Assert.That(Text, Does.StartWith("# `v0.7.0`: the readiness assessment\n\nAuthority: current.").And.Contain("It recommends; it authorizes nothing."));
            // (until §HQ one; since §HQ the publication's section has its own, first: V070PublicationTests)
            Assert.That(Regex.Matches(Text, @"\*\*Classification: [^*]*\*\*").Select(M => M.Value), Is.EqualTo(new[] { "**Classification: published and verified.**", "**Classification: ready for a separately approved candidate (G2).**" }));
            Assert.That(Part(Text, "Outcome"), Does.Contain("**Classification: ready for a separately approved candidate (G2).**")
                .And.Contain("No candidate exists, and none is created by this assessment").And.Contain("**It does not rest on** a person's test, a candidate, a real browser"));
            // D144's twelve requirements, each met and held by something named
            List<string[]> Requirements = Rows(Part(Text, "D144's requirements on `master`"), @"WA\d{2}");
            Assert.That(Requirements.Select(R => R[0]), Is.EqualTo(Numbered("WA", 12)));
            Assert.That(Requirements.All(R => R.Length == 4 && R[2].StartsWith("**Yes**", StringComparison.Ordinal) && R[3].Length > 0), Is.True);
            // the checklist: nothing owed is said done
            List<string[]> Checklist = Rows(Part(Text, "The checklist"), @"WC\d{2}");
            Assert.That(Checklist.Select(R => R[0]).ToList(), Is.EqualTo(Numbered("WC", Checklist.Count)).And.Count.EqualTo(18));
            foreach (string Owed in new[] { "WC14", "WC16", "WC17", "WC18" })
            {
                Assert.That(Checklist.Single(R => R[0] == Owed)[2], Does.StartWith("**Owed**"), Owed);
            }
            Assert.That(Checklist.Single(R => R[0] == "WC15")[2], Does.StartWith("**Not run**"));
            Assert.That(Part(Text, "The release state"), Does.Contain("**Nothing of `v0.7.0` is released:** no tag, no candidate").And.Contain("`campertron-unraid` is unchanged"));
            // the six pull requests with their merges
            foreach (string Merge in new[] { "| #257 |", "`d354037`", "| #258 |", "`c6f70c6`", "| #259 |", "`a825544`", "| #260 |", "`bdd4bf2`", "| #261 |", "`6696d44`", "| #262 |", "`b5e88e6`" })
            {
                Assert.That(Part(Text, "The six pull requests"), Does.Contain(Merge), Merge);
            }
            Assert.That(Regex.Matches(Text, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "it grants or claims no gated step");
            Assert.That(V070PublicationTests.Claims(Text), Is.Empty);
            Assert.That(Text.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
        }

        [Test]
        public void TheAssessment_GivesEachFindingOneClass_NoneABlocker_AndKeepsTheLimits()
        {
            string Text = Assessment();
            List<string[]> Findings = Rows(Part(Text, "Findings"), @"WF\d{2}");
            Assert.That(Findings.Select(R => R[0]).ToList(), Is.EqualTo(Numbered("WF", Findings.Count)).And.Count.EqualTo(13));
            Assert.That(Findings.Select(R => R[2]), Is.All.Matches<string>(C => C is "B" or "C" or "D"), "one class each, none A");
            Assert.That(Part(Text, "Findings"), Does.Contain("None is of class A."));
            Assert.That(Findings.Single(R => R[0] == "WF01")[1], Does.StartWith("TD-91:"));
            Assert.That(Findings.Single(R => R[0] == "WF01")[2], Is.EqualTo("C"));
            Assert.That(Findings.Single(R => R[0] == "WF02")[1], Does.StartWith("TD-92:"));
            Assert.That(Findings.Single(R => R[0] == "WF02")[3], Does.Contain("it fails closed").And.Contain("which every other job needs"));
            Assert.That(Findings.Single(R => R[0] == "WF06")[1], Does.StartWith("TD-79:"));
            Assert.That(Findings.Single(R => R[0] == "WF07")[1], Does.Contain("being prepared as 0.7.0"));
            Assert.That(Findings.Single(R => R[0] == "WF07")[3], Does.Contain("its removal is one of the README's publication-time edits"));
            Assert.That(Findings.Single(R => R[0] == "WF08")[3], Does.StartWith("Open question #68"));
            // the README's note stays until the publication's edits remove it, and nothing says it is gone
            Assert.That(PublicationTests.RecordHS(), Does.Contain("the note's second sentence, \"This README describes the main branch, which is being prepared as 0.7.0: the desktop app's web interface comes with that release.\" (PR F's, §HL, for the time before the publication);"), "WF07's sentence, until §HS");
            // the limits stay limits: nothing unrun called passed or failed
            string Limits = Part(Text, "Residual risks");
            Assert.That(Limits, Does.Contain("**The hosted web UI was used by no person.**").And.Contain("**The local network was seen only on Linux,**"));
            Assert.That(Part(Text, "The release validation"), Does.Contain("**What it does not show:** a person's use, a real browser (none is opened), a firewall's question")
                .And.Contain("**As compatibility execution:** the same on win-x86, a 32-bit process on 64-bit Windows, never called native (ER-28).")
                .And.Contain("its desktop app runs nowhere (no hosted runner)"));
            Assert.That(Part(Text, "Left for after the publication"), Does.Contain("remove its note that it describes the main branch, being prepared as 0.7.0")
                .And.Contain("**No template or listing change:**"));
        }

        [Test]
        public void TheSecurityReview_NamesEachProtection_AndWeakensNothing()
        {
            string Review = Part(Assessment(), "The security and dependency review");
            List<string[]> Items = Rows(Review, @"WP\d{2}");
            Assert.That(Items.Select(R => R[0]), Is.EqualTo(Numbered("WP", 12)));
            Assert.That(Items.All(R => R[2].StartsWith("**Yes**", StringComparison.Ordinal) || R[2] == "**None**"), Is.True);
            foreach (string Protection in new[] { "No known vulnerable package", "The sign-in kept", "The setup code's confidentiality", "The Host and Origin checks, the antiforgery and the rate limits",
                "The Data Protection keys", "Loopback by default", "The local network deliberate", "The password-off confirmation on the network", "The container", "Artifact integrity", "The attestations" })
            {
                Assert.That(Items.Select(R => R[1]), Does.Contain(Protection), Protection);
            }
            Assert.That(Review, Does.Contain("No security check was disabled, weakened or bypassed in `v0.7.0`'s work"));
            // the facts the review names are the repository's: the workflow's attestation step and its publishing jobs' permissions
            string Release = Read(".github", "workflows", "release.yml");
            Assert.That(Regex.Matches(Release, @"uses: actions/attest-build-provenance@").Count, Is.EqualTo(2));
            Assert.That(Release, Does.Contain("sha256sum --check --strict ../release/SHA256SUMS.txt"));
            Assert.That(Regex.Matches(Release, @"(?m)^      attestations: write$").Count, Is.EqualTo(2), "only the two publishing jobs attest");
        }

        // ---- the notes' draft ----

        [Test]
        public void TheNotesDraft_IsADraft_WithEverySection_AndWhatAUserOfTheDesktopAppNeeds()
        {
            string Text = Draft();
            Assert.That(Text, Does.StartWith("# `v0.7.0` release notes: the draft\n\nAuthority: current, a **draft**.")
                .And.Contain("It is not the curated fragment, not published and not approved for publication"));
            string Notes = Fragment();
            Assert.That(Notes, Does.StartWith("## What's new in 0.7.0\n").And.EndWith("\n"));
            Assert.That(Regex.Matches(Notes, @"(?m)^## .*$").Select(M => M.Value), Is.EqualTo(new[] { "## What's new in 0.7.0", "## How this version was checked", "## Known limitations", "## Questions and problems" }));
            Assert.That(Notes, Does.Not.Contain("\r").And.Not.Contain("# Campertron").And.Not.Contain("## Downloads").And.Not.Contain("campertron-gui-0.7.0"), "a fragment, not a body");
            foreach (string Needed in new[] { "**Settings > System > Web interface:** select **Start**, and your default browser opens the web UI.", "**On this computer only, by default:**",
                "Campertron never tries another port by itself.", "**Local network** lets browsers on other devices reach the web UI at one address of this computer that you choose.",
                "The choice is for that start only and is never saved", "Campertron changes no firewall rule", "the card shows a one-time setup code",
                "each start on the local network first asks whether to start without a password", "The web UI speaks plain HTTP.", "never forward a router's port to it",
                "**Closing the app stops the web UI.**", "close Campertron and open it again to use the new data", "`CampertronConsole --web`, the console and the container image work as before.",
                "On Unraid the container works as before", "about 12 to 13 MB larger", "The local network's choice was tested on Linux only, in isolated test networks." })
            {
                Assert.That(Notes, Does.Contain(Needed), Needed);
            }
            // the words it gives the app are the app's
            Assert.That(Read("CampertronGUI", "ViewModels", "CampgroundDataViewModel.cs"), Does.Contain("close Campertron and open it again to use the new data"));
            Assert.That(Read("CampertronLibrary", "function", "Forms", "WebSettingsViewModel.cs"), Does.Contain("\"_Listen on the network\""));
        }

        [Test]
        public void TheNotesDraft_ClaimsNothingThatDidNotHappen_AndNamesNothingInternal()
        {
            string Notes = Fragment();
            Assert.That(NotesClaims(Notes), Is.Empty);
            // the rules see what they are for
            Assert.That(NotesClaims("Version 0.7.0 is now available."), Does.Contain("the version is published"));
            Assert.That(NotesClaims("By hand, the maintainer tested the web interface."), Does.Contain("a person tested it"));
            Assert.That(NotesClaims("The local network choice was tested on Windows and macOS."), Does.Contain("the local network, a browser or a firewall tried beyond Linux"));
            Assert.That(NotesClaims("It also brings more notification providers."), Does.Contain("a later version's work"));
            Assert.That(NotesClaims("WebInterfaceHost (D196) passed its smoke test."), Does.Contain("an internal name"));
            Assert.That(Part(Assessment(), "The release notes' claims"), Does.Contain("The draft claims no publication, no person's test"));
        }

        // ---- the candidate plan ----

        [Test]
        public void TheCandidatePlan_IsAPlan_ItsGatesTheMaintainers_ItsProcedureExact_AndAsksNoChecklist()
        {
            string Text = CandidatePlan();
            Assert.That(Text, Does.StartWith("# `v0.7.0`: the candidate plan\n\nAuthority: current, a **plan**.")
                // (until §HN "exists" and "is run"; since §HN candidate #253 exists and is accepted: V070Candidate253Tests)
                .And.Contain("It authorizes nothing, and at its writing no candidate of `v0.7.0` existed and no item of it was run;"));
            List<string[]> Gates = Rows(Part(Text, "The gates, in order"), @"G\d{1,2}");
            Assert.That(Gates.Select(R => R[0]), Is.EqualTo(Enumerable.Range(1, 10).Select(N => "G" + N)));
            // (until §HN nothing done or approved; since §HN G1 to G5 are done for candidate #253, V070Candidate253Tests reads them; since §HO
            // G6 too: V070CuratedNotesTests)
            // (until §HQ nothing after G6 done or approved; since §HQ G7 to G9 are done: V070PublicationTests)
            // (from §HQ until §HS nothing after G9 done or approved; since §HS G10's README part is done: V070ReadmeTests; since §HT its site part is
            // approved and made, its deployment owed: V070WebsiteTests)
            Assert.That(Gates.Skip(9).Select(R => R[2]), Is.EqualTo(new[] { "**the README's part done**: PR #269, approved by the maintainer's instruction of 2026-12-15 (record §HS); **the site's part done**: PR #270, approved by the maintainer's instruction of 2026-12-16 (record §HT), deployed by its merge and checked live (record §HU)" }), "after G9 the README's part is done, and since §HU the site's");
            string Create = Part(Text, "Creating the candidate");
            Assert.That(Create, Does.Contain("Done only after G2's approval").And.Contain("`gh workflow run release.yml --ref master` (the workflow has no inputs; `workflow_dispatch: {}`)")
                .And.Contain("Expected: 30 jobs, 28 a success and the two publication jobs (`Publish image to GHCR`, `Create GitHub release`) skipped, at attempt 1.")
                .And.Contain("TD-79's stop rule").And.Contain("a rerun of the failed jobs alone only with the maintainer's explicit approval"));
            Assert.That(Read(".github", "workflows", "release.yml"), Does.Contain("\n  workflow_dispatch: {}\n"), "the dispatch takes no inputs, as the plan says");
            List<string[]> Checks = Rows(Part(Text, "Automated candidate validation"), @"CW\d{2}");
            Assert.That(Checks.Select(R => R[0]), Is.EqualTo(Numbered("CW", 12)));
            Assert.That(Checks.Select(R => R[2]), Is.All.EqualTo("passed for candidate #253 (record §HN)"), "not run until §HN");
            string Builds = Part(Text, "The maintainer's builds");
            foreach (string File in new[] { "`campertron-gui-0.0.0-dryrun.<n>-win-x64.zip`", "`campertron-console-0.0.0-dryrun.<n>-win-x64.zip`",
                "`campertron-gui-0.0.0-dryrun.<n>-linux-x64.tar.gz`", "`campertron-console-0.0.0-dryrun.<n>-linux-x64.tar.gz`", "`~/campertron-v070-candidate-<n>`" })
            {
                Assert.That(Builds, Does.Contain(File), File);
            }
            Assert.That(Builds, Does.Contain("no testing instructions are given with them"));
            string Tests = Part(Text, "The maintainer's tests");
            Assert.That(Tests, Does.Contain("no checklist, no button sequence and no repetition of the automated tests is asked of them")
                .And.Contain("a test is never called passed before they report it"));
            Assert.That(Regex.IsMatch(Text, @"(?m)^\| PT\d{2} \|"), Is.False, "no personal-test checklist");
            Assert.That(Regex.Matches(Text, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty);
            Assert.That(V070PublicationTests.Claims(Text), Is.Empty);
        }

        // ---- TD-92, #68, the plan, the current state ----

        [Test]
        public void TD92_AndQuestion68_AreIndexedAndRecorded_AndTheScriptIsAsTD92Says()
        {
            string Debt = Read("docs", "ai-context", "technical-debt.md");
            Assert.That(Debt, Does.Contain("This file is the current authority for the technical debt TD-01 to TD-100:").And.Contain("a new item takes TD-101 (")
                .And.Contain("| open | approval | no | — | §HK, §HM | [TD-92](#td-92) |").And.Contain("\n## Found by `v0.7.0`'s readiness (2026-12-14, §HM)\n\n### TD-92\n"));
            // the record stays true while the script is as it says: when it is corrected, this test and TD-92 change together
            string Suite = Read(".github", "release-policy", "test-release-policy.sh");
            Assert.That(Suite, Does.StartWith("#!").And.Contain("\nset -uo pipefail\n"));
            Assert.That(Regex.IsMatch(Suite, @"\n\{ for r in \$NATIVE_SMOKE_RIDS_DEFAULT; do [^\n]*\|\| exit 1; done; \\\n"), Is.True, "the older check's exit inside a block");
            string Release = Read(".github", "workflows", "release.yml");
            Assert.That(Release, Does.Contain("      - name: Test release policy\n        run: bash .github/release-policy/test-release-policy.sh\n"));
            foreach (string Job in new[] { "binaries", "smoke", "native-smoke", "emulated-smoke", "docker", "container-smoke", "assemble", "docker-publish", "release" })
            {
                Match Needs = Regex.Match(Release, @"\n  " + Regex.Escape(Job) + @":\n(?:    [^\n]*\n)*?    needs: ([^\n]+)\n");
                Assert.That(Needs.Success && Needs.Groups[1].Value.Contains("verify", StringComparison.Ordinal), Is.True, Job + " needs verify");
            }
            string Questions = Read("docs", "ai-context", "open-questions.md");
            Assert.That(Questions, Does.Contain("the open questions #1 to #68:").And.Contain("A new question takes #69 (").And.Contain("\n| #68 | Which roadmap after `v0.7.0` is current:")
                .And.Contain("\n\n## Recorded by `v0.7.0`'s readiness (2026-12-14, §HM)\n\nClosed or answered questions of this group: #68 (`history/open-questions.md`)."));
            // (open until D202 took the instructions' order on 2026-12-16, §HU; the question's record is in the history file, unchanged)
            Assert.That(Read("docs", "ai-context", "history", "open-questions.md"), Does.Contain("\nWhich roadmap after `v0.7.0` is current? **Open; recorded 2026-12-14 by `v0.7.0`'s readiness (§HM).**"));
            Assert.That(Read("docs", "ai-context", "decisions.md"), Does.Contain("| D202 | `v0.7.1`, the shared notification infrastructure and Pushover,").And.Not.Contain("| D211 |"));
            Assert.That(Read("docs", "ai-context", "roadmap-plans.md"), Does.Contain("The maintainer's decision of 2026-12-16 (D202), which answers open question #68."));
        }

        [Test]
        public void ThePlan_SaysTheReadinessIsDone_AndTheCandidateNotBegun()
        {
            string Stands = Part(Plan(), "Where it stands");
            Assert.That(Stands, Does.Contain("- **The readiness** (§HM): `v0.7.0-readiness.md` (ready for a separately approved candidate;")
                .And.Contain("found: TD-92, open, and open question #68. No product change.")
                // (until §HN the candidate, its tests and the next step G2 were not begun; since §HN: V070Candidate253Tests; since
                // §HO the notes' fragment is done too: V070CuratedNotesTests)
                .And.Contain("- **The site** (§HT, PR #270): its update (G10's site part), with its own approval:"));
            Assert.That(Plan(), Does.Contain("the readiness, the notes' draft and the candidate plan (done, §HM); a candidate;")
                .And.Contain("the README's publication-time edits (its note on the main branch removed, §HL) and the site after it."));
            Assert.That(V070PublicationTests.Claims(Plan()), Is.Empty);
        }

        [Test]
        public void TheCurrentState_AuthorizesTheReadinessAlone_AndNoCandidate()
        {
            // (as the current state said it from §HM until §HN, which moved each place it rewrote; V070Candidate253Tests reads it since)
            string Now = Current();
            Assert.That(PublicationTests.MovedHN("The top: Last verified"), Does.StartWith("Last verified: 2026-12-14 UTC (after `v0.7.0`'s readiness, §HM; earlier ones: §HL back to §DE; former text: §HM)."));
            string Changes = PublicationTests.ChangesSinceV061UntilHQ();
            Assert.That(Changes, Does.Contain("- **`v0.7.0`'s readiness: the assessment, the notes' draft and the candidate plan:** PR #263; §HM."));
            Assert.That(PublicationTests.MovedHN("§Changes on `master` since `v0.6.1`: the merges"), Is.EqualTo("PR #262's merge is recorded in §HM; PR #263's is owed to the next record. The earlier ones: §GF to §HL."));
            Assert.That(PublicationTests.MovedHN("Roadmap position: `v0.7.0`'s readiness"), Does.StartWith("  **Its readiness** (§HM; `v0.7.0-readiness.md`): ready for a separately approved candidate, no release blocker;"));
            // (until §HQ, which moved it when `v0.7.0` was published)
            Assert.That(PublicationTests.MovedHQ("Roadmap position: `v0.7.0`, its readiness, candidate and notes"), Does.Contain("  **Its readiness** (§HM; `v0.7.0-readiness.md`): no release blocker;"));
            string Position = PublicationTests.MovedHN("Roadmap position: authorized now, not authorized and what is next");
            Assert.That(Position.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal)), Is.EqualTo(
                "- Authorized now (the maintainer's instruction of 2026-12-14 UTC, after Microsoft 365 Copilot's review of PR F: `v0.7.0`'s release readiness): the readiness assessment, the notes' draft and the candidate plan, their validation and records (§HM), their pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            string NotAuthorized = Position.Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "`v0.7.0`'s candidate (its dispatch, G2)", "a rerun", "another dispatch", "publication recovery", "a change of the notes or the product",
                "the curated notes' fragment", "a site change", "a change of `campertron-unraid`, its template or the listing", "a hosted setting or ruleset", "`v0.7.1`'s audit and an announcement" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(Position, Does.Contain("- Next: Microsoft 365 Copilot's review of this report, then `v0.7.0`'s candidate (G2, one manual dispatch: `v0.7.0-candidate-testing.md`), with its own approval;"));
            Assert.That(Regex.Matches(Position, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap granted no gated step");
            Assert.That(Regex.Matches(Part(Now, "Roadmap position"), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
            Assert.That(V070PublicationTests.Claims(Now), Is.Empty);
            Assert.That(PublicationTests.MovedHQ("Latest release: `v0.6.1`"), Does.Contain("- **`v0.6.1`, Latest and immutable:**"));
            // the baseline it named then (since §HN the acceptance's: V070Candidate253Tests)
            Assert.That(PublicationTests.MovedHN("Repository: the validation baseline"), Does.StartWith("- The .NET validation baseline since §HM: 8,210 tests (6,253 unit, 946 GUI, 1,011 web;").And.Contain("1,034 release-policy cases"));
        }

        // ---- the routes, the labels and the core ----

        [Test]
        public void TheRoutesLabelsAndCore_NameRecordHM_TheNewDocuments_TheNextFreeLabels_AndKeepTheHeadroom()
        {
            string Router = DocumentationTests.Router();
            Assert.That(Router, Does.Contain("`decisions.md` (the index of D1 to D210 and R1 to R8;")
                .And.Contain("`technical-debt.md` (TD-01 to TD-100;").And.Contain("`open-questions.md` (#1 to #68;")
                .And.Contain("its evidence: records §HG to §HQ (PR B to PR F: D196 to D199) | `v0.7.0-plan.md`; `v0.7.0-readiness.md`; `v0.7.0-release-notes-draft.md` (a draft); `v0.7.0-candidate-testing.md` (a plan); `.github/release-notes/v0.7.0.md` (the fragment) |")
                .And.Contain("| `v0.7.0-plan.md` (complete); `v0.7.0-readiness.md`, `v0.7.0-candidate-testing.md` and `v0.7.0-release-notes-draft.md` (§HM);")
                .And.Contain("`.github/release-notes/v0.7.0.md` (`v0.7.0`'s fragment, D201) and its draft, `v0.7.0-release-notes-draft.md` (§HM);")
                // (from §HQ until §IJ the release operation's route named "`v0.7.0-candidate-testing.md` (`v0.7.0`'s gates and its candidate's creation) and
                // `v0.7.0-readiness.md`; `.github/release-notes/v0.7.0.md` (its fragment); records §HM, §HN (candidate #253, D200), §HO (the notes, D201), §HQ
                // (dry run #254, the tag, the publication);"; since §IJ they are its earlier ones)
                .And.Contain("the earlier ones (`v0.7.0-`, `v0.6.1-`, `v0.6.0-` and `v0.4.0-candidate-testing.md` and their `-readiness.md`; records §HM to §HQ, §GT to §HB)")
                .And.Contain("New records take the next free label: decisions D211, technical debt TD-101, open questions #69, validation records §IM, §IN and so on (in `history/validation/ih_v0.7.1.md`, started when `ia_v0.7.1.md` passed"));
            string History = Read("docs", "ai-context", "history", "README.md");
            Assert.That(History, Does.Contain("§BA to §IL in `validation/`").And.Contain("TD-01 to TD-100; open questions #1 to #68;")
                .And.Contain("A new record takes the next free label: §IM, §IN and so on; D211; R9; TD-101; #69; ER-56; business rule §56.")
                .And.Contain("§HM (PR #262's completion, and `v0.7.0`'s release readiness: the assessment, the notes' draft and the candidate plan, 2026-12-14) follows §HL in `validation/hi_v0.7.0.md`"));
            Assert.That(Read("CLAUDE.md"), Does.Not.Contain("§HM"), "the readiness adds nothing to CLAUDE.md");
            // each new document is current, routed and under its size recommendation
            foreach (string Name in new[] { "v0.7.0-readiness.md", "v0.7.0-release-notes-draft.md", "v0.7.0-candidate-testing.md" })
            {
                string Text = Read("docs", "ai-context", Name);
                Assert.That(Text, Does.Contain("\nAuthority: current"), Name);
                Assert.That(System.Text.Encoding.UTF8.GetByteCount(Text), Is.LessThan(60_000), Name);
                Assert.That(Text.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), Name);
            }
            // the core
            string[] Core = { Read("CLAUDE.md"), Read("docs", "ai-context", "README.md"), Read("docs", "ai-context", "current-state.md") };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_850), "at least the margin §GS left (3,850)");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            Assert.That(Paragraph("**The core's headroom** [V]"), Does.Contain("At `b5e88e6` the core was 122,135 characters (`CLAUDE.md` 45,687, the router 51,565, `current-state.md` 24,883): 3,865 below the tests' cap of 126,000")
                // (the core as §HM left it; since §HN the core is §HN's: V070Candidate253Tests)
                .And.Contain("is 121,927 after it (45,687, 51,778 and 24,462)")
                .And.Contain("4,073 below the tests' cap of 126,000, 8,073 below the policy's warning at 130,000 and 18,073 below its limit of 140,000"));
            Assert.That(Regex.Matches(Current() + "\n" + PublicationTests.StateUntilHN() + "\n" + PublicationTests.StateUntilHO(), @"(Former (text|lines|line)|former text|The full text): [^\n]*§HM\b", Loose).Count, Is.GreaterThanOrEqualTo(7), "the seven rewritten places of the current state that had a former text name §HM");
            // the blocks §HM moved, each unchanged and named in its place
            string Moved = Record()[Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)..];
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record()), Is.EqualTo(12), "§HM holds seven blocks of the current state and five rows or lines of the router");
            Assert.That(Regex.Matches(Moved, @"(?m)^- \*\*[^\n]*; `\.\./\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(7));
            Assert.That(Regex.Matches(Moved, @"(?m)^- \*\*[^\n]*; `\.\./\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(5));
            Assert.That(PublicationTests.StateUntilHM(), Does.Contain("Last verified: 2026-12-14 UTC (after `v0.7.0`'s PR F, §HL;")
                .And.Contain("- Authorized now (the maintainer's instruction of 2026-12-14 UTC, after Microsoft 365 Copilot's review of PR E: `v0.7.0`'s PR F)"));
            Assert.That(PublicationTests.MovedHM("Open risks: the Unraid milestone and container Beam"), Does.Contain("Proven since §GL: `--user 99:100`, with its folder-ownership condition."));
        }
    }
}
