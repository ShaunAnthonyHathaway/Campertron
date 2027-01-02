using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §IL and G10's site part for v0.7.1, read as files of the repository: PR #287's completion and §IK's owed evidence;
    // campertron.com's page, which names the published 0.7.1 as its current release and its notifications, email, ntfy and Pushover
    // with the Output Notifications and each provider's own Enabled, in the words of the README, the guides, the published notes and
    // the product's forms; nothing that turns Pushover on by itself, no real Pushover delivery or person's test, no "only email and
    // ntfy", Pushover not linked; its copy of ss21 the guides' recapture; no script, tracking or new host; the record's audit, hashes,
    // links, screenshot and browser checks against the page; the guides' findings left for a follow-up; the page's deployment owed to
    // the next record; the current state, the gates, the plan, the readiness and the procedures; the labels, the core and the text §IL
    // moved out of it. WebsiteTests reads the rest of the page and rebuilds v0.7.0's from it. Read-only; nothing is run, fetched or written.
    public class V071WebsiteTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        private const string Repository = "https://github.com/ShaunAnthonyHathaway/Campertron";
        private const string Release = Repository + "/releases/tag/v0.7.1";

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Context(string Name) => Read("docs", "ai-context", Name);
        private static string Current() => Context("current-state.md");
        private static string Page() => Read("site", "index.html");
        private static string Notes() => Read(".github", "release-notes", "v0.7.1.md");
        private static string Readme() => Read("README.md").Replace("\r\n", "\n");
        private static string Record() => PublicationTests.RecordIL();

        // §IL without the blocks it moved out of the core, which keep the former text as it was
        private static string Written() => Record()[..Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)];

        // a paragraph of §IL from its bold lead to the next bold lead at a line's start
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

        // what the page must not say of the notifications, each a thing `v0.7.1` doesn't do or no record shows
        private static readonly (string What, string Pattern)[] NotSo =
        {
            ("Pushover turns itself on", @"\bPushover\b[^.]*\b(is|gets|becomes|turns)\b[^.]*\b(on|enabled|turned on|set up|itself on)\b[^.]*\b(by itself|automatically|by default|on its own|once you|as soon as|when you save)\b|\b(automatically|by default)\b[^.]*\b(sends?|turns? on|enables?|uses?)\b[^.]*\bPushover\b"),
            ("only email and ntfy", @"\b(email|e-mail) and ntfy are the only\b|\bonly (by )?(email|e-mail) (and|or) (with )?ntfy\b|\bwith ntfy\b[^.]*, or both\b"),
            ("Pushover without its credentials", @"\bPushover\b[^.]*\bneeds? no\b|\bwithout (an? |your )?(application token|user key|token|key|account)\b[^.]*\bPushover\b"),
            ("the guided setup sets up Pushover", @"\bguided setup\b[^.]*\bPushover\b"),
            ("Email or Ntfy send through Pushover", @"\bOutput\b[^.]*\b(Email|Ntfy)\b[^.]*\b(also )?(sends?|uses?)\b[^.]*\bPushover\b"),
            ("a person's test of the real service", @"\b(tested|tried|used|checked|verified)\b[^.]*\b(real|actual|live) Pushover (service|account)\b(?<!\bdidn't use the real Pushover service\b)|\bPushover\b[^.]*\b(was|has been) (tested|tried|verified) (with|on|by)\b"),
        };

        private static List<string> Found(string Text) =>
            Text.Split('\n').SelectMany(DocumentationTests.Sentences).SelectMany(S => NotSo.Where(N => Regex.IsMatch(S, N.Pattern, Loose)).Select(N => N.What + ": " + S)).ToList();

        [TestCase("Pushover is turned on automatically when you save its keys.", "Pushover turns itself on")]
        [TestCase("By default Campertron also sends through Pushover.", "Pushover turns itself on")]
        [TestCase("Email and ntfy are the only notifications.", "only email and ntfy")]
        [TestCase("Get the open campsites in an email, as a push notification with ntfy, or both.", "only email and ntfy")]
        [TestCase("Pushover needs no account of your own.", "Pushover without its credentials")]
        [TestCase("The guided setup sets up Pushover for you.", "the guided setup sets up Pushover")]
        [TestCase("With the Output Email, Campertron also sends through Pushover.", "Email or Ntfy send through Pushover")]
        [TestCase("The maintainer tested it with the real Pushover service.", "a person's test of the real service")]
        public void TheRule_SeesWhatTheProductDoesNot(string Sentence, string Expected) => Assert.That(Found(Sentence), Is.EqualTo(new[] { Expected + ": " + Sentence }));

        [TestCase("Pushover needs your own application token and user key, and the Output Notifications, which sends through every provider you turned on with its own Enabled setting, and no other: nothing turns itself on.")]
        [TestCase("Email, ntfy and Pushover are the only notifications, and the automated tests didn't use the real Pushover service.")]
        [TestCase("The web UI's guided setup: email or ntfy, a first search, then the Monitoring.")]
        public void TheRule_SeesNoClaim_InTheWordsThePageUses(string Sentence) => Assert.That(Found(Sentence), Is.Empty);

        // ---- the page ----

        [Test]
        public void ThePage_NamesV071_OnlyInItsFourPlaces_ByItsTagsPage()
        {
            Assert.That(Regex.Matches(Page(), @"0\.\d+\.\d+(?!\.)").Select(M => M.Value).Where(V => V != "0.0.1").Distinct(), Is.EqualTo(new[] { "0.7.1" }), "the published release and no other");
            Assert.That(Regex.Matches(Page(), Regex.Escape(Release)).Count, Is.EqualTo(4), "its four places lead to its own page");
            Assert.That(Page(), Does.Not.Contain("/releases/latest"), "never the moving latest release");
            Assert.That(Regex.Matches(WebsiteTests.Visible(Page()), @"Campertron 0\.7\.1").Count, Is.EqualTo(3), "the hero's line and the two buttons name it");
            Assert.That(Read(".github", "release-notes", "v0.7.1.md"), Does.Not.Contain("not yet released"), "the version is the published one");
        }

        [Test]
        public void ThePage_SaysTheNotifications_AsTheReadmeTheGuidesTheNotesAndTheFormsDo()
        {
            string Html = Page(), Seen = WebsiteTests.Visible(Html), Readable = WebsiteTests.Readable(Html);
            // the heading and the providers, several at once
            Assert.That(Html, Does.Contain("<h3>Email, ntfy and Pushover notifications</h3>"));
            Assert.That(Seen, Does.Contain("Get the open campsites in an email, as a push notification with ntfy or Pushover, or with several of them."));
            Assert.That(Readme(), Does.Contain("sends new openings by email, ntfy or Pushover, or with several of them."));
            // Pushover's two credentials, the Output Notifications and each provider's own Enabled: nothing turns itself on
            Assert.That(Seen, Does.Contain("Pushover needs your own application token and user key, and the Output Notifications, which sends through every provider you turned on with its own Enabled setting, and no other: nothing turns itself on."));
            Assert.That(Notes(), Does.Contain("It needs two credentials of your own: the application token of an application you register at Pushover for yourself (Campertron brings none) and your user key.")
                .And.Contain("**Output** > **Notifications** (`outputTo: Notifications` in `General.yaml`) sends through every provider you turned on, and no other. Each provider is turned on by its own file: **Enabled** (`enabled: true`)")
                .And.Contain("- **Nothing turns itself on.**"));
            Assert.That(Readme(), Does.Contain("Pushover needs an application token and your user key, each from a file (recommended), an environment variable or `Pushover.yaml`, and `outputTo: Notifications`, which sends with every provider you turned on (`enabled: true`) and no other."));
            // the product's own words: the Output's choice and each provider's Enabled
            string Forms = DocumentationTests.Repo("CampertronLibrary", "function", "Forms");
            Assert.That(File.ReadAllText(Path.Combine(Forms, "GeneralSettingsViewModel.cs")), Does.Contain("new SettingChoice(OutputType.Notifications, \"Notifications: check every minute and send new results with every provider whose file turns it on"));
            foreach ((string File_, string Label) in new[] { ("PushoverSettingsViewModel.cs", "\"_Enabled: send new openings with Pushover\""), ("NtfySettingsViewModel.cs", "\"_Enabled: send new openings with ntfy\""),
                ("EmailSettingsViewModel.cs", "\"_Enabled: send new openings by email with Output Notifications\"") })
            {
                Assert.That(File.ReadAllText(Path.Combine(Forms, File_)), Does.Contain(Label), File_);
            }
            // where notifications go, the limitation in the published notes' words, what not to post
            Assert.That(Seen, Does.Contain("sends your notifications through the email or ntfy server you choose, or through Pushover if you set it up, and keeps your settings in a folder on that computer."));
            Assert.That(Seen, Does.Contain("Email, ntfy and Pushover are the only notifications, and the automated tests didn't use the real Pushover service. The web UI has one password and no HTTPS of its own."));
            Assert.That(Notes(), Does.Contain("- **The automated tests didn't use the real Pushover service.** Send a test notification before you rely on it."), "the published notes' words (D210)");
            Assert.That(Readme(), Does.Contain("\n- Email, ntfy and Pushover are the only notifications. The automated tests didn't use the real Pushover service.\n"), "the README's since §IK");
            Assert.That(Seen, Does.Contain("Please don't post your settings files, passwords, tokens, keys, ntfy topics, setup codes or pairing codes when you ask for help."));
            Assert.That(Notes(), Does.Contain("remove passwords, tokens, keys, topics"));
            // the description and its preview, without a version
            Assert.That(Readable, Does.Contain("and tells you by email, with ntfy or with Pushover. Free, open source").And.Contain("the campgrounds and dates you choose and tells you by email, with ntfy or with Pushover."));
            // the guided setup still sets up email or ntfy, as the notes say
            Assert.That(Seen, Does.Contain("The web UI's guided setup: email or ntfy, a first search, then the Monitoring."));
            Assert.That(Notes(), Does.Contain("The guided setup still sets up email or ntfy."));
            // nothing the product doesn't do or no record shows: Pushover on by itself, a real delivery, a person's test, only email and ntfy
            List<string> Wrong = Found(Readable);
            Assert.That(Wrong, Is.Empty, string.Join("\n", Wrong));
            Assert.That(V071PublicationTests.Claims(Readable), Is.Empty, "no real Pushover delivery, no person's test on macOS or of the published files");
            Assert.That(Readable, Does.Not.Contain("Email and ntfy are the only").And.Not.Contain(", or both."), "the former sentences are gone");
            // Pushover is named, never linked (the site links GitHub's pages and ntfy.sh alone)
            Assert.That(Regex.Matches(Html, @"href=""[^""]*pushover[^""]*""", Loose).Select(M => M.Value), Is.Empty);
        }

        [Test]
        public void ThePage_ShowsTheGuidesSs21_AndHasNoScriptTrackingOrOtherHost()
        {
            byte[] Copy = File.ReadAllBytes(DocumentationTests.Repo("site", "img", "ss21.png"));
            // (from §IL to §IT the web UI guide's file, byte for byte; since §IT the guide shows a later one, for which the site waits)
            Assert.That(Copy.SequenceEqual(File.ReadAllBytes(DocumentationTests.Repo("docs", "ss21.png"))), Is.EqualTo(!WebsiteTests.WaitingForTheSite.Contains("ss21.png")));
            Assert.That(Convert.ToHexStringLower(SHA256.HashData(Copy)), Is.EqualTo("7b20ebc36997e3eb4e6b8fb7c43a85fa2fa17a1f1efbcc6c8251d50b9fb25bd3").And.Not.EqualTo(WebsiteTests.Ss21OfHC));
            Assert.That(Copy.Length, Is.EqualTo(223_562));
            string Html = Page() + Read("site", "404.html");
            Assert.That(Regex.IsMatch(Html, @"<script\b|\bon[a-z]+=""|\bstyle=""", Loose), Is.False, "no script, handler or inline style");
            Assert.That(Regex.Matches(Html, @"\b(analytics|gtag|googletagmanager|plausible|matomo|umami|clarity|hotjar|pixel|beacon|adsbygoogle|doubleclick)\b", Loose).Select(M => M.Value), Is.Empty, "no tracking or ads");
            Assert.That(Page(), Does.Contain("<meta http-equiv=\"Content-Security-Policy\" content=\"default-src 'none'; img-src 'self'; style-src 'self'; base-uri 'none'; form-action 'none'\">"), "the policy as it was");
            List<string> Hosts = Regex.Matches(Html, @"(?:href|src)=""https?://([^/""]+)").Select(M => M.Groups[1].Value).Distinct().Order(StringComparer.Ordinal).ToList();
            Assert.That(Hosts, Is.EqualTo(new[] { "campertron.com", "github.com", "ntfy.sh" }), "no new host");
        }

        // ---- the record ----

        [Test]
        public void RecordIL_FollowsIK_NamesItsApproval_AndHasNoPlaceholderOrPrivateValue()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "ih_v0.7.1.md");
            Assert.That(Regex.Matches(File_, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "IH", "II", "IJ", "IK", "IL", "IM" }), "§IL follows §IK in its file");
            Assert.That(File_, Does.Contain("\n### IL. PR #287's completion, and the site's update for the published `v0.7.1` (G10's site part)\n"));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(File_), Is.LessThan(250_000));
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "§IL's own lines");
            Assert.That(Record(), Does.Not.Match("@[A-Z0-9]+@").And.Not.Contain("/home/"), "every placeholder filled, no home folder");
            Assert.That(Regex.Matches(Record(), @"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").Select(M => M.Value), Is.Empty, "no address");
            Assert.That(Regex.IsMatch(Record(), @"[\w.+-]+@[\w-]+\.[a-z]{2,}"), Is.False, "no e-mail address");
            Assert.That(Paragraph("**The approval** [V]"), Does.Contain("\"Shaun authorizes this website update and its normal deployment by executing this prompt.\"")
                .And.Contain("\"Shaun authorizes the normal website publication caused by merging the approved G10 website PR.\"").And.Contain("\"Do not rerun Release #276.\"")
                .And.Contain("\"A public announcement is not.\"").And.Contain("Not authorized by it: a manual dispatch or a rerun, of Pages or of anything else,"));
            Assert.That(Written(), Does.Contain("[V] marks what was read or run; [I] an inference."));
            string[] Controls = Regex.Matches(Record(), @"(?m)^\| (XO\d{2}) \| [^|\n]+ \| [^|\n]+ \|$").Select(M => M.Groups[1].Value).ToArray();
            Assert.That(Controls, Is.EqualTo(Enumerable.Range(1, Controls.Length).Select(I => $"XO{I:00}")).And.Length.GreaterThanOrEqualTo(12));
            Assert.That(Context("history/README.md"), Does.Contain("\n| §IL, with the text moved from `../current-state.md` and `../README.md` (the router) on 2026-12-23 UTC").And.Contain($"the negative controls XO01 to XO{Controls.Length:00} | `validation/ih_v0.7.1.md` |"));
            Assert.That(Paragraph("**The starting state** [V]"), Does.Contain("`960c3da45d2bd1cb2d774794dac58d8a83309194` (tree `f7ba213d4a3bdc48e04b6277ae80ab5ecb5f5ea3`)").And.Contain("release 493301079, Latest, immutable")
                .And.Contain("(`43d6c40cd1f2cdd997b4ed22fce58a1a3c54680b0d4e05fc0f447fc349bec250`)").And.Contain("`sha256:655eeebe8aec045cd7ed530b0af84b09f6638ac136a7b37d3ac396f28dde4039`")
                .And.Contain("(`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`)").And.Contain("The label §IL and the controls' prefix XO were free; this pull request is #288."));
            Assert.That(Paragraph("**The site before** [V]"), Does.Contain("served each of the 12 files byte for byte, `index.html` 27,016 bytes, SHA-256 `d31bf0ba5339591dac29ecc01820f9a8ea23648e35c6ad827c17572e989e84a3`, naming `0.7.0` in its four places"));
        }

        [Test]
        public void PR287sCompletion_IsRecorded_AsSectionIKOwedIt()
        {
            Assert.That(Paragraph("**A. PR #287's completion** [V]"), Does.Contain("base `d7fe2ceb5a6562ce21e752d23d13adf0f663d247`, opened on 2026-12-23 at 00:14:51 UTC; 63 files, 664 lines added and 245 removed")
                .And.Contain("`080cbba7887a92d5b0ec0592f96709ad2c697763` (the README), `27ce40a28aac64bc1f9dad568c7a7a1fdaaf11e2` (the records) and the head `da32f2b5984d9aee6f42f0713bef82bfdd03bb29` (the tests)")
                .And.Contain("CI #660 (51206092119, `pull_request`, attempt 1, 00:14:54 to 00:28:43 UTC)").And.Contain("\"Total 2326: passed 2261, failed 0, not executed 0\", its ACL tests 6 of 6")
                .And.Contain("`CampertronUnitTests` 6,961 passed and 44 skipped of 7,005, `CampertronGUITests` 978 of 978, `CampertronWebTests` 1,075 passed and 6 skipped of 1,081")
                .And.Contain("as `960c3da45d2bd1cb2d774794dac58d8a83309194` (parents `d7fe2ce` and `da32f2b`), a merge commit whose tree is the head's exactly (`f7ba213d4a3bdc48e04b6277ae80ab5ecb5f5ea3`)")
                .And.Contain("CI #661 (51208655888, `push`, on `960c3da`, attempt 1, 00:29:32 to 00:40:43 UTC) passed in both jobs").And.Contain("Nothing was dispatched or rerun.")
                .And.Contain("the branch held no commit `master` lacked (its head a parent of the merge) and was deleted locally and on GitHub").And.Contain("the evidence and the stash were kept")
                .And.Contain("at `960c3da` the README is §IK's 21,798 bytes (`1f98e817…`)").And.Contain("the README's edits changed no published artifact."));
            Assert.That(PublicationTests.RecordIK(), Does.Contain("- This pull request's checks, merge, post-merge CI and cleanup, to the next record (§IL)."), "what §IK owed");
            Assert.That(Paragraph("**§IK's owed evidence, completed** [V]"), Does.Contain("Nothing in §IK needed a correction; it stays as written."));
            // the README is what §IK recorded after its edits
            byte[] Bytes = File.ReadAllBytes(DocumentationTests.Repo("README.md"));
            Assert.That((Bytes.Length, Convert.ToHexStringLower(SHA256.HashData(Bytes))), Is.EqualTo((21_798, "1f98e817ca1e3d75cf60b96c106f89b50fed3d93cbaadeb02805ef63eb997785")));
        }

        [Test]
        public void TheUnrelatedLocalWork_IsNamedByItsBranchAndCommitsAlone_AndWasPreserved()
        {
            string Local = Paragraph("**The unrelated local work** [V]");
            Assert.That(Local, Does.Contain("the local `master` and the branch `aido/document-campertron-s-gui-architecture-f-01a299a2` both at `18f2ebfa6e943d8ff02f7ba7b9015510c3c2714a`")
                .And.Contain("no branch on GitHub holds `47ff4215…` or `18f2ebfa`").And.Contain("Nothing was reset, rebased, merged, deleted or pushed; this record's branch was made from GitHub's `master` in a worktree of its own."));
            Assert.That(Local, Does.Not.Contain("\""), "no commit subject or other text of that work is quoted");
            Assert.That(Written(), Does.Contain("The branch was made from GitHub's `master` (`960c3da`) in a worktree of its own, not from the local `master` (below)."));
        }

        [Test]
        public void TheAuditTheCorrectionsTheLinksTheScreenshotsAndTheBrowser_AreRecorded_AsThePageHasThem()
        {
            string Corrections = Paragraph("**C. The corrections** [V]"), Html = Page();
            byte[] Bytes = System.Text.Encoding.UTF8.GetBytes(Html);
            Assert.That(Corrections, Does.Contain("`site/index.html` is " + Bytes.Length.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " bytes, SHA-256 `" + Convert.ToHexStringLower(SHA256.HashData(Bytes)) + "`, blob `"
                + Convert.ToHexStringLower(SHA1.HashData(System.Text.Encoding.ASCII.GetBytes("blob " + Bytes.Length + "\0").Concat(Bytes).ToArray())) + "`."), "the page's identity");
            Assert.That(Corrections, Does.Contain("`" + Release + "`").And.Contain("never `/releases/latest`").And.Contain("With the version and these seven sentences put back it is `v0.7.0`'s page byte for byte (`d31bf0ba…`)"));
            Assert.That(WebsiteTests.SentencesOfV071sUpdate, Has.Length.EqualTo(7), "the record's seven sentences");
            // each sentence the record quotes is the page's, as far as it quotes it (the description in its metadata)
            string Readable = WebsiteTests.Readable(Html);
            List<string> Quoted = Regex.Matches(Corrections, "\"([^\"\n]{40,})\"").SelectMany(M => M.Groups[1].Value.Split('…')).Select(Q => Q.Trim(' ', ';', ',')).Where(Q => Q.Length > 0).ToList();
            Assert.That(Quoted, Has.Count.GreaterThanOrEqualTo(6));
            Assert.That(Quoted.Where(Q => !Readable.Contains(Q, StringComparison.Ordinal)), Is.Empty);
            // the audit's lines are the former page's, and the update changed those alone
            Assert.That(Paragraph("**B. The site's audit** [V]"), Does.Contain("the current release, `0.7.0`, in the four places D170 allows (lines 55, 57, 219 and 222);")
                .And.Contain("the page's description and its preview's (lines 11 and 17), the notifications' card, its heading and its text (127 and 128), the privacy sentence on where notifications go (203), the limitation \"Email and ntfy are the only notifications\" (239)")
                .And.Contain("without Pushover's user key (268);"));
            string[] Former = WebsiteTests.PageOfV070().Split('\n'), Now = Html.Split('\n');
            Assert.That(Former, Has.Length.EqualTo(Now.Length), "no line added or removed");
            Assert.That(Enumerable.Range(1, Former.Length).Where(N => Former[N - 1].Contains("0.7.0", StringComparison.Ordinal)), Is.EqualTo(new[] { 55, 57, 219, 222 }));
            Assert.That(Enumerable.Range(1, Former.Length).Where(N => Former[N - 1] != Now[N - 1]), Is.EqualTo(new[] { 11, 17, 55, 57, 127, 128, 203, 219, 222, 239, 268 }), "the lines the update changed");
            // the links
            List<string> External = Regex.Matches(Html + Read("site", "404.html"), @"href=""(https://[^""]+)""").Select(M => M.Groups[1].Value).Distinct().ToList();
            Assert.That((External.Count, External.Count(U => U.Contains('#', StringComparison.Ordinal)), Regex.Matches(Html, @"href=""(#[^""]+)""").Select(M => M.Groups[1].Value).Distinct().Count()), Is.EqualTo((26, 7, 9)));
            Assert.That(Paragraph("**D. The links** [V]"), Does.Contain("the page's 26 addresses outside it").And.Contain("the seven anchors exist on GitHub's pages, and the nine links inside the page lead to its sections.")
                .And.Contain("its list of files the API's 17 exactly, and each of the 17 downloads leads (by GitHub's redirect) to a file of its size"));
            // the screenshot, from the published program, and the others as they were
            string Shots = Paragraph("**E. The screenshots** [V]");
            Assert.That(Shots, Does.Contain("captured again from the published `v0.7.1`, not from a build").And.Contain("`34efd2425a7b0bdfeef1aed84731997d90754329deedcbdb07fc6a6bf4fd2e68`")
                .And.Contain("`docs/ss21.png` byte for byte (223,562 bytes, SHA-256 `7b20ebc36997e3eb4e6b8fb7c43a85fa2fa17a1f1efbcc6c8251d50b9fb25bd3`)")
                .And.Contain("It was §HC's (" + WebsiteTests.Ss21OfHCBytes.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " bytes, `" + WebsiteTests.Ss21OfHC + "`)")
                .And.Contain("No screenshot was added, and no other changed."));
            Assert.That(Regex.Matches(Html, @"src=""img/(ss\d+)\.png""").Select(M => M.Groups[1].Value).Order(StringComparer.Ordinal), Is.EqualTo(new[] { "ss14", "ss17", "ss18", "ss19", "ss21" }));
            foreach (string Shot in new[] { "ss14", "ss17", "ss18", "ss19", "ss21" })
            {
                Assert.That(File.ReadAllBytes(DocumentationTests.Repo("site", "img", Shot + ".png")).SequenceEqual(File.ReadAllBytes(DocumentationTests.Repo("docs", Shot + ".png"))), Is.EqualTo(!WebsiteTests.WaitingForTheSite.Contains(Shot + ".png")), Shot);
            }
            Assert.That(Paragraph("**F. The site in a browser** [V]"), Does.Contain("At 320, 390, 768, 1024, 1280 and 1920 pixels in light and dark: no horizontal scrolling").And.Contain("Each of the 175 text elements against its background at least 7:1 (the lowest 7.50 in light and 9.68 in dark)")
                .And.Contain("then 37 stops in the document's order").And.Contain("axe-core 4.14.1").And.Contain("no violation and nothing incomplete").And.Contain("0 packets beyond loopback, 0 DNS packets"));
            Assert.That(Paragraph("**Limitations:**"), Does.Contain("with no screen reader and no other browser; no person has looked at the updated page yet"));
        }

        [Test]
        public void TheGuidesFindings_AreRecordedForAFollowUp_AndStillStand()
        {
            string Findings = Paragraph("**G. The guides' findings** [V]");
            Assert.That(Findings, Does.Contain("recorded for a focused follow-up, not changed here, and none copied into the site."));
            (string File_, int Line, string Sentence)[] Sentences =
            {
                ("platforms.md", 43, "No message has been sent through the real Pushover service yet."),
                ("troubleshooting.md", 135, "No test has used a real Pushover account yet: send a test notification before you rely on it."),
                ("troubleshooting.md", 158, "and they were not yet sent between two computers in a test."),
            };
            foreach ((string File_, int Line, string Sentence) in Sentences)
            {
                Assert.That(Read("docs", File_), Does.Contain(Sentence), File_ + ": the line is the record's; since §IO the guide's text stands two lines later");
                Assert.That(Findings, Does.Contain("`docs/" + File_ + "`, line " + Line + ":").And.Contain(Sentence), File_ + ":" + Line + " recorded");
                Assert.That(WebsiteTests.Readable(Page()), Does.Not.Contain(Sentence), "not copied into the site");
            }
            Assert.That(Read("docs", "docker.md"), Does.Contain("replace `<version>` with a published version, such as `0.6.1`."));
            Assert.That(Read("examples", "notifications", "README.md").Replace("\r\n", "\n").Split('\n').Single(L => L.StartsWith("- `<version>` in `compose.yaml`", StringComparison.Ordinal)), Does.Contain("the image's version, such as `0.6.1`."));
            Assert.That(Findings, Does.Contain("in `docs/docker.md` (\"such as `0.6.1`\") and `examples/notifications/README.md` (line 24): a one-word edit of each."));
        }

        // ---- the current documents ----

        [Test]
        public void TheCurrentState_AuthorizesTheSitesUpdateAndItsOneDeployment_AndNothingElse()
        {
            // (as the current state said it from §IL until §IM, which moved each line it rewrote; V071SiteDeploymentTests reads it since)
            string Now = Current();
            string Position = PublicationTests.MovedIM("Roadmap position: `v0.7.1`'s gates") + "\n" + PublicationTests.MovedIM("Roadmap position: authorized now, not authorized and what is next");
            Assert.That(PublicationTests.MovedIM("The top: Last verified") + "\n" + PublicationTests.MovedIM("Repository: `master`"), Does.Contain("Last verified: 2026-12-23 UTC (after the site's update for the published `v0.7.1`, §IL; earlier ones: §IK back to §DE; former text: §IL).")
                .And.Contain("plus its publication's records (§IJ), the README's publication-time edits (§IK) and the site's update (§IL): documents, the site and their tests only."));
            string Changes = Part(Now, "Changes on `master` since `v0.7.1`");
            Assert.That(Changes, Does.Contain("- **The README names the published `v0.7.1` (G10's README part; no product code):** PR #287; §IK.\n- **The site's update for `v0.7.1` (G10's site part; no product code):** PR #288; §IL.\n"));
            Assert.That(PublicationTests.MovedIM("§Changes on `master` since `v0.7.1`: the merges, README and site"), Does.Contain("PR #287's merge and its post-merge CI #661, which passed, are recorded in §IL; PR #288's merge, with its Pages deployment, is owed to the next record.")
                .And.Contain("and since §IL `site/` does too, in its four places, with email, ntfy and Pushover in its notifications and its copy of the web UI's recaptured `ss21`; its merge deploys it (D87), and the live site's check is owed to the next record."));
            Assert.That(Position, Does.Contain("Of G10 the README's publication-time edits are made (§IK) and the site's update is in PR #288 (§IL), its deployment's record owed."));
            Assert.That(Position.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal)), Is.EqualTo(
                "- Authorized now (the maintainer's instruction of 2026-12-23 UTC for G10's second phase, after Microsoft 365 Copilot's review of §IK's report): the site's update for the published `v0.7.1` and its records (G10's site part, §IL), with PR #287's completion, the current state and the record tests, their pull request and its merge, whose push deploys the site through `pages.yml`, and that deployment's check; then stop for Microsoft 365 Copilot's review."));
            string NotAuthorized = Position.Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "a change of the guides or the examples", "another deployment or a deployment's recovery", "a rerun", "another dispatch", "publication recovery", "a replaced asset", "a moved or recreated tag",
                "a change of published notes", "any product code", "any workflow or release-policy change", "a manual Pages run", "a DNS, Cloudflare or Pages setting", "a change of the container, of `campertron-unraid`, its template or the listing", "a hosted setting or ruleset", "an announcement" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(Position, Does.Contain("- Next: the merge's one Pages deployment, by `pages.yml` and never by a dispatch, and the live site's check against the merged `site/`, both owed to the next record; then the maintainer's review of this pull request's report.")
                .And.Contain("and since §IK the README's limitation and since §IL the site's say it in the notes' words.")
                .And.Contain("three sentences of the guides that say more of the real Pushover service and of two computers than the records show (`docs/platforms.md` once, `docs/troubleshooting.md` twice; §IK, §IL)"));
            Assert.That(Regex.Matches(Position, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap granted no gated step");
            // (since §IM G10 is done and the live site names 0.7.1, both true: ClaimsSinceIM)
            foreach (string Name in new[] { "current-state.md", "README.md", "task-routing.md", "v0.7.1-plan.md", "v0.7.1-readiness.md", "v0.7.1-candidate-testing.md", "release-process.md", "maintainer-procedures.md" })
            {
                Assert.That(V071PublicationTests.ClaimsSinceIM(Context(Name)), Is.Empty, Name);
            }
            Assert.That(V071PublicationTests.Claims(Written()[..Written().IndexOf("**The negative controls** [V]", StringComparison.Ordinal)]), Is.Empty, "§IL before its controls, which quote the defects they put in");
            Assert.That(Regex.IsMatch(Now, @"\bPages (run )?#\d"), Is.False, "the current state names no Pages run");
            Match Baseline = Regex.Match(PublicationTests.MovedIM("Repository: the validation baseline"), @"- The \.NET validation baseline since §IL: ([\d,]+) tests \(([\d,]+) unit, ([\d,]+) GUI, ([\d,]+) web;");
            Assert.That(Baseline.Success, Is.True);
            Assert.That(Context("test-coverage.md"), Does.Contain("The site's update for `v0.7.1` (§IL, with PR #287's completion; the branch `v0.7.1/g10-website`) counted the same way: " + Baseline.Groups[2].Value + ", " + Baseline.Groups[3].Value + " and " + Baseline.Groups[4].Value + " cases"));
        }

        [Test]
        public void G10sSitePart_IsInItsPullRequest_ItsDeploymentOwed_InTheGatesThePlanTheReadinessAndTheProcedures()
        {
            List<string[]> Gates = Rows(Part(Context("v0.7.1-candidate-testing.md"), "The gates, in order"), @"G\d+");
            Assert.That(Gates.Select(G => G[0]), Is.EqualTo(Enumerable.Range(1, 10).Select(I => $"G{I}")));
            // (from §IL until §IM the cell ended "its merge deploys it, the deployment's check owed to the next record"; since §IM G10 is done: V071SiteDeploymentTests)
            Assert.That(Gates[9][2], Is.EqualTo("**the README's part done**: PR #287, approved by the maintainer's instruction of 2026-12-22 (record §IK); the site's part: PR #288, approved by the maintainer's instruction of 2026-12-23 (record §IL), deployed by the Pages run its merge started and checked live (record §IM); **G10 done**"));
            Assert.That(Context("v0.7.1-candidate-testing.md"), Does.Contain("Since §IK G10's README part is done, by PR #287 with its own approval; since §IL its site part is PR #288, with its own, which its merge deploys, the deployment's check owed to the next record."));
            string Stands = Part(Context("v0.7.1-plan.md"), "Where it stands");
            Assert.That(Stands, Does.Contain("- **The site** (§IL, PR #288): its update (G10's site part), with its own approval: `v0.7.1` is its current release, its notifications name Pushover and the Output Notifications, and its `ss21` is the web UI guide's. Its merge deploys it; the deployment's check is owed to the next record. No product change.\n")
                .And.Contain("- **The site's deployment and the closeout** (§IM, PR #289):").And.Not.Contain("- **Not begun:**"), "since §IM the next step is the closeout's review");
            Assert.That(Part(Context("v0.7.1-readiness.md"), "The publication"), Does.Contain("- **Since §IL** the site's update is PR #288 (G10's site part), with its own approval; its merge deploys it, and its check is owed to the next record.\n- **Since §IM** (2026-12-23) G10 is done:"));
            Assert.That(Context("release-process.md"), Does.Contain("\n     For `v0.7.1` it is PR #288's, after the README's edits, with its own approval (G10, §IL): the version in the same places, the notification sentences for Pushover and the Output Notifications, and the site's copy of the web UI's recaptured `ss21`; deployed by its merge and checked live (§IM).\n"), "until §IM \"its merge deploys it, and the deployment's check is owed to the next record\"");
            Assert.That(Context("maintainer-procedures.md"), Does.Contain("for `v0.7.1` PR #288's, its version, the notification sentences (Pushover and the Output Notifications) and its copy of `ss21` (§IL), deployed by its merge and checked live (§IM).")
                .And.Contain("since §IL the site's copy is the README's and the guides' file byte for byte again, and `WebsiteTests`' list `WaitingForTheSite` is empty."));
            Assert.That(Paragraph("**Owed** [V]"), Does.Contain("with its one Pages deployment (`pages.yml`, started by the merge, never by a dispatch)").And.Contain("to the next record (§IM).")
                .And.Contain("TD-79, TD-91, TD-92 and TD-98 stay open."));
            Assert.That(Paragraph("**Unchanged and not done** [V]"), Does.Contain("Before this pull request's merge nothing of the site's deployment ran.").And.Contain("Nothing was dispatched or rerun, and nothing was announced."));
            // pages.yml, which deploys it, is unchanged
            Assert.That(Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(DocumentationTests.Repo(".github", "workflows", "pages.yml")))), Does.StartWith("2499e469"));
        }

        // ---- the labels and the core ----

        [Test]
        public void TheLabelsAndTheRoutes_NameRecordIL_AndTheCoreKeepsItsHeadroom()
        {
            Assert.That(Context("README.md"), Does.Contain("decisions D215, technical debt TD-102, open questions #69, validation records §IU, §IV and so on (in `history/validation/in_v0.7.2.md`,"));
            Assert.That(Context("history/README.md"), Does.Contain("§BA to §IT in `validation/`").And.Contain("A new record takes the next free label: §IU, §IV and so on; D215; R9; TD-102; #69; ER-58; business rule §60."));
            string Landing = Context("task-routing.md").Split('\n').Single(L => L.StartsWith("| Landing page work", StringComparison.Ordinal));
            Assert.That(Landing, Does.Contain("§HD (the site after `v0.6.1`), §HT (after `v0.7.0`), §IL (after `v0.7.1`);").And.Contain("§DF (PR 14: the site after `v0.3.0` and its checks)"));
            Assert.That(Context("task-routing.md").Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(Context("maintainer-procedures.md"), Does.Contain("with the next free label, §IU or later"));
            Assert.That(Read("CLAUDE.md"), Does.Not.Contain("§IL"), "the instructions gain nothing from this record");
            string[] Core = { Read("CLAUDE.md"), Context("README.md"), Current() };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_850), "at least the margin §GS left (3,850)");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            // (as the core was after §IL's pull request; since §IM V071SiteDeploymentTests reads it)
            Assert.That(Paragraph("**The core** [V]"), Does.Contain("96,298 characters before, 96,661 after (CLAUDE.md, the router and the current state), 43,339 below the 140,000 limit and 29,339 below the tests' cap of 126,000"));
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record()), Is.EqualTo(7), "§IL holds six blocks of the current state and one of the router");
            string Moved = Record()[Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)..];
            Assert.That(Regex.Matches(Moved, @"(?m)^- \*\*[^\n]*; `\.\./\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(6));
            Assert.That(Regex.Matches(Moved, @"(?m)^- \*\*[^\n]*; `\.\./\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(1));
            Assert.That(PublicationTests.MovedIL("The router's maintenance: the next labels"), Does.Contain("validation records §IL, §IM and so on (in `history/validation/ih_v0.7.1.md`,"));
            Assert.That(PublicationTests.MovedIL("Roadmap position: `v0.7.1`, its last gates"), Does.EndWith("Of G10 the README's publication-time edits are made (§IK); the site's update is owed. Former text: §HV, §HY to §IK."));
        }
    }
}
