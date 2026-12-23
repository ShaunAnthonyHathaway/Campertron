using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §HE, read as files of the repository: PR #254's checks and merge; the Pages deployment its merge started, its
    // artifact the merged site/; the live site, each file byte for byte the merged tree's (the record's table against the
    // repository's site/); the cleanup and the published state unchanged; the current state, which says the site is deployed and
    // G10 done and authorizes these records alone; the gates, the readiness and the plan; the routes, the labels and the history
    // index; and the core's headroom with the blocks §HE moved out of it first. Read-only; nothing is run, fetched or written.
    public class V061SiteDeploymentTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Multiline;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Record() => PublicationTests.RecordHE();
        private static string Hash(byte[] Bytes) => Convert.ToHexStringLower(SHA256.HashData(Bytes));

        // §HE without the blocks it moved out of the core, which keep the former text as it was
        private static string Written()
        {
            string Record_ = Record();
            int Moved = Record_.IndexOf("**The text moved from the core**", StringComparison.Ordinal);
            Assert.That(Moved, Is.GreaterThan(0));
            return Record_[..Moved];
        }

        // a paragraph of §HE from its bold lead to the next bold lead at a line's start
        private static string Paragraph(string Lead)
        {
            string Written_ = Written();
            int Start = Written_.IndexOf("\n" + Lead, StringComparison.Ordinal);
            Assert.That(Start, Is.GreaterThan(0), Lead);
            Match Next = Regex.Match(Written_[(Start + 1)..], @"\n\*\*[^\n]*\*\*");
            return Next.Success ? Written_[(Start + 1)..(Start + 1 + Next.Index)] : Written_[(Start + 1)..];
        }

        private static string Part(string Document, string Heading)
        {
            Match Found_ = Regex.Match(Document + "\n## ", "\n## " + Regex.Escape(Heading) + "\n(.*?)(?=\n## )", RegexOptions.Singleline);
            Assert.That(Found_.Success, Is.True, "the section \"" + Heading + "\" exists");
            return Found_.Groups[1].Value;
        }

        private static List<string[]> Rows(string Text, string FirstCell) =>
            Regex.Matches(Text, @"^\| *(" + FirstCell + @") *\|([^\n]*)\|[ \t]*$", RegexOptions.Multiline)
                .Select(M => new[] { M.Groups[1].Value.Trim() }.Concat(M.Groups[2].Value.Split('|').Select(C => C.Trim())).ToArray()).ToList();

        // the claims a gate keeps, but the two that are true since §HD and §HE (the site names v0.6.1; the site was deployed)
        private static List<string> ClaimsSinceHE(string Text) => V061PublicationTests.Claims(Text).Where(C => C is not ("the site names v0.6.1" or "the site was deployed")).ToList();

        // ---- the record ----

        [Test]
        public void RecordHE_FollowsHD_InItsFile_WithItsLabel_AndHasNoPlaceholderOrPrivateValue()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "hb_v0.6.1.md");
            // (since §HF §HF follows §HE: UnraidMilestoneCompleteTests)
            Assert.That(Regex.Matches(File_, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value).Take(4), Is.EqualTo(new[] { "HB", "HC", "HD", "HE" }), "§HE follows §HD in its file");
            Assert.That(File_, Does.Contain("\n### HE. PR #254's completion: the site's deployment for the published `v0.6.1`, deployed and checked live (G10 done)\n"));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(File_), Is.LessThan(250_000), "the file stays under its size recommendation");
            Assert.That(File_.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no line over 1,000 characters");
            string Record_ = Record();
            Assert.That(Record_, Does.Not.Contain("PENDING").And.Not.Contain("INTERIM"), "every placeholder filled");
            Assert.That(Regex.Matches(Record_, @"(?m)^\| (WE\d{2}) \| [^|\n]+ \| [^|\n]+ \|$").Select(M => M.Groups[1].Value), Is.EqualTo(Enumerable.Range(1, 12).Select(I => $"WE{I:00}")));
            Assert.That(Regex.Matches(Record_, @"(?m)^\| WE\d{2} \| [^|\n]+ \| (\d+ failed|`check-docs\.sh`)").Count, Is.EqualTo(12), "each seen");
            Assert.That(Read("docs", "ai-context", "history", "README.md"), Does.Contain("the negative controls WE01 to WE12;"));
            // no private value: no address at all (the names' answers stay in the evidence), no e-mail address, no home folder, no code
            Assert.That(Regex.Matches(Record_, @"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").Select(M => M.Value).Where(V => V != "127.0.0.1"), Is.Empty);
            Assert.That(Regex.IsMatch(Record_, @"[\w.+-]+@[\w-]+\.[a-z]{2,}"), Is.False, "no e-mail address");
            Assert.That(Record_, Does.Not.Contain("/home/").And.Not.Contain("campertron-v061-candidate-242"));
            Assert.That(Regex.IsMatch(Record_, @"\b[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{4}\b"), Is.False, "no setup or pairing code");
            Assert.That(Paragraph("**The evidence**"), Does.Contain("`~/campertron-v061-website-evidence/`").And.Contain("No password, cookie or browser profile is kept."));
            // nothing it claims beyond what happened: the template, a listing or an announcement, a rerun, a person's test
            Assert.That(ClaimsSinceHE(Written()), Is.Empty);
            Assert.That(Paragraph("**The approval** [V]"), Does.Contain("\"post-deployment verification\"").And.Contain("\"If a documentation record is required after deployment, complete it without triggering unrelated application release operations.\"")
                .And.Contain("a Community Applications submission and a public announcement."));
        }

        [Test]
        public void PR254sChecksAndMerge_AreRecorded_WithItsTreeTheHeadsAndNoReleaseRun()
        {
            string Merge = Paragraph("**PR #254's checks and merge** [V]");
            Assert.That(Merge, Does.Contain("`ad815537cef4d448f635e8b59848e312db9620ee` the site, `5187b2cceae800594ab59f3a8873e1c9e305faba` the tests and `ec36c5c446fcd6b94e9c7cb29dc250daea39bd7e` the records, its head")
                .And.Contain("CI #587 (49008173382, `pull_request`, attempt 1, 18:09:32 to 18:20:04 UTC)").And.Contain("the tested merge `0cdb898ea48dc46294fff7bfaac031c96b318506` (parents `0205675` and `ec36c5c`, tree `8bd64ce26ed9fe9826a82a56176b325cdf4412c8`)")
                .And.Contain("`CampertronUnitTests` 6,046 passed and 44 skipped of 6,090, `CampertronGUITests` 880 of 880, `CampertronWebTests` 955 passed and 5 skipped of 960")
                .And.Contain("\"Total 1950: passed 1887, failed 0, not executed 0\"")
                .And.Contain("merged on 2026-12-12 at 18:20:59 UTC as `d0d910f6ecd4a7a6cbb0da70211679fbf48ba399` (parents `0205675` and `ec36c5c`), a merge commit whose tree is the tested merge's and the head's exactly (`8bd64ce26ed9fe9826a82a56176b325cdf4412c8`)")
                .And.Contain("Post-merge CI #588 (49009367351, `push`, on `d0d910f`, attempt 1,")
                .And.Contain("No Release dry run (its path filter)").And.Contain("Nothing was dispatched or rerun."));
            // §HD owed it to this record
            Assert.That(PublicationTests.RecordHD(), Does.Contain("this pull request's checks, merge, post-merge CI and cleanup, its one Pages deployment (`pages.yml`, started by the merge, never by a dispatch)"));
        }

        [Test]
        public void ThePagesDeployment_IsRun6FromTheMergesPush_ItsArtifactTheMergedSite_AndNothingWasDispatchedOrRerun()
        {
            string Pages = Paragraph("**The Pages deployment** [V]");
            Assert.That(Pages, Does.Contain("the merge's push started Pages run #6 (49009367379, `push` on `d0d910f`, attempt 1, 18:21:01 to 18:21:28 UTC, a success, never rerun)")
                .And.Contain("`Package site/` (150744514899, 18:21:05 to 18:21:13 UTC) and `Deploy to GitHub Pages` (150744576768, 18:21:16 to 18:21:27 UTC)")
                .And.Contain("No manual dispatch, no rerun, no second run, no other deployment, no recovery.")
                .And.Contain("Its artifact 16632025813, `github-pages`, 1,065,561 bytes, digest `sha256:d42c1bfc08c0cd5956b01b2ca8fae441b07ee29d926fe28103473987a9a36959`")
                .And.Contain("its tar (1,157,120 bytes) holds exactly the 12 files of the merged `site/`, each byte for byte its blob at `d0d910f` (SHA-256 compared), and no other file.")
                .And.Contain("Deployment 8499858840 (`github-pages`, commit `d0d910f6ecd4a7a6cbb0da70211679fbf48ba399`, created at 18:21:13 UTC) went from waiting through queued and in progress to `success` at 18:21:28 UTC, its environment address `https://campertron.com/`."));
            string Published = Paragraph("**The published state after its merge** [V]");
            Assert.That(Published, Does.Contain("`f924961cd31d716e5c082fa614b7e86be909957a65e32c1ba85a2a36bee5361b`").And.Contain("`sha256:61f32d4afc3219bc905baef44dc281a03917ba872637655d2c87f8544274fff8`")
                .And.Contain("the last Release run still #247").And.Contain("`campertron-unraid`'s `main` at `20b2584e34c19a72a210c14c7816bdd2e62558e4` with no open pull request")
                .And.Contain("no Cloudflare, DNS, ruleset, Pages-setting or other hosted-setting change; nothing was announced."));
            Assert.That(Paragraph("**The cleanup** [V]"), Does.Contain("is deleted locally and remotely and the references pruned").And.Contain("the one stash of 2026-11-28 kept"));
        }

        [Test]
        public void TheLiveSite_ServedEachFileOfTheMergedSite_ByteForByte_AsTheRecordsTableHasThem()
        {
            string Live = Paragraph("**The live site** [V]");
            string Root = DocumentationTests.Repo("site");
            List<string> Files = Directory.GetFiles(Root, "*", SearchOption.AllDirectories).Select(F => Path.GetRelativePath(Root, F).Replace('\\', '/')).Order(StringComparer.Ordinal).ToList();
            Assert.That(Files, Has.Count.EqualTo(12), "the site's 12 files");
            List<string[]> Table = Rows(Live, @"`site/[^`|]+`");
            Assert.That(Table.Select(Row => Row[0].Trim('`')), Is.EquivalentTo(Files.Select(F => "site/" + F)), "one row for each file, no other");
            foreach (string File_ in Files)
            {
                // (since §HT the page is v0.7.0's: what the live site served then is v0.6.1's, rebuilt; since §IL ss21 is the guides' recapture,
                // and what the live site served then §HC's, by its size and hash; the other files are the same)
                string[] Row = Table.Single(R => R[0] == "`site/" + File_ + "`");
                if (File_ == "img/ss21.png")
                {
                    Assert.That((Row[1], Row[2]), Is.EqualTo((WebsiteTests.Ss21OfHCBytes.ToString("N0", System.Globalization.CultureInfo.InvariantCulture), "`" + WebsiteTests.Ss21OfHC + "`")), File_);
                    continue;
                }
                byte[] Bytes = File_ == "index.html" ? System.Text.Encoding.UTF8.GetBytes(WebsiteTests.PageOfV061()) : File.ReadAllBytes(Path.Combine(Root, File_));
                Assert.That((Row[1], Row[2]), Is.EqualTo((Bytes.Length.ToString("N0", System.Globalization.CultureInfo.InvariantCulture), "`" + Hash(Bytes) + "`")), File_);
            }
            Assert.That(Live, Does.Contain("all 12 files of the merged `site/` are served byte for byte (12 of 12), `/` is `index.html`, `last-modified` Sat, 12 Dec 2026 18:21:21 GMT.")
                .And.Contain("no `Set-Cookie` and no Cloudflare header on any answer").And.Contain("a missing page answers 404 with `404.html`'s bytes.")
                .And.Contain("are identical to §HD's reading before the merge (the addresses are kept in the evidence, not here)."));
            Assert.That(Paragraph("**Limitations:**"), Does.Contain("The live site was not opened in a browser after the deployment").And.Contain("no person has looked at it yet"));
        }

        // ---- the current state, the gates, the readiness and the plan ----

        [Test]
        public void TheCurrentState_SaysTheSiteIsDeployed_G10Done_AndAuthorizesTheseRecordsAlone()
        {
            // (from §HE until §HF the current state's lines; since §HF read where §HF keeps them, the current ones
            // UnraidMilestoneCompleteTests')
            string Now = Current();
            Assert.That(PublicationTests.MovedHF("The top: Last verified"), Does.StartWith("Last verified: 2026-12-12 UTC (after the site's deployment for `v0.6.1`, §HE;"));
            Assert.That(PublicationTests.MovedHF("Repository: `master`"), Does.Contain("the README's publication-time edits (§HC), the site's update (§HD) and its deployment's record (§HE); no product file changed."));
            string Changes = PublicationTests.ChangesSinceV061UntilHQ();
            Assert.That(Changes, Does.Contain("- **The site's deployment for `v0.6.1`, checked live (G10 done):** PR #255; §HE.")
                .And.Contain("deployed and matched live (§HE)"));
            // (the line as it stood until §HL, which moved it)
            Assert.That(PublicationTests.MovedHL("§Changes on `master` since `v0.6.1`: README and site"), Does.Contain("the README's again; deployed and matched live (§HE)."));
            Assert.That(PublicationTests.MovedHF("§Changes on `master` since `v0.6.1`: the merges, the README and the site"), Does.StartWith("PR #254's merge and the Pages deployment it started are recorded in §HE; PR #255's merge, which changes no site file, is owed to the next record. The earlier ones: §GF to §HD."));
            Assert.That(Regex.IsMatch(Now, @"\bPages (run )?#\d"), Is.False, "the current state names no Pages run");
            string[] Authorization = PublicationTests.MovedHF("Roadmap position: authorized now, and not authorized").Split('\n');
            Assert.That(Authorization[0], Is.EqualTo(
                "- Authorized now (the maintainer's G10 website instruction of 2026-12-12 UTC): the record of the site's deployment and its live check (§HE), its pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            Assert.That(Authorization[1], Does.StartWith("  Not authorized and not begun:").And.Contain("a manual Pages run, another deployment or a deployment's recovery, a DNS, Cloudflare or Pages setting, a change of `campertron-unraid` (G11)"));
            string Next = PublicationTests.MovedHF("Roadmap position: what is next, and what needs its own approval");
            Assert.That(Next, Does.Contain("- Next: Microsoft 365 Copilot's review of the site's report; then `campertron-unraid`'s Beam receive port and the milestone's later gates (G11 to G15), each with its own approval"));
            Assert.That(Regex.Matches(V061ReadinessTests.WithoutG8(string.Join("\n", Authorization) + "\n" + Next), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap granted no gated step");
            // (since §HF the Unraid milestone's gates are done, so the claims they made true are not false any more)
            foreach ((string Name, string Text) in new[] { ("current-state.md", Now), ("v0.6.1-plan.md", Read("docs", "ai-context", "v0.6.1-plan.md")),
                ("v0.6.1-readiness.md", Part(Read("docs", "ai-context", "v0.6.1-readiness.md"), "The publication")), ("v0.6.1-candidate-testing.md", Read("docs", "ai-context", "v0.6.1-candidate-testing.md")) })
            {
                Assert.That(UnraidMilestoneCompleteTests.StillFalse(ClaimsSinceHE(Text)), Is.Empty, Name);
            }
            Assert.That(PublicationTests.MovedHE("Roadmap position: authorized now"), Does.StartWith("- Authorized now (the maintainer's G10 website instruction of 2026-12-12 UTC): the site's update for the published `v0.6.1` (G10's site part),"));
        }

        [Test]
        public void TheGatesTheReadinessAndThePlan_SayG10Done_AndG11ToG15NotApproved()
        {
            List<string[]> Gates = Rows(Part(Read("docs", "ai-context", "v0.6.1-candidate-testing.md"), "The gates, in order"), @"G\d{1,2}");
            Assert.That(Gates.Select(Row => Row[0]), Is.EqualTo(Enumerable.Range(1, 15).Select(N => "G" + N.ToString(System.Globalization.CultureInfo.InvariantCulture))));
            Assert.That(Gates[9][2], Does.EndWith("(record §HD), deployed by the Pages run its merge started and checked live (record §HE); **G10 done**"), "G10");
            UnraidMilestoneCompleteTests.G11ToG15Done(Gates.Skip(10).Select(Row => Row[2]), "G11 to G15; since §HF each done");
            Assert.That(Part(Read("docs", "ai-context", "v0.6.1-readiness.md"), "The publication"), Does.Contain("  Since §HE (2026-12-12) G10 is done: the Pages run PR #254's merge started deployed exactly the merged `site/`, and the live site serves it byte for byte. G11 to G15 stay not authorized."));
            Assert.That(Read("docs", "ai-context", "v0.6.1-plan.md"), Does.Contain("  Since §HE the site is deployed and checked live, and G10 is done; next Microsoft 365 Copilot's review, then G11, with its own approval.")
                .And.Contain("its deployment is owed to the next record. Since §HE it is deployed and matches the merged tree live."));
        }

        // ---- the routes, the labels and the core ----

        [Test]
        public void TheRoutesAndLabels_NameRecordHE_AndTheNextFreeLabels()
        {
            string Router = DocumentationTests.Router();
            Assert.That(PublicationTests.MovedHO("The router's authority map: `v0.6.1`"), Does.Contain("the tag and the publication, the README's and the site's edits after it and the site's deployment; its evidence: records §GM to §HE |"), "until §HO");
            Assert.That(Router, Does.Contain("New records take the next free label: decisions D211, technical debt TD-101, open questions #69, validation records §IM, §IN and so on (in `history/validation/ih_v0.7.1.md`, started when `ia_v0.7.1.md` passed"));
            string History = Read("docs", "ai-context", "history", "README.md");
            Assert.That(History, Does.Contain("§BA to §IL in `validation/`").And.Contain("A new record takes the next free label: §IM, §IN and so on; D211; R9; TD-101;")
                .And.Contain("| §HE, with the text moved from `../current-state.md` and the rows replaced in `../README.md` (the router) on 2026-12-12 UTC at its end")
                .And.Contain("§HE (PR #254's completion, the site's deployment and its live check, 2026-12-12) follows §HD; the file stays under its size recommendation."));
            Assert.That(Read("docs", "ai-context", "maintainer-procedures.md"), Does.Contain("with the next free label, §IM or later"));
            Assert.That(Read("docs", "ai-context", "decisions.md"), Does.Not.Contain("| D211 |"), "no new decision");
            Assert.That(Read("docs", "ai-context", "open-questions.md"), Does.Not.Contain("\n| #69 |"), "no new question");
            Assert.That(Read("docs", "ai-context", "technical-debt.md"), Does.Not.Contain("| TD-101 |"), "no new item");
        }

        [Test]
        public void TheCore_KeepsItsHeadroom_AndRecordHEHoldsTheTextItMovedFirst()
        {
            string[] Core = { Read("CLAUDE.md"), Read("docs", "ai-context", "README.md"), Read("docs", "ai-context", "current-state.md") };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_850), "at least the margin §GS left (3,850)");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            Assert.That(Paragraph("**The core's headroom** [V]"), Does.Contain("At `d0d910f` the core was 119,897 characters (`CLAUDE.md` 44,915, the router 50,688, `current-state.md` 24,294): 6,103 below the tests' cap of 126,000")
                .And.Contain("is 119,873 after it (44,915, 50,714 and 24,244)")
                .And.Contain("6,127 below the tests' cap of 126,000, 10,127 below the policy's warning at 130,000 and 20,127 below its limit of 140,000"), "as the core was after §HE's pull request; since §HF UnraidMilestoneCompleteTests reads it");
            string Record_ = Record();
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record_), Is.EqualTo(7), "§HE holds five blocks of the current state and two rows of the router");
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(5));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(2));
            Assert.That(PublicationTests.MovedHE("The top: Last verified"), Does.StartWith("Last verified: 2026-12-12 UTC (after the site's update for `v0.6.1`, §HD;"));
            Assert.That(PublicationTests.MovedHE("Repository: the validation baseline"), Does.StartWith("- The .NET validation baseline since §HD: 7,930 tests (6,090 unit,"));
            Assert.That(PublicationTests.MovedHE("The router's maintenance: the next labels"), Does.Contain("validation records §HE, §HF and so on"));
        }
    }
}
