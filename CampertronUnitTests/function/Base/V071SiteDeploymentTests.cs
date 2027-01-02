using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §IM and v0.7.1's closeout, read as files of the repository: PR #288's checks, merge, post-merge CI and cleanup, as §IL
    // owed them; the Pages run its merge started, its artifact the merged site/, its deployment, nothing dispatched or rerun; the live
    // site, each file byte for byte the merged tree's (the record's table against the repository's site/), read three times; the links,
    // the downloads and the published state unchanged; the unrelated local work by its branch and commits alone; the documentation and
    // tooling findings, still there, no cause claimed; the current state (G1 to G10 done, these records alone authorized, nothing after
    // them), the gates, the plan, the readiness and the procedures; the labels, the core and the text §IM moved out of it. The two claims
    // §IM made true are left out of V071PublicationTests' rule since (ClaimsSinceIM). Read-only; nothing is run, fetched or written.
    public class V071SiteDeploymentTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        private const string Release = "https://github.com/ShaunAnthonyHathaway/Campertron/releases/tag/v0.7.1";

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Context(string Name) => Read("docs", "ai-context", Name);
        private static string Current() => Context("current-state.md");
        private static string Record() => PublicationTests.RecordIM();
        private static string Hash(byte[] Bytes) => Convert.ToHexStringLower(SHA256.HashData(Bytes));
        private static string Invariant(int N) => N.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

        // §IM without the blocks it moved out of the core, which keep the former text as it was
        private static string Written() => Record()[..Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)];

        // §IM before its controls, which quote the defects they put in
        private static string BeforeControls() => Written()[..Written().IndexOf("**The negative controls** [V]", StringComparison.Ordinal)];

        // a paragraph of §IM from its bold lead to the next bold lead at a line's start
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

        // ---- the rule since §IM ----

        [TestCase("G10 is done.")]
        [TestCase("The site's deployment was verified.")]
        [TestCase("The live site serves 0.7.1.")]
        public void AClaimSectionIMMadeTrue_IsLeftOut_SinceIM(string Sentence)
        {
            Assert.That(V071PublicationTests.Claims(Sentence), Is.Not.Empty, "the rule still sees it");
            Assert.That(V071PublicationTests.ClaimsSinceIM(Sentence), Is.Empty, "true since §IM");
        }

        [TestCase("Campertron was announced.", "an announcement happened")]
        [TestCase("A real Pushover message was delivered to the maintainer's phone.", "a real Pushover delivery was verified")]
        [TestCase("The maintainer tested the published release.", "a person tested the published release")]
        [TestCase("The tag was recreated.", "a final artifact was changed")]
        [TestCase("`v0.8.0`'s installer has begun.", "a later version is begun")]
        public void EveryOtherClaim_IsStillSeen_SinceIM(string Sentence, string Expected) => Assert.That(V071PublicationTests.ClaimsSinceIM(Sentence), Is.EqualTo(new[] { Expected }));

        // ---- the record ----

        [Test]
        public void RecordIM_FollowsIL_NamesItsApproval_AndHasNoPlaceholderOrPrivateValue()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "ih_v0.7.1.md");
            Assert.That(Regex.Matches(File_, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "IH", "II", "IJ", "IK", "IL", "IM" }), "§IM follows §IL in its file");
            Assert.That(File_, Does.Contain("\n### IM. PR #288's completion: the site's deployment for the published `v0.7.1`, checked live, and `v0.7.1`'s closeout (G10 done)\n"));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(File_), Is.LessThan(250_000), "the file stays under its size recommendation");
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "§IM's own lines");
            Assert.That(Record(), Does.Not.Match("@[A-Z0-9]+@").And.Not.Contain("/home/"), "every placeholder filled, no home folder");
            Assert.That(Regex.Matches(Record(), @"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").Select(M => M.Value), Is.Empty, "no address");
            Assert.That(Regex.IsMatch(Record(), @"[\w.+-]+@[\w-]+\.[a-z]{2,}"), Is.False, "no e-mail address");
            Assert.That(Regex.IsMatch(Record(), @"\b[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{4}\b"), Is.False, "no setup or pairing code");
            Assert.That(Paragraph("**The approval** [V]"), Does.Contain("\"CAMPERTRON v0.7.1 FINAL G10 RECORDS AND RELEASE CLOSEOUT\"")
                .And.Contain("\"Shaun authorizes this final records-only closeout PR by executing this prompt.\"").And.Contain("\"Do not modify the website source.\"")
                .And.Contain("\"Do not redeploy the website.\"").And.Contain("\"This is a records-only closeout.\"").And.Contain("\"Do not make a public announcement.\"")
                .And.Contain("Not authorized by it: a tag or a moved tag,").And.Contain("\"Do not assert their root causes without evidence.\""));
            Assert.That(Written(), Does.Contain("[V] marks what was read or run; [I] an inference.")
                .And.Contain("its merge changes no file of `site/`, so it starts no Pages run.")
                .And.Contain("The branch was made from GitHub's `master` (`c9af0dc`) in a worktree of its own, not from the local `master` (below)."));
            string[] Controls = Regex.Matches(Record(), @"(?m)^\| (XP\d{2}) \| [^|\n]+ \| [^|\n]+ \|$").Select(M => M.Groups[1].Value).ToArray();
            Assert.That(Controls, Is.EqualTo(Enumerable.Range(1, Controls.Length).Select(I => $"XP{I:00}")).And.Length.GreaterThanOrEqualTo(12));
            Assert.That(Regex.Matches(Record(), @"(?m)^\| XP\d{2} \| [^|\n]+ \| (\d+ failed|`check-docs\.sh`)").Count, Is.EqualTo(Controls.Length), "each seen");
            Assert.That(Context("history/README.md"), Does.Contain("\n| §IM, with the text moved from `../current-state.md` and `../README.md` (the router) on 2026-12-23 UTC")
                .And.Contain($"the negative controls XP01 to XP{Controls.Length:00} | `validation/ih_v0.7.1.md` |"));
            Assert.That(Paragraph("**The starting state** [V]"), Does.Contain("`c9af0dc7536c5eb0813c4386fba0e959b8fccd1a` (tree `face2ceeb68954b77c7b3ed4132ecdba560f060f`), PR #288's merge, its post-merge CI #663 and its Pages run #8 a success")
                .And.Contain("release 493301079, Latest, immutable").And.Contain("(`43d6c40cd1f2cdd997b4ed22fce58a1a3c54680b0d4e05fc0f447fc349bec250`)")
                .And.Contain("`sha256:655eeebe8aec045cd7ed530b0af84b09f6638ac136a7b37d3ac396f28dde4039`").And.Contain("(`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`)")
                .And.Contain("The label §IM and the controls' prefix XP were free; this pull request is #289."));
            // nothing it claims beyond what happened, but what §IM made true
            List<string> Claims = V071PublicationTests.ClaimsSinceIM(BeforeControls());
            Assert.That(Claims, Is.Empty, string.Join("\n", Claims));
            Assert.That(Regex.Matches(BeforeControls(), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "no gated step granted");
        }

        [Test]
        public void PR288sChecksMergeAndCleanup_AreRecorded_AsSectionILOwedThem()
        {
            string Merge = Paragraph("**A. PR #288's checks and merge** [V]");
            Assert.That(Merge, Does.Contain("base `960c3da45d2bd1cb2d774794dac58d8a83309194`, opened on 2026-12-23 at 04:47:59 UTC; 65 files, 880 lines added and 268 removed")
                .And.Contain("`e9362dc98c2e5d981be8d0dfa4ccd7eac8b11a3b` (the site), `8f3287e9bd146a89fbd2a5a8714bd7003627019d` (the records) and the head `aac9455906a30f955978e253abd4a7def9713571` (the tests)")
                .And.Contain("CI #662 (51250213342, `pull_request`, attempt 1, 04:48:03 to 05:00:29 UTC) ran on the tested merge `6ce86003c3720149517767856848f0b55297a53d` (parents `960c3da` and `aac9455`, tree `face2ceeb68954b77c7b3ed4132ecdba560f060f`)")
                .And.Contain("(158307502584, 04:48:11 to 05:00:29 UTC)").And.Contain("(158307502879, 04:48:14 to 04:53:26 UTC; \"Total 2326: passed 2261, failed 0, not executed 0\", its ACL tests 6 of 6)")
                .And.Contain("`CampertronUnitTests` 6,988 passed and 44 skipped of 7,032, `CampertronGUITests` 978 of 978, `CampertronWebTests` 1,075 passed and 6 skipped of 1,081")
                .And.Contain("`check-docs.sh` 0 errors and 215 warnings, its tests 117 passed; no vulnerable package in the seven projects")
                .And.Contain("on 2026-12-23 at 05:05:12 UTC as `c9af0dc7536c5eb0813c4386fba0e959b8fccd1a` (parents `960c3da` and `aac9455`), a merge commit whose tree is the tested merge's and the head's exactly (`face2ceeb68954b77c7b3ed4132ecdba560f060f`)")
                .And.Contain("Its `site/`, tree `0d64656f12f246c265d401fc39fd8160d1206d36` (§IL's C), differs from `960c3da`'s (`2e6f2912…`) in `index.html` and `img/ss21.png` alone.")
                .And.Contain("CI #663 (51252828856, `push`, on `c9af0dc`, attempt 1, 05:05:15 to 05:15:57 UTC) passed in both jobs (158316093359, the required one, 05:05:21 to 05:15:57 UTC; 158316092978, Windows, 05:05:19 to 05:11:47 UTC)")
                .And.Contain("Nothing was dispatched or rerun.")
                .And.Contain("the branch held no commit `master` lacked (its head a parent of the merge) and was deleted locally and on GitHub").And.Contain("the evidence and the stash were kept."));
            // what §IL owed, and what it recorded of itself, which CI repeated
            Assert.That(PublicationTests.RecordIL(), Does.Contain("- This pull request's checks, merge, post-merge CI and cleanup, with its one Pages deployment (`pages.yml`, started by the merge, never by a dispatch), its artifact's check against the merged `site/` and the live site's check against the merged tree, to the next record (§IM)."));
            Assert.That(PublicationTests.RecordIL(), Does.Contain("7,032 unit cases (6,988 passed, 44 skipped), 978 GUI cases (all passed) and 1,081 web cases (1,075 passed, 6 skipped)").And.Contain("215 warnings"));
            Assert.That(Paragraph("**§IL's owed evidence, completed** [V]"), Does.Contain("Nothing in §IL needed a correction; it stays as written."));
            // what it merged is the repository's site/ now: §IL's page and the guides' ss21
            byte[] Page = File.ReadAllBytes(DocumentationTests.Repo("site", "index.html"));
            Assert.That((Page.Length, Hash(Page)), Is.EqualTo((27_434, "658b40421115fa16aaa657a42f172174a4e552a4bb1de4af9268b885c624ab9f")));
            Assert.That(PublicationTests.RecordIL(), Does.Contain("`site/index.html` is 27,434 bytes, SHA-256 `658b40421115fa16aaa657a42f172174a4e552a4bb1de4af9268b885c624ab9f`"));
            Assert.That(Merge, Does.Contain("Its browser checks (six widths in light and dark, 200 % zoom, 7:1 contrast, the keyboard and axe-core) ran on the branch's `site/`, the merged tree's byte for byte."));
        }

        [Test]
        public void ThePagesDeployment_IsRun8FromTheMergesPush_ItsArtifactTheMergedSite_AndNothingWasDispatchedOrRerun()
        {
            string Pages = Paragraph("**B. The Pages deployment** [V]");
            Assert.That(Pages, Does.Contain("the merge's push started Pages run #8 (51252828930, `push` on `c9af0dc`, attempt 1, 05:05:15 to 05:05:51 UTC, a success, never rerun)")
                .And.Contain("`Package site/` (158316093369, 05:05:23 to 05:05:33 UTC) and `Deploy to GitHub Pages` (158316245797, 05:05:41 to 05:05:50 UTC)")
                .And.Contain("No manual dispatch, no rerun, no second run, no other deployment, no recovery;")
                .And.Contain("Its artifact 17628689824, `github-pages`, 1,069,062 bytes, digest `sha256:1cee01cedfd16ddeb37643e42a88c0fcab9e557cbf248820fdcba3a959444def`")
                .And.Contain("its tar (1,157,120 bytes) holds exactly the 12 files of the merged `site/`, each byte for byte its blob at `c9af0dc`, and no other file.")
                .And.Contain("Deployment 8781296608 (`github-pages`, commit `c9af0dc7536c5eb0813c4386fba0e959b8fccd1a`, created at 05:05:33 UTC) went from waiting (05:05:34) through queued (05:05:35) and in progress (05:05:42) to `success` at 05:05:51 UTC")
                .And.Contain("The environment's one protection rule is its branch policy, with no reviewer and no wait timer"));
            // pages.yml, which deployed it, is unchanged, and still runs on a push to master that changes site/ or itself
            string Workflow = Read(".github", "workflows", "pages.yml");
            Assert.That(Hash(File.ReadAllBytes(DocumentationTests.Repo(".github", "workflows", "pages.yml"))), Does.StartWith("2499e469"));
            Assert.That(Workflow, Does.Contain("site/**"));
        }

        [Test]
        public void TheLiveSite_ServedEachFileOfTheMergedSite_ByteForByte_ThreeTimes_AsTheRecordsTableHasThem()
        {
            string Live = Paragraph("**C. The live site** [V]");
            string Root = DocumentationTests.Repo("site");
            List<string> Files = Directory.GetFiles(Root, "*", SearchOption.AllDirectories).Select(F => Path.GetRelativePath(Root, F).Replace('\\', '/')).Order(StringComparer.Ordinal).ToList();
            Assert.That(Files, Has.Count.EqualTo(12), "the site's 12 files");
            List<string[]> Table = Rows(Live, @"`site/[^`|]+`");
            Assert.That(Table.Select(Row => Row[0].Trim('`')), Is.EquivalentTo(Files.Select(F => "site/" + F)), "one row for each file, no other");
            foreach (string File_ in Files)
            {
                byte[] Bytes = File.ReadAllBytes(Path.Combine(Root, File_));
                string[] Row = Table.Single(R => R[0] == "`site/" + File_ + "`");
                Assert.That((Row[1], Row[2]), Is.EqualTo((Invariant(Bytes.Length), "`" + Hash(Bytes) + "`")), File_);
            }
            Assert.That(Live, Does.Contain("at 05:06:19 UTC, a minute after the deployment; at 05:16:37 UTC, after the 600 seconds its `cache-control` allows; and for this record at 11:28:40 UTC;")
                .And.Contain("each time the page's answer said `x-cache: MISS` and `age: 0`, so each reading was the server's then, not a cache's")
                .And.Contain("each time all 12 files of the merged `site/` were served byte for byte (12 of 12)")
                .And.Contain("So the page names `0.7.1` only in its four permitted places, each leading to `" + Release + "`")
                .And.Contain("no `Set-Cookie` and no Cloudflare header on any answer").And.Contain("a missing page answers 404 with `404.html`'s bytes.")
                .And.Contain("redirect (301) to `https://campertron.com/`").And.Contain("DNS and Cloudflare's own settings were not read."));
            // the page it served: 0.7.1 in its four places by the tag's page, no script or other host (V071WebsiteTests reads the rest)
            string Html = Read("site", "index.html");
            Assert.That(Regex.Matches(Html, Regex.Escape(Release)).Count, Is.EqualTo(4));
            Assert.That(Regex.IsMatch(Html, @"<script\b", Loose), Is.False);
            // the links and the downloads, asked twice after the deployment
            List<string> External = Regex.Matches(Html + Read("site", "404.html"), @"href=""(https://[^""]+)""").Select(M => M.Groups[1].Value).Distinct().ToList();
            Assert.That(External, Has.Count.EqualTo(26));
            Assert.That(Paragraph("**D. The links and the downloads** [V]"), Does.Contain("the page's 26 addresses outside it, the same 26 as §IL's, answered 200 without a redirect after the deployment (by 05:07 UTC) and again for this record (11:29 UTC;")
                .And.Contain("`https://ntfy.sh` first reset the connection, then answered 200 three times").And.Contain("The release's 17 downloads each answered 200 at their sizes"));
            Assert.That(Paragraph("**Limitations:**"), Does.Contain("The live site was not opened in a browser after the deployment [I]").And.Contain("no person has looked at the updated page yet, as far as the records show.")
                .And.Contain("(inference from the header, not observed)"));
        }

        [Test]
        public void ThePublishedStateAndTheUnrelatedLocalWork_StayAsTheyWere()
        {
            string Published = Paragraph("**E. The published state after the merge** [V]");
            Assert.That(Published, Does.Contain("`v0.7.1` and `v0.7.0` as §IL found them, their 17 assets each equal by ID, name, size, digest, state and update time, their bodies and their immutability").And.Contain("Latest `v0.7.1`; 19 releases, no draft; 21 tags")
                .And.Contain("no manual dispatch or rerun, no release, asset, body, tag or GHCR change").And.Contain("nothing was announced."));
            // the attestations listed again, and no more claimed of them than the listing shows
            Assert.That(Published, Does.Contain("each digest of `v0.7.1`'s 17 assets has the same two, the build provenance (SLSA v1, one statement with the 17 subjects, `release.yml` on `refs/tags/v0.7.1` and run 51088960866 at attempt 6, as §IJ's verification named them) and the immutable release's own (one statement with 18 subjects)")
                .And.Contain("`v0.7.0`'s were not listed again, and no attestation was verified again with `gh attestation verify`."));
            Assert.That(PublicationTests.RecordIJ(), Does.Contain("each naming `refs/tags/v0.7.1`, `5594ee5` and run 51088960866, attempt 6"));
            string Local = Paragraph("**The unrelated local work** [V]");
            Assert.That(Local, Does.Contain("the local `master` and the branch `aido/document-campertron-s-gui-architecture-f-01a299a2` both at `18f2ebfa6e943d8ff02f7ba7b9015510c3c2714a`")
                .And.Contain("no branch on GitHub holds `47ff4215…` or `18f2ebfa`").And.Contain("Nothing was reset, rebased, merged, deleted or pushed;"));
            Assert.That(Local, Does.Not.Contain("\""), "no commit subject or other text of that work is quoted");
            Assert.That(Paragraph("**Unchanged and not done** [V]"), Does.Contain("No deployment was started, nothing was dispatched or rerun, and nothing was announced."));
            Assert.That(Paragraph("**The evidence**"), Does.Contain("`~/campertron-v071-g10-closeout-evidence/`").And.Contain("`~/campertron-v071-g10-site-evidence/`"));
            // the published release as the current state names it
            Assert.That(Current(), Does.Contain("body 14,682 bytes, SHA-256 `43d6c40cd1f2cdd997b4ed22fce58a1a3c54680b0d4e05fc0f447fc349bec250`")
                .And.Contain("GitHub release 493301079: immutable, Latest, not a draft, `prerelease: false`; 17 assets"));
        }

        [Test]
        public void TheFindings_AreStillThere_Unchanged_AndNoCauseIsClaimed()
        {
            string Findings = Paragraph("**G. The documentation and tooling findings** [V]");
            Assert.That(Findings, Does.Contain("not corrected here, each for its own review and approval; no cause is claimed for any of them.")
                .And.Contain("`docs/platforms.md`, line 43, and `docs/troubleshooting.md`, lines 135 and 158")
                .And.Contain("in `docs/docker.md` and `examples/notifications/README.md` (line 24)")
                .And.Contain("whether the documents' counts or the comparison is wrong was not investigated."));
            foreach (string Class in new[] { "ContainmentTests", "ContainmentScriptTests", "ContainmentEnvironmentTests", "ConsecutiveStayTests", "ConsecutiveStayBaselineTests", "ConsecutiveStayAtOneCampsiteTests" })
            {
                Assert.That(Findings, Does.Contain("`" + Class + "`"), Class);
            }
            (string File_, int Line, string Sentence)[] Sentences =
            {
                ("platforms.md", 43, "No message has been sent through the real Pushover service yet."),
                ("troubleshooting.md", 135, "No test has used a real Pushover account yet: send a test notification before you rely on it."),
                ("troubleshooting.md", 158, "and they were not yet sent between two computers in a test."),
            };
            foreach ((string File_, int Line, string Sentence) in Sentences)
            {
                Assert.That(Read("docs", File_), Does.Contain(Sentence), File_ + ": the line is the record's; since §IO the guide's text stands two lines later");
            }
            Assert.That(Read("docs", "docker.md"), Does.Contain("replace `<version>` with a published version, such as `0.6.1`."));
            Assert.That(Read("examples", "notifications", "README.md").Replace("\r\n", "\n").Split('\n').Single(L => L.StartsWith("- `<version>` in `compose.yaml`", StringComparison.Ordinal)), Does.Contain("the image's version, such as `0.6.1`."));
            // the current state keeps each for its own approval
            string IfWanted = Part(Current(), "Roadmap position").Split('\n').Single(L => L.StartsWith("  If wanted, each with its own approval:", StringComparison.Ordinal));
            Assert.That(IfWanted, Does.Contain("the guides' two example versions, three sentences of the guides").And.Contain("(`docs/platforms.md` once, `docs/troubleshooting.md` twice; §IK to §IM)")
                .And.Contain("the count differences `check-docs.sh --trx-dir` reports for six test classes, a check CI doesn't run, their cause not investigated (§IL, §IM)")
                .And.Contain("The public announcement stays deferred (no version assigned, D169), and none was made."));
        }

        // ---- the current documents ----

        [Test]
        public void TheCurrentState_SaysG10Done_AuthorizesTheseRecordsAlone_AndNothingAfterThem()
        {
            string Now = Current(), Position = Part(Now, "Roadmap position");
            // (since §IN the current state is v0.7.2's PR 1's, V072PlanTests; what §IM wrote there is read from the blocks §IN moved)
            string Then = PublicationTests.MovedIN("Roadmap position: authorized now, not authorized and what is next");
            Assert.That("\n" + PublicationTests.MovedIN("The top: Last verified") + "\n" + PublicationTests.MovedIN("Repository: `master`"), Does.Contain("\nLast verified: 2026-12-23 UTC (after the site's deployment for the published `v0.7.1`, checked live, and `v0.7.1`'s closeout, §IM; earlier ones: §IL back to §DE; former text: §IM).")
                .And.Contain("the README's publication-time edits (§IK), the site's update (§IL) and its deployment's record with `v0.7.1`'s closeout (§IM): documents, the site and their tests only."));
            string Changes = Part(Now, "Changes on `master` since `v0.7.1`");
            Assert.That(Changes, Does.Contain("- **The site's update for `v0.7.1` (G10's site part; no product code):** PR #288; §IL.\n- **The site's deployment for `v0.7.1`, checked live, and `v0.7.1`'s closeout (G10 done; records and tests only, no site or product change):** PR #289; §IM.\n")
                );
            Assert.That(PublicationTests.MovedIO("§Changes on `master` since `v0.7.1`: the merges"), Does.Contain("PR #289's merge and its post-merge CI #665, a success, are recorded in §IN;"), "from §IN until §IO");
            Assert.That(PublicationTests.MovedIN("§Changes on `master` since `v0.7.1`: the merges"), Does.Contain("PR #288's merge, its post-merge CI #663 and the Pages deployment its merge started, each a success, are recorded in §IM; PR #289's merge, which changes no site file, is owed to the next record."));
            Assert.That(Changes, Does.Contain("its copy of the web UI's recaptured `ss21`; deployed and matched live, file by file (§IM)."));
            Assert.That(Position, Does.Contain("**Its gates G1 to G10 are done** (§IG to §IM)")
                .And.Contain("and G10: the README's publication-time edits (§IK) and the site's update (§IL), deployed by the Pages run its merge started and checked live, file by file (§IM)."));
            Assert.That(Then.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal)), Is.EqualTo(
                "- Authorized now (the maintainer's instruction of 2026-12-23 UTC for G10's final records, after Microsoft 365 Copilot's review of §IL's report): the record of PR #288's completion, its Pages deployment and the live site's check, and `v0.7.1`'s closeout (§IM), with the current state and the record tests, their pull request and its merge, which changes no site file and starts no deployment; then stop for Microsoft 365 Copilot's review."));
            string NotAuthorized = Then.Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "a site change", "another deployment or a deployment's recovery", "a change of the guides, the examples or the documentation policy's checks", "a rerun", "another dispatch",
                "publication recovery", "a replaced asset", "a moved or recreated tag", "a change of published notes, of the published release or of its images", "another candidate or version", "any product code",
                "any workflow or release-policy change", "a manual Pages run", "a DNS, Cloudflare or Pages setting", "a change of the container, of `campertron-unraid`, its template or the listing", "a hosted setting or ruleset",
                "any later version's work and an announcement" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(Then, Does.Contain("- Next: Microsoft 365 Copilot's review of this pull request's report. `v0.7.1`'s ten gates are done and recorded; only this pull request's own checks and merge are owed, to the next record, and nothing after them is authorized.")
                .And.Contain("and since §IK the README's limitation and since §IL the site's say it in the notes' words."));
            Assert.That(Regex.Matches(Position, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
            foreach (string Name in new[] { "current-state.md", "README.md", "task-routing.md", "v0.7.1-plan.md", "v0.7.1-readiness.md", "v0.7.1-candidate-testing.md", "release-process.md", "maintainer-procedures.md" })
            {
                Assert.That(V071PublicationTests.ClaimsSinceIM(Context(Name)), Is.Empty, Name);
            }
            Assert.That(Regex.IsMatch(Now, @"\bPages (run )?#\d"), Is.False, "the current state names no Pages run");
            // the open risks and the open debt stay as they were
            Assert.That(Part(Now, "Open risks"), Does.Contain("so no record says that its service, a real account's limits or a real message were tried."));
            foreach (string Item in new[] { "TD-79", "TD-91", "TD-92", "TD-98" })
            {
                Assert.That(Rows(Context("technical-debt.md"), Item).Single()[2], Does.StartWith("open"), Item);
            }
            Match Baseline = Regex.Match(PublicationTests.MovedIN("Repository: the validation baseline"), @"- The \.NET validation baseline since §IM: ([\d,]+) tests \(([\d,]+) unit, ([\d,]+) GUI, ([\d,]+) web;");
            Assert.That(Baseline.Success, Is.True);
            Assert.That(Context("test-coverage.md"), Does.Contain("The closeout's records for `v0.7.1` (§IM, with PR #288's completion; the branch `v0.7.1/g10-closeout-records`) counted the same way: " + Baseline.Groups[2].Value + ", " + Baseline.Groups[3].Value + " and " + Baseline.Groups[4].Value + " cases"));
        }

        [Test]
        public void TheGatesThePlanTheReadinessAndTheProcedures_SayG10Done()
        {
            List<string[]> Gates = Rows(Part(Context("v0.7.1-candidate-testing.md"), "The gates, in order"), @"G\d+");
            Assert.That(Gates.Select(G => G[0]), Is.EqualTo(Enumerable.Range(1, 10).Select(I => $"G{I}")));
            foreach (string[] Gate in Gates.Take(9))
            {
                Assert.That(Gate[2], Does.StartWith("**done**").Or.StartWith("**passed**"), Gate[0]);
            }
            Assert.That(Gates[9][2], Does.StartWith("**the README's part done**: PR #287").And.EndWith("(record §IL), deployed by the Pages run its merge started and checked live (record §IM); **G10 done**"));
            Assert.That(Context("v0.7.1-candidate-testing.md"), Does.Contain(" Since §IM it is deployed, by the Pages run its merge started, and checked live: G10 is done, and with it the ten gates.\n"));
            string Stands = Part(Context("v0.7.1-plan.md"), "Where it stands");
            Assert.That(Stands, Does.Contain("- **The site's deployment and the closeout** (§IM, PR #289): the Pages run PR #288's merge started deployed exactly the merged `site/`, and the live site serves it byte for byte; G10 is done, and with it the ten gates. Records only.\n")
                .And.Contain("- **The next step:** none of this plan's: `v0.7.1` is closed (§IM). What the maintainer approved after it is D211's and D212's, in `v0.7.2-plan.md`."));
            Assert.That(Part(Context("v0.7.1-readiness.md"), "The publication"), Does.Contain("- **Since §IM** (2026-12-23) G10 is done: the Pages run PR #288's merge started deployed exactly the merged `site/`, and the live site serves it byte for byte; the ten gates are done.\n- **Not authorized:**"));
            Assert.That(Context("release-process.md"), Does.Contain("and the site's copy of the web UI's recaptured `ss21`; deployed by its merge and checked live (§IM).\n"));
            Assert.That(Context("maintainer-procedures.md"), Does.Contain("and its copy of `ss21` (§IL), deployed by its merge and checked live (§IM)."));
            Assert.That(Paragraph("**F. `v0.7.1`'s closeout** [V]"), Does.Contain("its ten gates are done, each with its own approval and record:").And.Contain("Open and unchanged: TD-79, TD-91, TD-92 and TD-98")
                .And.Contain("the public announcement, deferred with no version assigned (D169): none was made."));
            Assert.That(Paragraph("**Owed** [V]"), Does.Contain("This pull request's checks, merge, post-merge CI and cleanup, to the next record (§IN); its merge changes no file of `site/` and starts no Pages run."));
        }

        // ---- the labels and the core ----

        [Test]
        public void TheLabelsAndTheCore_NameRecordIM_AndTheMovedBlocksAreVerified()
        {
            Assert.That(Context("README.md"), Does.Contain("decisions D215, technical debt TD-102, open questions #69, validation records §IU, §IV and so on (in `history/validation/in_v0.7.2.md`,"));
            Assert.That(Context("history/README.md"), Does.Contain("§BA to §IT in `validation/`").And.Contain("A new record takes the next free label: §IU, §IV and so on; D215; R9; TD-102; #69; ER-58; business rule §60."));
            Assert.That(Context("maintainer-procedures.md"), Does.Contain("with the next free label, §IU or later"));
            Assert.That(Context("decisions.md"), Does.Not.Contain("| D215 |"), "§IM took no decision; D211 and D212 are §IN's");
            Assert.That(Context("open-questions.md"), Does.Not.Contain("\n| #69 |"), "no new question");
            Assert.That(Context("technical-debt.md"), Does.Not.Contain("| TD-102 |"), "no new item");
            Assert.That(Read("CLAUDE.md"), Does.Not.Contain("§IM"), "the instructions gain nothing from this record");
            string[] Core = { Read("CLAUDE.md"), Context("README.md"), Current() };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_850), "at least the margin §GS left (3,850)");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            // (as the core was after §IM's pull request; since §IN V072PlanTests reads it)
            Assert.That(Paragraph("**The core** [V]"), Does.Contain("96,661 characters before, 97,153 after (CLAUDE.md, the router and the current state), 42,847 below the 140,000 limit and 28,847 below the tests' cap of 126,000"));
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record()), Is.EqualTo(7), "§IM holds six blocks of the current state and one of the router");
            string Moved = Record()[Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)..];
            Assert.That(Regex.Matches(Moved, @"(?m)^- \*\*[^\n]*; `\.\./\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(6));
            Assert.That(Regex.Matches(Moved, @"(?m)^- \*\*[^\n]*; `\.\./\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(1));
            Assert.That(PublicationTests.MovedIM("The router's maintenance: the next labels"), Does.Contain("validation records §IM, §IN and so on (in `history/validation/ih_v0.7.1.md`,"));
            Assert.That(PublicationTests.MovedIM("Roadmap position: `v0.7.1`'s gates"), Does.Contain("**Its gates G1 to G9 are done** (§IG to §IJ)").And.EndWith("Of G10 the README's publication-time edits are made (§IK) and the site's update is in PR #288 (§IL), its deployment's record owed. Former text: §HV, §HY to §IL."));
            Assert.That(PublicationTests.MovedIM("Roadmap position: authorized now, not authorized and what is next"), Does.StartWith("- Authorized now (the maintainer's instruction of 2026-12-23 UTC for G10's second phase,"));
        }
    }
}
