using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §HB, read as files of the repository: PR #251's completion; the pre-tag Release dry run #246 (G7); the tag `v0.6.1`
    // and its one push and Release run #247, which published it (G8); the GitHub release, its seventeen assets and attestations,
    // GHCR's tags and the image's manifests, verified (G9); what is claimed by kind and what is not; the current state, the
    // readiness and the plans after the publication, which keep G10 to G15 each its own; the routes, the labels and the history
    // index; and the core's headroom with the blocks §HB moved out of it first. Read-only; nothing is run, fetched or written.
    public class V061PublicationTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Multiline;

        private const string TagObject = "6376b3cb0b1806cefb890b53c3c372dbaefa92be";
        private const string Commit = "72b4f3d6842d369ffdcd3ca5c4ce86cb5c614c1e";
        private const string Tree = "e62ca886aaa9efbfa40a5f48b2213f16ae3c50a7";
        private const string RunId = "48973885777";
        private const string ReleaseId = "479468453";
        private const string Body = "f924961cd31d716e5c082fa614b7e86be909957a65e32c1ba85a2a36bee5361b";
        private const string Image = "sha256:61f32d4afc3219bc905baef44dc281a03917ba872637655d2c87f8544274fff8";

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Record() => PublicationTests.RecordHB();

        // §HB without the blocks it moved out of the core, which keep the former text as it was
        private static string Written()
        {
            string Record_ = Record();
            int Moved = Record_.IndexOf("**The text moved from the core**", StringComparison.Ordinal);
            Assert.That(Moved, Is.GreaterThan(0));
            return Record_[..Moved];
        }

        // a paragraph of §HB from its bold lead to the next bold lead at a line's start
        private static string Paragraph(string Lead)
        {
            string Written_ = Written();
            int Start = Written_.IndexOf("\n" + Lead, StringComparison.Ordinal);
            Assert.That(Start, Is.GreaterThan(0), Lead);
            Match Next = Regex.Match(Written_[(Start + 1)..], @"\n\*\*[^\n]*\*\*");
            return Next.Success ? Written_[(Start + 1)..(Start + 1 + Next.Index)] : Written_[(Start + 1)..];
        }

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

        // what no current document may claim after the publication, each by a rule a sentence says it is seen by (from §HB until
        // §HC also that the README names v0.6.1 or that its edits are done; since §HC, G10's README part, that is true, and only
        // the site's stays a false claim: V061ReadmeTests reads the README's edits; since §HD, G10's site part, the site's is true
        // too, and its readers leave it out, while its deployment stays unclaimed until the next record: V061WebsiteTests; since §HE,
        // its deployment's record, the site was deployed: V061SiteDeploymentTests)
        internal static readonly (string What, string Pattern)[] FalseClaims =
        {
            ("the site names v0.6.1", @"\b(the )?site('s)? (now )?(names?|shows?|says?) `?v?0\.6\.1`?\b|\b(the )?site('s)? (edits?|update) (for `v0\.6\.1` )?(is|are|was|were|has been|have been) (done|made|merged|deployed|published)\b"),
            ("the site was deployed", @"\b(the )?site (was|has been|is) (now )?(deployed|published|updated)\b|\bPages (run )?#6\b"),
            ("the template has its Beam port", @"\b(the )?template (now has|now carries|now publishes|has gained|gained|was given) (its |a |the )?Beam (receive )?port\b|\bcampertron-unraid`? (was|is|has been) (changed|updated|corrected)\b"),
            // (until §HF one claim, "a submission or an announcement happened"; since §HF two, because Campertron was submitted and
            // is listed, which UnraidMilestoneCompleteTests.TrueSinceHF names, and nothing is announced)
            ("a submission happened", @"(?<!\b(nothing|never|not|no)\b[^.\n]{0,20})\b(was|has been|is now) (submitted|listed)\b|\bCampertron is (now )?listed\b"),
            ("an announcement happened", @"(?<!\b(nothing|never|not|no)\b[^.\n]{0,20})\b(was|has been|is now) announced\b|\bCampertron (was|has been|is now) announced\b"),
            ("something was rerun or recovered", @"(?<!\b(no|or|nothing|never)\b[^.\n]{0,30})\b(a |the )?(rerun|recovery|second dispatch) (was|has been) (made|done|run|needed)\b|(?<!\b(nothing|never|not)\b[^.\n]{0,20})\b(was|were) (rerun|recovered|re-tagged|moved by hand)\b"),
            ("a person tested the published release", @"\b(the maintainer|a person|Shaun) (tested|ran|tried) the published (release|programs?|image)\b|\bpersonal tests? (of|on) the published release (passed|ran)\b"),
        };

        internal static List<string> Claims(string Text) =>
            FalseClaims.Where(C => Regex.IsMatch(Text, C.Pattern, Loose)).Select(C => C.What).ToList();

        // the current documents §HB changed, each by its name
        private static IEnumerable<(string Name, string Text)> State() => new[]
        {
            ("current-state.md", Current()), ("v0.6.1-plan.md", Read("docs", "ai-context", "v0.6.1-plan.md")), ("unraid-ca-plan.md", Read("docs", "ai-context", "unraid-ca-plan.md")),
            ("v0.6.1-readiness.md", Part(Read("docs", "ai-context", "v0.6.1-readiness.md"), "The publication")), ("v0.6.1-candidate-testing.md", Read("docs", "ai-context", "v0.6.1-candidate-testing.md")),
            ("v0.6.1-release-notes-draft.md", Read("docs", "ai-context", "v0.6.1-release-notes-draft.md")), ("§HB", Written()),
        };

        [Test]
        public void TheFalseClaims_AreSeen_AndTheirDenialsAreNot()
        {
            foreach (string Sentence in new[] { "The site now names v0.6.1.", "The site's update for `v0.6.1` is done.", "The site was deployed.", "The template now has its Beam port.", "Campertron is now listed.", "Campertron has been announced.",
                "A rerun was made.", "The tag was moved by hand.", "The maintainer tested the published release." })
            {
                Assert.That(Claims(Sentence), Is.Not.Empty, "seen: " + Sentence);
            }
            foreach (string Sentence in new[] { "The README and the site still name `v0.6.0` as the current release.", "The template in `campertron-unraid` has no Beam receive port yet (G11).",
                "No person tested the published release.", "Nothing was submitted, and the portal showed no stored draft.", "The README now names v0.6.1.", "The README's edits for `v0.6.1` are done.", "The milestone is paused until the template carries the Beam receive port.", "Nothing failed, so no recovery, rerun or second dispatch was needed, asked for or made.", "The publication was verified; nothing was rerun or recovered." })
            {
                Assert.That(Claims(Sentence), Is.Empty, "a denial is no claim: " + Sentence);
            }
        }

        // ---- the record ----

        [Test]
        public void RecordHB_StartsItsOwnFile_WithItsLabel_AndHasNoPlaceholderOrPrivateValue()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "hb_v0.6.1.md");
            Assert.That(File_, Does.StartWith("# Validation records from §HB: `v0.6.1`'s publication\n\n> **Historical record — not current authority.**"));
            Assert.That(File_, Does.Contain("\n### HB. PR #251's completion, and `v0.6.1`'s pre-tag dry run #246, tag, publication and the records after it\n"));
            // (until §HC the file held §HB alone; since §HC §HB and §HC, in that order: V061ReadmeTests; since §HD §HD after them:
            // V061WebsiteTests; since §HE §HE: V061SiteDeploymentTests; since §HF §HF: UnraidMilestoneCompleteTests)
            Assert.That(Regex.Matches(File_, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value).Take(4), Is.EqualTo(new[] { "HB", "HC", "HD", "HE" }), "the file holds §HB, then §HC, §HD and §HE");
            Assert.That(Read("docs", "ai-context", "history", "validation", "gu_v0.6.1.md"), Does.Not.Contain("\n### HB."), "§HB is not in the file of §GU to §HA");
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(File_), Is.LessThan(250_000));
            Assert.That(File_.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no line over 1,000 characters");
            Assert.That(File_, Does.Not.Contain("PENDING"), "every placeholder filled");
            // no private value: no address but loopback, no e-mail address, no home folder but the evidence folders' ~ form
            Assert.That(Regex.Matches(File_, @"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").Select(M => M.Value).Where(V => V != "127.0.0.1"), Is.Empty);
            Assert.That(Regex.IsMatch(File_, @"[\w.+-]+@[\w-]+\.[a-z]{2,}"), Is.False, "no e-mail address");
            Assert.That(File_, Does.Not.Contain("/home/").And.Not.Contain("campertron-v061-candidate-242"));
            Assert.That(Written(), Does.Contain("`~/campertron-v061-release-evidence/`").And.Contain("`~/campertron-v061-pretag/`"));
        }

        [Test]
        public void TheApprovals_AreRecordedSeparately_AndNothingBeyondThemWasDone()
        {
            string Approvals = Paragraph("**The approvals this record covers** [V]");
            Assert.That(Approvals, Does.Contain("1. \"CAMPERTRON v0.6.1 G7 PRE-TAG DRY RUN AND RELEASE READINESS VALIDATION\"")
                .And.Contain("2. \"CAMPERTRON v0.6.1 G8 RELEASE TAG AND AUTHORIZED PUBLICATION\"").And.Contain("\"Shaun has explicitly approved G8.\"")
                .And.Contain("creating the tag `v0.6.1` on exactly `" + Commit + "` (tree `" + Tree + "`) and pushing it once")
                .And.Contain("\"Do not tag a newer documentation commit.\"")
                .And.Contain("Not authorized by it: a manual rerun, another dispatch, publication recovery, a replaced asset, a moved or recreated tag,")
                .And.Contain("a Community Applications submission and a public announcement.")
                .And.Contain("Nothing failed, so no recovery, rerun or second dispatch was needed, asked for or made."));
            string Unchanged = Paragraph("**Unchanged and not done** [V]");
            Assert.That(Unchanged, Does.Contain("No rerun, no second dispatch, no recovery, no release, asset, image or tag made, moved or edited by hand; the site was neither changed nor deployed; `campertron-unraid` stays at `20b2584`;")
                .And.Contain("no Community Applications submission; nothing was announced."));
            Assert.That(Written(), Does.Contain("Documents and record tests only; no product code, project file, workflow, Dockerfile, dependency, release note or package; no README, site, Pages, Cloudflare, DNS, ruleset or hosted-setting change; no announcement."));
            // (since §HD, G10's site part, the site names v0.6.1 and its update is made: V061WebsiteTests reads what stays false;
            // since §HE the site is deployed: V061SiteDeploymentTests; since §HF the Unraid milestone's gates are done:
            // UnraidMilestoneCompleteTests, and §HB's own text keeps every claim false)
            foreach ((string Name, string Text) in State())
            {
                Assert.That(UnraidMilestoneCompleteTests.StillFalse(Claims(Text).Where(C => C is not ("the site names v0.6.1" or "the site was deployed"))), Is.Empty, Name);
                Assert.That(Claims(Text), Does.Not.Contain("an announcement happened"), Name);
            }
        }

        [Test]
        public void Pr251sCompletion_AndThePreTagDryRun246_AreRecordedWithTheirIdentities()
        {
            string A = Paragraph("**A. PR #251's completion** [V]");
            Assert.That(A, Does.Contain("`82c939da9fd1cb3bb8c29f1c16ddab1586787440`").And.Contain("`3d310c3be26253961b446a7950cb6c37de2af947`")
                .And.Contain("CI #581 (48968060386, `pull_request`, attempt 1,").And.Contain("\"Total 1950: passed 1887, failed 0\"")
                .And.Contain("- **The merge:** `" + Commit + "`, a merge commit, at 2026-12-12T11:31:24Z").And.Contain("the tree `" + Tree + "`, the head's tree")
                .And.Contain("CI #582 (48969052403, `push`, on `72b4f3d`, attempt 1,").And.Contain("TD-79 did not occur."));
            string B = Paragraph("**B. The pre-tag Release dry run #246 (G7)** [V]");
            Assert.That(B, Does.Contain("`gh workflow run release.yml --ref master`, once,").And.Contain("Release dry run #246 (48970229747, `workflow_dispatch` without inputs, attempt 1), on `master` at `72b4f3d…`")
                .And.Contain("**success**").And.Contain("\"Publish image to GHCR\" (150624831336) and \"Create GitHub release\" (150624831579) were skipped with 0 steps")
                .And.Contain("the verdict script's 19 checks, each `PASS`").And.Contain("no tag, release, GHCR tag, Pages run, rerun or second dispatch"));
        }

        [Test]
        public void TheTag_ItsOnePush_AndReleaseRun247_AreRecordedExactly()
        {
            string Tag = Paragraph("**The tag** [V]");
            Assert.That(Tag, Does.Contain("`git tag -a v0.6.1 -m \"Campertron 0.6.1\" " + Commit + "`").And.Contain("object `" + TagObject + "` (type `tag`)")
                .And.Contain("target commit `" + Commit + "`, tree `" + Tree + "`, message \"Campertron 0.6.1\"")
                .And.Contain("Unsigned, as `v0.6.0` and the earlier tags").And.Contain("No other tag was created."));
            Assert.That(Paragraph("**The push** [V]"), Does.Contain("`git push origin v0.6.1`, that ref only, no force,").And.Contain("(34 to 36)").And.Contain("The tag was never moved, deleted or pushed again."));
            string Run = Paragraph("**Release run #247** [V]");
            Assert.That(Run, Does.StartWith("**Release run #247** [V] (" + RunId + ", `push` of `refs/tags/v0.6.1`, head `72b4f3d…`")
                .And.Contain("version `0.6.1`, publishing, `prerelease=false`; the only run the push created; attempt 1,").And.Contain("**success, all 30 jobs**")
                .And.Contain("\"Publish image to GHCR\"** (150637229329,").And.Contain("\"Create GitHub release\"** (150637644503,")
                .And.Contain("each moved forward to 0.6.1 = `sha256:61f32d4a…` (D59)").And.Contain("published at 12:48:22 UTC"));
            // the current state, the history index and the release history give the same identity
            // (the current state until §HQ, which moved the section when `v0.7.0` was published; since §HQ `v0.6.1` keeps its identity in one line)
            string Latest = PublicationTests.MovedHQ("Latest release: `v0.6.1`");
            // (from §HQ until §IJ, which moved the section when `v0.7.1` was published; since §IJ `v0.7.0` keeps its identity in one line)
            Assert.That(PublicationTests.MovedIJ("Latest release: `v0.7.0`"), Does.Contain("`v0.6.1` is release " + ReleaseId + " (tag object `6376b3cb…` on `72b4f3d`, body `f924961c…`, §HB)"));
            Assert.That(Part(Current(), "Latest release"), Does.Not.Contain("`v0.6.1`, Latest"));
            foreach (string Value in new[] { "- **`v0.6.1`, Latest and immutable:**", TagObject, Commit, Tree, "Release run #247 (" + RunId + ") published it at its attempt 1, all 30 jobs",
                "GitHub release " + ReleaseId + ": immutable, Latest, not a draft, `prerelease: false`; 17 assets (16 archives and `SHA256SUMS.txt`), each with its attestation", Body,
                "`0.6.1`, `0.6` and `latest` at `" + Image + "` (D59)" })
            {
                Assert.That(Latest, Does.Contain(Value), "current-state.md §Latest release gives " + Value);
            }
            Assert.That(Latest, Does.Contain("`v0.6.0` is release 474459389 (tag object `977474d1…` on `6384b21`, body `ae86ecf4…`, §GG)").And.Not.Contain("`v0.6.0`, Latest"));
            string Index = Part(Read("docs", "ai-context", "history", "README.md"), "Release index");
            // (the last until §HQ, whose row of `v0.7.0` follows it, and since §IJ `v0.7.1`'s)
            Assert.That(Index.TrimEnd().Split('\n').Where(L => L.StartsWith("| `v", StringComparison.Ordinal)).SkipLast(2).Last(), Is.EqualTo("| `v0.6.1` | 2026-12-12 12:48:22 | `6376b3cb` → `72b4f3d` | " + RunId + " | " + ReleaseId + " | §HB |"));
            Assert.That(Read("docs", "ai-context", "history", "releases.md"), Does.Contain("**`v0.6.1`, published 2026-12-12 12:48:22 UTC** [V]").And.Contain("object `" + TagObject + "` (\"Campertron 0.6.1\"), pointing to commit `" + Commit + "`"));
        }

        [Test]
        public void TheRelease_HasSeventeenAssets_EachOnceWithItsDigest_AndItsAttestations()
        {
            string Release = Paragraph("**The GitHub release** [V]");
            Assert.That(Release, Does.StartWith("**The GitHub release** [V]: ID " + ReleaseId + ", https://github.com/ShaunAnthonyHathaway/Campertron/releases/tag/v0.6.1, \"Campertron 0.6.1\"")
                .And.Contain("not a draft, `prerelease: false`, **immutable**, **Latest**").And.Contain("Exactly one `v0.6.1` release; no draft.")
                .And.Contain("13,934 bytes, SHA-256 `" + Body + "`").And.Contain("never edited by hand"));
            List<string[]> Assets = Rows(Release, @"\d{9}");
            Assert.That(Assets, Has.Count.EqualTo(17));
            Assert.That(Assets.Select(A => A[0]).Distinct().Count(), Is.EqualTo(17), "seventeen asset IDs");
            Assert.That(Assets.Select(A => A[3]).Distinct().Count(), Is.EqualTo(17), "seventeen digests");
            Assert.That(Assets.Select(A => A[3]), Is.All.Match(@"^`[0-9a-f]{64}`$"));
            string[] Rids = { "linux-arm", "linux-arm64", "linux-x64", "osx-arm64", "osx-x64", "win-arm64", "win-x64", "win-x86" };
            string[] Expected = new[] { "console", "gui" }.SelectMany(P => Rids.Select(R => "`campertron-" + P + "-0.6.1-" + R + (R.StartsWith("win", StringComparison.Ordinal) ? ".zip" : ".tar.gz") + "`"))
                .Append("`SHA256SUMS.txt`").ToArray();
            Assert.That(Assets.Select(A => A[1]), Is.EquivalentTo(Expected), "the sixteen archives and the sums, by their exact names");
            Assert.That(Assets.Single(A => A[1] == "`SHA256SUMS.txt`")[2], Is.EqualTo("1670"));
            Assert.That(Assets.Where(A => A[1] != "`SHA256SUMS.txt`").Select(A => long.Parse(A[2], System.Globalization.CultureInfo.InvariantCulture)), Is.All.InRange(70_000_000L, 90_000_000L));
            Assert.That(Paragraph("**The attestations** [V]"), Does.Contain("`gh attestation verify` with the release workflow as signer passed (exit code 0)").And.Contain("17 subjects, signed for `refs/tags/v0.6.1`, commit `" + Commit + "`, run " + RunId + " attempt 1"));
            Assert.That(Paragraph("**The independent re-verification** [V]"), Does.Contain("17 of 17 equal to GitHub's size and digest, 0 mismatches, 17 distinct names").And.Contain("`sha256sum --check --strict` 16 of 16; `gh attestation verify` 17 of 17"));
        }

        [Test]
        public void Ghcr_ServesTheValidatedIndex_UnderItsThreeTags_AndMovedOnlyForward()
        {
            string Ghcr = Paragraph("**GHCR** [V]");
            Assert.That(Ghcr, Does.Contain("`0.6.1`, `0.6` and `latest` each serve the same index bytes, `" + Image + "`, the run's validated OCI archive's")
                .And.Contain("linux/amd64 `sha256:d1cff2ab49663e8f02f9eba997b8facaddb4aa2704c7baef40510dd505b0b95b`").And.Contain("linux/arm64 `sha256:e9515e7bd3caaabb7e62d9866b9dc9d19aa92d9675d82e9bc8c433f40c3bf689`")
                .And.Contain("version `0.6.1`, revision `" + Commit + "`").And.Contain("`DOTNET_VERSION` and `ASPNET_VERSION` 11.0.1; exactly 8790/tcp and 8791/tcp exposed")
                .And.Contain("The tags went from 39 to 41: `0.6.1` created").And.Contain("`0.6` and `latest` moved forward from `0.6.0`'s `sha256:5d5dcad2…` (D59)")
                .And.Contain("`0.6.0` stays at `sha256:5d5dcad211729a990763395a4be3d97fdff3de055fdc3cdf02de4da255e94b58`, `0.5.0` and `0.5` at `sha256:bd97611a3d33dd7b152e58b2ddbb128c8980ddb4352b482c5743a5965b8efeab`, and no other tag moved or went."));
            Assert.That(Part(Read("docs", "ai-context", "release-process.md"), "Versions, candidates and publication"), Does.Contain("- [V] `v0.6.1` (Release run #247, at its attempt 1) created `0.6.1` and moved `0.6` and `latest` forward from `0.6.0`'s image, while `0.6.0`, `0.5.0`, `0.5` and the older tags stayed, all read back anonymously (§HB)."), "the image tags' account names the `0.6` move");
        }

        [Test]
        public void TheEvidence_IsClaimedByKind_AndNoPersonsTestOfThePublishedReleaseIsClaimed()
        {
            string Kinds = Paragraph("**The evidence by kind** [V]");
            Assert.That(Kinds, Does.Contain("- **Compatibility:** win-x86 on 64-bit Windows. **Emulated:** linux-arm (QEMU user mode), the transfer and Beam self-tests only.")
                .And.Contain("- **Personal:** the maintainer's personal tests were candidate #245's, reported passed and not itemized (D193, §HA); none was run on #246 or on the published release, and this record adds none.")
                .And.Contain("No person ran a published program on macOS or Windows for this record: that evidence is the hosted smoke jobs' only."));
            Assert.That(Paragraph("**The verification after the publication** [V]"), Does.Contain("14 of 14 container checks with `--network none`").And.Contain("0 packets beyond loopback, 0 DNS packets").And.Contain("**TD-79 did not occur.**"));
            Assert.That(Written(), Does.Contain("Not claimed: a native linux-arm run, a signature or notarization, a person's test of the published release, a real recreation.gov answer, email or ntfy notification, a local run on macOS or Windows."));
            string Limits = Paragraph("**Limitations:**");
            Assert.That(Limits, Does.Contain("the release verify job runs outside the network containment (D153 (6))").And.Contain("The README and the site still name `v0.6.0` as the current release: their edits for `v0.6.1` are G10's, not approved.")
                .And.Contain("The template in `campertron-unraid` has no Beam receive port yet (G11).").And.Contain("Release run #247's artifacts expire on 2026-12-19"));
            Assert.That(Paragraph("**Owed**"), Does.Contain("this pull request's checks, merge, post-merge CI and cleanup, to the next record (§HC)"));
        }

        // ---- the current state, the readiness and the plans ----

        [Test]
        public void TheCurrentState_SaysV061IsPublished_AuthorizesG8sStepsAlone_AndKeepsG10ToG15TheirOwn()
        {
            string Now = Current();
            // (the lines §HB wrote that §HC replaced are read where they moved; V061ReadmeTests reads the current ones)
            Assert.That(PublicationTests.MovedHC("The top: Last verified"), Does.Contain("Last verified: 2026-12-12 UTC (after `v0.6.1`'s publication, §HB;"));
            Assert.That(PublicationTests.ChangesSinceV061UntilHQ(), Does.Contain("- **`v0.6.1`'s publication records:** PR #252; §HB."));
            Assert.That(PublicationTests.MovedHC("§Changes on `master` since `v0.6.1`: the merges, the README and the site"), Does.Contain("PR #251's merge is recorded in §HB; PR #252's is owed to the next record. The earlier ones: §GF to §HA.")
                .And.Contain("still name `v0.6.0` as the current release, one release behind since §HB: their edits for `v0.6.1` are owed (G10"));
            Assert.That(Part(Now, "Changes on `master` since `v0.6.0`"), Is.EqualTo("\nUntil `v0.6.1`'s publication: this section's list moved unchanged to `history/validation/hb_v0.6.1.md` §HB on 2026-12-12.\n"));
            string Position = Part(Now, "Roadmap position");
            // (§HB's authorization, its closed list and its next step are read where §HC moved them; V061ReadmeTests reads §HC's)
            string PositionHB = PublicationTests.MovedHC("Roadmap position: authorized now, not authorized and next");
            string Authorized = PositionHB.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal));
            Assert.That(Authorized, Does.StartWith("- Authorized now (the maintainer's G8 instruction of 2026-12-12 UTC): the tag `v0.6.1` on `72b4f3d`, pushed once, its run's publication and its verification (G8, G9), and these records (§HB) and their merge; then stop for Microsoft 365 Copilot's review."));
            string NotAuthorized = PositionHB.Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "a rerun", "another dispatch", "publication recovery", "a replaced asset", "a moved or recreated tag", "another candidate or version",
                "the README's or the site's edits or a deployment (G10)", "a change of `campertron-unraid` (G11)", "the portal or the GitHub App", "Validate or Scan", "a submission", "a forum post",
                "a hosted setting or ruleset", "`v0.7.0` or later work and an announcement" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(PositionHB, Does.Contain("- Next: Microsoft 365 Copilot's review of the publication's report; then the README's and the site's edits (G10), then `campertron-unraid`'s Beam receive port and the milestone's later gates (G11 to G15), each with its own approval"));
            // (from §HB until §HM, moved unchanged to §HM; since §HM with its candidate and its runs in one line)
            Assert.That(PublicationTests.MovedHM("Roadmap position: `v0.6.1` published, its candidate and publication"), Does.Contain("  **`v0.6.1` is published** (D188; `v0.6.1-plan.md`; §HB): container-aware Beam."));
            Assert.That(Position, Does.Contain("  **`v0.6.1` is published** (D188, §HB): container-aware Beam, by candidate #245 (D193, §HA)"));
            // (until §HF nothing submitted and no Beam port, read where §HF moved it; since §HF: UnraidMilestoneCompleteTests)
            Assert.That(PublicationTests.MovedHF("Roadmap position: the Unraid milestone, `v0.6.1` and candidate #245"), Does.Contain("No Community Applications submission occurred; the template still has no Beam port."));
            // (since §HN the line names `v0.7.0`'s candidate #253 after it; until §HN its candidate #245: §HN keeps the line)
            // (since §HQ `v0.7.0` is published, and §HQ keeps the line that named `v0.6.1` so)
            Assert.That(PublicationTests.MovedHQ("Release blockers: none open"), Does.Contain("- No release blocker is open: `v0.6.1` is published (§HB);").And.Contain("TD-79 stays open with its stop rule"));
            Assert.That(Part(Now, "Release blockers"), Does.Contain("TD-79 stays open with its stop rule").And.Contain("- `v0.6.1` was published with no blocker open at its tag (§HB)."));
            Assert.That(PublicationTests.MovedHN("Release blockers: none open, the personal tests"), Does.StartWith("- No release blocker is open: `v0.6.1` is published (§HB). Its candidate #245 (§GX) passed the maintainer's personal tests and was accepted (D193, §HA), not waived;"));
            Assert.That(PublicationTests.MovedHQ("Roadmap boundaries: done"), Does.Contain("  Done: the campertron.com landing page after `v0.2.0`, live but not promoted (**COMPLETE**, §CA), and `v0.3.0` to `v0.6.1`"), "until §HQ");
            Assert.That(Part(Now, "Roadmap boundaries"), Does.Contain("**PUBLISHED** on 2026-12-12 (§HB); the template's change and the milestone's later gates followed, each with its own approval, and completed the milestone (§HF);"), "since §HF; until it \"follow\"");
            Assert.That(Regex.Matches(V061ReadinessTests.WithoutG8(Position), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "nothing but G8's line grants a gated step");
        }

        [Test]
        public void TheReadinessAndThePlans_SayPublishedOnce_AndTheGatesAfterG9StayNotApproved()
        {
            string Readiness = Read("docs", "ai-context", "v0.6.1-readiness.md");
            Assert.That(Regex.Matches(Readiness, @"(?m)^## (.+)$").Select(M => M.Groups[1].Value).First(), Is.EqualTo("The publication"), "read first");
            string Publication = Part(Readiness, "The publication");
            Assert.That(Publication, Does.Contain("**Classification: published and verified.**").And.Contain("object `" + TagObject + "`").And.Contain("Release run #247 (" + RunId + ")")
                .And.Contain("- **Not authorized:** the README's and the site's edits (G10), the template's change (G11) and every later gate of the Unraid milestone, each with its own approval; an announcement."));
            Assert.That(Regex.Matches(Readiness, @"\*\*Classification: published and verified\.\*\*").Count, Is.EqualTo(1), "classified once");
            List<string[]> Gates = Rows(Part(Read("docs", "ai-context", "v0.6.1-candidate-testing.md"), "The gates, in order"), @"G\d{1,2}");
            Assert.That(Gates.Select(G => G[0]), Is.EqualTo(Enumerable.Range(1, 15).Select(N => "G" + N.ToString(System.Globalization.CultureInfo.InvariantCulture))));
            Assert.That(Gates[0][1], Does.EndWith("; since §HB of the publication's report"), "G1");
            Assert.That(Gates[6][2], Does.StartWith("**passed**: Release dry run #246 (48970229747) on `72b4f3d`").And.EndWith("its outcome record §HB)"), "G7");
            Assert.That(Gates[7][2], Does.StartWith("**done**: approved by the maintainer's instruction of 2026-12-12; the tag object `6376b3cb…` on `72b4f3d`, pushed once;"), "G8");
            Assert.That(Gates[8][2], Does.StartWith("**done**: verified, with G8's approval (record §HB);"), "G9");
            UnraidMilestoneCompleteTests.G11ToG15Done(Gates.Skip(10).Select(G => G[2]), "G11 to G15 (until §HD G10 to G15; since §HD G10's site part approved); since §HF each done");
            string Plan = Part(Read("docs", "ai-context", "v0.6.1-plan.md"), "Where it stands");
            Assert.That(Plan, Does.Contain("- **`v0.6.1` is published** (2026-12-12, §HB; §The pull requests, in order: steps 4 and 5):").And.Contain("The publication was verified; nothing was rerun or recovered.")
                .And.Contain("Since §HB the next step is Microsoft 365 Copilot's review of the publication's report, then the README's and the site's edits (G10) and the template's Beam receive port (G11), each with its own approval."));
            Assert.That(Read("docs", "ai-context", "unraid-ca-plan.md"), Does.Contain("  Since §HB `v0.6.1` is published (2026-12-12): `latest` and `0.6` serve the corrected image (`sha256:61f32d4a…`), so the template's Beam receive port (G11) is the milestone's next gate, with its own approval;"));
            Assert.That(Read("docs", "ai-context", "v0.6.1-release-notes-draft.md"), Does.Contain("**Since §HB `v0.6.1` is published** (2026-12-12): the fragment `.github/release-notes/v0.6.1.md`, unchanged since §GV, composed the published body (13,934 bytes, SHA-256 `f924961c…`"));
            Assert.That(Read("docs", "ai-context", "technical-debt.md"), Does.Contain("**After `v0.6.1`'s publication** [V] (2026-12-12, §HB): no occurrence").And.Contain("the item stays open with its stop rule."));
        }

        // ---- the routes, the labels and the core ----

        [Test]
        public void TheRoutesAndLabels_NameRecordHB_AndTheNextFreeLabels()
        {
            string Router = DocumentationTests.Router();
            // (§HC's authority row and line of labels, which since §HD say §HD: V061WebsiteTests)
            // (both rows until §HO, which moved them)
            Assert.That(PublicationTests.MovedHO("The router's authority map: `v0.6.1`"), Does.Contain("D193, the pre-tag dry run #246, the tag and the publication, the README's and the site's edits after it and the site's deployment; its evidence: records §GM to §HE |"));
            Assert.That(PublicationTests.MovedHO("The router's route: `v0.6.1`"), Does.Contain("TD-89; candidate #245; TD-90; published) |")
                .And.Contain("| records §GM to §HB (each named in `v0.6.1-plan.md` §Where it stands); decisions D148, D150, D151, D154, D184, D187 to D193;"));
            Assert.That(Router, Does.Contain("(D188 to D193; published; this row's former text: record §HO)")
                .And.Contain("New records take the next free label: decisions D211, technical debt TD-101, open questions #69, validation records §IM, §IN and so on (in `history/validation/ih_v0.7.1.md`, started when `ia_v0.7.1.md` passed its size recommendation;"));
            // (from §HB until §HM the release operation's route named `v0.6.1`'s records, moved unchanged to §HM; since §HM they are its earlier ones)
            Assert.That(PublicationTests.MovedHM("The router's routes: release notes and release operation"), Does.Contain("§HA (D193), §HB (the pre-tag dry run #246, the tag and the publication);"));
            // (from §HM until §IJ "the earlier ones (`v0.6.1-candidate-testing.md`, `v0.6.0-` and `v0.4.0-candidate-testing.md` and their `-readiness.md`;
            // `v0.6.1`'s records §GT to §HB)"; since §IJ `v0.7.0`'s are earlier ones too)
            Assert.That(Router, Does.Contain("the earlier ones (`v0.7.0-`, `v0.6.1-`, `v0.6.0-` and `v0.4.0-candidate-testing.md` and their `-readiness.md`; records §HM to §HQ, §GT to §HB)"));
            string History = Read("docs", "ai-context", "history", "README.md");
            // (§HB's file held §HB and the records after it until §HI started `hi_v0.7.0.md`; since §HI its row ends at §HH)
            Assert.That(History, Does.Contain("§BA to §IL in `validation/`").And.Contain("A new record takes the next free label: §IM, §IN and so on; D211; R9; TD-101;")
                .And.Contain("| §GU to §HA | `validation/gu_v0.6.1.md` (§Validation record index) | historical |").And.Contain("| §HB to §HH | `validation/hb_v0.6.1.md` (§Validation record index) | historical |")
                .And.Contain("| §HB, with the text moved from `../current-state.md` and the rows replaced in `../README.md` (the router) on 2026-12-12 UTC at its end")
                .And.Contain("so §HB (PR #251's completion, and `v0.6.1`'s pre-tag dry run #246, tag, publication and the records after it, 2026-12-12) starts a new file, `validation/hb_v0.6.1.md`"));
            Assert.That(Read("docs", "ai-context", "maintainer-procedures.md"), Does.Contain("with the next free label, §IM or later"), "since §HE; from §HC until §HD §HD, from §HD until §HE §HE");
            Assert.That(Read("docs", "ai-context", "decisions.md"), Does.Contain("A new decision takes the next free ID, D211").And.Not.Contain("| D211 |"), "no new decision");
            Assert.That(Read("docs", "ai-context", "open-questions.md"), Does.Not.Contain("\n| #69 |"), "no new question");
            Assert.That(Read("docs", "ai-context", "technical-debt.md"), Does.Not.Contain("| TD-101 |"), "no new item");
        }

        [Test]
        public void TheCore_KeepsItsHeadroom_AndRecordHBHoldsTheTextItMovedFirst()
        {
            string[] Core = { Read("CLAUDE.md"), Read("docs", "ai-context", "README.md"), Read("docs", "ai-context", "current-state.md") };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_850), "at least the margin §GS left (3,850)");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            string Number(int N) => N.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
            string Headroom = Written().Split('\n').Single(L => L.StartsWith("**The core's headroom** [V]", StringComparison.Ordinal));
            // (as the core was after §HB's pull request; since §HC the core is the README's edits', which V061ReadmeTests reads)
            Assert.That(Headroom, Does.Contain("At `72b4f3d` the core was 122,126 characters (`CLAUDE.md` 44,915, the router 50,312, `current-state.md` 26,899): 3,874 below the tests' cap of 126,000")
                .And.Contain("is 119,057 after it (44,915, 50,536 and 23,606)")
                .And.Contain("6,943 below the tests' cap of 126,000, 10,943 below the policy's warning at 130,000 and 20,943 below its limit of 140,000"));
            Assert.That(Number(119_057), Is.EqualTo("119,057"));
            // the blocks it moved first are the text it says, each with its line, bytes and SHA-256 as it stood at 72b4f3d
            string Record_ = Record();
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record_), Is.EqualTo(19), "§HB holds thirteen blocks of the current state and six rows of the router");
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(13));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(6));
            Assert.That(PublicationTests.MovedHB("The top: Last verified"), Does.StartWith("Last verified: 2026-12-12 UTC (after D193, §HA;"));
            Assert.That(PublicationTests.MovedHB("Latest release"), Does.StartWith("- **`v0.6.0`, Latest and immutable:**"));
            Assert.That(PublicationTests.MovedHB("Roadmap position: authorized now, not authorized and next"), Does.StartWith("- Authorized now (the maintainer's instruction of 2026-12-12 UTC): D193's records (§HA) and their merge, then one pre-tag dry run (G7) on it and its checks;"));
            Assert.That(PublicationTests.MovedHB("The router's maintenance: the next labels"), Does.Contain("validation records §HB, §HC and so on (in `history/validation/gu_v0.6.1.md`,"));
            Assert.That(PublicationTests.ChangesSinceV060UntilHB(), Does.Contain("- **Candidate #245 accepted and the pre-tag dry run authorized** (D193; PR #250's completion; documents and tests): PR #251; §HA."));
        }
    }
}
