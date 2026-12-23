using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §HC, read as files of the repository: PR #252's completion; the README's publication-time edits for the published
    // v0.6.1 (G10's README part, the maintainer's approval) with the guides, the examples page and the four screenshots they
    // needed, recaptured; the site's former copies kept until its own update; the current state, the readiness and the plans,
    // which keep the site's part and G11 to G15 each its own; the routes, the labels and the history index; and the core's
    // headroom with the blocks §HC moved out of it first. Read-only; nothing is run, fetched or written.
    public class V061ReadmeTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Multiline;
        private const string Repository = "https://github.com/ShaunAnthonyHathaway/Campertron";

        // the four recaptures (§HC) and the files they replaced, which the site keeps until its update (ss20 the site has no copy of)
        private static readonly (string Name, int Width, int Height, string Bytes, string Hash, string Former)[] Shots =
        {
            ("ss14", 1280, 1517, "233,334", "7e33b07957a4e01eccf919224dcbdedf57ba792ae2516fcee311acbb5885097e", "5f270ba7402f4660e33f8ee06e92797aa9a2091a021e82089a235ef8a683343d"),
            ("ss18", 1574, 1424, "205,202", "bf667aa16f7dfe7ab64a6bd328028582cfcfdee0262d3f15cfed9e23cd4b1317", "c376bcfcffa2bcda97e73ff0f38b227a0605e548ac1c0094331b0572de25ffc0"),
            ("ss20", 1574, 526, "65,158", "cf891c41bb5f1162f1381ad51e76f77c45b046d4a2696c24dbd61139b7dd2919", "a25369ae05a4e0158a9d652d8b4aa71c9ae657aa30eb13475a351daed5ec93e8"),
            ("ss21", 1280, 1490, "221,605", "0d601bb30b48eae9d0baba2ca121039d7cd11c765305ad976ee224cf528122a5", "555f7722cd7095257122b46905492c2817af621ff7b87332730c07ccd905d876"),
        };

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Record() => PublicationTests.RecordHC();
        private static string Hash(byte[] Bytes) => Convert.ToHexStringLower(SHA256.HashData(Bytes));

        // §HC without the blocks it moved out of the core, which keep the former text as it was
        private static string Written()
        {
            string Record_ = Record();
            int Moved = Record_.IndexOf("**The text moved from the core**", StringComparison.Ordinal);
            Assert.That(Moved, Is.GreaterThan(0));
            return Record_[..Moved];
        }

        // a paragraph of §HC from its bold lead to the next bold lead at a line's start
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

        // ---- the record ----

        [Test]
        public void RecordHC_FollowsHB_InItsFile_WithItsLabel_AndHasNoPlaceholderOrPrivateValue()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "hb_v0.6.1.md");
            // (until §HD the file held §HB and §HC; since §HD §HD follows them: V061WebsiteTests)
            Assert.That(Regex.Matches(File_, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value).Take(2), Is.EqualTo(new[] { "HB", "HC" }), "§HC follows §HB in its file");
            Assert.That(File_, Does.Contain("\n### HC. PR #252's completion, and `v0.6.1`'s README publication-time edits (G10's README part) with four screenshots recaptured\n"));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(File_), Is.LessThan(250_000), "the file stays under its size recommendation");
            Assert.That(File_.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no line over 1,000 characters");
            string Record_ = Record();
            Assert.That(Record_, Does.Not.Contain("PENDING").And.Not.Contain("INTERIM"), "every placeholder filled");
            // the negative controls: RM01 to RM20 in order, one row each, each seen (RM08 after its scan was widened), and the history index counts them
            Assert.That(Regex.Matches(Record_, @"(?m)^\| (RM\d{2}) \| [^|\n]+ \| [^|\n]+ \|$").Select(M => M.Groups[1].Value), Is.EqualTo(Enumerable.Range(1, 20).Select(I => $"RM{I:00}")));
            Assert.That(Regex.Matches(Record_, @"(?m)^\| RM\d{2} \| [^|\n]+ \| \d+ failed").Count, Is.EqualTo(19), "nineteen seen at once");
            Assert.That(Record_, Does.Contain("| RM08 | The Docker guide says a send from a container was tested by hand | At first not seen:").And.Contain("then 1 failed, `DocumentationTests`' Beam evidence"));
            Assert.That(Read("docs", "ai-context", "history", "README.md"), Does.Contain("the negative controls RM01 to RM20;"));
            Assert.That(Paragraph("**The local validation of this branch** [V]"), Does.Contain("`CampertronUnitTests` 6,036 passed and 44 skipped of 6,080, `CampertronGUITests` 880 of 880 and `CampertronWebTests` 955 passed and 5 skipped of 960, 0 failed")
                .And.Contain("0 errors and 43 warnings at 43 sites (32 identities)").And.Contain("the release policy 958 passed").And.Contain("TD-79 did not occur."));
            // no private value: no address but loopback, no e-mail address, no home folder but the evidence folder's ~ form, no code
            Assert.That(Regex.Matches(Record_, @"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").Select(M => M.Value).Where(V => V != "127.0.0.1"), Is.Empty);
            Assert.That(Regex.IsMatch(Record_, @"[\w.+-]+@[\w-]+\.[a-z]{2,}"), Is.False, "no e-mail address");
            Assert.That(Record_, Does.Not.Contain("/home/shaun").And.Not.Contain("campertron-v061-candidate-242"));
            Assert.That(Regex.IsMatch(Record_, @"\b[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{4}\b"), Is.False, "no setup or pairing code");
            Assert.That(Paragraph("**The evidence**"), Does.Contain("`~/campertron-v061-readme-evidence/`").And.Contain("The web run's kept lines omit the setup code; no password, cookie or browser profile is kept."));
            // nothing it claims beyond what happened (V061PublicationTests' false claims: the site, the template, a listing, a rerun)
            Assert.That(V061PublicationTests.Claims(Written()), Is.Empty);
        }

        [Test]
        public void TheApproval_IsG10sReadmePart_AndPR252sCompletionIsRecorded()
        {
            Assert.That(Paragraph("**The approval** [V]"), Does.Contain("\"CAMPERTRON v0.6.1 G10 MAIN REPOSITORY README UPDATE\" (one pasted instruction of 2026-12-12 UTC)")
                .And.Contain("\"Shaun has explicitly approved the G10 main repository README update following successful v0.6.1 publication.\"")
                .And.Contain("Not authorized by it: the website's change or deployment, hosted infrastructure, a new candidate, a manual dispatch or rerun, a tag,")
                .And.Contain("a change of `campertron-unraid`, a Community Applications submission and a public announcement."));
            Assert.That(Paragraph("**The starting state** [V]"), Does.Contain("`ed0fefc9c85680f10c5b2ecb65c2f87e465d61ee`, tree `99ce758e6fef20ce5899d42a5b32b62af52f58af`, PR #252's merge"));
            string Completion = Paragraph("**A. PR #252's completion** [V]");
            Assert.That(Completion, Does.Contain("`8b1cdbea0e1a960e2ea4d329a067302a218e39e2` (§HB and the documents) and `d2760e68944de61f85c36de6f3a4ce1822f17d51`")
                .And.Contain("CI #583 (48983946158, `pull_request`, attempt 1,").And.Contain("on the tested merge `c63bd8b` (`d2760e6` into `72b4f3d`)")
                .And.Contain("`CampertronUnitTests` 6,026 passed and 44 skipped of 6,070, `CampertronGUITests` 880 of 880, `CampertronWebTests` 955 passed and 5 skipped of 960")
                .And.Contain("\"Total 1950: passed 1887, failed 0\"")
                .And.Contain("`ed0fefc9c85680f10c5b2ecb65c2f87e465d61ee`, a merge commit, at 2026-12-12T14:21:36Z, with the parents `72b4f3d…` and `d2760e6…` and the tree `99ce758e6fef20ce5899d42a5b32b62af52f58af`")
                .And.Contain("CI #584 (48984945198, `push`, on `ed0fefc`, attempt 1,").And.Contain("it was deleted locally and on the remote, and the stale reference pruned"));
            // §HB owed it to this record
            Assert.That(Read("docs", "ai-context", "history", "validation", "hb_v0.6.1.md"), Does.Contain("this pull request's checks, merge, post-merge CI and cleanup, to the next record (§HC)"));
        }

        // ---- the README and the guides ----

        [Test]
        public void TheReadme_NamesThePublishedV061_PublishesTheBeamPortOnlyToReceive_AndKeepsItsTables()
        {
            string Readme = Read("README.md");
            Assert.That(Readme, Does.Contain("> **Current release:** [Campertron 0.7.1](" + Repository + "/releases/tag/v0.7.1), the [latest release](" + Repository + "/releases/latest)."), "0.6.1 from §HC until §HS, 0.7.0 from §HS until §IK, whose edits name 0.7.1");
            Assert.That(Readme, Does.Contain("  --publish 8790:8790 \\\n  ghcr.io/shaunanthonyhathaway/campertronconsole:0.7.1 --web\n"), "the run example publishes the web UI's port only");
            Assert.That(Readme, Does.Contain("To receive settings by Beam in the container, also publish its Beam port, for example `--publish 8791:8791`, and keep it on your home network: the sender types this computer's address and that host port."));
            Assert.That(Readme, Does.Contain("| Container images (`linux/amd64`, `linux/arm64`) | started; the web UI answers and receives settings by Beam once | not applicable |")
                .And.Contain("they don't search or send notifications there, and they sign in only in the container images, to receive by Beam.")
                .And.Contain("- Beam needs an IP address you type and a firewall that lets the receiver accept its port; in a container, a published port."));
            // the interfaces table keeps §GR's correction: HTML, Start it's share of the table
            Assert.That(Regex.Matches(Readme, "<th scope=\"col\" width=\"35%\">Start it</th>").Count, Is.EqualTo(1), "Start it keeps its width (§GR)");
            Assert.That(Regex.Matches(Readme, @"(?m)^\|---").Count, Is.EqualTo(2), "two Markdown tables, the archives' and the platforms', as before");
            // nothing a gate keeps: no listing, no forwarding, no announcement, no internal word
            Assert.That(Regex.Matches(Readme, @"Community Applications|forward(ing)? (it|the port|Beam)|announce|advertised|EXPOSE|D1\d\d\b|§[A-Z]{2}\b", Loose).Select(M => M.Value), Is.Empty);
            Assert.That(Readme, Does.Not.Contain("a Beam port (never published unless you publish it)"), "the sentence §HC replaced");
        }

        [Test]
        public void TheGuides_SayWhatWasTriedByHand_AsThePublishedNotesDo_AndNameTheExampleVersion()
        {
            Assert.That(Read(".github", "release-notes", "v0.6.1.md"), Does.Contain("received settings by Beam from another computer into a test container on an Unraid server"));
            Assert.That(Read("docs", "docker.md"), Does.Contain("replace `<version>` with a published version, such as `0.6.1`.")
                .And.Contain("by hand, settings were received from another computer into a container on an Unraid server.")
                .And.Contain("never forward it from your router").And.Contain("Campertron is in Unraid's Community Applications ("), "until §HF \"Campertron is not yet listed in Unraid Community Applications.\"");
            Assert.That(Read("examples", "notifications", "README.md"), Does.Contain("- `<version>` in `compose.yaml`: the image's version, such as `0.6.1`."));
            Assert.That(Read("docs", "platforms.md"), Does.Contain("These checks don't search, monitor or send anything, and they sign in only in the container images, to receive by Beam."));
            Assert.That(Read("docs", "searches.md"), Does.Contain("alt=\"The desktop app's search form in the dark theme: Consecutive nights set to 3 with its hint, the unchecked box Stay at one campsite without moving with its explanation, and People set to 2\""));
            // the sentences §HC replaced are gone from every guide
            foreach (string Guide in new[] { "docker.md", "platforms.md", "transfer.md", "troubleshooting.md", "searches.md" })
            {
                Assert.That(Regex.Matches(Read("docs", Guide), @"a container receiving from another computer|between a container and another computer it was not part of the tests|\((consecutiveDays|stayAtOneCampsite|totalHumans)\)|don't sign in, search", Loose).Select(M => M.Value), Is.Empty, Guide);
            }
            // §HC says what it corrected, and claims no send from a container
            Assert.That(Paragraph("**C. The corrections** [V]"), Does.Contain("Nothing claims a send from a container (the published notes: not tried by hand)"));
        }

        [Test]
        public void TheAudit_TheDownloadsAndTheRendering_AreRecorded_WhatWasStaleAndWhatWasChecked()
        {
            string Audit = Paragraph("**B. The README's audit** [V]");
            Assert.That(Audit, Does.Contain("- The current-release note and the Docker command named `0.6.0`.")
                .And.Contain("since §GO the container images' smoke test signs in through its setup code to receive by Beam (`.github/release-policy/web-smoke.py`), and the native ones still don't.")
                .And.Contain("(§GT's PT03, reported passed without detail)")
                .And.Contain("Checked and kept: the description, the interfaces table (its HTML and Start it's `width=\"35%\"`, §GR)")
                .And.Contain("No upgrade, rollback, roadmap or announcement wording was added, and no Community Applications listing is claimed"));
            // the smoke test the README's new sentences rest on signs in in a container only (its own words)
            Assert.That(Read(".github", "release-policy", "web-smoke.py"), Does.Contain("Each gets a password through its one-time"));
            string Downloads = Paragraph("**D. The current release, its downloads and the container** [V]");
            Assert.That(Downloads, Does.Contain("`…/releases/latest` answers 302 to `…/releases/tag/v0.6.1`, which answers 200;")
                .And.Contain("the release's 17 assets are the 16 archives the README's table describes")
                .And.Contain("`sha256:61f32d4afc3219bc905baef44dc281a03917ba872637655d2c87f8544274fff8`")
                .And.Contain("the exposed ports 8790 and 8791 (TCP), no volume and no health check")
                .And.Contain("An exposed port is not a published one: the README publishes 8790 for the web UI and names 8791 only to receive by Beam"));
            // every platform the README's archive table names has its two archives in the published release's names
            foreach (string Platform in Regex.Matches(Read("README.md"), @"(?m)^\| [^|\n]+ \| `([a-z0-9-]+)` \| `(\.zip|\.tar\.gz)` \|$").Select(M => M.Groups[1].Value))
            {
                Assert.That(Downloads, Does.Contain("`campertron-gui-0.6.1-<platform>` and `campertron-console-0.6.1-<platform>`"), Platform);
            }
            Assert.That(Regex.Matches(Read("README.md"), @"(?m)^\| [^|\n]+ \| `([a-z0-9-]+)` \| `(\.zip|\.tar\.gz)` \|$").Count, Is.EqualTo(8), "eight platforms, sixteen archives");
            string Rendering = Paragraph("**F. The README as GitHub renders it** [V]");
            Assert.That(Rendering, Does.Contain("GitHub's Markdown API (`gfm`, the repository's context) rendered the branch's README and, for comparison, `ed0fefc`'s;")
                .And.Contain("At 1,012 and 838 pixels every table fits the README without a scroll bar, each command of the interfaces table is on one line")
                .And.Contain("the page never scrolls sideways at any width").And.Contain("the lengthened container cell changes no layout"));
        }

        // ---- the screenshots ----

        [Test]
        public void TheFourScreenshots_AreRecaptured_TheirRecordsMatch_AndTheSiteCopiesThreeSinceItsUpdate()
        {
            string Documentation = Read("docs", "ai-context", "v0.4.0-documentation.md");
            string Table = Paragraph("**E. The screenshots** [V]");
            foreach ((string Name, int Width, int Height, string Bytes, string Hash_, string Former) in Shots)
            {
                // (since §IB the README's ss21 is a later recapture, with Pushover.yaml in the settings' row; §HC's file was the site's
                // copy until the site's update for that version, §IL, and WebsiteTests keeps its size and hash since)
                if (Name == "ss21")
                {
                    Assert.That((Hash_, Bytes), Is.EqualTo((WebsiteTests.Ss21OfHC, WebsiteTests.Ss21OfHCBytes.ToString("N0", System.Globalization.CultureInfo.InvariantCulture))), Name + " is §HC's recapture");
                }
                else
                {
                    byte[] File_ = File.ReadAllBytes(DocumentationTests.Repo("docs", Name + ".png"));
                    Assert.That(Hash(File_), Is.EqualTo(Hash_), Name + " is §HC's recapture");
                    Assert.That(File_.Length.ToString("N0", System.Globalization.CultureInfo.InvariantCulture), Is.EqualTo(Bytes), Name);
                }
                Assert.That(Documentation.Contains("| `docs/" + Name + ".png` | " + Width + "×" + Height + " | " + Bytes + " | `" + Hash_ + "` |", StringComparison.Ordinal), Is.EqualTo(Name != "ss21"), Name + "'s record");
                Assert.That(Table, Does.Contain("| `docs/" + Name + ".png` | " + Width + "×" + Height + " | " + Bytes + " | `" + Hash_ + "` |"), Name + " in §HC");
                Assert.That(Table, Does.Contain("`" + Former + "`"), Name + "'s former file named");
                string Site = DocumentationTests.Repo("site", "img", Name + ".png");
                if (Name != "ss20")
                {
                    // (from §HC to the site's update, §HD, the site kept the file before §HC; since §HD its copy is the recapture; since
                    // §IL its ss21 is the guides' later one, §IB's, and neither §HC's nor the one before)
                    string Copy = Hash(File.ReadAllBytes(Site));
                    Assert.That(Copy, Name == "ss21" ? Is.EqualTo(Hash(File.ReadAllBytes(DocumentationTests.Repo("docs", "ss21.png")))).And.Not.EqualTo(Hash_).And.Not.EqualTo(Former) : Is.EqualTo(Hash_).And.Not.EqualTo(Former),
                        Name + ": since §HD the site's copy is §HC's recapture, since §IL ss21's the guides' later one");
                }
                else
                {
                    Assert.That(File.Exists(Site), Is.False, "the site has no copy of ss20");
                }
            }
            foreach (string Kept in new[] { "ss17", "ss19" })
            {
                Assert.That(File.ReadAllBytes(DocumentationTests.Repo("site", "img", Kept + ".png")), Is.EqualTo(File.ReadAllBytes(DocumentationTests.Repo("docs", Kept + ".png"))), Kept + " is not recaptured and the site's copy is the README's");
            }
            Assert.That(Documentation, Does.Contain("`ss14`, `ss18`, `ss20` and `ss21` were recaptured on 2026-12-12 UTC for the published `0.6.1` (record §HC)"));
            Assert.That(Read("docs", "ai-context", "maintainer-procedures.md"), Does.Contain("- **The recaptures of §HC** (2026-12-12 UTC, `ss14`, `ss18`, `ss20`, `ss21`):")
                .And.Contain("From §HC to the site's update for `0.6.1` (§HD) the site kept its former copies of `ss14`, `ss18` and `ss21` while the README showed their recaptures"));
            Assert.That(Table, Does.Contain("`ss18` `-crop 1574x1424+0+0` of the first, `ss20` `-crop 1574x526+0+816` of the second")
                .And.Contain("cut `-crop 1280x1517+0+0` and `-crop 1280x1490+0+0`. No receiver was started: the page holds no address and no pairing code."));
        }

        // ---- the current state, the readiness and the plans ----

        [Test]
        public void TheCurrentState_SaysTheReadmeNamesV061_TheSiteOwed_AndAuthorizesG10sReadmePartAlone()
        {
            // (from §HC until §HD the current state said this; since §HD its lines are read where §HD moved them, and
            // V061WebsiteTests reads the current ones)
            string Now = Current();
            Assert.That(PublicationTests.MovedHD("The top: Last verified"), Does.StartWith("Last verified: 2026-12-12 UTC (after `v0.6.1`'s README publication-time edits, §HC;"));
            Assert.That(PublicationTests.MovedHD("Repository: `master`"), Does.Contain("plus its publication's records (§HB) and the README's publication-time edits (§HC); no product file changed."));
            string Changes = PublicationTests.ChangesSinceV061UntilHQ();
            Assert.That(Changes, Does.Contain("- **`v0.6.1`'s README publication-time edits (G10's README part, with the guides, the examples page and four screenshots it needed):** PR #253; §HC."));
            // (the line as it stood until §HL, which moved it; since, it says the same more shortly: V070GuidesTests)
            Assert.That(PublicationTests.MovedHL("§Changes on `master` since `v0.6.1`: README and site"), Does.Contain("since §HC the README names the published `v0.6.1` as the current release, in its note and its Docker command, with `ss14`, `ss18`, `ss20` and `ss21` recaptured."));
            Assert.That(Changes, Does.Contain("since §HC the README names the published `v0.6.1` as the current release (its note, its Docker command)"));
            Assert.That(PublicationTests.MovedHD("§Changes on `master` since `v0.6.1`: the merges, the README and the site"), Does.Contain("PR #252's merge is recorded in §HC; PR #253's is owed to the next record. The earlier ones: §GF to §HB.")
                .And.Contain("`site/` (§GJ; deployed and matched live, §GK) still names `v0.6.0` and keeps its former copies of `ss14`, `ss18` and `ss21`: its update for `v0.6.1` is owed (G10's site part"));
            string Position = PublicationTests.MovedHD("Roadmap position: authorized now, not authorized and next");
            Assert.That(Position.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal)), Is.EqualTo(
                "- Authorized now (the maintainer's G10 instruction of 2026-12-12 UTC): the README's publication-time edits for the published `v0.6.1`, with the guides, screenshots, validation and records they need (§HC), their pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            string NotAuthorized = Position.Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "a rerun", "another dispatch", "publication recovery", "a replaced asset", "a moved or recreated tag", "another candidate or version",
                "a change of the notes or the product", "the site's edits or a deployment (G10's site part)", "a change of `campertron-unraid` (G11)", "a submission", "a forum post", "`v0.7.0` or later work and an announcement" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(NotAuthorized, Does.Not.Contain("the README's or the site's edits"), "since §HC the README's edits are authorized");
            Assert.That(Position, Does.Contain("- Next: Microsoft 365 Copilot's review of the README's report; then the site's update (G10's site part; its merge publishes it), then `campertron-unraid`'s Beam receive port"));
            // the current documents claim nothing a gate keeps (the template, a listing, a rerun; until §HD the site's update too,
            // which since §HD is made, and until §HE its deployment, which since §HE is recorded)
            foreach ((string Name, string Text) in new[] { ("current-state.md", Now), ("v0.6.1-plan.md", Read("docs", "ai-context", "v0.6.1-plan.md")),
                ("v0.6.1-readiness.md", Part(Read("docs", "ai-context", "v0.6.1-readiness.md"), "The publication")), ("v0.6.1-candidate-testing.md", Read("docs", "ai-context", "v0.6.1-candidate-testing.md")) })
            {
                // (since §HF the Unraid milestone's gates are done: what they made true is not checked here, UnraidMilestoneCompleteTests)
                Assert.That(UnraidMilestoneCompleteTests.StillFalse(Name, V061PublicationTests.Claims(Text).Where(C => C is not ("the site names v0.6.1" or "the site was deployed"))), Is.Empty, Name);
            }
            Assert.That(Regex.Matches(V061ReadinessTests.WithoutG8(Position), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
        }

        [Test]
        public void TheReadinessThePlansAndTheGates_SayG10sReadmePartDone_AndItsSitePartAndG11ToG15NotApproved()
        {
            string Gates = Read("docs", "ai-context", "v0.6.1-candidate-testing.md");
            List<string[]> Rows_ = Rows(Part(Gates, "The gates, in order"), @"G\d{1,2}");
            Assert.That(Rows_.Select(Row => Row[0]), Is.EqualTo(Enumerable.Range(1, 15).Select(N => "G" + N.ToString(System.Globalization.CultureInfo.InvariantCulture))));
            // (until §HD the site's update was not approved; since §HD approved: V061WebsiteTests reads the rest of the cell)
            Assert.That(Rows_[9][2], Does.StartWith("**the README's part done** (record §HC): approved by the maintainer's G10 instruction of 2026-12-12, the README with the guides, the examples page and the four screenshots it needed;"), "G10");
            UnraidMilestoneCompleteTests.G11ToG15Done(Rows_.Skip(10).Select(Row => Row[2]), "G11 to G15; since §HF each done");
            Assert.That(Part(Read("docs", "ai-context", "v0.6.1-readiness.md"), "The publication"), Does.Contain("  Since §HC (2026-12-12) the README's part of G10 is done, with the maintainer's approval: the README names the published `v0.6.1`, its Docker section publishes the Beam port only to receive, and four screenshots are recaptured. The site's update stays not authorized, like the later gates."));
            string Plan = Read("docs", "ai-context", "v0.6.1-plan.md");
            Assert.That(Plan, Does.Contain("  Since §HC the README's publication-time edits are done (G10's README part, with the maintainer's approval); the next step is Microsoft 365 Copilot's review of their report, then the site's update (G10's site part; its merge publishes it) and the template's Beam receive port (G11), each with its own approval.")
                .And.Contain("Since §HC the README's publication-time edits are done: its Docker section names the published tag and the Beam port to publish for a receive, and the guides' sentences on what was tried by hand follow the published notes; still owed: the Unraid listing's mention once it exists, and the site."));
            Assert.That(Paragraph("**Owed**"), Does.Contain("this pull request's checks, merge, post-merge CI and cleanup, to the next record (§HD)")
                .And.Contain("then the site's update for `v0.6.1` (G10's site part; its merge publishes it), then the template's Beam receive port (G11)"));
        }

        // ---- the routes, the labels and the core ----

        [Test]
        public void TheRoutesAndLabels_NameRecordHC_AndTheNextFreeLabels()
        {
            string Router = DocumentationTests.Router();
            // (§HC's rows as it wrote them, since §HD read where §HD moved them; V061WebsiteTests reads the current ones)
            Assert.That(PublicationTests.MovedHD("Authority map: `v0.6.1`"), Does.Contain("D193, the pre-tag dry run #246, the tag and the publication, the README's edits after it; its evidence: records §GM to §HC |"));
            // (the route ended at §HS until §IK, which added §IB and itself)
            Assert.That(Router, Does.Contain("§GR (the table of interfaces), §HC (`v0.6.1`'s README edits, `ss14`, `ss18`, `ss20` and `ss21` recaptured), §HL (`v0.7.0`'s guides, `ss22`), §HS (its README edits), §IB (`v0.7.1`'s guides), §IK (its README edits) | RP |"));
            Assert.That(PublicationTests.MovedHD("The router's maintenance: the next labels"), Does.Contain("validation records §HD, §HE and so on (in `history/validation/hb_v0.6.1.md`,"));
            // (the v0.6.1 route's records stayed §GM to §HB, the release's, until §HO moved the route; the README's route names §HC)
            Assert.That(PublicationTests.MovedHO("The router's route: `v0.6.1`"), Does.Contain("| records §GM to §HB (each named in `v0.6.1-plan.md` §Where it stands);"));
            string History = Read("docs", "ai-context", "history", "README.md");
            // (until §HD the index's labels ended at §HC, §HD the next; since §HD: V061WebsiteTests)
            Assert.That(History, Does.Contain("| §HC, with the text moved from `../current-state.md` and the rows replaced in `../README.md` (the router) on 2026-12-12 UTC at its end")
                .And.Contain("§HC (PR #252's completion, and `v0.6.1`'s README publication-time edits with four screenshots recaptured, 2026-12-12) follows §HB; the file stays under its size recommendation."));
            Assert.That(Read("docs", "ai-context", "maintainer-procedures.md"), Does.Contain("with the next free label, §IM or later"), "since §HE; from §HC §HD, from §HD §HE");
            Assert.That(Read("docs", "ai-context", "decisions.md"), Does.Not.Contain("| D211 |"), "no new decision");
            Assert.That(Read("docs", "ai-context", "open-questions.md"), Does.Not.Contain("\n| #69 |"), "no new question");
            Assert.That(Read("docs", "ai-context", "technical-debt.md"), Does.Not.Contain("| TD-101 |"), "no new item");
        }

        [Test]
        public void TheCore_KeepsItsHeadroom_AndRecordHCHoldsTheTextItMovedFirst()
        {
            string[] Core = { Read("CLAUDE.md"), Read("docs", "ai-context", "README.md"), Read("docs", "ai-context", "current-state.md") };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_850), "at least the margin §GS left (3,850)");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            // (as the core was after §HC's pull request; since §HD the core is the site's update's, which V061WebsiteTests reads)
            string Headroom = Paragraph("**The core's headroom** [V]");
            Assert.That(Headroom, Does.Contain("At `ed0fefc` the core was 119,057 characters (`CLAUDE.md` 44,915, the router 50,536, `current-state.md` 23,606): 6,943 below the tests' cap of 126,000")
                .And.Contain("is 119,582 after it (44,915, 50,642 and 24,025)")
                .And.Contain("6,418 below the tests' cap of 126,000, 10,418 below the policy's warning at 130,000 and 20,418 below its limit of 140,000"));
            // the blocks it moved first are the text it says, each with its line, bytes and SHA-256 as it stood at ed0fefc
            string Record_ = Record();
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record_), Is.EqualTo(8), "§HC holds five blocks of the current state and three rows of the router");
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(5));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(3));
            Assert.That(PublicationTests.MovedHC("The top: Last verified"), Does.StartWith("Last verified: 2026-12-12 UTC (after `v0.6.1`'s publication, §HB;"));
            Assert.That(PublicationTests.MovedHC("Roadmap position: authorized now, not authorized and next"), Does.StartWith("- Authorized now (the maintainer's G8 instruction of 2026-12-12 UTC): the tag `v0.6.1` on `72b4f3d`,"));
            Assert.That(PublicationTests.MovedHC("The router's maintenance: the next labels"), Does.Contain("validation records §HC, §HD and so on (in `history/validation/hb_v0.6.1.md`,"));
            Assert.That(PublicationTests.MovedHC("Task routing: README and user documentation work"), Does.Contain("§GR (the table of interfaces) | RP |"));
        }
    }
}
