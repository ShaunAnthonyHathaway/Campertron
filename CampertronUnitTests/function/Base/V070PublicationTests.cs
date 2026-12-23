using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §HQ, read as files of the repository: PR #266's completion; the pre-tag dry run #254 (G7); the tag `v0.7.0`, pushed
    // once, and Release run #255, which published it at its attempt 4 after three attempts without a macOS arm64 runner (G8); the
    // GitHub release, its seventeen assets, the attestations and GHCR's tags, verified (G9); the same identity in the current state,
    // the release index and the release history; the gates, the plan and the readiness after the publication, with the README's and
    // the site's edits (G10) owed and not claimed; the roadmap's open question; the labels; the core and the text §HQ moved out of
    // it. Read-only; nothing is run, fetched or written.
    public class V070PublicationTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

        private const string TagObject = "e92cb0244078c26965a369cc22856ed8c0f94c6b";
        private const string Commit = "d3a5d872d368756e251253c6e960bdc53133fffb";
        private const string Tree = "6b2ce4db72fc13da1ad8f22333e08c1eac52883f";
        private const string RunId = "49586168137";
        private const string ReleaseId = "483757107";
        private const string Body = "667ff33d0f3cdc7aded9b8e56dd687b34fa6d6d6d49859a3573321d8594d8a99";
        private const string Image = "sha256:83a52c568ad840819a3ac30d4a1f6e89dd0d30b3a32af76481f7fa8299274949";

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Context(string Name) => Read("docs", "ai-context", Name);
        private static string Current() => Context("current-state.md");
        private static string Record() => PublicationTests.RecordHQ();

        // §HQ without the blocks it moved out of the core, which keep the former text as it was
        private static string Written() => Record()[..Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)];

        // a paragraph of §HQ from its bold lead to the next bold lead at a line's start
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

        private static List<string[]> Rows(string Text, string FirstCell) =>
            Regex.Matches(Text, @"^\| *(" + FirstCell + @") *\|([^\n]*)\|[ \t]*$", RegexOptions.Multiline)
                .Select(M => new[] { M.Groups[1].Value.Trim() }.Concat(M.Groups[2].Value.Split('|').Select(C => C.Trim())).ToArray()).ToList();

        // what no current document may claim after `v0.7.0`'s publication: the deployment of its site's update (until §HS the README's edits
        // too, which §HS made: V070ReadmeTests; until §HT the site's, which §HT made, and whose deployment §HU records as done: V070WebsiteTests
        // and V071PlanTests), a later version's work (v0.7.1's decisions and plan are made since §HU, its implementation isn't),
        // an announcement, a person's test of the published files, or a change of what is final
        private const string Not = @"(?<!\b(not|no|nothing|never|until|before|once|neither|nor)\b[^.\n]{0,60})";
        private static readonly (string What, string Pattern)[] FalseClaims =
        {
            ("the live site names another version", Not + @"\b(live site|campertron\.com)\b[^.;|\n]{0,20}\b(now )?(names?|shows?|says?|serves?) `?v?0\.(?!7\.0\b)\d+\.\d+\b"),
            ("v0.7.1 is implemented or published", Not + @"`v0\.7\.1`('s (implementation|code|release|candidate|tag))? (is|was|has been|has) (now )?(begun|started|done|implemented|released|published|tagged|accepted)\b"),
            ("a later version is begun", Not + @"`v0\.(8\.0|9\.0|10\.0)`('s (audit|scope|work))? (is|was|has been|has) (now )?(approved|authorized|begun|started|done|implemented)\b"),
            ("an announcement happened", Not + @"\bCampertron (was|has been|is now) (publicly )?announced\b|" + Not + @"\bpublic announcement (was|has been|is) (made|done|published)\b"),
            ("a person tested the published release", Not + @"\b(the maintainer|a person|Shaun) (tested|ran|tried) the published (release|files|programs?|image)\b"),
            ("a final artifact was changed", Not + @"\b(tag|asset|assets|notes|body|image) (was|were|has been|have been) (moved|recreated|replaced|edited|re-tagged|deleted)\b"),
        };

        internal static List<string> Claims(string Text) => FalseClaims.Where(C => Regex.IsMatch(Text, C.Pattern, Loose)).Select(C => C.What).ToList();

        // the current documents §HQ changed, each by its name
        private static IEnumerable<(string Name, string Text)> State() => new[]
        {
            "current-state.md", "README.md", "v0.7.0-plan.md", "v0.7.0-readiness.md", "v0.7.0-candidate-testing.md", "v0.7.0-release-notes-draft.md", "release-process.md", "roadmap-plans.md", "open-questions.md"
        }.Select(N => (N, Context(N))).Append(("§HQ", Written()));

        // ---- the rule the tests use ----

        [TestCase("campertron.com now names `v0.7.1`.", "the live site names another version")]
        [TestCase("The live site serves 0.6.1.", "the live site names another version")]
        [TestCase("`v0.7.1` is implemented.", "v0.7.1 is implemented or published")]
        [TestCase("`v0.7.1`'s code has begun.", "v0.7.1 is implemented or published")]
        [TestCase("`v0.7.1` was published.", "v0.7.1 is implemented or published")]
        [TestCase("`v0.8.0`'s audit has begun.", "a later version is begun")]
        [TestCase("Campertron was announced.", "an announcement happened")]
        [TestCase("The maintainer tested the published release.", "a person tested the published release")]
        [TestCase("The tag was recreated.", "a final artifact was changed")]
        public void AFalseClaim_IsSeen(string Sentence, string Expected)
        {
            Assert.That(Claims(Sentence), Is.EqualTo(new[] { Expected }));
        }

        [TestCase("The README's edits for `v0.7.0` are owed (G10), each with its own approval.")]
        [TestCase("No person has tested the published files.")]
        [TestCase("It was never moved, deleted or recreated.")]
        [TestCase("Nothing of `v0.7.1` is implemented.")]
        [TestCase("`v0.7.0` is published, and its tag is final.")]
        public void ADenial_IsNoClaim(string Sentence)
        {
            Assert.That(Claims(Sentence), Is.Empty);
        }

        // ---- the record ----

        [Test]
        public void RecordHQ_StartsItsOwnFile_HasNoPlaceholderOrPrivateValue_AndNamesEachApproval()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "hq_v0.7.0.md");
            Assert.That(File_, Does.StartWith("# Validation records from §HQ: `v0.7.0`'s publication\n\n> **Historical record — not current authority.**"));
            Assert.That(Regex.Matches(File_, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value).First(), Is.EqualTo("HQ"), "the file's first record");
            Assert.That(Read("docs", "ai-context", "history", "validation", "hi_v0.7.0.md"), Does.Not.Contain("\n### HQ."), "§HQ is not in the file of §HI to §HP");
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(File_), Is.LessThan(250_000));
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(File_, Does.Not.Contain("TBM-").And.Not.Match("@[A-Z]+@").And.Not.Contain("/home/"), "every placeholder filled, no home folder");
            Assert.That(Regex.Matches(File_, @"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").Select(M => M.Value), Is.Empty, "no address");
            Assert.That(Regex.IsMatch(File_, @"[\w.+-]+@[\w-]+\.[a-z]{2,}"), Is.False, "no e-mail address");
            Assert.That(Regex.IsMatch(Written(), @"\b[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{4}\b"), Is.False, "no setup or pairing code");
            string[] Controls = Regex.Matches(Record(), @"(?m)^\| (WQ\d{2}) \| [^|\n]+ \| [^|\n]+ \|$").Select(M => M.Groups[1].Value).ToArray();
            Assert.That(Controls, Is.EqualTo(Enumerable.Range(1, Controls.Length).Select(I => $"WQ{I:00}")).And.Length.GreaterThanOrEqualTo(10));
            Assert.That(Paragraph("**The negative controls** [V]"), Does.Contain($"(WQ01 to WQ{Controls.Length:00};"));
            Assert.That(Context("history/README.md"), Does.Contain("\n| §HQ, with the text moved from `../current-state.md` and `../README.md` (the router) on 2026-12-15 UTC").And.Contain($"the negative controls WQ01 to WQ{Controls.Length:00};"));
            string Approvals = Paragraph("**The approvals** [V]");
            Assert.That(Regex.Matches(Approvals, "\n- \"").Count, Is.EqualTo(6), "six instructions, each for its own step");
            Assert.That(Approvals, Does.Contain("\"Shaun has explicitly approved G7.\"").And.Contain("\"one targeted rerun of the failed G7 Release workflow job\"").And.Contain("\"Shaun has explicitly approved G8.")
                .And.Contain("\"up to THREE targeted recovery reruns of Release workflow #255\"").And.Contain("\"Do not begin the README or website update.\""));
        }

        [Test]
        public void PR266sChecks_MergeAndCleanup_AreRecorded()
        {
            Assert.That(Paragraph("**PR #266's checks and merge** [V]"), Does.Contain("base `1fff98e6c3d9d4b413dd36860b4a12a6073f71db`, opened on 2026-12-15 at 14:14:32 UTC; 48 files")
                .And.Contain("the head `465c970bccf1ce5340d402497a1f6670a771e465`").And.Contain("CI #613 (49560355292, `pull_request`, attempt 1, 14:14:38 to 14:24:29 UTC)").And.Contain("\"Total 1986: passed 1923, failed 0\"")
                .And.Contain("It was merged on 2026-12-15 at 14:25:00 UTC as `" + Commit + "` (parents `1fff98e` and `465c970`), a merge commit whose tree is the head's exactly (`" + Tree + "`).")
                .And.Contain("Post-merge CI #614 (49562534936, `push`, attempt 1, 14:25:03 to 14:36:39 UTC) passed in both jobs").And.Contain("the one stash of 2026-11-28 (`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`) was kept"));
            Assert.That(PublicationTests.RecordHP(), Does.Contain("**Owed:** this pull request's checks, merge and cleanup, to the next record (§HQ)."), "what §HP owed");
        }

        [Test]
        public void ThePreTagDryRun_AndTheTagsOnePush_AreRecordedExactly()
        {
            Assert.That(Paragraph("**G7, the pre-tag dry run #254** [V]"), Does.Contain("run 49570145845, dispatched once on 2026-12-15 at 15:00:41 UTC from `master`, on `d3a5d87`, the commit the tag names")
                .And.Contain("- **Attempt 2**, the one approved rerun of the failed job (15:46:22 to 15:52:09 UTC): success, 28 succeeded and 2 skipped.")
                .And.Contain("only Campertron's own version-stamped files and the image's labels differ"));
            string Tag = Paragraph("**The tag** [V]");
            Assert.That(Tag, Does.Contain("`v0.7.0`, annotated, unsigned, as every earlier one, with the message \"Campertron 0.7.0\": object `" + TagObject + "` on `" + Commit + "` (tree `" + Tree + "`)")
                .And.Contain("pushed alone, once, with `git push origin refs/tags/v0.7.0` at 16:12:37 UTC, without force. It was never moved, deleted or recreated."));
            // the notes it published are the approved fragment, unchanged
            byte[] Fragment = System.Text.Encoding.UTF8.GetBytes(Read(".github", "release-notes", "v0.7.0.md"));
            string Hash = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(Fragment));
            Assert.That(Paragraph("**Before the tag** [V]"), Does.Contain("5,935 bytes, SHA-256 `" + Hash + "` (D201)").And.Contain("the accepted body of 11,814 bytes, `" + Body + "`"));
            Assert.That(Fragment, Has.Length.EqualTo(5_935));
        }

        [Test]
        public void ReleaseRun255_TookFourAttempts_ThreeOfThemWithoutARunner_AndNoMoreRerunsThanApproved()
        {
            string Run = Paragraph("**Release run #255** [V]");
            Assert.That(Run, Does.StartWith("**Release run #255** [V] (" + RunId + ", `push` of `v0.7.0`, on `d3a5d87`):"));
            List<string[]> Attempts = Rows(Run, @"\d(?:, approved rerun)?");
            Assert.That(Attempts.Select(A => A[0]), Is.EqualTo(new[] { "1", "2, approved rerun", "3, approved rerun", "4, approved rerun" }));
            Assert.That(Attempts.Take(3).Select(A => A[2]), Is.All.EndsWith(": no runner, cancelled, no step"));
            Assert.That(Attempts.Take(3).Select(A => A[3]), Is.All.EndsWith(": skipped"));
            Assert.That(Attempts.Take(3).Select(A => A[4]), Is.All.EndsWith("nothing published"));
            Assert.That(Attempts[3].Skip(1), Is.EqualTo(new[] { "19:15:41 to 19:19:08", "152830307939: passed, 13 steps", "152830772887, 152832228514: passed", "**30 of 30, published**" }));
            Assert.That(Run, Does.Contain("No product, test or workflow failure occurred in any attempt, and nothing in the repository changed between them.").And.Contain("All three approved reruns were used.")
                .And.Contain("win-x86 as compatibility execution on 64-bit Windows; linux-arm emulated (the transfer and Beam self-tests only)")
                .And.Contain("[I] That a run started in those hours is safer is an inference from this small sample; the cause is GitHub's and not known here."));
            Assert.That(Paragraph("**The published files, run** [V]"), Does.Contain("no person has tested the published files. The maintainer's personal tests were candidate #253's (§HN, D200)."));
        }

        [Test]
        public void TheRelease_HasSeventeenAssets_AndTheSameIdentityEverywhere()
        {
            string Release = Paragraph("**The GitHub release** [V]");
            Assert.That(Release, Does.Contain(ReleaseId + ", \"Campertron 0.7.0\", https://github.com/ShaunAnthonyHathaway/Campertron/releases/tag/v0.7.0").And.Contain("published 2026-12-15 19:19:04 UTC: **immutable, Latest**, not a draft, `prerelease: false`")
                .And.Contain("11,814 bytes, SHA-256 `" + Body + "`").And.Contain("One `v0.7.0` release, no draft."));
            List<string[]> Assets = Rows(Release, @"\d{9}");
            string[] Rids = { "linux-arm", "linux-arm64", "linux-x64", "osx-arm64", "osx-x64", "win-arm64", "win-x64", "win-x86" };
            Assert.That(Assets.Select(A => A[1]), Is.EquivalentTo(new[] { "console", "gui" }.SelectMany(P => Rids.Select(R => "`campertron-" + P + "-0.7.0-" + R + (R.StartsWith("win", StringComparison.Ordinal) ? ".zip" : ".tar.gz") + "`")).Append("`SHA256SUMS.txt`")));
            Assert.That(Assets.Select(A => A[0]), Is.Unique);
            Assert.That(Assets.Select(A => A[3]), Is.Unique.And.All.Match("^`[0-9a-f]{64}`$"));
            Assert.That(Assets.Single(A => A[1] == "`SHA256SUMS.txt`").Skip(2), Is.EqualTo(new[] { "1,670", "`e77da441e62c9a032c95e534b287db5962ab2e6d2bd8e75f98e7bd5aad83600a`" }));
            Assert.That(Paragraph("**The attestations** [V]"), Does.Contain("passed for 17 of 17 files").And.Contain("for the image's three tags").And.Contain("each naming `refs/tags/v0.7.0`, `d3a5d87` and run " + RunId + ", attempt 4"));
            // the current state, the release index, the release history, the readiness and the plan's gates agree with it
            // (the section as it stood from §HQ until §IJ, which moved it when `v0.7.1` was published; since §IJ `v0.7.1` is Latest: V071PublicationTests)
            string Latest = PublicationTests.MovedIJ("Latest release: `v0.7.0`");
            Assert.That(Part(Current(), "Latest release"), Does.Contain("- **`v0.7.1`, Latest and immutable:**").And.Contain("`v0.7.0` is release " + ReleaseId + " (tag object `e92cb024…` on `d3a5d87`, body `667ff33d…`, §HQ)").And.Not.Contain("`v0.7.0`, Latest"));
            foreach (string Value in new[] { "- **`v0.7.0`, Latest and immutable:** the ninth stable version, published 2026-12-15 19:19:04 UTC", "object `" + TagObject + "`", "on commit `" + Commit + "` (tree `" + Tree + "`)",
                "Release run #255 (" + RunId + ") published it at its attempt 4, all 30 jobs", "GitHub release " + ReleaseId + ": immutable, Latest, not a draft, `prerelease: false`; 17 assets", "body 11,814 bytes, SHA-256 `" + Body + "`", "`0.7.0`, `0.7` and `latest` at `" + Image + "` (D59)" })
            {
                Assert.That(Latest, Does.Contain(Value), Value);
            }
            // (the index's last row until §IJ; since §IJ `v0.7.1`'s follows it)
            Assert.That(Part(Context("history/README.md"), "Release index").TrimEnd().Split('\n').Where(L => L.StartsWith("| `v", StringComparison.Ordinal)).SkipLast(1).Last(),
                Is.EqualTo("| `v0.7.0` | 2026-12-15 19:19:04 | `e92cb024` → `d3a5d87` | " + RunId + " | " + ReleaseId + " | §HQ |"));
            string Entry = Context("history/releases.md")[Context("history/releases.md").IndexOf("\n**`v0.7.0`, published 2026-12-15 19:19:04 UTC** [V]\n", StringComparison.Ordinal)..];
            string Publication = Part(Context("v0.7.0-readiness.md"), "The publication");
            foreach (string Value in new[] { TagObject, Commit, RunId, ReleaseId })
            {
                Assert.That(Entry, Does.Contain(Value), "the release history gives " + Value);
                Assert.That(Publication, Does.Contain(Value), "the readiness gives " + Value);
            }
            Assert.That(Entry, Does.Contain(Tree).And.Contain(Body).And.Contain(Image).And.Contain("attempts 1 to 3 published nothing"));
        }

        [Test]
        public void Ghcr_MovedOnlyForward_AndV061IsUnchanged()
        {
            Assert.That(Paragraph("**GHCR** [V]"), Does.Contain("`0.7.0`, `0.7` and `latest` at the index `" + Image + "`").And.Contain("41 tags became 44: `0.7.0`, `0.7` and the attestation's `sha256-83a52c56…` were created and `latest` moved forward")
                .And.Contain("No other tag moved or went: `0.6.1` and `0.6` at `sha256:61f32d4afc3219bc905baef44dc281a03917ba872637655d2c87f8544274fff8`, `0.6.0` at `sha256:5d5dcad211729a990763395a4be3d97fdff3de055fdc3cdf02de4da255e94b58`"));
            Assert.That(Part(Context("release-process.md"), "Versions, candidates and publication"), Does.Contain("- [V] `v0.7.0` (Release run #255, at its attempt 4) created `0.7.0` and `0.7` and moved `latest` forward from `0.6.1`'s image, while `0.6.1`, `0.6` and the older tags stayed, all read back anonymously (§HQ)."));
            Assert.That(Paragraph("**`v0.6.1` and the rest, unchanged** [V]"), Does.Contain("`v0.6.1` (release 479468453, tag object `6376b3cb…` on `72b4f3d`, 17 assets, body `f924961cd31d716e5c082fa614b7e86be909957a65e32c1ba85a2a36bee5361b`) changed only in no longer being Latest."));
            // (the section as it stood from §HQ until §IJ, moved unchanged to §IJ; since §IJ `0.7.0` stays at its image: V071PublicationTests)
            Assert.That(PublicationTests.MovedIJ("Latest release: `v0.7.0`"), Does.Contain("`0.6.1` and `0.6` unchanged at `sha256:61f32d4a…`").And.Contain("`v0.6.1` is release 479468453 (tag object `6376b3cb…` on `72b4f3d`, body `f924961c…`, §HB)")
                .And.Contain("`v0.7.0` is final, like `v0.1.x` to `v0.6.1`: its tag, release, body, assets, attestations and GHCR tag `0.7.0` are never changed, and a fix is a new version."));
        }

        // ---- the current documents ----

        [Test]
        public void TheCurrentState_SaysPublished_AuthorizesTheseRecordsAlone_AndKeepsEachLaterStepItsOwnApproval()
        {
            string Now = Current();
            string Position = Part(Now, "Roadmap position");
            // (as the current state said it from §HQ until §HR, which moved each line it rewrote; V070StandInCountTests reads it since)
            Assert.That(PublicationTests.MovedHR("The top: Last verified") + PublicationTests.MovedHR("Repository: `master`"), Does.Contain("Last verified: 2026-12-15 UTC (after `v0.7.0`'s publication, §HQ;").And.Contain("- `master` is `v0.7.0`'s source commit `d3a5d87` (tree `6b2ce4db…`; PR #266's merge) plus its publication's records (§HQ)"));
            Assert.That(PublicationTests.ChangesSinceV070UntilIJ(), Does.Contain("- **`v0.7.0`'s publication records:** PR #267; §HQ.\n"));
            Assert.That(PublicationTests.MovedHR("§Changes on `master` since `v0.7.0`: the merges"), Does.Contain("PR #266's merge is recorded in §HQ; PR #267's is owed to the next record."));
            Assert.That(Part(Now, "Changes on `master` since `v0.6.1`"), Is.EqualTo("\nUntil `v0.7.0`'s publication: this section's list moved unchanged to `history/validation/hq_v0.7.0.md` §HQ on 2026-12-15.\n"));
            Assert.That(Position, Does.Contain("- **`v0.7.0`, the desktop-managed web interface, is published** (2026-12-15, D195 to D201, §HQ; `v0.7.0-plan.md`)").And.Contain("Its six pull requests, A to F (PR #257 to PR #262, §HG to §HL), are complete.").And.Contain("**Its gates G1 to G10 are done**"));
            Assert.That(PublicationTests.MovedHU("Roadmap position: `v0.7.0`'s gates"), Does.StartWith("  **Its gates G1 to G9 are done**"), "until §HU");
            Assert.That(PublicationTests.MovedHR("Roadmap position: authorized now").TrimEnd('\n'), Is.EqualTo(
                "- Authorized now (the maintainer's approval, by the instruction of 2026-12-15 UTC, after Microsoft 365 Copilot's review of the completed `v0.7.0` report): these records alone (§HQ), their pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            // (as the current state said it from §HT until §HU, which moved these lines; V071PlanTests reads them since)
            string UntilHU = PublicationTests.MovedHU("Roadmap position: authorized now, not authorized and what is next");
            string NotAuthorized = UntilHU.Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "a rerun", "another dispatch", "publication recovery", "a replaced asset", "a moved or recreated tag", "another candidate or version", "a change of the notes or the product", "a workflow change",
                "a manual Pages run", "another deployment or a deployment's recovery", "a DNS, Cloudflare or Pages setting", "a change of `campertron-unraid`, its template or the listing", "a hosted setting or ruleset", "`v0.7.1`'s audit and an announcement" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(PublicationTests.MovedHT("Roadmap position: authorized now, not authorized and what is next"), Does.Contain("then the site's update (G10's site part), with its own approval (a site merge publishes it)"));
            Assert.That(UntilHU, Does.Contain("- Next: Microsoft 365 Copilot's review of the site's report; then, if wanted, each with its own approval, the guides' two example versions and TD-91's and TD-92's corrections.")
                .And.Contain("its exact scope needs its own read-only audit and the maintainer's approval, and the order after it is open question #68's; nothing later is pulled forward."));
            Assert.That(Regex.Matches(Position, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
            foreach ((string Name, string Text) in State())
            {
                Assert.That(Claims(Text), Is.Empty, Name);
            }
            // the totals are test-coverage's account of §HQ
            Match Baseline = Regex.Match(PublicationTests.MovedHR("Repository: the validation baseline"), @"- The \.NET validation baseline since §HQ: ([\d,]+) tests \(([\d,]+) unit, ([\d,]+) GUI, ([\d,]+) web;");
            Assert.That(Baseline.Success, Is.True);
            Assert.That(Context("test-coverage.md"), Does.Contain("counted the same way: " + Baseline.Groups[2].Value + ", " + Baseline.Groups[3].Value + " and " + Baseline.Groups[4].Value + " cases in 240, 52 and 69 classes; 13 new test methods (25 cases)"));
            Assert.That(Baseline.Groups[1].Value, Is.EqualTo("8,303"));
        }

        [Test]
        public void TheGatesThePlanAndTheReadiness_SayG7ToG9Done_AndG10Owed_AsTheReadmeAndTheSiteShow()
        {
            List<string[]> Gates = Rows(Part(Context("v0.7.0-candidate-testing.md"), "The gates, in order"), @"G\d+");
            Assert.That(Gates.Select(G => G[0]), Is.EqualTo(Enumerable.Range(1, 10).Select(I => $"G{I}")));
            Assert.That(Gates[0][2], Does.EndWith("the publication's before its records, §HQ's before TD-93's correction, §HR's before the README's edits (the instructions of 2026-12-15) and §HS's before the site's update (the instruction of 2026-12-16); since then the maintainer's next instructions followed the site's report, for the read-only audit and `v0.7.1`'s PR 1 (2026-12-16, §HU)"));
            Assert.That(Gates[6][2], Does.StartWith("**passed**: Release dry run #254 (49570145845) on `d3a5d87`").And.EndWith("(record §HQ)"));
            Assert.That(Gates[7][2], Does.StartWith("**done**: the tag object `e92cb024…` on `d3a5d87`, pushed once on 2026-12-15 at 16:12:37 UTC; Release run #255 (" + RunId + ") published it at its attempt 4"));
            Assert.That(Gates[8][2], Is.EqualTo("**done**: verified on 2026-12-15 (record §HQ)"));
            Assert.That(Gates[9][2], Does.EndWith("**the site's part done**: PR #270, approved by the maintainer's instruction of 2026-12-16 (record §HT), deployed by its merge and checked live (record §HU)"));
            Assert.That(Part(Context("v0.7.0-plan.md"), "Where it stands"), Does.Contain("- **The publication** (§HQ): the pre-tag dry run #254 on `d3a5d87`").And.Contain("`v0.7.0` is final: a fix is a new version.")
                .And.Contain("- **The site** (§HT, PR #270): its update (G10's site part), with its own approval:").And.Contain("- **Closed:** nothing of G1 to G10 is left (§HU, 2026-12-16)."));
            string Readiness = Context("v0.7.0-readiness.md");
            Assert.That(Regex.Match(Readiness, @"(?m)^## (.+)$").Groups[1].Value, Is.EqualTo("The publication"), "read first");
            Assert.That(Part(Readiness, "The publication"), Does.Contain("**Classification: published and verified.**").And.Contain("- **Not authorized:** a change of the tag, the release, its notes, its assets or its image;"));
            Assert.That(Context("v0.7.0-release-notes-draft.md"), Does.Contain("**Published:** since 2026-12-15 (record §HQ)"));
            // what was owed is what the files showed: §HQ's records changed neither the README, whose edits §HS made, nor the site, which §HT changed
            Assert.That(PublicationTests.MovedHS("§Changes on `master` since `v0.7.0`: the merges, README and site"), Does.Contain("but the README's note still says that it is being prepared, and the README (its current release, its Docker command) and `site/` still name `v0.6.1`"));
            Assert.That(WebsiteTests.PageOfV061(), Does.Contain("Current release: <a href=\"https://github.com/ShaunAnthonyHathaway/Campertron/releases/tag/v0.6.1\">").And.Not.Contain("0.7.0"));
            Assert.That(PublicationTests.MovedHS("§Changes on `master` since `v0.7.0`: the merges, README and site"), Does.Contain("the README (its current release, its Docker command) and `site/` still name `v0.6.1`, one release behind since §HQ: their edits for `v0.7.0` are owed (G10;"));
            Assert.That(Paragraph("**Owed** [V]"), Does.Contain("- G10, the README:").And.Contain("- G10, campertron.com (`site/`), after the README:").And.Contain("TD-79, TD-91, TD-92 and open question #68 stay open."));
        }

        [Test]
        public void TheRoadmap_WasUnchangedByThePublication_AndQuestion68StayedOpenUntilD202()
        {
            // (§HQ changed neither; D202 decided both on 2026-12-16, §HU: the question's record is in the history file, below its answer, and
            // the roadmap's lines as they were are in §HU: V071PlanTests reads what they say since)
            string Question = Context("history/open-questions.md");
            Question = Question[Question.IndexOf("\n### #68\n", StringComparison.Ordinal)..];
            Assert.That(Question, Does.Contain("Which roadmap after `v0.7.0` is current? **Open;").And.Contain("(2026-12-15, §HQ) names the same order again: `v0.7.1`, expanded notification providers, proposed next")
                .And.Contain("so nothing recorded changed.").And.Contain("until then the documents keep D169's and D129's."));
            string Boundaries = Part(Current(), "Roadmap boundaries"), Former = PublicationTests.MovedHU("Roadmap boundaries: the announcement, after `v1.0.0` and the other notification providers");
            int[] Order = new[] { "  `v0.7.0` Desktop-managed Web interface", "  `v0.8.0` Installer and distribution foundations", "  `v0.9.0` Operational resilience", "  `v0.10.0` Stabilization and formal 1.0 readiness" }
                .Select(V => Boundaries.IndexOf(V, StringComparison.Ordinal)).ToArray();
            Assert.That(Order, Is.Ordered.And.All.GreaterThan(0), "the recorded order (D169), which D202 kept");
            Assert.That(new[] { "`v1.1.0` calendar and date selection", "`v1.2.0` Updates and Distribution Management" }.Select(V => Former.IndexOf(V, StringComparison.Ordinal)), Is.Ordered.And.All.GreaterThan(0), "D129's numbers until D202");
            Assert.That(Former, Does.Contain("Other notification providers").And.Contain("no version assigned (D169)").And.Not.Contain("v0.7.1"));
            Assert.That(Context("decisions.md"), Does.Contain("A new decision takes the next free ID, D211").And.Not.Contain("| D211 |"), "D202, §HU's, is the one after D201");
            Assert.That(Context("technical-debt.md"), Does.Not.Contain("\n| TD-101 |").And.Contain("**After `v0.7.0`'s publication** [V] (2026-12-15, §HQ): no occurrence"));
            Assert.That(Context("open-questions.md"), Does.Not.Contain("| #69 |"));
        }

        // ---- the labels and the core ----

        [Test]
        public void TheRoutesAndLabels_NameRecordHQ_AndTheNextFreeLabels()
        {
            Assert.That(Context("README.md"), Does.Contain("| `v0.7.0`, the desktop-managed web interface (D195; published): the decisions M1 to M7").And.Contain("its pre-tag dry run, its tag and its publication (§HQ); its evidence: records §HG to §HQ (PR B to PR F: D196 to D199) |")
                .And.Contain("New records take the next free label: decisions D211, technical debt TD-101, open questions #69, validation records §IM, §IN and so on (in `history/validation/ih_v0.7.1.md`, started when `ia_v0.7.1.md` passed its size recommendation;"));
            string Table = Context("task-routing.md");
            // (from §HQ until §IJ the release operation's route named `v0.7.0`'s documents and records §HM to §HQ, §HQ the last release's record,
            // and the release verification's route ended with §HQ; since §IJ they are the earlier ones, §IJ the last: V071PublicationTests)
            Assert.That(Table, Does.Contain("the earlier ones (`v0.7.0-`, `v0.6.1-`, `v0.6.0-` and `v0.4.0-candidate-testing.md` and their `-readiness.md`; records §HM to §HQ, §GT to §HB)").And.Contain("; §HQ for `v0.7.0`; §HB for `v0.6.1`;")
                .And.Contain("§HB (`v0.6.1`), §HQ (`v0.7.0`), §IJ (`v0.7.1`); history/releases").And.Contain("| `v0.7.0`: the desktop-managed web interface (D195; its pull requests A to F; its readiness; candidate #253; its curated notes; published) |"));
            string History = Context("history/README.md");
            Assert.That(History, Does.Contain("§BA to §IL in `validation/`").And.Contain("A new record takes the next free label: §IM, §IN and so on; D211; R9; TD-101; #69; ER-56; business rule §56.")
                .And.Contain("| §HI to §HP | `validation/hi_v0.7.0.md` (§Validation record index) |").And.Contain("| §HQ to §HZ | `validation/hq_v0.7.0.md` (§Validation record index) |")
                .And.Contain("starts a new file, `validation/hq_v0.7.0.md`, named for the version it closes; §HI to §HP stay in `hi_v0.7.0.md`."));
            Assert.That(Context("maintainer-procedures.md"), Does.Contain("with the next free label, §IM or later"));
        }

        [Test]
        public void TheCore_KeepsItsHeadroom_AndRecordHQHoldsTheTextItMoved()
        {
            string[] Core = { Read("CLAUDE.md"), Context("README.md"), Current() };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_850), "at least the margin §GS left (3,850)");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            Match Sizes = Regex.Match(Paragraph("**The validation** [V]"), @"has ([\d,]+) characters, ([\d,]+) before: ([\d,]+) below the tests' cap of 126,000 and ([\d,]+) below the policy's limit of 140,000\.");
            Assert.That(Sizes.Success, Is.True);
            int[] Numbers = Sizes.Groups.Cast<Group>().Skip(1).Select(G => int.Parse(G.Value.Replace(",", ""))).ToArray();
            Assert.That(new[] { Numbers[0] + Numbers[2], Numbers[0] + Numbers[3] }, Is.EqualTo(new[] { 126_000, 140_000 }), "the record's numbers agree");
            Assert.That(Numbers[0], Is.LessThan(Numbers[1]), "the core got smaller");
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record()), Is.EqualTo(13), "§HQ holds twelve blocks of the current state and one of the router");
            Assert.That(PublicationTests.StateUntilHQ(), Does.Contain("Last verified: 2026-12-15 UTC (after the routing table's move, §HP;").And.Contain("- **`v0.6.1`, Latest and immutable:**")
                .And.Contain("then the pre-tag dry run (G7, one manual dispatch on this pull request's merge:"));
            Assert.That(PublicationTests.ChangesSinceV061UntilHQ(), Does.Contain("- **`v0.6.1`'s publication records:** PR #252; §HB.\n").And.Contain("PR #266; §HP.\n").And.Contain("\nREADME and site (D87): since §HC the README names the published `v0.6.1`"));
            Assert.That(Part(Current(), "Changes on `master` since `v0.7.1`"), Does.Contain("\nKept: unpromoted until the public announcement"), "kept in the current state (since §IJ in its list since `v0.7.1`)");
            Assert.That(PublicationTests.MovedHQ("The router's maintenance: the next labels"), Does.Contain("validation records §HQ, §HR and so on (in `history/validation/hi_v0.7.0.md`,"));
        }
    }
}
