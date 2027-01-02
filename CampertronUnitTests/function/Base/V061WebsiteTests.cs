using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §HD, read as files of the repository: PR #253's completion; the site's update for the published v0.6.1 (G10's site
    // part, the maintainer's approval) with its three corrected sentences and its copies of ss14, ss18 and ss21 the README's
    // again; the browser, link and image checks it records; nothing of its Pages deployment called done (the merge starts it; the
    // next record says how it went); the current state, the readiness and the plans; the routes, the labels and the history
    // index; and the core's headroom with the blocks §HD moved out of it first. Read-only; nothing is run, fetched or written.
    public class V061WebsiteTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Multiline;
        private const string Release = "https://github.com/ShaunAnthonyHathaway/Campertron/releases/tag/v0.6.1";

        // the three copies (§HC's recaptures, byte for byte) with their Git blobs, and the files Pages run #5 served before them
        private static readonly (string Name, int Width, int Height, string Bytes, string Hash, string Blob, string Former)[] Copies =
        {
            ("ss14", 1280, 1517, "233,334", "7e33b07957a4e01eccf919224dcbdedf57ba792ae2516fcee311acbb5885097e", "dd433e137fc6faf9269917d807dda51b1877c82e", "5f270ba7"),
            ("ss18", 1574, 1424, "205,202", "bf667aa16f7dfe7ab64a6bd328028582cfcfdee0262d3f15cfed9e23cd4b1317", "d11801c04a1b435953683b59d569d64555d50d80", "c376bcfc"),
            ("ss21", 1280, 1490, "221,605", "0d601bb30b48eae9d0baba2ca121039d7cd11c765305ad976ee224cf528122a5", "658ae060e9828729596023bd88d31f1405d8e442", "555f7722"),
        };

        // what a record written before the merge must not say happened: the deployment, a later Pages run, the live site's update,
        // an announcement, a listing, a change of Cloudflare, DNS or a hosted setting
        private static readonly (string What, string Pattern)[] NotYet =
        {
            ("a Pages run after #5", @"\bPages (run )?#([6-9]|\d{2,})\b"),
            ("the deployment done", @"(?<!\bnothing of )\b(the|its|this) (site's |website's |Pages )?deployment\b[^.\n]*\b(passed|succeeded|completed|is done|was done|ran|finished)\b"),
            ("the site deployed or checked live", @"\b(site|website|campertron\.com|live site)\b[^.\n]*\b(was|is|has been) (deployed|redeployed|checked live|verified live)\b"),
            ("the live site serves the update", @"\b(live site|campertron\.com)\b[^.\n]*\b(serves|shows|names)\b[^.\n]*\b(0\.6\.1|the update|the recaptures?)\b"),
            ("an announcement", @"(?<!\b(nothing|never|not)\b[^.\n]{0,20})\b(was|were|is|has been) announced\b|\bthe announcement (was|is) (made|done|published)\b"),
            ("a listing or submission", @"(?<!\b(nothing|never|not|no)\b[^.\n]{0,20})\b(was|has been|is now) (submitted|listed)\b|\bCampertron is (now )?listed\b"),
            ("Cloudflare, DNS or a hosted setting changed", @"(?<!\b(no|nothing|never)\b[^.\n]{0,40})\b(Cloudflare|DNS|a DNS record|Pages' settings|a hosted setting)\b[^.\n]*\b(was|were|has been|have been) (changed|updated|modified|edited|added|removed|purged)\b"),
        };

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Record() => PublicationTests.RecordHD();
        private static string Hash(byte[] Bytes) => Convert.ToHexStringLower(SHA256.HashData(Bytes));
        private static string GitBlob(byte[] Bytes) => Convert.ToHexStringLower(SHA1.HashData(System.Text.Encoding.ASCII.GetBytes("blob " + Bytes.Length + "\0").Concat(Bytes).ToArray()));
        private static List<string> Found(string Text, (string What, string Pattern)[] Rules) => Rules.Where(R => Regex.IsMatch(Text, R.Pattern, Loose)).Select(R => R.What).ToList();

        // §HD without the blocks it moved out of the core, which keep the former text as it was
        private static string Written()
        {
            string Record_ = Record();
            int Moved = Record_.IndexOf("**The text moved from the core**", StringComparison.Ordinal);
            Assert.That(Moved, Is.GreaterThan(0));
            return Record_[..Moved];
        }

        // a paragraph of §HD from its bold lead to the next bold lead at a line's start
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
            Match Found_ = Regex.Match(Document + "\n## ", "\n## " + Regex.Escape(Heading) + "\n(.*?)(?=\n## )", RegexOptions.Singleline);
            Assert.That(Found_.Success, Is.True, "the section \"" + Heading + "\" exists");
            return Found_.Groups[1].Value;
        }

        private static List<string[]> Rows(string Text, string FirstCell) =>
            Regex.Matches(Text, @"^\| *(" + FirstCell + @") *\|([^\n]*)\|[ \t]*$", RegexOptions.Multiline)
                .Select(M => new[] { M.Groups[1].Value.Trim() }.Concat(M.Groups[2].Value.Split('|').Select(C => C.Trim())).ToArray()).ToList();

        // ---- the record ----

        [Test]
        public void RecordHD_FollowsHC_InItsFile_WithItsLabel_AndHasNoPlaceholderOrPrivateValue()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "hb_v0.6.1.md");
            // (since §HE §HE follows §HD: V061SiteDeploymentTests)
            Assert.That(Regex.Matches(File_, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value).Take(3), Is.EqualTo(new[] { "HB", "HC", "HD" }), "§HD follows §HC in its file");
            Assert.That(File_, Does.Contain("\n### HD. PR #253's completion, and the site's update for the published `v0.6.1` (G10's site part) with three screenshots copied from the README\n"));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(File_), Is.LessThan(250_000), "the file stays under its size recommendation");
            Assert.That(File_.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no line over 1,000 characters");
            string Record_ = Record();
            Assert.That(Record_, Does.Not.Contain("PENDING").And.Not.Contain("INTERIM"), "every placeholder filled");
            // the negative controls: WU01 to WU20 in order, one row each, each seen, and the history index counts them
            Assert.That(Regex.Matches(Record_, @"(?m)^\| (WU\d{2}) \| [^|\n]+ \| [^|\n]+ \|$").Select(M => M.Groups[1].Value), Is.EqualTo(Enumerable.Range(1, 20).Select(I => $"WU{I:00}")));
            Assert.That(Regex.Matches(Record_, @"(?m)^\| WU\d{2} \| [^|\n]+ \| (\d+ failed|`check-docs\.sh`)").Count, Is.EqualTo(20), "each seen");
            Assert.That(Read("docs", "ai-context", "history", "README.md"), Does.Contain("the negative controls WU01 to WU20;"));
            // no private value: no address but loopback, no e-mail address, no home folder but the evidence folder's ~ form, no code
            Assert.That(Regex.Matches(Record_, @"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").Select(M => M.Value).Where(V => V != "127.0.0.1"), Is.Empty);
            Assert.That(Regex.IsMatch(Record_, @"[\w.+-]+@[\w-]+\.[a-z]{2,}"), Is.False, "no e-mail address");
            Assert.That(Record_, Does.Not.Contain("/home/").And.Not.Contain("campertron-v061-candidate-242"));
            Assert.That(Regex.IsMatch(Record_, @"\b[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{4}\b"), Is.False, "no setup or pairing code");
            Assert.That(Paragraph("**The evidence**"), Does.Contain("`~/campertron-v061-website-evidence/`").And.Contain("No password, cookie or browser profile is kept."));
            // nothing it claims beyond what happened: the template, a listing, a rerun (V061PublicationTests' false claims but the
            // site's, which since §HD is true), and nothing of the deployment its merge starts
            Assert.That(V061PublicationTests.Claims(Written()).Where(C => C != "the site names v0.6.1"), Is.Empty);
            Assert.That(Found(Written(), NotYet), Is.Empty, "§HD claims what did not happen before its merge");
        }

        [Test]
        public void TheApproval_IsG10sSitePart_WithItsDeployment_AndPR253sCompletionIsRecorded()
        {
            Assert.That(Paragraph("**The approval** [V]"), Does.Contain("\"CAMPERTRON v0.6.1 G10 WEBSITE UPDATE AND AUTHORIZED DEPLOYMENT\" (one pasted instruction of 2026-12-12 UTC)")
                .And.Contain("\"Shaun has explicitly approved the website portion of G10, including the automatic GitHub Pages deployment triggered by merging the approved website changes.\"")
                .And.Contain("Not authorized by it: a manual rerun, another dispatch of a deployment, a deployment's recovery, a hosted setting, a DNS or Cloudflare change,")
                .And.Contain("a change of `campertron-unraid`, a Community Applications submission and a public announcement."));
            Assert.That(Paragraph("**The starting state** [V]"), Does.Contain("`02056750d103bb59949797992ebd7ed8c133a67c`, tree `1344078365328a714c364e4e2ba0236db525998d`, PR #253's merge")
                .And.Contain("`f924961cd31d716e5c082fa614b7e86be909957a65e32c1ba85a2a36bee5361b`").And.Contain("its last run #5 (48289877510, `push` on `f1ba09c`, a success)"));
            Assert.That(Paragraph("**The site before** [V]"), Does.Contain("tree `c97d1fb1c228c219e5d708c0142a309bade5e612`").And.Contain("`62dd1170e2988b262b549b7ecc18fd66e816869abc04a7d4862a8f2687912616`")
                .And.Contain("each of the 12 files byte for byte its blob at `0205675`, naming `0.6.0`").And.Contain("no `Set-Cookie` and no Cloudflare header"));
            string Completion = Paragraph("**A. PR #253's completion** [V]");
            Assert.That(Completion, Does.Contain("`3f7e858770dad2c7adfd8957458298a09bc36293`").And.Contain("`e3c95a60cf157efee933ecd824af103b46c89ab7`").And.Contain("`6650f342f655ed02a2c9b57c78ef609bf69ec77d`")
                .And.Contain("CI #585 (48998302506, `pull_request`, attempt 1,").And.Contain("on the tested merge `ae93997` (`6650f34` into `ed0fefc`)")
                .And.Contain("`CampertronUnitTests` 6,036 passed and 44 skipped of 6,080, `CampertronGUITests` 880 of 880, `CampertronWebTests` 955 passed and 5 skipped of 960")
                .And.Contain("\"Total 1950: passed 1887, failed 0\"")
                .And.Contain("`02056750d103bb59949797992ebd7ed8c133a67c`, a merge commit, at 2026-12-12T16:44:47Z, with the parents `ed0fefc…` and `6650f34…` and the tree `1344078365328a714c364e4e2ba0236db525998d`")
                .And.Contain("CI #586 (48999426367, `push`, on `0205675`, attempt 1,").And.Contain("it was deleted locally and on the remote, and the stale reference pruned")
                .And.Contain("G10's README part is complete (§HC)."));
            // §HC owed it to this record
            Assert.That(PublicationTests.RecordHC(), Does.Contain("this pull request's checks, merge, post-merge CI and cleanup, to the next record (§HD)"));
        }

        // ---- the site ----

        [Test]
        public void TheAuditAndTheCorrections_AreRecorded_AsThePageHasThem()
        {
            string Audit = Paragraph("**B. The site's audit** [V]");
            Assert.That(Audit, Does.Contain("named `v0.6.0` (lines 55, 57, 218 and 221): the four places D170 allows, nothing historical.")
                .And.Contain("(§GT's PT03, reported passed without detail)").And.Contain("(`.github/release-policy/web-smoke.py`), and the native ones still don't.")
                .And.Contain("Checked and kept: the title and the metadata (no version)").And.Contain("The site does not show `ss20`.")
                .And.Contain("Nothing claims a send from a container (the published notes: not tried by hand)").And.Contain("nothing encourages forwarding Beam through a router."));
            string Corrections = Paragraph("**C. The corrections** [V]");
            // (from §HD until §HT the site's page; since §HT v0.7.0's update has changed it, and WebsiteTests rebuilds v0.6.1's from it)
            string Page = WebsiteTests.PageOfV061();
            byte[] Bytes = System.Text.Encoding.UTF8.GetBytes(Page);
            foreach ((string Before, string After) in WebsiteTests.SentencesOfTheUpdate)
            {
                Assert.That(Page, Does.Contain(After), "the page has the sentence");
                Assert.That(Page, Does.Not.Contain(Before), "and not the one it replaced");
            }
            Assert.That(Corrections, Does.Contain("\"To receive settings by Beam in the container, also publish its Beam port, normally 8791, and keep it on your home network.\"")
                .And.Contain("\"In a container, the release checks receive through a published port on one computer, and by hand settings were received from another computer into a container on a Linux server.\"")
                .And.Contain("The published notes name the server's system, Unraid, a Linux-based one; the site says \"a Linux server\" because its rules never name Unraid")
                .And.Contain("never `/releases/latest`").And.Contain("`" + Release + "`"));
            // the page's identity as the record gives it, and the commit's tree of site/
            Assert.That(Corrections, Does.Contain("`" + Hash(Bytes) + "`").And.Contain("`" + GitBlob(Bytes) + "`")
                .And.Contain("tree `8b6b6e109f65539a2e965dbf0b276933d9a2d94b`").And.Contain("(`62dd1170…`), which `WebsiteTests` checks."));
            // the published notes' sentence the site follows, and the receive the release checks make in the images only
            Assert.That(Read(".github", "release-notes", "v0.6.1.md"), Does.Contain("received settings by Beam from another computer into a test container on an Unraid server"));
            Assert.That(Read(".github", "release-policy", "web-smoke.py"), Does.Contain("Each gets a password through its one-time"));
        }

        [Test]
        public void TheThreeCopies_AreTheReadmesRecaptures_ByteForByte_AndTheirRowsMatch()
        {
            string Table = Paragraph("**E. The screenshots** [V]");
            Assert.That(Table, Does.Contain("`cp docs/ssN.png site/img/`, then `cmp`, for `ss14`, `ss18` and `ss21`, not re-encoded"));
            foreach ((string Name, int Width, int Height, string Bytes, string Hash_, string Blob, string Former) in Copies)
            {
                byte[] Site = File.ReadAllBytes(DocumentationTests.Repo("site", "img", Name + ".png"));
                // (from §IB the README's ss21 was a later recapture and the site kept §HD's copy until its own update, §IL; since §IL the
                // site's copy is the README's file again, and §HD's ss21 is kept by its size and hash in WebsiteTests)
                Assert.That(Site.SequenceEqual(File.ReadAllBytes(DocumentationTests.Repo("docs", Name + ".png"))), Is.EqualTo(!WebsiteTests.WaitingForTheSite.Contains(Name + ".png")), Name + " is the README's file, but for one that waits");
                if (Name == "ss21")
                {
                    Assert.That((Hash_, Bytes), Is.EqualTo((WebsiteTests.Ss21OfHC, WebsiteTests.Ss21OfHCBytes.ToString("N0", System.Globalization.CultureInfo.InvariantCulture))), Name);
                }
                else
                {
                    Assert.That((Hash(Site), GitBlob(Site), Site.Length.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)), Is.EqualTo((Hash_, Blob, Bytes)), Name);
                }
                Assert.That(Table, Does.Contain("| `site/img/" + Name + ".png` | " + Width + "×" + Height + " | " + Bytes + " | `" + Hash_ + "` | `" + Blob + "` | `" + Former + "…`"), Name + "'s row");
                // its size is the former copy's, so the page keeps its width and height
                Assert.That(Read("site", "index.html"), Does.Contain("src=\"img/" + Name + ".png\" width=\"" + Width + "\" height=\"" + Height + "\""), Name + "'s attributes");
            }
            Assert.That(Table, Does.Contain("no image was generated or redrawn"));
        }

        [Test]
        public void TheBrowserTheLinksAndTheImage_AreRecorded_AndAxeCoresAbsenceIsSaid()
        {
            string Browser = Paragraph("**F. The site in a browser** [V]");
            Assert.That(Browser, Does.Contain("extracted from `ad81553`").And.Contain("inside `.github/test-network/run-contained.sh`; headless Chrome 158.0.8127.107")
                .And.Contain("At 320, 390, 768, 1024, 1280 and 1920 pixels in light and dark: the page's scroll width is the viewport's (no horizontal scrolling)")
                .And.Contain("Each of the 167 text elements against its background at least 7:1 (the lowest 7.50 in light and 9.68 in dark)")
                .And.Contain("200 % zoom (a 640×450 viewport at scale 2)").And.Contain("37 stops in the document's order, each visible when it has the focus and each with a 3-pixel ring")
                .And.Contain("A missing page: 404 with `404.html`").And.Contain("The containment: 0 packets beyond loopback, 0 DNS packets, no process or listening socket left")
                .And.Contain("axe-core was not run").And.Contain("the last that ran it with no violation (§FN)"));
            Assert.That(PublicationTests.Record("fk_v0.4.0.md", "FN"), Does.Contain("axe-core (`wcag2a` to `wcag2aaa`, `best-practice`) on both pages at 320 and 1280 in both schemes: no violation"), "§FN ran axe-core");
            Assert.That(Paragraph("**D. The current release and its links** [V]"), Does.Contain("each answer 200 without a redirect (26 addresses); the seven anchors exist on GitHub's pages as its `user-content-` ids.")
                .And.Contain("`sha256:61f32d4afc3219bc905baef44dc281a03917ba872637655d2c87f8544274fff8`"));
            // the external addresses the record counts are the site's
            List<string> External = Regex.Matches(Read("site", "index.html") + Read("site", "404.html"), @"href=""(https://[^""]+)""").Select(M => M.Groups[1].Value).Distinct().ToList();
            Assert.That(External, Has.Count.EqualTo(26));
            Assert.That(External.Count(U => U.Contains('#', StringComparison.Ordinal)), Is.EqualTo(7));
            Assert.That(Paragraph("**Limitations:**"), Does.Contain("axe-core was not run this time (F)").And.Contain("no person has looked at the updated site yet"));
        }

        // ---- nothing of the deployment before it ran ----

        [Test]
        public void NothingOfTheDeployment_IsCalledDone_NorAnythingAnnouncedListedOrChanged()
        {
            // (until §HE also the current state, the plan, the readiness and the gates; since §HE they record the deployment, and
            // V061SiteDeploymentTests reads them, so §HD's own text, written before its merge, here)
            foreach ((string Name, string Text) in new[] { ("§HD", Written()) })
            {
                Assert.That(Found(Text, NotYet), Is.Empty, Name);
                Assert.That(V061PublicationTests.Claims(Text).Where(C => C != "the site names v0.6.1"), Is.Empty, Name);
            }
            foreach (string Sentence in new[] { "The site was deployed by Pages run #6.", "Its deployment succeeded.", "The live site serves 0.6.1.", "Campertron 0.6.1 was announced.",
                "Campertron is now listed.", "The DNS records were changed in Cloudflare." })
            {
                Assert.That(Found(Sentence, NotYet), Is.Not.Empty, "seen: " + Sentence);
            }
            foreach (string Sentence in new[] { "Before this pull request's merge nothing of the site's deployment ran.", "No Cloudflare or DNS setting was changed, and nothing was announced.",
                "Campertron is not yet listed in Community Applications." })
            {
                Assert.That(Found(Sentence, NotYet), Is.Empty, "a denial is no claim: " + Sentence);
            }
            Assert.That(Paragraph("**Owed**"), Does.Contain("its one Pages deployment (`pages.yml`, started by the merge, never by a dispatch), the Pages artifact's check against the merged `site/` and the live site's check against the merged tree, to the next record (§HE)"));
            Assert.That(Paragraph("**Unchanged and not done** [V]"), Does.Contain("Before this pull request's merge nothing of the site's deployment ran.").And.Contain("workflows (`pages.yml` among them)"));
        }

        // ---- the current state, the readiness and the plans ----

        [Test]
        public void TheCurrentState_NamesTheSitesUpdate_ItsDeploymentOwed_AndAuthorizesG10sSitePart()
        {
            // (from §HD until §HE the current state's lines; since §HE read where §HE keeps them, the current ones V061SiteDeploymentTests's)
            string Now = Current();
            Assert.That(PublicationTests.MovedHE("The top: Last verified"), Does.StartWith("Last verified: 2026-12-12 UTC (after the site's update for `v0.6.1`, §HD;"));
            Assert.That(PublicationTests.MovedHE("Repository: `master`"), Does.Contain("plus its publication's records (§HB), the README's publication-time edits (§HC) and the site's update (§HD); no product file changed."));
            string Changes = PublicationTests.ChangesSinceV061UntilHQ();
            Assert.That(Changes, Does.Contain("- **The site's update for `v0.6.1` (G10's site part, with three screenshots copied from the README):** PR #254; §HD."));
            Assert.That(PublicationTests.MovedHE("§Changes on `master` since `v0.6.1`: the merges, the README and the site"), Does.Contain("PR #253's merge is recorded in §HD; PR #254's, with its Pages deployment, is owed to the next record. The earlier ones: §GF to §HC.")
                .And.Contain("Since §HD `site/` names it too, in its four places, with the Docker card's ports and its copies of `ss14`, `ss18` and `ss21` the README's again; its merge deploys it (D87), and its deployment's record is owed to the next record."));
            // (no Pages run is named in the current state: the run its merge starts is the next record's; WebsiteTests reads the rest)
            Assert.That(Regex.IsMatch(Now, @"\bPages (run )?#\d"), Is.False);
            string Position = Part(Now, "Roadmap position");
            Assert.That(PublicationTests.MovedHE("Roadmap position: authorized now"), Is.EqualTo(
                "- Authorized now (the maintainer's G10 website instruction of 2026-12-12 UTC): the site's update for the published `v0.6.1` (G10's site part), with the screenshot copies, validation and records it needs (§HD), its pull request and its merge, whose push deploys the site through `pages.yml`, then the deployment's verification and its record; then stop for Microsoft 365 Copilot's review."));
            // (the list as §HE left it, moved unchanged to §HF; since §HF the milestone's, UnraidMilestoneCompleteTests)
            string NotAuthorized = PublicationTests.MovedHF("Roadmap position: authorized now, and not authorized").Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "a rerun", "another dispatch", "publication recovery", "another candidate or version", "a change of the notes or the product",
                "a manual Pages run, another deployment or a deployment's recovery", "a DNS, Cloudflare or Pages setting", "a change of `campertron-unraid` (G11)", "a submission", "`v0.7.0` or later work and an announcement" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(NotAuthorized, Does.Not.Contain("the site's edits or a deployment"), "since §HD the site's update and its deployment are authorized");
            // (until §HF; since §HF the milestone is complete, and that line moved unchanged to §HF: UnraidMilestoneCompleteTests)
            Assert.That(PublicationTests.MovedHF("Roadmap position: what is next, and what needs its own approval"), Does.Contain("- Next: Microsoft 365 Copilot's review of the site's report; then `campertron-unraid`'s Beam receive port and the milestone's later gates (G11 to G15), each with its own approval"));
            Assert.That(Regex.Matches(V061ReadinessTests.WithoutG8(Position), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
            // the text it replaced is in §HD
            Assert.That(PublicationTests.MovedHD("Roadmap position: authorized now, not authorized and next"), Does.StartWith("- Authorized now (the maintainer's G10 instruction of 2026-12-12 UTC): the README's publication-time edits"));
        }

        [Test]
        public void TheGatesTheReadinessAndThePlan_SayG10sSitePartApprovedAndMade_ItsDeploymentOwed_AndG11ToG15NotApproved()
        {
            string Gates = Read("docs", "ai-context", "v0.6.1-candidate-testing.md");
            List<string[]> Rows_ = Rows(Part(Gates, "The gates, in order"), @"G\d{1,2}");
            Assert.That(Rows_.Select(Row => Row[0]), Is.EqualTo(Enumerable.Range(1, 15).Select(N => "G" + N.ToString(System.Globalization.CultureInfo.InvariantCulture))));
            // (until §HE its deployment and verification owed to the next record; since §HE done: V061SiteDeploymentTests)
            Assert.That(Rows_[9][2], Does.StartWith("**the README's part done** (record §HC): approved by the maintainer's G10 instruction of 2026-12-12, the README with the guides, the examples page and the four screenshots it needed; **the site's update approved** by the maintainer's G10 website instruction of 2026-12-12 (record §HD),"), "G10");
            UnraidMilestoneCompleteTests.G11ToG15Done(Rows_.Skip(10).Select(Row => Row[2]), "G11 to G15; since §HF each done");
            Assert.That(Part(Read("docs", "ai-context", "v0.6.1-readiness.md"), "The publication"), Does.Contain("  Since §HD (2026-12-12) the site's update is approved and made (G10's site part): the site names the published `v0.6.1`, its Docker card the Beam port to publish only to receive, and its copies of `ss14`, `ss18` and `ss21` are the README's; its merge's Pages deployment and its verification are owed to the next record. G11 to G15 stay not authorized."));
            Assert.That(Read("docs", "ai-context", "v0.6.1-plan.md"), Does.Contain("  Since §HD the site's update is made (G10's site part, with the maintainer's approval), its Pages deployment owed to the next record; then Microsoft 365 Copilot's review, then the template's Beam receive port (G11), with its own approval.")
                .And.Contain("Since §HD the site's update is made too: the site names the published `v0.6.1`, and its Docker card names the web UI's port and the Beam port to publish to receive; its deployment is owed to the next record."));
            Assert.That(Read("docs", "ai-context", "maintainer-procedures.md"), Does.Contain("for `v0.6.1` PR #254's, its version, three sentences (the Docker card's ports, Beam's evidence in a container, the release checks' sign-in) and its copies of `ss14`, `ss18` and `ss21` (§HD);")
                .And.Contain("since §HD the site's copies are the README's recaptures byte for byte again (D87, D170)."));
        }

        // ---- the routes, the labels and the core ----

        [Test]
        public void TheRoutesAndLabels_NameRecordHD_AndTheNextFreeLabels()
        {
            string Router = DocumentationTests.Router();
            // (§HD's authority row and line of labels, which since §HE say §HE, read where §HE keeps them)
            Assert.That(PublicationTests.MovedHE("Authority map: `v0.6.1`"), Does.Contain("D193, the pre-tag dry run #246, the tag and the publication, the README's and the site's edits after it; its evidence: records §GM to §HD |"));
            Assert.That(Router, Does.Contain("§GJ (the site after `v0.6.0`: its version and its copy of `ss18`), §HD (the site after `v0.6.1`), §HT (after `v0.7.0`), §IL (after `v0.7.1`); test-coverage (`WebsiteTests`)"), "(§HT since §HT, §IL since §IL)");
            Assert.That(PublicationTests.MovedHE("The router's maintenance: the next labels"), Does.Contain("validation records §HE, §HF and so on (in `history/validation/hb_v0.6.1.md`,"));
            string History = Read("docs", "ai-context", "history", "README.md");
            // (from §HD until §HE the labels ended at §HD, §HE the next; since §HE: V061SiteDeploymentTests)
            Assert.That(History, Does.Contain("| §HD, with the text moved from `../current-state.md` and the rows replaced in `../README.md` (the router) on 2026-12-12 UTC at its end")
                .And.Contain("§HD (PR #253's completion, and the site's update for the published `v0.6.1`, 2026-12-12) follows §HC; the file stays under its size recommendation."));
            Assert.That(Read("docs", "ai-context", "maintainer-procedures.md"), Does.Contain("with the next free label, §IU or later"), "since §HE; from §HD until it §HE");
            Assert.That(Read("docs", "ai-context", "decisions.md"), Does.Not.Contain("| D215 |"), "no new decision");
            Assert.That(Read("docs", "ai-context", "open-questions.md"), Does.Not.Contain("\n| #69 |"), "no new question");
            Assert.That(Read("docs", "ai-context", "technical-debt.md"), Does.Not.Contain("| TD-102 |"), "no new item");
        }

        [Test]
        public void TheCore_KeepsItsHeadroom_AndRecordHDHoldsTheTextItMovedFirst()
        {
            string[] Core = { Read("CLAUDE.md"), Read("docs", "ai-context", "README.md"), Read("docs", "ai-context", "current-state.md") };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_850), "at least the margin §GS left (3,850)");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            string Headroom = Paragraph("**The core's headroom** [V]");
            Assert.That(Headroom, Does.Contain("At `0205675` the core was 119,582 characters (`CLAUDE.md` 44,915, the router 50,642, `current-state.md` 24,025): 6,418 below the tests' cap of 126,000")
                .And.Contain("is 119,897 after it (44,915, 50,688 and 24,294)")
                .And.Contain("6,103 below the tests' cap of 126,000, 10,103 below the policy's warning at 130,000 and 20,103 below its limit of 140,000"), "as the core was after §HD's pull request; since §HE V061SiteDeploymentTests reads it");
            // the blocks it moved first are the text it says, each with its line, bytes and SHA-256 as it stood at 0205675
            string Record_ = Record();
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record_), Is.EqualTo(8), "§HD holds five blocks of the current state and three rows of the router");
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(5));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(3));
            Assert.That(PublicationTests.MovedHD("The top: Last verified"), Does.StartWith("Last verified: 2026-12-12 UTC (after `v0.6.1`'s README publication-time edits, §HC;"));
            Assert.That(PublicationTests.MovedHD("§Changes on `master` since `v0.6.1`: the merges, the README and the site"), Does.Contain("`site/` (§GJ; deployed and matched live, §GK) still names `v0.6.0` and keeps its former copies of `ss14`, `ss18` and `ss21`"));
            Assert.That(PublicationTests.MovedHD("The router's maintenance: the next labels"), Does.Contain("validation records §HD, §HE and so on (in `history/validation/hb_v0.6.1.md`,"));
            Assert.That(PublicationTests.MovedHD("Task routing: landing page work"), Does.Contain("§GJ (the site after `v0.6.0`: its version and its copy of `ss18`); test-coverage (`WebsiteTests`)"));
        }
    }
}
