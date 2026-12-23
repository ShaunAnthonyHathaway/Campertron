using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §IJ, read as files of the repository: PR #285's completion; the pre-tag dry run #275 (G7); the tag `v0.7.1`, pushed once,
    // and Release run #276, which published it at its attempt 6 after five attempts without a macOS arm64 runner (G8), the verified
    // no-runner condition apart from the inferred capacity shortage, and attempt 1's carried jobs apart from attempt 6's; the GitHub
    // release, its seventeen assets, the attestations and GHCR's tags, verified (G9); the same identity in the current state, the release
    // index and the release history; the gates, the plan, the readiness and the notes' draft after the publication, with the README's and
    // the site's edits (G10) owed and not claimed; no claim of a real Pushover delivery or of a person's test on macOS; the unrelated local
    // work named by its branch and commits alone; the labels; the core and the text §IJ moved out of it. Read-only; nothing is run,
    // fetched or written.
    public class V071PublicationTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

        private const string TagObject = "2b769f439618e4328fa5f4b886b2d05f57d264ef";
        private const string Commit = "5594ee50c947be39f85857ff7a4b5b2a925d2581";
        private const string Tree = "4edda0e880873708a350640a6ba3ab8c86ddfadc";
        private const string RunId = "51088960866";
        private const string ReleaseId = "493301079";
        private const string Body = "43d6c40cd1f2cdd997b4ed22fce58a1a3c54680b0d4e05fc0f447fc349bec250";
        private const string Image = "sha256:655eeebe8aec045cd7ed530b0af84b09f6638ac136a7b37d3ac396f28dde4039";
        private const string ImageV070 = "sha256:83a52c568ad840819a3ac30d4a1f6e89dd0d30b3a32af76481f7fa8299274949";

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Context(string Name) => Read("docs", "ai-context", Name);
        private static string Current() => Context("current-state.md");
        private static string Record() => PublicationTests.RecordIJ();

        // §IJ without the blocks it moved out of the core, which keep the former text as it was
        private static string Written() => Record()[..Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)];

        // a paragraph of §IJ from its bold lead to the next bold lead at a line's start
        private static string Paragraph(string Lead)
        {
            int Start = Written().IndexOf("\n" + Lead, StringComparison.Ordinal);
            Assert.That(Start, Is.GreaterThan(0), Lead);
            string From = Written()[(Start + 1)..];
            Match Next = Regex.Match(From, @"\n\*\*[^\n]*\*\*");
            return Next.Success ? From[..Next.Index] : From;
        }

        // a list item of §IJ from its bold lead at a line's start to the next item or paragraph
        private static string Item(string Lead)
        {
            int Start = Written().IndexOf("\n- " + Lead, StringComparison.Ordinal);
            Assert.That(Start, Is.GreaterThan(0), Lead);
            string From = Written()[(Start + 1)..];
            Match Next = Regex.Match(From, @"\n(- \*\*|\*\*|\n)");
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

        // what no current document may claim after `v0.7.1`'s publication: G10 done (the site's update deployed or live, or the live site
        // naming it; until §IK the README's edits too, which §IK made; until §IL the site's update made or `site/` naming it, which §IL
        // made, and whose deployment only the merge starts and the next record says), an announcement, a real Pushover delivery verified, a person's test on macOS, a person's
        // test of the published files, an attempt without a runner that passed or published, a later version begun, or a change of what is final
        private const string Not = @"(?<!\b(not|no|nothing|never|until|before|once|neither|nor|without)\b[^.\n]{0,60})";
        private static readonly (string What, string Pattern)[] FalseClaims =
        {
            ("G10 is done", Not + @"\b((?<!\bG1 to )G10(?!'s README part)|the site's (update|deployment)|the (live )?site)\b(?:(?!README)[^.;|\n]){0,40}\b(is|are|was|were|has been|have been) (now )?(done|merged|complete|completed|deployed|redeployed|live|published|checked live|verified)\b"),
            ("the live site names v0.7.1", Not + @"\b(live site|campertron\.com)\b[^.;|\n]{0,20}\b(now )?(names?|shows?|says?|serves?) `?v?0\.7\.1\b"),
            ("an announcement happened", Not + @"\bCampertron (was|has been|is now) (publicly )?announced\b|" + Not + @"\bpublic announcement (was|has been|is) (made|done|published)\b"),
            ("a real Pushover delivery was verified", Not + @"\b(real|actual|live)\b[^.;\n]{0,30}\bPushover\b[^.;\n]{0,40}\b(delivered|received|verified|confirmed|arrived)\b|" + Not + @"\bPushover (message|notification|delivery)s? (was|were|has been|have been) (personally )?(delivered|received|verified|confirmed)\b"),
            ("a person tested on macOS", Not + @"\b(the maintainer|a person|Shaun)\b[^.;\n]{0,40}\b(tested|ran|used|tried)\b[^.;\n]{0,40}\b(on (a )?Mac|on macOS|natively on macOS)\b|" + Not + @"\bnative macOS (personal )?tests? (passed|were run|was run|ran)\b"),
            ("a person tested the published release", Not + @"\b(the maintainer|a person|Shaun) (tested|ran|tried) the published (release|files|programs?|image)\b"),
            ("an attempt without a runner succeeded", @"\battempts? [1-5]( to [2-5])?,? (passed|succeeded|was a success|were successes|published (it|the release|`v0\.7\.1`))\b"),
            ("a later version is begun", Not + @"`v0\.(8\.0|9\.0|10\.0)`('s (audit|scope|work|installer))? (is|was|has been|has) (now )?(approved|authorized|begun|started|done|implemented)\b"),
            ("a final artifact was changed", Not + @"\b(tag|asset|assets|notes|body|image) (was|were|has been|have been) (moved|recreated|replaced|edited|re-tagged|deleted)\b"),
        };

        internal static List<string> Claims(string Text) => FalseClaims.Where(C => Regex.IsMatch(Text, C.Pattern, Loose)).Select(C => C.What).ToList();

        // the claims the rule refuses but the two §IM made true (the site's update deployed and checked live, G10 done; the live site
        // naming 0.7.1): a scan of the current documents, or of §IM, since §IM; every other claim stays refused
        internal static List<string> ClaimsSinceIM(string Text) => Claims(Text).Where(C => C is not ("G10 is done" or "the live site names v0.7.1")).ToList();

        // the current documents §IJ changed, each by its name, and §IJ's own text before its controls, which quote the defects they put in
        private static IEnumerable<(string Name, string Text)> State() => new[]
        {
            "current-state.md", "README.md", "task-routing.md", "v0.7.1-plan.md", "v0.7.1-readiness.md", "v0.7.1-candidate-testing.md", "v0.7.1-release-notes-draft.md", "release-process.md", "roadmap-plans.md", "technical-debt.md"
        }.Select(N => (N, Context(N))).Append(("§IJ", Written()[..Written().IndexOf("**The negative controls** [V]", StringComparison.Ordinal)]));

        // ---- the rules the tests use ----

        [TestCase("G10 is done.", "G10 is done")]
        [TestCase("The site's update was merged.", "G10 is done")]
        [TestCase("campertron.com now names `v0.7.1`.", "the live site names v0.7.1")]
        [TestCase("The live site serves 0.7.1.", "the live site names v0.7.1")]
        [TestCase("The site's update is live.", "G10 is done")]
        [TestCase("The site's deployment was verified.", "G10 is done")]
        [TestCase("Campertron was announced.", "an announcement happened")]
        [TestCase("A real Pushover message was delivered to the maintainer's phone.", "a real Pushover delivery was verified")]
        [TestCase("Pushover delivery was personally verified.", "a real Pushover delivery was verified")]
        [TestCase("The maintainer tested the forms on macOS.", "a person tested on macOS")]
        [TestCase("Native macOS personal tests passed.", "a person tested on macOS")]
        [TestCase("The maintainer tested the published release.", "a person tested the published release")]
        [TestCase("Attempt 3 passed.", "an attempt without a runner succeeded")]
        [TestCase("Attempts 1 to 5 published the release.", "an attempt without a runner succeeded")]
        [TestCase("`v0.8.0`'s installer has begun.", "a later version is begun")]
        [TestCase("The tag was recreated.", "a final artifact was changed")]
        public void AFalseClaim_IsSeen(string Sentence, string Expected)
        {
            Assert.That(Claims(Sentence), Is.EqualTo(new[] { Expected }));
        }

        [TestCase("G10, the README's publication-time edits and then the site's update, is owed.")]
        [TestCase("Of G10 the README's publication-time edits are made (§IK); the site's update is owed.")]
        [TestCase("G10's README part is done.")]
        [TestCase("Of G10 the README's publication-time edits are made (§IK) and the site's update is in PR #288 (§IL), its deployment's record owed.")]
        [TestCase("Since §IL `site/` does too, in its four places.")]
        [TestCase("No record says that a real Pushover account was used.")]
        [TestCase("No Mac was used, macOS only by the release run's own starts.")]
        [TestCase("No person has tested the published files.")]
        [TestCase("`v0.7.0`'s gates G1 to G10 are done.")]
        [TestCase("Attempts 1 to 5 published nothing.")]
        [TestCase("Attempt 6 carried the 27 jobs attempt 1 had passed.")]
        [TestCase("It was never moved, deleted or recreated.")]
        [TestCase("`v0.7.1` is published, and its tag is final.")]
        public void ADenial_IsNoClaim(string Sentence)
        {
            Assert.That(Claims(Sentence), Is.Empty);
        }

        // ---- the record ----

        [Test]
        public void RecordIJ_FollowsII_HasNoPlaceholderOrPrivateValue_AndNamesEachApproval()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "ih_v0.7.1.md");
            // (§IJ was the file's last record until §IK, which follows it: V071ReadmeTests)
            Assert.That(Regex.Matches(File_, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "IH", "II", "IJ", "IK", "IL", "IM" }), "§IJ follows §II in its file");
            Assert.That(File_, Does.Contain("\n### IJ. PR #285's completion, and `v0.7.1`'s publication: its pre-tag dry run, its tag and Release run #276 at its attempt 6\n"));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(File_), Is.LessThan(250_000));
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "§IJ's own lines");
            Assert.That(Record(), Does.Not.Contain("TBM-").And.Not.Match("@[A-Z]+@").And.Not.Contain("/home/"), "every placeholder filled, no home folder");
            Assert.That(Regex.Matches(Record(), @"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").Select(M => M.Value), Is.Empty, "no address");
            Assert.That(Regex.IsMatch(Record(), @"[\w.+-]+@[\w-]+\.[a-z]{2,}"), Is.False, "no e-mail address");
            Assert.That(Regex.IsMatch(Written(), @"\b[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{4}\b"), Is.False, "no setup or pairing code");
            string[] Controls = Regex.Matches(Record(), @"(?m)^\| (XL\d{2}) \| [^|\n]+ \| [^|\n]+ \|$").Select(M => M.Groups[1].Value).ToArray();
            Assert.That(Controls, Is.EqualTo(Enumerable.Range(1, Controls.Length).Select(I => $"XL{I:00}")).And.Length.GreaterThanOrEqualTo(10));
            Assert.That(Context("history/README.md"), Does.Contain("\n| §IJ, with the text moved from `../current-state.md` and `../README.md` (the router) on 2026-12-22 UTC").And.Contain($"the negative controls XL01 to XL{Controls.Length:00} |"));
            string Approvals = Paragraph("**The approvals** [V]");
            Assert.That(Regex.Matches(Approvals, "\n- \"").Count, Is.EqualTo(5), "five instructions, each for its own step");
            Assert.That(Approvals, Does.Contain("\"This authorization permits exactly ONE manual release.yml workflow dispatch.\"").And.Contain("\"This authorizes creating and pushing exactly one v0.7.1 release tag at the approved commit.\"")
                .And.Contain("\"Shaun authorizes exactly ONE failed-jobs rerun by executing this prompt.\"").And.Contain("\"Do not rerun all jobs.\"")
                .And.Contain("\"Only for this workflow and only while the failure remains the same verified GitHub-hosted macOS arm64 runner allocation problem.\"")
                .And.Contain("\"Shaun authorizes this focused post-publication records PR by executing this prompt.\" \"Do not begin G10.\""));
            Assert.That(Written(), Does.Contain("[V] marks what was read or run; [I] an inference."));
        }

        [Test]
        public void PR285sChecks_MergeAndCleanup_AreRecorded_AsSectionIIOwedThem()
        {
            Assert.That(Paragraph("**PR #285's checks and merge** [V]"), Does.Contain("base `8d05f8f3ddf6bc852e9e5429ae567885d4a910f5`, opened on 2026-12-22 at 13:42:03 UTC; 68 files")
                .And.Contain("`209cc14a30d4692a9978e887b7dc06e11c272396` (the tests, the head)").And.Contain("CI #656 (51072409530, `pull_request`, attempt 1, 13:42:08 to 13:52:29 UTC) passed in both jobs.")
                .And.Contain("\"Total 2326: passed 2261, failed 0, not executed 0\"").And.Contain("6,907 unit tests passed and 44 skipped of 6,951, 978 GUI tests passed of 978, 1,075 web tests passed and 6 skipped of 1,081")
                .And.Contain("It was merged on 2026-12-22 at 13:53:29 UTC as `" + Commit + "` (parents `8d05f8f` and `209cc14`), a merge commit whose tree is the head's exactly (`" + Tree + "`).")
                .And.Contain("Post-merge CI #657 (51074807752, `push`, on `5594ee5`, attempt 1, 13:53:32 to 14:07:35 UTC) passed in both jobs"));
            Assert.That(Paragraph("**The cleanup** [V]"), Does.Contain("the one stash of 2026-11-28 (`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`) was kept, and is kept by this work."));
            Assert.That(PublicationTests.RecordII(), Does.Contain("**Owed** [V]: this pull request's checks (its required CI; its path filter starts no Release dry run), merge, post-merge CI and cleanup, to the next record (§IJ)."), "what §II owed");
            Assert.That(Paragraph("**§II's owed evidence, completed** [V]"), Does.Contain("§II stays as written, D210 with it."));
        }

        [Test]
        public void TheUnrelatedLocalWork_IsNamedByItsBranchAndCommitsAlone_AndWasPreserved()
        {
            string Local = Paragraph("**The unrelated local work** [V]");
            Assert.That(Local, Does.Contain("a local branch `aido/document-campertron-s-gui-architecture-f-01a299a2` with one commit, `47ff4215…`, and its merge into the local `master`, `18f2ebfa6e943d8ff02f7ba7b9015510c3c2714a` (first parent `5594ee5`)")
                .And.Contain("neither was pushed").And.Contain("nothing was reset, rebased, merged, deleted or pushed; this record's branch was made from GitHub's `master` in a worktree of its own."));
            Assert.That(Local, Does.Not.Contain("\""), "no commit subject or other text of that work is quoted");
            Assert.That(Written(), Does.Contain("The branch was made from GitHub's `master` (`5594ee5`) in a worktree of its own, not from the local `master` (below)."));
        }

        [Test]
        public void ThePreTagDryRun_AndTheTagsOnePush_AreRecordedExactly()
        {
            string G7 = Paragraph("**G7, the pre-tag dry run #275** [V]");
            Assert.That(G7, Does.Contain("run 51079832912, dispatched once on 2026-12-22 at 14:16:51 UTC from `master`, on `5594ee5`, the commit the tag names")
                .And.Contain("- **Attempt 1, its only one** (14:16:53 to 14:43:30 UTC): success, 28 jobs succeeded and the two publication jobs").And.Contain("Nothing was rerun.")
                .And.Contain("`SHA256SUMS.txt` `2d9227aa354a7e09c6220821263d662b79ead60837b49f9ee7149648a4bea2c3`, 16 of 16 matching")
                .And.Contain("- **Nothing published** (read after it): 20 tags and 18 releases, none of `v0.7.1`, no draft; `v0.7.0` Latest; GHCR's tags as before."));
            string Tag = Paragraph("**The tag** [V]");
            Assert.That(Tag, Does.Contain("`v0.7.1`, annotated, unsigned, as every earlier one, with the message \"Campertron 0.7.1\": object `" + TagObject + "` on `" + Commit + "` (tree `" + Tree + "`)")
                .And.Contain("pushed alone, once, with `git push origin refs/tags/v0.7.1` at 14:57:37 UTC, without force").And.Contain("It was never moved, deleted or recreated.")
                .And.Contain("Created locally at 14:57:26 UTC on the approved commit, not the local `HEAD`").And.Contain("nothing was dispatched for it."));
            // the notes it published are the approved fragment, unchanged
            byte[] Fragment = System.Text.Encoding.UTF8.GetBytes(Read(".github", "release-notes", "v0.7.1.md"));
            string Hash = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(Fragment));
            Assert.That(Paragraph("**Before the tag** [V]"), Does.Contain("(14:57:13 UTC; 35 checks, all passed)").And.Contain("the notes' fragment's SHA-256 `" + Hash + "` at the commit and in the tree")
                .And.Contain("No `v0.7.1` tag, release, draft or GHCR tag (GHCR answered 404)"));
            Assert.That(Hash, Is.EqualTo("9ea38cfb7b77bfb62877c45ea0366ece3d90a9c20f2b387978674e7691544500"), "D210's fragment");
        }

        [Test]
        public void ReleaseRun276_TookSixAttempts_FiveWithoutARunner_TheConditionVerifiedAndItsCauseInferred()
        {
            string Run = Paragraph("**Release run #276** [V]");
            Assert.That(Run, Does.StartWith("**Release run #276** [V] (" + RunId + ", `push` of `v0.7.1`, on `5594ee5`):"));
            List<string[]> Attempts = Rows(Run, @"\d(?:, approved rerun)?");
            Assert.That(Attempts.Select(A => A[0]), Is.EqualTo(new[] { "1", "2, approved rerun", "3, approved rerun", "4, approved rerun", "5, approved rerun", "6, approved rerun" }));
            Assert.That(Attempts.Take(5).Select(A => A[2]), Is.All.EndsWith(": no runner, cancelled, no step"));
            Assert.That(Attempts.Take(5).Select(A => A[3]), Is.All.EndsWith(": skipped"));
            Assert.That(Attempts.Take(5).Select(A => A[4]), Is.All.EndsWith("nothing published"), "no earlier attempt is written as a success");
            Assert.That(Attempts[0][4], Is.EqualTo("27 jobs passed, nothing published"));
            Assert.That(Attempts[5].Skip(1), Is.EqualTo(new[] { "17:57:53 to 18:07:22", "157896677132: passed, 13 steps", "157900989464, 157902617805: passed", "**30 of 30, published**" }));
            // the verified condition and the inferred cause, each marked
            string Miss = Item("**What each miss was** [V]");
            Assert.That(Miss, Does.Contain("never given a runner (runner ID 0, no runner's name), no step executed").And.Contain("\"The job was not acquired by Runner of type hosted even after multiple attempts\"")
                .And.Contain("No product, test or workflow failure occurred in any attempt, and nothing in the repository changed between them."));
            string[] Sentences = DocumentationTests.Sentences(Miss).ToArray();
            Assert.That(Sentences.Where(S => Regex.IsMatch(S, @"\bcapacity\b") && !S.Contains("\"Due to capacity constraints", StringComparison.Ordinal)), Is.All.StartWith("[I] "), "the capacity shortage only as an inference");
            Assert.That(Miss, Does.Contain("[I] That GitHub lacked macOS arm64 capacity is an inference from its notice; the annotation says only that no hosted runner took the job. Its cause is GitHub's and not known here."));
            Assert.That(Paragraph("**The evidence's limits** [V]"), Does.Contain("- The no-runner condition is what GitHub's answers show (runner ID 0, no step, the annotation); why no runner came is not known here [I]."));
            // the reruns: the failed jobs only, each approved, none dispatched
            string Reruns = Item("**The reruns** [V]");
            Assert.That(Reruns, Does.Contain("each `gh run rerun 51088960866 --failed`, never all jobs, one attempt at a time").And.Contain("17 before attempt 2").And.Contain("11 before each of attempts 3 to 6")
                .And.Contain("Attempt 2 was the single rerun of the instruction of 15:54 UTC; attempts 3 to 6 the repeated reruns of the instruction of 17:01 UTC").And.Contain("No workflow was dispatched."));
            Assert.That(Paragraph("**The published files, run** [V]"), Does.Contain("no person has tested the published files; no Mac was used, macOS only by the release run's own starts."));
        }

        [Test]
        public void Attempt6_RanThreeJobs_AndCarriedAttempt1sTwentySeven_EachKeptApart()
        {
            string Six = Item("**Attempt 6** [V]");
            Assert.That(Six, Does.StartWith("- **Attempt 6** [V] carried the 27 jobs attempt 1 had passed, without running them again, and ran three.")
                .And.Contain("was given runner 1000008044 (label `macos-26`, image `macos-26-arm64` 20261215.0569.1) and ran from 18:03:01 to 18:03:37 UTC: 13 steps")
                .And.Contain("`docker-publish` (157900989464, 18:03:46 to 18:05:43 UTC)").And.Contain("`release` (157902617805, 18:05:52 to 18:07:21 UTC)")
                .And.Contain("\"Published body is byte-identical to the approved notes (SHA-256 43d6c40c…)\""));
            string Carried = Item("**The carried jobs** [V]");
            Assert.That(Carried, Does.Contain("attempt 1's verification job (157753599576, 14:57:50 to 15:15:30 UTC; in attempt 6's list 157896671226, with the same times, not run again)")
                .And.Contain("are attempt 1's too; their artifacts, inspected after attempt 1, are what attempt 6 published (below)."));
            Assert.That(Paragraph("**The evidence's limits** [V]"), Does.Contain("- Attempt 6 ran three jobs; the other 27 are attempt 1's, from 14:57 to 15:31 UTC, which built and checked every file it published."));
            Assert.That(Paragraph("**The attestations** [V]"), Does.Contain("passed for 17 of 17 files (attestation 85340662").And.Contain("each naming `refs/tags/v0.7.1`, `5594ee5` and run " + RunId + ", attempt 6").And.Contain("(85340383, made by attempt 6's `docker-publish`"));
        }

        [Test]
        public void TheRelease_HasSeventeenAssets_AndTheSameIdentityEverywhere()
        {
            string Release = Paragraph("**The GitHub release** [V]");
            Assert.That(Release, Does.Contain(ReleaseId + ", \"Campertron 0.7.1\", https://github.com/ShaunAnthonyHathaway/Campertron/releases/tag/v0.7.1").And.Contain("published 2026-12-22 18:07:16 UTC: **immutable, Latest**, not a draft, `prerelease: false`")
                .And.Contain("14,682 bytes, SHA-256 `" + Body + "`").And.Contain("One `v0.7.1` release, no draft."));
            List<string[]> Assets = Rows(Release, @"\d{9}");
            string[] Rids = { "linux-arm", "linux-arm64", "linux-x64", "osx-arm64", "osx-x64", "win-arm64", "win-x64", "win-x86" };
            Assert.That(Assets.Select(A => A[1]), Is.EquivalentTo(new[] { "console", "gui" }.SelectMany(P => Rids.Select(R => "`campertron-" + P + "-0.7.1-" + R + (R.StartsWith("win", StringComparison.Ordinal) ? ".zip" : ".tar.gz") + "`")).Append("`SHA256SUMS.txt`")));
            Assert.That(Assets.Select(A => A[0]), Is.Unique);
            Assert.That(Assets.Select(A => A[3]), Is.Unique.And.All.Match("^`[0-9a-f]{64}`$"));
            Assert.That(Assets.Single(A => A[1] == "`SHA256SUMS.txt`").Skip(2), Is.EqualTo(new[] { "1,670", "`87117e426d8e0c805c3d4070535a4bb6f5f01856a87e3a1b5816b973f3594eda`" }));
            // the current state, the release index, the release history, the readiness and the plan agree with it
            string Latest = Part(Current(), "Latest release");
            foreach (string Value in new[] { "- **`v0.7.1`, Latest and immutable:** the tenth stable version, published 2026-12-22 18:07:16 UTC", "object `" + TagObject + "`", "on commit `" + Commit + "` (tree `" + Tree + "`)",
                "Release run #276 (" + RunId + ") published it at its attempt 6, all 30 jobs", "GitHub release " + ReleaseId + ": immutable, Latest, not a draft, `prerelease: false`; 17 assets", "body 14,682 bytes, SHA-256 `" + Body + "`",
                "`0.7.1`, `0.7` and `latest` at `" + Image + "` (D59)", "`v0.7.0` is release 483757107 (tag object `e92cb024…` on `d3a5d87`, body `667ff33d…`, §HQ)" })
            {
                Assert.That(Latest, Does.Contain(Value), Value);
            }
            Assert.That(Latest, Does.Not.Contain("`v0.7.0`, Latest"));
            Assert.That(Part(Context("history/README.md"), "Release index").TrimEnd().Split('\n').Last(L => L.StartsWith("| `v", StringComparison.Ordinal)),
                Is.EqualTo("| `v0.7.1` | 2026-12-22 18:07:16 | `2b769f43` → `5594ee5` | " + RunId + " | " + ReleaseId + " | §IJ |"));
            string Entry = Context("history/releases.md")[Context("history/releases.md").IndexOf("\n**`v0.7.1`, published 2026-12-22 18:07:16 UTC** [V]\n", StringComparison.Ordinal)..];
            string Publication = Part(Context("v0.7.1-readiness.md"), "The publication");
            foreach (string Value in new[] { TagObject[..8], Commit[..7], RunId, ReleaseId })
            {
                Assert.That(Entry, Does.Contain(Value), "the release history gives " + Value);
                Assert.That(Publication, Does.Contain(Value), "the readiness gives " + Value);
            }
            Assert.That(Entry, Does.Contain(Tree).And.Contain(Body).And.Contain(Image).And.Contain("attempts 1 to 5 published nothing"));
        }

        [Test]
        public void Ghcr_MovedOnlyForward_AndV070IsUnchanged()
        {
            string Ghcr = Paragraph("**GHCR** [V]");
            Assert.That(Ghcr, Does.Contain("`0.7.1`, `0.7` and `latest` serve the same index, `" + Image + "`, the OCI archive the run had validated (ER-29).")
                .And.Contain("44 tags became 46: `0.7.1` and the attestation's `sha256-655eeebe…`").And.Contain("`0.7` and `latest` moved forward from `0.7.0`'s `sha256:83a52c56…`")
                .And.Contain("No other tag moved or went: `0.7.0` at `" + ImageV070 + "`"));
            Assert.That(Part(Context("release-process.md"), "Versions, candidates and publication"), Does.Contain("- [V] `v0.7.1` (Release run #276, at its attempt 6) created `0.7.1` and moved `0.7` and `latest` forward from `0.7.0`'s image, while `0.7.0`, `0.6.1`, `0.6` and the older tags stayed, all read back anonymously (§IJ)."));
            Assert.That(Paragraph("**`v0.7.0` and the rest, unchanged** [V]"), Does.Contain("`v0.7.0` (release 483757107, tag object `e92cb024…` on `d3a5d87`, 17 assets, body `667ff33d0f3cdc7aded9b8e56dd687b34fa6d6d6d49859a3573321d8594d8a99`) changed only in no longer being Latest.")
                .And.Contain("18 releases became 19 and only `v0.7.1` was added, no earlier one changed; only the tag `v0.7.1` was added."));
            Assert.That(Part(Current(), "Latest release"), Does.Contain("`v0.7.1` is final, like `v0.1.x` to `v0.7.0`").And.Contain("`v0.7.0.md` and `v0.7.1.md`"));
        }

        // ---- the current documents ----

        [Test]
        public void TheCurrentState_SaysPublished_AuthorizesTheseRecordsAlone_AndKeepsG10ItsOwnApproval()
        {
            string Now = Current();
            string Position = Part(Now, "Roadmap position");
            // (the lines §IK rewrote, as §IJ left them, are §IK's moved blocks; since §IK the README's edits are made: V071ReadmeTests)
            string Until = PublicationTests.MovedIK("Roadmap position: authorized now, not authorized and what is next");
            Assert.That(PublicationTests.MovedIK("The top: Last verified"), Does.Contain("Last verified: 2026-12-22 UTC (after `v0.7.1`'s publication and its verification, §IJ; earlier ones: §II back to §DE; former text: §IJ)."));
            Assert.That(Now, Does.Contain("- `master` is `v0.7.1`'s source commit `5594ee5` (tree `4edda0e8…`; PR #285's merge) plus its publication's records (§IJ)"));
            string Changes = Part(Now, "Changes on `master` since `v0.7.1`");
            Assert.That(Changes, Does.Contain("- **`v0.7.1`'s publication records:** PR #286; §IJ.\n"));
            Assert.That(PublicationTests.MovedIK("§Changes on `master` since `v0.7.1`: the merges, README and site"), Does.Contain("PR #285's merge is recorded in §IJ; PR #286's is owed to the next record."));
            Assert.That(Part(Now, "Changes on `master` since `v0.7.0`"), Is.EqualTo("\nUntil `v0.7.1`'s publication: this section's list moved unchanged to `history/validation/ih_v0.7.1.md` §IJ on 2026-12-22.\n"));
            Assert.That(Position, Does.Contain("- **`v0.7.1`, the shared notification infrastructure and Pushover, is published** (2026-12-22, D202 to D210, §IJ;").And.Contain("**Its gates G1 to G10 are done** (§IG to §IM)"), "since §IM: V071SiteDeploymentTests");
            Assert.That(PublicationTests.MovedIM("Roadmap position: `v0.7.1`'s gates"), Does.StartWith("  **Its gates G1 to G9 are done** (§IG to §IJ)"), "from §IJ until §IM");
            Assert.That(PublicationTests.MovedIK("Roadmap position: `v0.7.1`, its last gates"), Does.Contain("G10, the README's publication-time edits and then the site's update, is owed."));
            string Authorized = Until.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal));
            Assert.That(Authorized, Is.EqualTo("- Authorized now (the maintainer's instruction of 2026-12-22 UTC for these records, after Microsoft 365 Copilot's review of the G8 and G9 report): these records alone (§IJ) of G7 to G9 as they ran, with PR #285's completion, the current state and the record tests, their pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            string NotAuthorized = Until.Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "the README's or the site's edits or a deployment (G10)", "a rerun", "another dispatch", "publication recovery", "a replaced asset", "a moved or recreated tag", "a change of published notes",
                "any product code", "any workflow or release-policy change", "a manual Pages run", "a DNS, Cloudflare or Pages setting", "a change of the container, of `campertron-unraid`, its template or the listing", "a hosted setting or ruleset", "an announcement" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(Regex.Matches(Position + "\n" + Until, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
            foreach ((string Name, string Text) in State())
            {
                Assert.That(ClaimsSinceIM(Text), Is.Empty, Name);
            }
            // the open risks keep what no record shows: no real Pushover delivery, no person's use of the forms on Windows or macOS
            string Risks = Part(Now, "Open risks");
            Assert.That(Risks, Does.Contain("- **Pushover and the notification settings (§HY to §IB, §IG, §IH), published in `v0.7.1` (§IJ):**").And.Contain("so no record says that its service, a real account's limits or a real message were tried.")
                .And.Contain("the tag's run #276 had none at its attempts 1 to 5"));
            // the totals are test-coverage's account of §IJ
            Match Baseline = Regex.Match(PublicationTests.MovedIK("Repository: the validation baseline"), @"- The \.NET validation baseline since §IJ: ([\d,]+) tests \(([\d,]+) unit, ([\d,]+) GUI, ([\d,]+) web;");
            Assert.That(Baseline.Success, Is.True);
            Assert.That(Context("test-coverage.md"), Does.Contain("`v0.7.1`'s publication records (§IJ, with PR #285's completion; the branch `v0.7.1/publication-records`) counted the same way: " + Baseline.Groups[2].Value + ", " + Baseline.Groups[3].Value + " and " + Baseline.Groups[4].Value + " cases"));
        }

        [Test]
        public void TheGatesThePlanTheReadinessAndTheDraft_SayG7ToG9Done_AndG10Next_AsTheReadmeAndTheSiteShow()
        {
            List<string[]> Gates = Rows(Part(Context("v0.7.1-candidate-testing.md"), "The gates, in order"), @"G\d+");
            Assert.That(Gates.Select(G => G[0]), Is.EqualTo(Enumerable.Range(1, 10).Select(I => $"G{I}")));
            Assert.That(Gates[6][2], Does.StartWith("**passed**: Release dry run #275 (51079832912) on `5594ee5`").And.EndWith("a success at its attempt 1, nothing rerun (record §IJ)"));
            Assert.That(Gates[7][2], Does.StartWith("**done**: the tag object `2b769f43…` on `5594ee5`, pushed once on 2026-12-22 at 14:57:37 UTC; Release run #276 (" + RunId + ") published it at its attempt 6, after five attempts without a macOS arm64 runner"));
            Assert.That(Gates[8][2], Is.EqualTo("**done**: verified on 2026-12-22, its records by PR #286 (record §IJ)"));
            // (G10 was "**next**; not approved, not begun" from §IJ until §IK, which made its README part: V071ReadmeTests; its site part
            // was next until §IL, which made it: V071WebsiteTests)
            Assert.That(Gates[9][2], Does.StartWith("**the README's part done**: PR #287"));
            Assert.That(Context("v0.7.1-candidate-testing.md"), Does.Contain("since §IJ `v0.7.1` is published (G7 to G9 done).").And.Contain("candidate #274's binaries were never published, the tag run's own were. Since §IK G10's README part is done,"));
            string Stands = Part(Context("v0.7.1-plan.md"), "Where it stands");
            // (from §IJ until §IK "Not begun: the README's publication-time edits and the site's update after them (G10)", the next step the README's
            // edits; from §IK until §IL the README made and the site's update not begun: V071ReadmeTests; since §IL the site's update in PR #288: V071WebsiteTests)
            Assert.That(Stands, Does.Contain("- **The publication** (§IJ): the pre-tag dry run #275 on `5594ee5`").And.Contain("`v0.7.1` is final: a fix is a new version."));
            string Readiness = Context("v0.7.1-readiness.md");
            Assert.That(Regex.Match(Readiness, @"(?m)^## (.+)$").Groups[1].Value, Is.EqualTo("The publication"), "read first");
            Assert.That(Part(Readiness, "The publication"), Does.Contain("**Classification: published and verified.** `v0.7.1` was published on 2026-12-22 at 18:07:16 UTC."));
            Assert.That(Context("v0.7.1-release-notes-draft.md"), Does.Contain("**Published:** since 2026-12-22 (record §IJ) the fragment, with the generated sections, is the body of the immutable release `v0.7.1` (14,682 bytes, SHA-256 `43d6c40c…`)."));
            // what is owed is what the files show: the README said that 0.7.1 was being prepared until §IK's edits, and the site named
            // v0.7.0 until §IL's update (WebsiteTests rebuilds that page from the present one)
            Assert.That(Read("README.md"), Does.Contain("0.7.1"), "the README's note on the main branch until §IK, its current release since");
            Assert.That(WebsiteTests.PageOfV070(), Does.Contain("/releases/tag/v0.7.0").And.Not.Contain("0.7.1"), "the site named v0.7.0 until G10's site part");
            Assert.That(Paragraph("**Owed** [V]"), Does.Contain("- G10, the README:").And.Contain("- G10, campertron.com (`site/`), after the README:").And.Contain("TD-79, TD-91, TD-92 and TD-98 stay open."));
        }

        [Test]
        public void TheRoadmap_IsUnchanged_AndNoLabelButSectionIJIsTaken()
        {
            Assert.That(Paragraph("**The roadmap** [V]"), Does.StartWith("**The roadmap** [V]: unchanged (D202)."));
            Assert.That(Part(Current(), "Roadmap boundaries"), Does.Contain("**PUBLISHED** on 2026-12-22 (§IJ)").And.Contain("  `v0.8.0` Installer and distribution foundations"));
            Assert.That(Context("roadmap-plans.md"), Does.Contain("; **published** on 2026-12-22 (§IJ)"));
            Assert.That(Context("decisions.md"), Does.Contain("A new decision takes the next free ID, D211").And.Not.Contain("| D211 |"), "no new decision");
            Assert.That(Context("technical-debt.md"), Does.Not.Contain("\n| TD-101 |").And.Contain("**After `v0.7.1`'s publication** [V] (2026-12-22, §IJ): no occurrence in the contained local runs of the published release"));
            Assert.That(Context("open-questions.md"), Does.Not.Contain("| #69 |"));
        }

        // ---- the labels and the core ----

        [Test]
        public void TheRoutesAndLabels_NameRecordIJ_AndTheNextFreeLabels()
        {
            Assert.That(Context("README.md"), Does.Contain("| `v0.7.1`, the shared notification infrastructure and Pushover (D202 to D206; published;").And.Contain("since §IJ its pre-tag dry run, tag and publication; its evidence: records §HU, §HV, §HX to §IJ |")
                .And.Contain("New records take the next free label: decisions D211, technical debt TD-101, open questions #69, validation records §IN, §IO and so on (in `history/validation/ih_v0.7.1.md`,"));
            // (§IK, §IL from §IJ until §IK, which took §IK: its moved block)
            Assert.That(PublicationTests.MovedIK("The router's maintenance: the next labels"), Does.Contain("validation records §IK, §IL and so on"));
            string Table = Context("task-routing.md");
            Assert.That(Table, Does.Contain("`v0.7.1-candidate-testing.md` (`v0.7.1`'s gates and its candidate's creation) and `v0.7.1-readiness.md`; `.github/release-notes/v0.7.1.md` (its fragment); records §IH (candidate #274, D209), §II (the notes, D210), §IJ (dry run #275, the tag, the publication);")
                .And.Contain("the last release's record (§IJ for `v0.7.1`, with §IH, §II and `v0.7.1-readiness.md`; §HQ for `v0.7.0`;").And.Contain("§HQ (`v0.7.0`), §IJ (`v0.7.1`); history/releases")
                .And.Contain("and §IJ (the tag run's artifacts against the pre-tag dry run #275);").And.Contain("| `v0.7.1`: the shared notification infrastructure and Pushover (D202; its six pull requests; published) |").And.Contain("§IJ (the publication);"));
            Assert.That(Table.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            string History = Context("history/README.md");
            // (up to §IJ and next §IK from §IJ until §IK)
            Assert.That(History, Does.Contain("§BA to §IM in `validation/`").And.Contain("A new record takes the next free label: §IN, §IO and so on; D211; R9; TD-101; #69; ER-56; business rule §56.")
                .And.Contain("| `v0.7.1` | 2026-12-22 18:07:16 | `2b769f43` → `5594ee5` | " + RunId + " | " + ReleaseId + " | §IJ |"));
            Assert.That(Context("maintainer-procedures.md"), Does.Contain("with the next free label, §IN or later"), "§IK or later from §IJ until §IK");
            Assert.That(Read("CLAUDE.md"), Does.Not.Contain("§IJ"), "the instructions gain nothing from this record");
        }

        [Test]
        public void TheCore_KeepsItsHeadroom_AndRecordIJHoldsTheTextItMoved()
        {
            string[] Core = { Read("CLAUDE.md"), Context("README.md"), Current() };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_850), "at least the margin §GS left (3,850)");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            // §IJ's own numbers: the core's size until §IK, which changed it (V071ReadmeTests)
            Assert.That(Paragraph("**The core** [V]"), Does.Contain("102,191 characters before, 95,976 after (CLAUDE.md, the router and the current state), 44,024 below the 140,000 limit"));
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record()), Is.EqualTo(16), "§IJ holds fourteen blocks of the current state and two of the router");
            string Moved = Record()[Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)..];
            Assert.That(Regex.Matches(Moved, @"(?m)^- \*\*[^\n]*; `\.\./\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(14));
            Assert.That(Regex.Matches(Moved, @"(?m)^- \*\*[^\n]*; `\.\./\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(2));
            Assert.That(PublicationTests.StateUntilIJ(), Does.Contain("Last verified: 2026-12-22 UTC (after `v0.7.1`'s curated notes, D210, §II;").And.Contain("- **`v0.7.0`, Latest and immutable:**")
                .And.Contain("Not made: the pre-tag dry run (G7) or any later gate."));
            Assert.That(PublicationTests.ChangesSinceV070UntilIJ(), Does.Contain("- **`v0.7.0`'s publication records:** PR #267; §HQ.\n").And.Contain("PR #285; §II.\n").And.Contain("PR #284's merge and its post-merge CI #655, which passed, are recorded in §II; PR #285's merge is owed to the next record."));
            Assert.That(PublicationTests.MovedIJ("The router's maintenance: the next labels"), Does.Contain("decisions D211, technical debt TD-101, open questions #69, validation records §IJ, §IK and so on"));
            Assert.That(PublicationTests.MovedIJ("The authority map: `v0.7.1`"), Does.Contain("(D202 to D206; PR 1, its decisions and plan;").And.Contain("its evidence: records §HU, §HV, §HX to §II |"));
        }
    }
}
