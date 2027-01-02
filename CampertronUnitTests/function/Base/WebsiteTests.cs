using System.Net;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using CampertronLibrary.function.Base;

namespace CampertronUnitTests.function.Base
{
    // The campertron.com landing page (site/) after v0.4.0's publication (D170, record §FN), since §FZ after v0.5.0's, since §GJ
    // after v0.6.0's, since §HD after v0.6.1's and since §HT after v0.7.0's, read as files of the repository.
    // What is checked is what a visitor would be misled by, not how the page is laid out: the current release and its stable
    // links, each interface as the product has it, consecutive stays in the product's words, Beam as it is and as far as it was
    // tested, the receiving computer's firewall without a firewall turned off, the web UI's network facts, no signature,
    // notarization, Unraid availability, announcement, automatic update, installer, upgrade or rollback claim, the README's current
    // screenshots byte for byte, links that lead somewhere approved, no private address, pairing code, person's folder, secret or
    // internal name, the page's own rules (D87), the Pages workflow as approved (D78), and the site's deployment said only by
    // the record that holds it. A claim is looked for sentence by sentence, and a sentence that denies it is not the claim
    // (DocumentationTests.Claims). Read-only on the repository; nothing is run, fetched or written.
    public class WebsiteTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        private const string Repository = "https://github.com/ShaunAnthonyHathaway/Campertron";
        // the release the site describes: v0.7.1 since its own, separately approved update (§IL; D87, D170), before it v0.7.0
        // (§HT), whose page is the one this page differs from only by the version and the sentences on the notifications, v0.6.1
        // (§HD), whose page v0.7.0's differs from only by the version and the sentences on the web UI the desktop app runs, v0.6.0
        // (§GJ), v0.5.0 (§FZ) and v0.4.0 (§FN)
        private const string PublishedVersion = "0.7.1";
        private const string EarlierVersion = "0.7.0";
        private const string V061Version = "0.6.1";
        private const string Release = Repository + "/releases/tag/v" + PublishedVersion;
        // v0.6.0's release page, which the site named from §GJ to §HD and §GJ and §GK record
        private const string V060Version = "0.6.0";
        private const string V060Release = Repository + "/releases/tag/v" + V060Version;
        private const string Releases = Repository + "/releases";
        private const string Documents = Repository + "/blob/master/";
        private const string Site_ = "https://campertron.com/";

        // the README's screenshots the site shows (copies of docs/), and the ones of 0.3.0 it no longer shows
        private static readonly string[] Screenshots = { "ss14.png", "ss17.png", "ss18.png", "ss19.png", "ss21.png" };
        private static readonly string[] RemovedScreenshots = { "ss11.png", "ss6.png", "ss15.png", "ss2.png" };

        // .github/workflows/pages.yml as D78 approved it (unchanged since d9aa9ca)
        private const string PagesWorkflowSha256 = "2499e469e4a8cab9f9e4b39a6baeafd834624b9d86301c29fa750761d84918c8";

        // ---- the page, read as a visitor reads it ----

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Page() => Read("site", "index.html");
        private static IEnumerable<(string Name, string Html)> Pages() => new[] { ("site/index.html", Page()), ("site/404.html", Read("site", "404.html")) };

        // the text a visitor reads: the body (or the fragment) without its tags, each block on a line of its own, entities decoded
        internal static string Visible(string Html)
        {
            Match Body = Regex.Match(Html, "<body[^>]*>(.*)</body>", RegexOptions.Singleline);
            string Text = Body.Success ? Body.Groups[1].Value : Html;
            Text = Regex.Replace(Text, @"<(script|style)\b.*?</\1>", " ", RegexOptions.Singleline | RegexOptions.IgnoreCase);
            Text = Regex.Replace(Text, @"</(p|li|h[1-6]|figcaption|div|section|ul|ol|header|footer|nav|main|pre|figure)>|<br\s*/?>", "\n", RegexOptions.IgnoreCase);
            Text = WebUtility.HtmlDecode(Regex.Replace(Text, "<[^>]+>", ""));
            return string.Join("\n", Text.Split('\n').Select(L => Regex.Replace(L, @"\s+", " ").Trim()).Where(L => L.Length > 0));
        }

        private static List<string> AttributeValues(string Html, string Name) =>
            Regex.Matches(Html, @"\s" + Name + @"=""([^""]*)""").Select(M => WebUtility.HtmlDecode(M.Groups[1].Value)).ToList();

        private static string Title(string Html) => WebUtility.HtmlDecode(Regex.Match(Html, "<title>(.*?)</title>", RegexOptions.Singleline).Groups[1].Value);

        // every <meta> with a name or property, and its content
        private static List<(string Key, string Content)> Metas(string Html) =>
            Regex.Matches(Html, @"<meta\s+(?:name|property)=""([^""]+)""\s+content=""([^""]*)""").Select(M => (M.Groups[1].Value, WebUtility.HtmlDecode(M.Groups[2].Value))).ToList();

        // what a link preview or a search engine shows
        private static string Metadata(string Html) => Title(Html) + "\n" + string.Join("\n", Metas(Html).Select(M => M.Content));

        // everything a visitor, a screen reader or a link preview can read
        internal static string Readable(string Html) => Visible(Html) + "\n" + string.Join("\n", AttributeValues(Html, "alt")) + "\n" + Metadata(Html);

        private static string Section(string Html, string Id)
        {
            Match Found = Regex.Match(Html, @"<section id=""" + Regex.Escape(Id) + @"""[^>]*>(.*?)</section>", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, "the page has its section #" + Id);
            return Found.Groups[1].Value;
        }

        private sealed record Link(string Href, string Text, string Attributes);

        private static List<Link> Links(string Html) =>
            Regex.Matches(Html, @"<a\s([^>]*)>(.*?)</a>", RegexOptions.Singleline)
                .Select(M => new Link(WebUtility.HtmlDecode(Regex.Match(M.Groups[1].Value, @"href=""([^""]*)""").Groups[1].Value), Visible(M.Groups[2].Value), M.Groups[1].Value)).ToList();

        // the sentences of a text that make a claim (they match, and deny nothing)
        private static List<string> Claims(string Text, string Pattern) => DocumentationTests.Claims(Text, Pattern);

        private static List<string> ClaimsOf(string Text, IEnumerable<(string Claim, string Pattern)> Patterns) =>
            Patterns.SelectMany(P => Claims(Text, P.Pattern).Select(S => P.Claim + ": " + S)).ToList();

        private static (string Claim, string Pattern)[] FalseClaims(params string[] Names) =>
            Names.Select(N => DocumentationTests.FalseClaims.Single(C => C.Claim == N)).ToArray();

        private static void Says(string Text, string Where, params string[] Patterns)
        {
            foreach (string Pattern in Patterns)
            {
                Assert.That(Regex.IsMatch(Text, Pattern, Loose), Is.True, Where + " says /" + Pattern + "/:\n" + Text);
            }
        }

        // a beta, a prerelease or a preview build (Beam's "preview" of what would change is none)
        private const string Prerelease = @"\b(alpha|beta|pre-?releases?|release candidates?|nightly|unstable)\b|\bpreview( release| build| version|\.\d)|-(rc|alpha|beta)\.?\d";

        // a version as text gives one: 0.4.0 or v0.3.0, never an IPv4 address such as 127.0.0.1
        private static List<string> VersionsIn(string Text) =>
            Regex.Matches(Regex.Replace(Text, @"\b\d{1,3}(\.\d{1,3}){3}\b", " "), @"(?<![\w.])v?\d+(\.\d+)+\b").Select(M => M.Value.TrimStart('v')).ToList();

        // ---- the current release ----

        [Test]
        public void TheSite_NamesThePublishedReleaseAsCurrent_WithStableLinks()
        {
            string Html = Page();
            Assert.That(Visible(Html), Does.Contain("Current release: Campertron " + PublishedVersion), "the hero names the current release");
            List<Link> All = Links(Html);
            Assert.That(All.Any(L => L.Href == Release && L.Text == "Campertron " + PublishedVersion), Is.True, "the release's name leads to its release page");
            List<Link> Primary = All.Where(L => Regex.IsMatch(L.Attributes, @"class=""[^""]*\bbutton-primary\b")).ToList();
            Assert.That(Primary, Is.Not.Empty, "a clear download action");
            foreach (Link Button in Primary)
            {
                Assert.That((Button.Href, Button.Text), Is.EqualTo((Release, "Download Campertron " + PublishedVersion)), "every primary button downloads the current release");
            }
            // every release link is the published release's page or the Releases page: never an asset, a run, an artifact, a dry
            // run or the moving latest release, which would no longer be the release the page names
            List<string> ReleaseLinks = All.Select(L => L.Href).Where(H => H.Contains("/releases", StringComparison.Ordinal)).Distinct().ToList();
            Assert.That(ReleaseLinks, Is.EquivalentTo(new[] { Release, Releases }), "the release links");
            Assert.That(Regex.Matches(Html, @"releases/download/|/releases/latest|/actions/runs/|/artifacts/|dryrun", Loose).Select(M => M.Value), Is.Empty);
            // the only version the site names is the published one (D170), and the metadata names none, so a preview never goes stale
            foreach ((string Name, string Page_) in Pages())
            {
                Assert.That(VersionsIn(Readable(Page_)).Distinct(), Is.SubsetOf(new[] { PublishedVersion }), Name + " names no other version");
                Assert.That(VersionsIn(Metadata(Page_)), Is.Empty, Name + ": the title and the metadata name no version");
                Assert.That(Regex.Matches(Readable(Page_), Prerelease, Loose).Select(M => M.Value), Is.Empty,
                    Name + ": no beta or prerelease wording");
            }
            // the checks see what they look for
            foreach (string Sentence in new[] { "This is a beta.", "Try the preview release.", "Campertron 0.5.0-rc.1", "A prerelease of the next version." })
            {
                Assert.That(Regex.IsMatch(Sentence, Prerelease, Loose), Is.True, "seen: " + Sentence);
            }
            Assert.That(Regex.IsMatch("The receiver sees a preview and chooses Apply there.", Prerelease, Loose), Is.False, "Beam's preview is none");
            Assert.That(VersionsIn("Current release: Campertron 0.3.0. Start it with --listen 127.0.0.1 on port 8790."), Is.EqualTo(new[] { "0.3.0" }));
            Assert.That(VersionsIn("v0.5.0-beta.1"), Does.Contain("0.5.0"));
        }

        // ---- the site's update for the published v0.7.1 (record §IL; before it v0.7.0's, §HT, v0.6.1's, §HD, v0.6.0's, §GJ, and
        // v0.5.0's, §FZ) ----

        // site/index.html as v0.7.0's update made it and Pages run #7 deployed it (§HT, §HU); the update for v0.7.1 changed the page's
        // version and the sentences of SentencesOfV071sUpdate, and the site's copy of ss21, nothing else
        private const string V070PageSha256 = "d31bf0ba5339591dac29ecc01820f9a8ea23648e35c6ad827c17572e989e84a3";
        // site/index.html as v0.6.1's update made it and Pages run #6 deployed it (§HD, §HE); the update for v0.7.0 changed the page's
        // version and the sentences of SentencesOfV070sUpdate, nothing else: no image, no other file of site/
        private const string V061PageSha256 = "df25d7212c27eed3f582b920e017fbc95ba44760551eb59adaeb2347ce853993";
        // site/index.html as v0.6.0's update made it and Pages run #5 deployed it (§GJ, §GK); the update for v0.6.1 changed the
        // page's version, the three sentences below and the site's copies of ss14, ss18 and ss21, nothing else (the update for
        // v0.6.0 changed the version and ss18; the update for v0.5.0 the version only)
        private const string V060PageSha256 = "62dd1170e2988b262b549b7ecc18fd66e816869abc04a7d4862a8f2687912616";
        // site/index.html as v0.5.0's update made it and Pages run #4 deployed it (§FZ, §GA; before it D170's, bacb4423…, §FN, §FO)
        private const string EarlierPageSha256 = "f279d0b1682149b3705c49d16d3e4b316e5430e646412aa319e07ec69d0fbf5d";
        // the page before §FZ's update, which named 0.4.0
        private const string V040PageSha256 = "bacb4423459155debebf7c09fff56b8c68a1a9a8ee48d87bc65f0f867f058607";
        // the site's copy of ss18 from §GJ to §HD: the README's recapture of §GH byte for byte; until §GJ phase 25's file (§FH)
        private const string Ss18 = "c376bcfcffa2bcda97e73ff0f38b227a0605e548ac1c0094331b0572de25ffc0";
        private const string Ss18Former = "6234c3454883734bf176df5b641ec5cb7374262d1a7459578be6c7babf31aa3b";
        // the screenshots the guides show as later recaptures than the site does: the site names only what is published (D87), so
        // a site's update takes them over and empties this list. From §IB to §IL ss21 waited (§IB's shows Pushover.yaml in the
        // settings' row); from §IL to §IT the site's copy was that file; since §IT ss21 waits again (it shows OpenClaw.yaml and
        // Webhook.yaml) for the site's update after v0.7.2's publication
        internal static readonly string[] WaitingForTheSite = { "ss21.png" };
        // the site's copy of ss21 from §HC to §IL: §HC's recapture, without Pushover.yaml, which Pages runs #6 and #7 served
        internal const string Ss21OfHC = "0d601bb30b48eae9d0baba2ca121039d7cd11c765305ad976ee224cf528122a5";
        internal const int Ss21OfHCBytes = 221_605;

        // the site's copies the update for v0.6.1 replaced by the README's recaptures of §HC: the files Pages run #5 served
        private static readonly Dictionary<string, string> FormerCopies = new()
        {
            ["ss14.png"] = "5f270ba7402f4660e33f8ee06e92797aa9a2091a021e82089a235ef8a683343d",
            ["ss18.png"] = Ss18,
            ["ss21.png"] = "555f7722cd7095257122b46905492c2817af621ff7b87332730c07ccd905d876",
        };
        // the three sentences the update for v0.6.1 changed, each as the page had it and as it has it: the Docker card names the
        // web UI's port and the Beam port to publish only to receive (D188); Beam's evidence says what was done in a container
        // (the release checks' receive and the receive by hand, as the published notes say it, without naming the server's
        // system, which the site never names); and the release checks sign in only in the container images, to receive by Beam
        internal static readonly (string Before, string After)[] SentencesOfTheUpdate =
        {
            (@"It monitors unattended, or runs the web UI with <code class=""nowrap"">--web</code>. Your settings stay in a folder you mount at <code>/config</code>, beside one for <code>/cache</code>, and only the ports you publish are reachable: no Beam port is published unless you publish it yourself.</p>",
             @"It monitors unattended, or runs the web UI with <code class=""nowrap"">--web</code> on port 8790. Your settings stay in a folder you mount at <code>/config</code>, beside one for <code>/cache</code>, and only the ports you publish are reachable: no Beam port is published unless you publish it yourself. To receive settings by Beam in the container, also publish its Beam port, normally 8791, and keep it on your home network.</p>"),
            ("Not tested: Beam on macOS with another computer, Campertron in a container on Windows, a container receiving through a published port, a router between two networks, or a VPN.",
             "In a container, the release checks receive through a published port on one computer, and by hand settings were received from another computer into a container on a Linux server. Not tested: Beam on macOS with another computer, Campertron in a container on Windows, a router between two networks, or a VPN."),
            ("check their answers and stop them; they don't sign in, search or send notifications there.",
             "check their answers and stop them; they don't search or send notifications there, and they sign in only in the container images, to receive by Beam."),
        };
        // what the update for v0.7.0 changed, each as the page had it and as it has it: the desktop app can run the web UI itself
        // (D195 to D198), so the two cards, the firewall note's program, the setup code's place, the two ways it listens and what
        // monitors only while it is open say both ways to run it; V070WebsiteTests reads them against the guides and the notes
        internal static readonly (string Before, string After)[] SentencesOfV070sUpdate =
        {
            ("and export, import or beam your settings. It follows your system's light or dark theme, or the one you choose.</p>",
             "and export, import or beam your settings. It can run the web UI too: under <strong>Settings &gt; System &gt; Web interface</strong>, select <strong>Start</strong>, and your default browser opens it. It follows your system's light or dark theme, or the one you choose.</p>"),
            (@"<p><code>CampertronConsole</code> with <code class=""nowrap"">--web</code> on a computer or server that stays on, used from a browser on your home network. You sign in",
             @"<p>Campertron in your browser. Start it from the desktop app: it shares the app's Monitoring, and closing the app stops it. Or run it on its own, without the desktop app: <code>CampertronConsole</code> with <code class=""nowrap"">--web</code> on a computer or server that stays on, used from your home network. You sign in"),
            ("The web UI runs inside <code>CampertronConsole.exe</code>, so it generally uses the console's answer when it is the same file in the same folder.</li>",
             "Started on its own, the web UI runs inside <code>CampertronConsole.exe</code>, so it generally uses the console's answer when it is the same file in the same folder; started from the desktop app, it uses <code>CampertronGUI.exe</code>'s.</li>"),
            ("The first start writes a one-time setup code to its output; you enter it in the browser and choose the password.</li>",
             "The first start gives you a one-time setup code, in its output or in the desktop app; you enter it in the browser and choose the password.</li>"),
            ("<li><strong>It listens on every network interface by default,</strong>",
             "<li><strong>Started from the desktop app, it listens on this computer only,</strong> unless you deliberately choose <strong>Local network</strong> and one address of this computer for that start.</li>\n          <li><strong>Started on its own, it listens on every network interface by default,</strong>"),
            ("<li>The desktop app and the interactive console monitor only while they are open. For monitoring around the clock, use the web UI, <code>",
             "<li>The desktop app and the interactive console monitor only while they are open, and the web UI the desktop app runs stops with it. For monitoring around the clock, use the web UI on its own, <code>"),
        };

        // what the update for v0.7.1 changed, each as the page had it and as it has it: Pushover and the Output Notifications
        // (D203 to D206), so the description and its preview, the notifications' card, where notifications go, the limitation in the
        // published notes' words and what not to post name them; V071WebsiteTests reads them against the README, the guides and the notes
        internal static readonly (string Before, string After)[] SentencesOfV071sUpdate =
        {
            ("and tells you by email or with ntfy. Free, open source", "and tells you by email, with ntfy or with Pushover. Free, open source"),
            ("the campgrounds and dates you choose and tells you by email or with ntfy.\">", "the campgrounds and dates you choose and tells you by email, with ntfy or with Pushover.\">"),
            ("<h3>Email and ntfy notifications</h3>", "<h3>Email, ntfy and Pushover notifications</h3>"),
            (@"as a push notification with <a href=""https://ntfy.sh"">ntfy</a>, or both. The interactive console",
             @"as a push notification with <a href=""https://ntfy.sh"">ntfy</a> or Pushover, or with several of them. Pushover needs your own application token and user key, and the Output <strong>Notifications</strong>, which sends through every provider you turned on with its own <strong>Enabled</strong> setting, and no other: nothing turns itself on. The interactive console"),
            ("through the email or ntfy server you choose, and keeps", "through the email or ntfy server you choose, or through Pushover if you set it up, and keeps"),
            ("<li>Email and ntfy are the only notifications, and the web UI has one password",
             "<li>Email, ntfy and Pushover are the only notifications, and the automated tests didn't use the real Pushover service. The web UI has one password"),
            ("passwords, tokens, ntfy topics,", "passwords, tokens, keys, ntfy topics,"),
        };

        // the page with one update undone: the version before in its places, and each changed sentence as it was
        private static string Undone(string Html, string Version, string Before_, (string Before, string After)[] Sentences)
        {
            string Earlier = Html.Replace("/releases/tag/v" + Version, "/releases/tag/v" + Before_).Replace("Campertron " + Version + "<", "Campertron " + Before_ + "<");
            foreach ((string Before, string After) in Sentences)
            {
                Assert.That(Regex.Matches(Earlier, Regex.Escape(After)).Count, Is.EqualTo(1), "the page has the sentence once: " + After);
                Earlier = Earlier.Replace(After, Before);
            }
            return Earlier;
        }

        // site/index.html as §HT made it and Pages run #7 deployed it, rebuilt from the present page: what §HT's and §HU's tests
        // read since §IL
        internal static string PageOfV070()
        {
            string Earlier = Undone(Page(), PublishedVersion, EarlierVersion, SentencesOfV071sUpdate);
            Assert.That(System.Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(Earlier))), Is.EqualTo(V070PageSha256),
                "the page differs from v0.7.0's only by its version and the sentences of v0.7.1's update");
            return Earlier;
        }

        // site/index.html as §HD made it and Pages run #6 deployed it, rebuilt from v0.7.0's page (until §IL from the present one):
        // what §HD's, §HE's and the v0.6.1 readiness's tests read since §HT
        internal static string PageOfV061()
        {
            string Earlier = Undone(PageOfV070(), EarlierVersion, V061Version, SentencesOfV070sUpdate);
            Assert.That(System.Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(Earlier))), Is.EqualTo(V061PageSha256),
                "the page differs from v0.6.1's only by its version and the sentences of v0.7.0's update");
            return Earlier;
        }

        private static readonly (string File, string Sha256)[] UnchangedFiles =
        {
            ("404.html", "297fe7523ffabc9dcb5eeda3fcd2b03805a56839f8af8fceb019c8255973073e"),
            ("apple-touch-icon.png", "f562911062b31d8e725b93979c76b008679fca957730a46c3886828f87dcd22b"),
            ("favicon.png", "170764b32db92c2d3927d79118c64295570bb4f0f2aa9602a3926fe5037d20ed"),
            ("img/icon.svg", "0aaeaebc4a5d75c88f114d6433fcf167c2ff1c47a8cbcf6de2f0c3a4a5609bdb"),
            ("img/logo.jpg", "60f58d6c67fd103c90c972972c3a89d9f24c35ff4f815147ca6eb058aa78f2dd"),
            // (the copies of the README's recaptures: ss14's and ss18's v0.6.1's update, §HD; ss21's v0.7.1's, §IL, before it §HD's)
            ("img/ss14.png", "7e33b07957a4e01eccf919224dcbdedf57ba792ae2516fcee311acbb5885097e"),
            ("img/ss17.png", "841a79e7cd20b8d8b922db027e9ba20efe593875b61111e09c591470549b3249"),
            ("img/ss18.png", "bf667aa16f7dfe7ab64a6bd328028582cfcfdee0262d3f15cfed9e23cd4b1317"),
            ("img/ss19.png", "3815777293877abb32cb924e08c96ae95ca331f9a9701c00551cd2463673ae9b"),
            ("img/ss21.png", "7b20ebc36997e3eb4e6b8fb7c43a85fa2fa17a1f1efbcc6c8251d50b9fb25bd3"),
            ("style.css", "0c295a897c26b75227059e1a781ca08b1d1659ecd281142b5d98087adf8af8d5"),
        };

        // the page without the two places D170 lets it name the release: the hero's current-release line and the download buttons
        private static string WithoutTheReleasesPlaces(string Html) =>
            Regex.Replace(Regex.Replace(Html, @"<p class=""release"">.*?</p>", " ", RegexOptions.Singleline),
                @"<a class=""button button-primary""[^>]*>.*?</a>", " ", RegexOptions.Singleline);

        // D170: the version only in the hero's current-release line and the download buttons, each leading to the release's own
        // page; the title, the metadata, the canonical address and the general copy name none; and the update for v0.7.1 changed
        // nothing but the version, seven sentences and the copy of ss21: the page is v0.7.0's with those replaced, that one v0.6.1's
        // with the version and six sentences replaced (the update for v0.7.0, whose six the test's name keeps) and that one v0.6.0's
        // with the version and three sentences replaced; every other file of site/ is the one deployed before, the README's
        // screenshots byte for byte among them
        [Test]
        public void TheSite_NamesTheVersionOnlyInItsCurrentReleaseLineAndDownloadButtons_AndTheUpdateChangedOnlySixSentences()
        {
            string Html = Page();
            Assert.That(Regex.Matches(Html, @"<p class=""release"">.*?</p>", RegexOptions.Singleline).Select(M => M.Value),
                Is.EqualTo(new[] { @"<p class=""release"">Current release: <a href=""" + Release + @""">Campertron " + PublishedVersion + "</a></p>" }), "the hero's one current-release line");
            Assert.That(Regex.Matches(Html, @"<a class=""button button-primary""[^>]*>.*?</a>", RegexOptions.Singleline).Select(M => M.Value).Distinct(),
                Is.EqualTo(new[] { @"<a class=""button button-primary"" href=""" + Release + @""">Download Campertron " + PublishedVersion + "</a>" }), "the download buttons");
            string Rest = WithoutTheReleasesPlaces(Html);
            Assert.That(VersionsIn(Readable(Rest)), Is.Empty, "no version in the title, the metadata, an alt text or the general copy");
            Assert.That(Regex.Matches(Html, @"<link\s[^>]*>").Select(M => M.Value).Where(L => Regex.IsMatch(L, @"\d+\.\d+\.\d+|/v\d")), Is.Empty, "the canonical address and the other links of the head name no version");
            // the one other link to the release's page is the download guide's "current release on GitHub", whose words name no version
            Assert.That(Links(Rest).Where(L => L.Href == Release).Select(L => L.Text), Is.EqualTo(new[] { "current release on GitHub" }));
            Assert.That(Links(Html).Where(L => L.Href == Releases).Select(L => L.Text), Is.EqualTo(new[] { "All releases" }), "All releases stays, to the Releases page");
            // the updates, undone one after the other, byte for byte: v0.7.1's and v0.7.0's (PageOfV070 and PageOfV061 check their
            // pages' hashes), then v0.6.1's, whose page is v0.6.0's with its version and three sentences replaced; and every other file as it was
            string Earlier = Undone(PageOfV061(), V061Version, V060Version, SentencesOfTheUpdate);
            Assert.That(System.Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(Earlier))).ToLowerInvariant(), Is.EqualTo(V060PageSha256),
                "v0.6.1's page differs from v0.6.0's only by its version and the three sentences");
            string[] Files = Directory.GetFiles(DocumentationTests.Repo("site"), "*", SearchOption.AllDirectories)
                .Select(F => Path.GetRelativePath(DocumentationTests.Repo("site"), F).Replace('\\', '/')).OrderBy(F => F, StringComparer.Ordinal).ToArray();
            Assert.That(Files, Is.EqualTo(UnchangedFiles.Select(F => F.File).Append("index.html").OrderBy(F => F, StringComparer.Ordinal)),
                "the site's files: none added or removed");
            // (from §GJ to §HC the site's ss18 was the README's docs/ss18.png byte for byte; from §HC to §HD the README's ss14, ss18
            // and ss21 were later recaptures and the site kept the files before them; since §HD the site's copies are the
            // README's again, and never the files Pages run #5 served)
            foreach ((string Shot, string Former) in FormerCopies)
            {
                byte[] Copy = File.ReadAllBytes(DocumentationTests.Repo("site", "img", Shot));
                Assert.That(Copy.SequenceEqual(File.ReadAllBytes(DocumentationTests.Repo("docs", Shot))), Is.EqualTo(!WaitingForTheSite.Contains(Shot)), "site/img/" + Shot + " is the README's recapture byte for byte");
                Assert.That(System.Convert.ToHexString(SHA256.HashData(Copy)).ToLowerInvariant(), Is.Not.EqualTo(Former).And.Not.EqualTo(Ss18Former).And.Not.EqualTo(Ss21OfHC), "site/img/" + Shot + " is not a former copy");
            }
            foreach ((string File_, string Sha256) in UnchangedFiles)
            {
                Assert.That(System.Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(DocumentationTests.Repo(("site/" + File_).Split('/'))))).ToLowerInvariant(), Is.EqualTo(Sha256),
                    "site/" + File_ + " is unchanged by the update");
            }
            // the checks see a version in the general copy, the title or a description, and a stale or moving download
            foreach (string Tampered in new[]
            {
                Html.Replace("<p class=\"lead\">", "<p class=\"lead\">Campertron " + PublishedVersion + ": "),
                Html.Replace("<title>Campertron:", "<title>Campertron " + PublishedVersion + ":"),
                Html.Replace("<meta name=\"description\" content=\"Campertron watches", "<meta name=\"description\" content=\"Campertron " + PublishedVersion + " watches"),
            })
            {
                Assert.That(VersionsIn(Readable(WithoutTheReleasesPlaces(Tampered))), Is.Not.Empty, "seen: a version outside its places");
            }
            string Moving = Html.Replace(@"href=""" + Release + @""">Download", @"href=""" + Repository + @"/releases/latest"">Download");
            Assert.That(Links(Moving).Select(L => L.Href).Where(H => H.Contains("/releases", StringComparison.Ordinal)).Distinct(), Is.Not.EquivalentTo(new[] { Release, Releases }),
                "seen: a download to the moving latest release");
        }

        // §FZ records PR #225's completion and the site's update before its merge: what the page named before and after, the
        // release's own page, All releases kept; it calls nothing of the deployment done (the merge starts it; the next record
        // says how it went), and claims no announcement and no Cloudflare, DNS, Pages setting or hosted setting changed
        [Test]
        public void TheSitesUpdateForV050_IsRecordedInFz_WithItsDeploymentOwedToTheNextRecord()
        {
            string Records = Read("docs", "ai-context", "history", "validation", "fv_v0.5.0.md");
            Match Record = Regex.Match(Records, @"\n### FZ\. [^\n]*\n(.*?)(?=\n### [A-Z]{2}\. |$)", RegexOptions.Singleline);
            Assert.That(Record.Success, Is.True, "the record §FZ exists");
            Assert.That(Read("docs", "ai-context", "history", "README.md"), Does.Contain("| §FZ, with the text moved from `../current-state.md` on 2026-12-07 UTC at its end"), "§FZ is indexed");
            string[] Lines = Record.Groups[1].Value.Split('\n');
            string Stated = string.Join("\n", Lines.Where(L => !L.StartsWith("| ", StringComparison.Ordinal) && !L.StartsWith("  >", StringComparison.Ordinal)));
            string Line(string Start) => Lines.Single(L => L.StartsWith(Start, StringComparison.Ordinal));
            // a paragraph: its first line and the lines after it up to the next empty one
            string Paragraph(string Start) => string.Join("\n", Lines.SkipWhile(L => !L.StartsWith(Start, StringComparison.Ordinal)).TakeWhile(L => L.Length > 0));
            Assert.That(Paragraph("**PR #225's completion** [V]"), Does.Contain("9bcf515844b2013c5ab451556887959b216806bb").And.Contain("59459130ccaba12d5a2fa706d8ed4b12224b85d2")
                .And.Contain("e59ec8c7c1111f306d9f079d70b16aac0bebe77b").And.Contain("91bb99eefcf23edd455461cd2436c8cfc81288fd").And.Contain("9031ba05f70bec737ec5596e103903be69cc5f34")
                .And.Contain("CI #523 (47720483181").And.Contain("CI #524 (47721558648"));
            Assert.That(Paragraph("**The site before** [V]"), Does.Contain("933bc45194066fc5179389c24e8b425bed2d5dfc").And.Contain(V040PageSha256).And.Contain("byte for byte"));
            Assert.That(Paragraph("**The site's update** [V]"), Does.Contain("f279d0b1682149b3705c49d16d3e4b316e5430e646412aa319e07ec69d0fbf5d").And.Contain("`https://github.com/ShaunAnthonyHathaway/Campertron/releases/tag/v0.5.0`")
                .And.Contain("\"All releases\"").And.Contain("never `/releases/latest`"));
            Assert.That(Line("**Owed**"), Does.Contain("Pages deployment").And.Contain("the next record (§GA)"));
            // nothing of the deployment is called done, nothing announced, and no Cloudflare, DNS, Pages or hosted setting changed
            (string Claim, string Pattern)[] Done =
            {
                ("a later Pages run", @"\bPages (run )?#([4-9]|\d{2,})\b"),
                ("the deployment done", @"\b(the|its|this) (site's |website's )?deployment\b[^.\n]*\b(passed|succeeded|completed|is done|was done|ran)\b"),
                ("the site deployed or verified", @"\b(site|website|campertron\.com|live site)\b[^.\n]*\b(was|is|has been) (deployed|redeployed|checked live)\b"),
                ("the live site serves the update", @"\b(live site|campertron\.com)\b[^.\n]*\b(serves|shows|names)\b[^.\n]*\b0\.5\.0\b"),
                ("an announcement", @"\b(was|were|is|has been) announced\b|\bannounced (the release|0\.5\.0|`v0\.5\.0`)|\bthe announcement (was|is) (made|done|published)\b"),
                ("Cloudflare or DNS changed", @"\b(Cloudflare|DNS|a DNS record|the DNS records)\b[^.\n]*\b(was|were|has been|have been) (changed|updated|modified|edited|added|removed)\b|\b(changed|updated|modified|edited) (the )?(Cloudflare|DNS)\b"),
                ("a hosted or Pages setting changed", @"\b(Pages' settings|the Pages settings|a hosted setting|the repository's settings)\b[^.\n]*\b(was|were|has been|have been) (changed|updated|modified)\b"),
            };
            List<string> Found = ClaimsOf(Stated, Done);
            Assert.That(Found, Is.Empty, "§FZ claims what did not happen before its merge:\n" + string.Join("\n", Found));
            foreach (string Sentence in new[] { "The site was deployed by Pages run #4.", "Campertron 0.5.0 was announced.", "The DNS records were changed in Cloudflare.", "Pages' settings were changed." })
            {
                Assert.That(ClaimsOf(Sentence, Done), Is.Not.Empty, "seen: " + Sentence);
            }
            Assert.That(ClaimsOf("No Cloudflare or DNS setting was changed, and nothing was announced.", Done), Is.Empty, "a denial is no claim");
            // the current state: since §GA the deployment is recorded (TheRecords_SayTheSitesDeploymentOnlyWhereItIsRecorded reads
            // §GA; since §GG in the list of the changes until v0.6.0's publication, which moved there); §FZ itself stays as it was
            // written before its merge, and no run after Pages run #4 is named; until §GJ the current state named v0.5.0 as the
            // site's (its line moved to §GJ)
            string Current = Read("docs", "ai-context", "current-state.md");
            Assert.That(PublicationTests.ChangesSince050(), Does.Contain("PR #226 (`2d65fec`, merged as `3aea8cd`); §FZ. Its merge deployed the site through `pages.yml` (Pages run #4), and the live site matched the merged tree (§GA)."));
            Assert.That(PublicationTests.MovedGJ("§Changes on `master` since `v0.6.0`: the merges line and the README and site line"), Does.Contain("`site/` still names `v0.5.0` (§FZ; Pages run #4, §GA)"));
            Assert.That(Current, Does.Not.Contain("`site/` still names `v0.5.0`"));
            Assert.That(Regex.IsMatch(Current, @"\bPages (run )?#([5-9]|\d{2,})\b"), Is.False, "no later Pages run named");
        }

        // §GJ records the site's update for the published v0.6.0 before its merge (PR #234's completion is §GI's, before it): the
        // published identities in full and the live site before it, every version reference of site/ classified, the page and
        // ss18 after it, All releases kept, the release's own page; it calls nothing of the deployment done (the merge starts it;
        // the next record says how it went), and claims no announcement, no Unraid work and no Cloudflare, DNS, Pages setting or
        // hosted setting changed
        [Test]
        public void TheSitesUpdateForV060_IsRecordedInGj_WithSs18SynchronizedAndItsDeploymentOwedToTheNextRecord()
        {
            string Records = Read("docs", "ai-context", "history", "validation", "gi_v0.6.0.md");
            Match Record = Regex.Match(Records, @"\n### GJ\. [^\n]*\n(.*?)(?=\n### [A-Z]{2}\. |$)", RegexOptions.Singleline);
            Assert.That(Record.Success, Is.True, "the record §GJ exists");
            Assert.That(Read("docs", "ai-context", "history", "README.md"), Does.Contain("| §GJ, with the text moved from `../current-state.md` and the rows moved from `../README.md` on 2026-12-09 UTC at its end"), "§GJ is indexed");
            string[] Lines = Record.Groups[1].Value.Split('\n');
            string Stated = string.Join("\n", Lines.Where(L => !L.StartsWith("| ", StringComparison.Ordinal) && !L.StartsWith("  >", StringComparison.Ordinal)));
            string Line(string Start) => Lines.Single(L => L.StartsWith(Start, StringComparison.Ordinal));
            string Paragraph(string Start) => string.Join("\n", Lines.SkipWhile(L => !L.StartsWith(Start, StringComparison.Ordinal)).TakeWhile(L => L.Length > 0));
            // the published identities read before it, in full: the tag, the release and its body, GHCR's index and its two images,
            // the last Pages run and deployment, and the merged PR #234 it started from
            Assert.That(Paragraph("**The starting state** [V]"), Does.Contain("`977474d17a5f20369d145517d90e351f92ff966f`").And.Contain("`6384b218df6708f349a3fbeb58f7e8acf59684bf`")
                .And.Contain("`477e8c68d062d8f23c0a0b8fc26c7d90f9695a85`").And.Contain("474459389").And.Contain("`ae86ecf48123bed66cd71b4d1f485e67fd7845cedb331bc152d363e54e4728cb`")
                .And.Contain("`sha256:5d5dcad211729a990763395a4be3d97fdff3de055fdc3cdf02de4da255e94b58`").And.Contain("`sha256:b2fe33009c22dc675e9a2a29439595bbeccc0a309426a33b10f74ab4230204fc`")
                .And.Contain("`sha256:0fc70d45547459998a01ebd45d7e99a723c99e2824dc0fded305b6ecb28fd420`").And.Contain("Pages run #4 (47730183420").And.Contain("deployment 8336209384")
                .And.Contain("`88a5246f8e75a212118271d313c64a20bbeaee71`").And.Contain("`ad166cf757c3ae0bcc35eddb53edb76d18d02284`"));
            Assert.That(Paragraph("**The site before** [V]"), Does.Contain("`a7126b5a20727cd74ff30b8ae842c0da4e84579d`").And.Contain("12 files").And.Contain(EarlierPageSha256)
                .And.Contain(Ss18Former).And.Contain("byte for byte"));
            // every version reference classified: the four places D170 allows, nothing historical, nothing else
            Assert.That(Paragraph("**The references to `v0.5.0`** [V]"), Does.Contain("Line 55").And.Contain("Line 57").And.Contain("Line 218").And.Contain("Line 221")
                .And.Contain("no immutable historical reference"));
            // (the page §GJ made, which Pages run #5 deployed; since §HD the page is v0.6.1's)
            Assert.That(Paragraph("**The site's update** [V]"), Does.Contain("`" + V060Release + "`").And.Contain("\"All releases\"").And.Contain("never `/releases/latest`")
                .And.Contain(V060PageSha256).And.Contain(Ss18).And.Contain("1574×1424").And.Contain("209,434 bytes").And.Contain("byte for byte"));
            Assert.That(Line("**Owed**"), Does.Contain("Pages deployment").And.Contain("the next record (§GK)").And.Contain("the Unraid Community Applications milestone (D184)"));
            // nothing of the deployment is called done, nothing announced, no Unraid work, and no Cloudflare, DNS, Pages or hosted
            // setting changed
            (string Claim, string Pattern)[] Done =
            {
                ("a later Pages run", @"\bPages (run )?#([5-9]|\d{2,})\b"),
                ("the deployment done", @"\b(the|its|this) (site's |website's )?deployment\b[^.\n]*\b(passed|succeeded|completed|is done|was done|ran)\b"),
                ("the site deployed or verified", @"\b(site|website|campertron\.com|live site)\b[^.\n]*\b(was|is|has been) (deployed|redeployed|checked live)\b"),
                ("the live site serves the update", @"\b(live site|campertron\.com)\b[^.\n]*\b(serves|shows|names)\b[^.\n]*\b(0\.6\.0|the recapture)\b"),
                ("an announcement", @"\b(was|were|is|has been) announced\b|\bannounced (the release|0\.6\.0|`v0\.6\.0`)|\bthe announcement (was|is) (made|done|published)\b"),
                ("Unraid work begun", @"\bUnraid\b[^.\n]*\b(was|is|has been) (begun|started|submitted)\b|\b(began|started|submitted) the Unraid\b"),
                ("Cloudflare or DNS changed", @"\b(Cloudflare|DNS|a DNS record|the DNS records)\b[^.\n]*\b(was|were|has been|have been) (changed|updated|modified|edited|added|removed|purged)\b|\b(changed|updated|modified|edited|purged) (the )?(Cloudflare|DNS)\b"),
                ("a hosted or Pages setting changed", @"\b(Pages' settings|the Pages settings|a hosted setting|the repository's settings)\b[^.\n]*\b(was|were|has been|have been) (changed|updated|modified)\b"),
            };
            List<string> Found = ClaimsOf(Stated, Done);
            Assert.That(Found, Is.Empty, "§GJ claims what did not happen before its merge:\n" + string.Join("\n", Found));
            foreach (string Sentence in new[] { "The site was deployed by Pages run #5.", "The live site serves 0.6.0.", "Campertron 0.6.0 was announced.", "The Unraid milestone was begun.",
                "The DNS records were changed in Cloudflare.", "Pages' settings were changed." })
            {
                Assert.That(ClaimsOf(Sentence, Done), Is.Not.Empty, "seen: " + Sentence);
            }
            Assert.That(ClaimsOf("No Cloudflare or DNS setting was changed, nothing was announced and the Unraid milestone is not begun.", Done), Is.Empty, "a denial is no claim");
            // the current state: the site's update made; until §GK its deployment was owed to the next record, since it the
            // deployment is that record's (TheRecords_SayTheSitesDeploymentOnlyWhereItIsRecorded reads it); no Pages run named
            string Current = Read("docs", "ai-context", "current-state.md");
            // (since §GO the account is one short sentence; the text it replaced is in §GO)
            // (from §HB until §HC the README and the site named v0.6.0 one release behind, their edits owed: G10, the merges up to §HA
            // the earlier ones; since §HC the README names v0.6.1 and the site still v0.6.0, its update owed, the merges up to §HB)
            Assert.That(PublicationTests.MovedHC("§Changes on `master` since `v0.6.1`: the merges, the README and the site"), Does.Contain("`site/` (§GJ; deployed and matched live, §GK) still name `v0.6.0` as the current release, one release behind since §HB").And.Contain("The earlier ones: §GF to §HA."));
            // (from §HC until §HD; since §HD the site names v0.6.1, its deployment owed to the record after §HD: V061WebsiteTests)
            Assert.That(PublicationTests.MovedHD("§Changes on `master` since `v0.6.1`: the merges, the README and the site"), Does.Contain("`site/` (§GJ; deployed and matched live, §GK) still names `v0.6.0` and keeps its former copies of `ss14`, `ss18` and `ss21`").And.Contain("The earlier ones: §GF to §HB."));
            Assert.That(PublicationTests.ChangesSinceV060UntilHB(), Does.Contain("`site/` (§GJ; deployed and matched live, §GK) name the published `v0.6.0` as the current release").And.Contain("The earlier ones: §GF to §GY."), "since §GX the merges recorded up to §GV are the earlier ones; since §GY up to §GW; since §GZ up to §GX; from §HA until §HB up to §GY");
            Assert.That(PublicationTests.MovedGZ("§Changes on `master` since `v0.6.0`: the line of PR #249 and the merges line"), Does.Contain("The earlier ones: §GF to §GW."), "from §GY until §GZ, up to §GW");
            Assert.That(PublicationTests.MovedGX("§Changes on `master` since `v0.6.0`: the line of PR #247 and the merges line"), Does.Contain("The earlier ones: §GF to §GU."), "from §GV until §GX, up to §GU");
            Assert.That(PublicationTests.MovedGV("§Changes on `master` since `v0.6.0`: the merges line"), Does.Contain("The earlier ones: §GF to §GS."), "from §GU until §GV, up to §GS");
            Assert.That(PublicationTests.MovedGU("§Changes on `master` since `v0.6.0`: the merges line"), Does.Contain("The earlier ones: §GF to §GR."), "from §GT until §GU, up to §GR");
            Assert.That(PublicationTests.MovedGT("§Changes on `master` since `v0.6.0`: the merges line"), Does.Contain("The earlier ones: §GF to §GQ."), "as the list said it from §GS until §GT");
            Assert.That(PublicationTests.MovedGR("§Changes on `master` since `v0.6.0`: the merges line"), Does.Contain("The earlier ones: §GF to §GO."), "as the list said it from §GQ until §GR");
            Assert.That(PublicationTests.MovedGQ("§Changes on `master` since `v0.6.0`: the merges line"), Does.Contain("The earlier ones: §GF to §GN."), "as the list said it from §GP until §GQ");
            // (until §GP the list named PR #235's merge and deployment record itself; §GP keeps that line)
            Assert.That(PublicationTests.MovedGP("§Changes on `master` since `v0.6.0`: the merges line"), Does.Contain("PR #235's, with its Pages deployment, in §GK;"));
            Assert.That(PublicationTests.MovedGO("§Changes on `master` since `v0.6.0`: README and site, and Website sync"), Does.Contain("Since §GJ `site/` names `v0.6.0` too"));
            Assert.That(Regex.IsMatch(Current, @"\bPages (run )?#([5-9]|\d{2,})\b"), Is.False, "no later Pages run named");
            Assert.That(Regex.IsMatch(Current, @"PR #235's?[^.;\n]*\bowed\b"), Is.False, "PR #235's deployment is no longer owed");
            Assert.That(PublicationTests.MovedGL("§Changes on `master` since `v0.6.0`: the merges line and the README and site line"), Does.Contain("PR #235's, with its Pages deployment, is owed to the next record."));
            // the text it moved: every block is the text it says, with its bytes, hash and lines
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record.Groups[1].Value), Is.EqualTo(12), "§GJ moved ten blocks of the current state and two rows of the router");
        }

        // ---- the interfaces and the features ----

        // each interface's card: its heading, the facts it must give and its guide
        private static readonly (string Heading, string Guide, string[] Facts)[] Interfaces =
        {
            ("Interactive console", "docs/console.md", new[] { @"\bCampertronConsole\b", @"\bin a terminal\b", @"\bnumbered\b", @"\bUp and Down arrows\b", @"\bSettings\b", @"\bSearches\b",
                @"\bResults\b", @"\bMonitoring\b", @"\bGuided setup\b", @"\bExport and Import\b", @"\bBeam\b" }),
            ("Desktop app", "docs/desktop.md", new[] { @"\bCampertronGUI\b", @"\bWindows, macOS and Linux\b", @"\bSearches, Results, Monitoring, Settings and Campgrounds\b",
                @"\bguided setup\b", @"\bMonitoring while the window is open\b", @"\bexport, import or beam\b",
                @"\bIt can run the web UI too: under Settings > System > Web interface, select Start, and your default browser opens it\." }),
            // (since §HT both ways to run it: from the desktop app, and on its own without it)
            ("Web UI", "docs/web-ui.md", new[] { @"\bStart it from the desktop app: it shares the app's Monitoring, and closing the app stops it\.", @"\bOr run it on its own, without the desktop app: CampertronConsole with --web on a computer or server that stays on\b", @"\bpassword\b", @"\bsettings and searches\b", @"\bresults\b", @"\bMonitoring\b",
                @"\bguided setup\b", @"\bexport, import or beam\b", @"\bwhere it listens\b" }),
            // (since §HD, v0.6.1's container Beam receive: the web UI's port 8790, and the Beam port, normally 8791, published only
            // to receive and kept on the home network)
            ("Docker", "docs/docker.md", new[] { @"ghcr\.io/shaunanthonyhathaway/campertronconsole\b", @"--web on port 8790\b", @"/config\b", @"\bonly the ports you publish\b",
                @"\bno Beam port is published unless you publish it yourself\b", @"\bTo receive settings by Beam in the container, also publish its Beam port, normally 8791, and keep it on your home network\.",
                @"(?s)\A(?!.*\bforward)" }),
        };

        [Test]
        public void TheSite_DescribesTheInteractiveConsoleTheDesktopAppTheWebUIAndDocker()
        {
            string Section_ = Section(Page(), "interfaces");
            var Cards = Regex.Matches(Section_, @"<div class=""card"">(.*?)</div>", RegexOptions.Singleline)
                .Select(M => (Heading: Visible(Regex.Match(M.Groups[1].Value, "<h3>(.*?)</h3>").Groups[1].Value), Html: M.Groups[1].Value)).ToList();
            Assert.That(Cards.Select(C => C.Heading), Is.EqualTo(Interfaces.Select(I => I.Heading)), "one card for each interface, in this order");
            foreach ((string Heading, string Guide, string[] Facts) in Interfaces)
            {
                string Card = Cards.Single(C => C.Heading == Heading).Html;
                Says(Visible(Card), "the card " + Heading, Facts);
                Assert.That(Links(Card).Select(L => L.Href), Does.Contain(Documents + Guide), Heading + " links its guide");
            }
            Says(Visible(Page()), "the hero", @"\bin a terminal, as a desktop app, in your browser or as a Docker container\b");
        }

        [Test]
        public void TheSite_SaysConsecutiveStaysInTheProductsWords()
        {
            string Features = Visible(Section(Page(), "features"));
            Says(Features, "What it does", @"\bconsecutive stay\b", @"\beven when different campsites cover different nights\b", Regex.Escape(StayWording.MayChange.TrimEnd('.')),
                Regex.Escape(StayWording.OneCampsite), @"\bcampsites open on each night\b", @"\bonly stays where one campsite is open every night\b");
            // never a stay across campsites said to keep one campsite, nor one campsite said to be the default
            (string Claim, string Pattern)[] NotSo = FalseClaims("a stay at the same campsite where moving is allowed").Concat(new[]
            {
                ("a consecutive stay only at one campsite", @"\bconsecutive stays?\b[^.]*\b(only|always) (when|where|at|with|if) (one|a single|the same) campsite\b"),
                ("one campsite by default", @"\b(one|a single) campsite\b[^.]*\bby default\b"),
            }).ToArray();
            List<string> Found = ClaimsOf(Readable(Page()), NotSo);
            Assert.That(Found, Is.Empty, string.Join("\n", Found));
            Assert.That(ClaimsOf("Campertron finds a consecutive stay only when one campsite covers every night.", NotSo), Is.Not.Empty, "the check sees the claim");
        }

        // ---- Beam ----

        [Test]
        public void TheSite_DescribesBeamAsItIs()
        {
            string Beam = Visible(Section(Page(), "beam"));
            Says(Beam, "Beam", @"\bdirect, one-time transfer\b", @"\bno cloud service\b", @"\bno account\b", @"\bno relay server\b", @"\blistens only when you start it\b",
                @"\bshort-lived, one-use pairing code\b", @"\bstops listening after one transfer\b", @"\bsender only delivers\b", @"\btold only that the receiver has the settings\b",
                @"\bsees a preview and chooses Apply there\b", @"\bsender can't make another computer import\b", @"\bnever looks for other computers\b",
                @"\bnever changes a firewall or router\b", @"\bisn't carried by a reverse proxy\b", @"\bpublishes no container port by itself\b");
            (string Claim, string Pattern)[] NotSo = FalseClaims("Beam finds receivers", "a sender applies", "a reverse proxy carries Beam", "a firewall or router is set up by Campertron",
                "Beam's port is published by itself", "a relay or cloud service carries Beam", "Beam on one computer only").Concat(new[]
            {
                ("Beam only on this computer", @"\bBeam\b[^.]*\b(only|just) (on|within|between programs on) (this|one|the same) computer\b"),
                ("a container publishes Beam's port", @"\b(container|image)\b[^.]*\bpublish(es)?\b[^.]*\bBeam\b[^.]*\b(automatically|by itself|by default)\b"),
            }).ToArray();
            List<string> Found = ClaimsOf(Readable(Page()), NotSo);
            Assert.That(Found, Is.Empty, string.Join("\n", Found));
            foreach (string Sentence in new[] { "Beam finds other Campertrons on your network.", "The sender applies the settings at the receiver.", "Beam was tested only on one computer.",
                "The container publishes Beam's port automatically." })
            {
                Assert.That(ClaimsOf(Sentence, NotSo), Is.Not.Empty, "seen: " + Sentence);
            }
        }

        [Test]
        public void TheSite_GivesBeamsEvidenceBetweenLinuxAndWindows_AndWhatWasNotTested()
        {
            string Beam = Visible(Section(Page(), "beam"));
            List<string> Sentences = DocumentationTests.Sentences(Beam).ToList();
            string Tested = Sentences.Single(S => S.StartsWith("Beam was tested between", StringComparison.Ordinal));
            Says(Tested, "the evidence", @"\ba Linux computer and a Windows computer\b", @"\bin both directions\b",
                @"\bevery pairing of the interactive console, the desktop app and the web UI as sender and receiver\b");
            string NotTested = Sentences.Single(S => S.StartsWith("Not tested:", StringComparison.Ordinal));
            Says(NotTested, "what was not tested", @"\bmacOS\b", @"\bcontainer on Windows\b", @"\brouter\b", @"\bVPN\b");
            // since §HD (v0.6.1) a container's receive through a published port is no longer untested: the release checks run it on
            // one computer, and by hand settings were received from another computer into a container (on an Unraid server, the
            // published notes say; the site names the server's system only as Linux, because it never names Unraid). Nothing
            // says a send from a container was tried.
            Assert.That(NotTested, Does.Not.Contain("published port").And.Not.Contain("receiving"), "a container's receive is no longer untested");
            string Container = Sentences.Single(S => S.StartsWith("In a container,", StringComparison.Ordinal));
            Assert.That(Container, Is.EqualTo("In a container, the release checks receive through a published port on one computer, and by hand settings were received from another computer into a container on a Linux server."));
            Assert.That(Read(".github", "release-notes", "v0.6.1.md"), Does.Contain("received settings by Beam from another computer into a test container on an Unraid server"), "the published notes' evidence, which the sentence follows");
            const string SendTried = @"\b(?:send(?:ing|s)?|sent)\b[^.\n]{0,60}?\bfrom (?:a|the|inside a|inside the) container\b[^.\n]*\b(?:tested|tried|worked)\b|\b(?:tested|tried)\b[^.\n]*\b(?:send(?:ing|s)?|sent)\b[^.\n]{0,60}?\bfrom (?:a|the|inside a|inside the) container\b";
            Assert.That(Regex.Matches(Readable(Page()), SendTried, Loose).Select(M => M.Value), Is.Empty, "no send from a container is claimed tried");
            Assert.That(Regex.IsMatch("Sending settings from a container was tested by hand too.", SendTried, Loose), Is.True, "the check sees the claim");
            Says(Beam, "the fallback", @"\bExport and Import always work as the fallback\b");
            // macOS's limit is said where the platforms are, too
            Says(Visible(Section(Page(), "platforms")), "the platforms", @"\bOn macOS only those release checks ran\b", @"\bno screen reader\b");
            (string Claim, string Pattern)[] NotSo = FalseClaims("Beam tested on macOS", "Beam tested with a container").Concat(PublicationTests.Unearned.Where(U => U.Claim.Contains("macOS"))).ToArray();
            List<string> Found = ClaimsOf(Readable(Page()), NotSo);
            Assert.That(Found, Is.Empty, string.Join("\n", Found));
            foreach (string Sentence in new[] { "Beam was tested by hand on macOS.", "Beam was also tested with Campertron in a container on Windows." })
            {
                Assert.That(ClaimsOf(Sentence, NotSo), Is.Not.Empty, "seen: " + Sentence);
            }
        }

        [Test]
        public void TheSite_HasTheReceivingComputersFirewallNote_AndNeverAdvisesTurningAFirewallOff()
        {
            string Html = Section(Page(), "beam");
            Says(Visible(Html), "the firewall note", @"\ballow inbound TCP connections on the port its receiver shows, normally 8791\b", @"\bWindows may show its firewall question\b",
                @"\bCampertronGUI\.exe\b", @"\bCampertronConsole\.exe\b", @"\bStarted on its own, the web UI runs inside CampertronConsole\.exe\b", @"; started from the desktop app, it uses CampertronGUI\.exe's\.", @"\bOn Linux, a firewall may need a temporary rule\b",
                @"\bRemove it after the transfer\b", @"\bonly on a trusted private network\b", @"\bdon't turn a firewall off\b", @"\bCampertron never changes your firewall settings\b");
            Assert.That(Links(Html).Select(L => L.Href), Does.Contain(Documents + "docs/transfer.md#firewalls").And.Contain(Documents + "docs/transfer.md#if-beam-cant-connect"),
                "the details are in the transfer guide, not on the page");
            // the shared pattern, and the firewall named before "off" ("turn the firewall off"), which it does not see
            (string Claim, string Pattern)[] NotSo = FalseClaims("a firewall to be turned off").Append(("a firewall to be turned off, its name first", @"\bturn(ing)? (the|a|your|its|their|each) (\w+ )?firewall( \w+)? off\b")).ToArray();
            List<string> Found = ClaimsOf(Readable(Page()), NotSo);
            // a sentence with a denial elsewhere ("If Beam can't connect, turn the firewall off") still advises it: here a denial
            // excuses the advice only when it governs it, within the few words before it (control WS14)
            Found.AddRange(TurnedOff(Readable(Page())));
            Assert.That(Found, Is.Empty, string.Join("\n", Found));
            Assert.That(ClaimsOf("To use Beam, turn the firewall off on the receiving computer.", NotSo), Is.Not.Empty);
            Assert.That(TurnedOff("If Beam still can't connect, turn the firewall off on the receiving computer."), Is.Not.Empty, "a denial elsewhere excuses nothing");
            Assert.That(TurnedOff("Allow Beam only on a trusted private network, and don't turn a firewall off for it."), Is.Empty, "a governing denial excuses it");
            // no command lines on the landing page: the guide has them
            Assert.That(Regex.Matches(Page(), @"New-NetFirewallRule|\bufw\b|firewall-cmd|netsh", Loose).Select(M => M.Value), Is.Empty);
        }

        // advice to turn a firewall off, unless "don't", "do not", "never", "not" or "no need to" comes within the few words before it
        private static List<string> TurnedOff(string Text)
        {
            const string Advice = @"\b(turn(ing)? (it |the |a |your |its |their |each )?(\w+ )?firewall( \w+)? off|turn(ing)? off (the |a |your )?(\w+ )?firewall|disabl(e|ing) (the |a |your )?(\w+ )?firewall|switch(ing)? (it |the |a |your )?(\w+ )?firewall( \w+)? off|stop(ping)? (the |a |your )?(\w+ )?firewall)\b";
            return Regex.Matches(Text, Advice, Loose)
                .Where(M => !Regex.IsMatch(Text.Substring(Math.Max(0, M.Index - 30), Math.Min(30, M.Index)), @"\b(don't|do not|never|not|no need to)\b[^.!?]*$", Loose))
                .Select(M => "advice to turn a firewall off: " + M.Value).ToList();
        }

        // ---- the web UI on a network ----

        [Test]
        public void TheSite_DescribesTheWebUIsSignInListeningAndHttpAsTheProductHasThem()
        {
            string Html = Section(Page(), "security");
            Says(Visible(Html), "the web UI's facts", @"\basks for a password by default\b", @"\bone-time setup code, in its output or in the desktop app\b", @"\bStarted on its own, it listens on every network interface by default\b",
                @"\bStarted from the desktop app, it listens on this computer only, unless you deliberately choose Local network and one address of this computer for that start\.",
                @"--listen 127\.0\.0\.1 to keep it to this computer\b", @"\bplain HTTP\b", @"\bpassword doesn't encrypt the connection\b", @"\bdon't open it to the Internet\b",
                @"\breverse proxy that you run and set up yourself\b", @"\bdoesn't set up HTTPS, certificates, routers, firewalls or reverse proxies\b");
            Assert.That(Links(Html).Select(L => L.Href), Does.Contain(Documents + "docs/web-ui.md#keep-it-safe-on-your-network").And.Contain(Documents + "docs/security.md"));
            // the default the product has: web mode listens on every interface unless --listen says otherwise
            Assert.That(Read("docs", "web-ui.md"), Does.Contain("By default it listens on port 8790 on **every network interface**"));
            (string Claim, string Pattern)[] NotSo = FalseClaims("Campertron serves HTTPS itself").Concat(new[]
            {
                ("the web UI reaches the Internet by itself", @"\b(automatically|by itself|by default)\b[^.]*\b(on|to|from) the Internet\b|\bInternet\b[^.]*\b(automatically|by itself)\b"),
                ("the web UI is safe on the Internet", @"\bsafe (to (open|expose)|on) (to )?the Internet\b"),
                ("the web UI listens on this computer only by default", @"\b(this computer|localhost|loopback) only by default\b|\bby default\b[^.]*\b(only (on )?this computer|(this computer|localhost|loopback) only)\b"),
            }).ToArray();
            List<string> Found = ClaimsOf(Readable(Page()), NotSo);
            Assert.That(Found, Is.Empty, string.Join("\n", Found));
            Assert.That(ClaimsOf("By default the web UI listens on this computer only.", NotSo), Is.Not.Empty);
        }

        // ---- what the site never claims ----

        [Test]
        public void TheSite_ClaimsNoSignatureNotarizationUnraidAvailabilityAnnouncementAutomaticUpdateOrInstaller()
        {
            (string Claim, string Pattern)[] NotSo = PublicationTests.Unearned.Where(U => !U.Claim.Contains("macOS"))
                .Concat(FalseClaims("an Unraid Community Applications template")).Concat(new[]
            {
                ("Unraid", @"\bUnraid\b"),
                ("an announcement", @"\b(introducing|now available|just released|announc\w*|new release|new version|what's new|launch(ed|es)?|out now)\b"),
                ("an automatic update", @"\bupdates? (itself )?automatically\b|\bauto-?updat\w*|\bautomatic(ally)? updat\w*"),
                ("an installer", @"\binstall(er|ers)\b|\bsetup wizard\b"),
            }).ToArray();
            foreach ((string Name, string Html) in Pages())
            {
                List<string> Found = ClaimsOf(Readable(Html), NotSo);
                Assert.That(Found, Is.Empty, Name + ":\n" + string.Join("\n", Found));
            }
            // the limits are said
            Says(Visible(Section(Page(), "platforms")), "the limitations", @"\bprograms aren't code-signed\b", @"\bmacOS programs aren't notarized\b", @"\bthere are no installers\b",
                @"\bCampertron doesn't update itself\b");
            foreach (string Sentence in new[] { "The programs are code-signed and notarized.", "Campertron is available in Unraid's Community Applications.",
                "Introducing Campertron, now available!", "Campertron updates itself automatically.", "Use the installer for Windows." })
            {
                Assert.That(ClaimsOf(Sentence, NotSo), Is.Not.Empty, "seen: " + Sentence);
            }
        }

        [Test]
        public void TheSite_GivesNoUpgradeOrRollbackGuidance()
        {
            // the pre-1.0 documentation rule (D168): the site describes the current product; it has no file-format warning to keep
            foreach ((string Name, string Html) in Pages())
            {
                List<string> Found = Regex.Matches(Readable(Html), @"\bupgrad\w*|\bdowngrad\w*|\broll(ing|ed)? ?back\b|\bgo(ing)? back to\b|\bmigrat\w*|\b(earlier|older|previous) (versions?|releases?)\b", Loose)
                    .Select(M => M.Value).ToList();
                Assert.That(Found, Is.Empty, Name + ": " + string.Join(", ", Found));
            }
        }

        // ---- the screenshots and the links ----

        private static (int Width, int Height, List<string> Chunks) PngInfo(byte[] Bytes)
        {
            Assert.That(Bytes.Take(8), Is.EqualTo(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }), "a PNG");
            var Chunks = new List<string>();
            for (int At = 8; At + 8 <= Bytes.Length;)
            {
                int Length = (Bytes[At] << 24) | (Bytes[At + 1] << 16) | (Bytes[At + 2] << 8) | Bytes[At + 3];
                Chunks.Add(System.Text.Encoding.ASCII.GetString(Bytes, At + 4, 4));
                At += 12 + Length;
            }
            int Big(int At) => (Bytes[At] << 24) | (Bytes[At + 1] << 16) | (Bytes[At + 2] << 8) | Bytes[At + 3];
            return (Big(16), Big(20), Chunks);
        }

        [Test]
        public void TheSite_ShowsTheReadmesCurrentScreenshots_ByteForByte_WithTheirSizesAndDescriptions()
        {
            string Html = Page();
            var Images = Regex.Matches(Html, @"<img\s([^>]*)>").Select(M => M.Groups[1].Value).ToList();
            var Shots = Images.Select(A => (Src: Regex.Match(A, @"src=""img/(ss\d+\.png)""").Groups[1].Value, Attributes: A)).Where(S => S.Src.Length > 0).ToList();
            Assert.That(Shots.Select(S => S.Src), Is.EquivalentTo(Screenshots), "the page shows the README's current screenshots");
            string Folder = DocumentationTests.Repo("site", "img");
            Assert.That(Directory.GetFiles(Folder, "ss*.png").Select(Path.GetFileName), Is.EquivalentTo(Screenshots), "site/img holds exactly those screenshots");
            foreach (string Removed in RemovedScreenshots)
            {
                Assert.That(Html, Does.Not.Contain("img/" + Removed), Removed + " (0.3.0's) is not shown");
            }
            foreach ((string Src, string Attributes) in Shots)
            {
                byte[] Copy = File.ReadAllBytes(Path.Join(Folder, Src));
                // (from the README's edits, §GH, to the site's update, §GJ, the site kept phase 25's ss18 while the README's was
                // the recapture; from §GJ to §HC every copy was the README's; from §HC to the site's update for 0.6.1, §HD, the site
                // kept the files of ss14, ss18 and ss21 the README showed before; since §HD every copy is the README's again; since
                // §IB the site waits for v0.7.1's publication with ss21)
                Assert.That(Copy.SequenceEqual(File.ReadAllBytes(DocumentationTests.Repo("docs", Src))), Is.EqualTo(!WaitingForTheSite.Contains(Src)), Src + " is the README's file byte for byte");
                (int Width, int Height, List<string> Chunks) = PngInfo(Copy);
                Assert.That(Chunks.Distinct(), Is.EquivalentTo(new[] { "IHDR", "IDAT", "IEND" }), Src + " carries no metadata");
                Assert.That(Regex.Match(Attributes, @"width=""(\d+)""").Groups[1].Value, Is.EqualTo(Width.ToString()), Src + "'s width");
                Assert.That(Regex.Match(Attributes, @"height=""(\d+)""").Groups[1].Value, Is.EqualTo(Height.ToString()), Src + "'s height");
                string Alt = WebUtility.HtmlDecode(Regex.Match(Attributes, @"alt=""([^""]*)""").Groups[1].Value);
                Assert.That(Alt.Length, Is.GreaterThan(80), Src + " has a description that says what it shows");
            }
            // a result shown is example data, and says so
            string ResultsAlt = Shots.Single(S => S.Src == "ss19.png").Attributes;
            Assert.That(ResultsAlt, Does.Contain("example data").And.Contain(StayWording.MayChange.TrimEnd('.')));
            Assert.That(Visible(Section(Html, "screenshots")), Does.Contain("example data"));
            // every image has a description (empty only beside the name it repeats), a width and a height
            foreach (string Attributes in Images)
            {
                Assert.That(Attributes, Does.Match(@"\balt=""").And.Match(@"\bwidth=""\d+""").And.Match(@"\bheight=""\d+"""), Attributes);
            }
        }

        [Test]
        public void EveryLinkOfTheSite_LeadsSomewhereApproved()
        {
            var Found = new List<string>();
            var Repository_ = new[] { Repository, Repository + "/issues", Release, Releases };
            foreach ((string Name, string Html) in Pages())
            {
                var Ids = AttributeValues(Html, "id").ToHashSet();
                var Targets = Links(Html).Select(L => L.Href).Concat(Regex.Matches(Html, @"<(?:img|link)\s[^>]*(?:src|href)=""([^""]+)""").Select(M => M.Groups[1].Value)).ToList();
                foreach (string Target in Targets)
                {
                    if (Target.StartsWith('#'))
                    {
                        if (!Ids.Contains(Target[1..])) { Found.Add(Name + ": no element " + Target); }
                    }
                    else if (Target.StartsWith("https://", StringComparison.Ordinal))
                    {
                        if (Target.StartsWith(Documents, StringComparison.Ordinal))
                        {
                            string[] Parts = Target[Documents.Length..].Split('#', 2);
                            string File_ = DocumentationTests.Repo(Parts[0].Split('/'));
                            if (!File.Exists(File_)) { Found.Add(Name + ": a link to a file the repository does not have: " + Target); }
                            else if (Parts.Length == 2 && !DocumentationTests.Anchors(File_).Contains(Parts[1])) { Found.Add(Name + ": a link to a heading " + Parts[0] + " does not have: " + Target); }
                        }
                        else if (!Repository_.Contains(Target) && Target != "https://ntfy.sh" && Target != Site_)
                        {
                            Found.Add(Name + ": a link outside the approved stable targets: " + Target);
                        }
                    }
                    else if (Regex.IsMatch(Target, "^[a-z]+:", RegexOptions.IgnoreCase))
                    {
                        Found.Add(Name + ": a link that is not https: " + Target);
                    }
                    else
                    {
                        // index.html's own files are relative; 404.html's start at the site's root (it is served for any address)
                        string Local = Target.Split('#')[0].TrimStart('/');
                        if (Local.Length > 0 && !File.Exists(DocumentationTests.Repo(new[] { "site" }.Concat(Local.Split('/')).ToArray()))) { Found.Add(Name + ": a file the site does not have: " + Target); }
                        if (Name.EndsWith("index.html", StringComparison.Ordinal) && Target.StartsWith('/')) { Found.Add(Name + ": not relative: " + Target); }
                    }
                }
            }
            Assert.That(Found, Is.Empty, string.Join("\n", Found));
            // the guides the site leads to
            List<string> Hrefs = Links(Page()).Select(L => L.Href).ToList();
            foreach (string Guide in new[] { "README.md", "docs/getting-started.md", "docs/searches.md", "docs/notifications.md", "docs/console.md", "docs/desktop.md",
                "docs/web-ui.md", "docs/docker.md", "docs/transfer.md", "docs/platforms.md", "docs/security.md", "docs/troubleshooting.md", "LICENSE" })
            {
                Assert.That(Hrefs, Does.Contain(Documents + Guide), "the site links " + Guide);
            }
        }

        // ---- what never appears ----

        [Test]
        public void TheSite_NamesNoPrivateAddressPairingCodePersonsFolderSecretOrInternalName()
        {
            var Found = new List<string>();
            string Folder = DocumentationTests.Repo("site");
            foreach (string File_ in Directory.GetFiles(Folder, "*", SearchOption.AllDirectories).Where(F => Regex.IsMatch(F, @"\.(html|css|svg|txt|xml|json)$")))
            {
                string Name = Path.GetRelativePath(DocumentationTests.RepositoryRoot(), File_).Replace('\\', '/');
                string Text = File.ReadAllText(File_);
                Found.AddRange(Regex.Matches(Text, @"\b(10\.\d{1,3}\.\d{1,3}\.\d{1,3}|192\.168\.\d{1,3}\.\d{1,3}|172\.(1[6-9]|2\d|3[01])\.\d{1,3}\.\d{1,3}|169\.254\.\d{1,3}\.\d{1,3})\b|\bf[cd][0-9a-f]{2}:[0-9a-f:]+|\bfe80:[0-9a-f:]*", RegexOptions.IgnoreCase)
                    .Select(M => Name + ": a private address: " + M.Value));
                Found.AddRange(Regex.Matches(Text, @"/home/[A-Za-z0-9_.-]+|/Users/[A-Za-z0-9_.-]+|[A-Z]:\\Users\\|\.local/share/Campertron|CampertronConfig/|/tmp/|scratch")
                    .Select(M => Name + ": a person's or a machine's folder: " + M.Value));
                Found.AddRange(Regex.Matches(Text, @"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}").Select(M => Name + ": an email address: " + M.Value));
                Found.AddRange(Regex.Matches(Text, @"\b(ghp|gho|ghs|github_pat)_[A-Za-z0-9_]{10,}|\bBearer [A-Za-z0-9._-]{10,}|-----BEGIN|\btk_[A-Za-z0-9]{8,}|\b(password|passphrase|token|topic)\s*[:=]\s*[""']?[A-Za-z0-9!@#$%^&*-]{8,}", RegexOptions.IgnoreCase)
                    .Select(M => Name + ": what looks like a secret: " + M.Value));
                if (File_.EndsWith(".html", StringComparison.Ordinal))
                {
                    string Readable_ = Readable(Text);
                    Found.AddRange(Regex.Matches(Readable_, @"\b[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{4}\b|\b(?=[A-Z0-9]*\d)(?=[A-Z0-9]*[A-Z])[A-Z0-9]{12}\b")
                        .Select(M => Name + ": what looks like a pairing or setup code: " + M.Value));
                    Found.AddRange(Regex.Matches(Readable_, @"\bD\d{2,3}\b|\bTD-\d+\b|\bPR ?#\d+|§|\bphase \d+|\bER-\d+\b|\b(CI|Pages|Release) (run )?#\d+|\b(RL|PA|SF|PX|DC|PB|WS|RD|CT|MX|PT|EC|HG|SA|SV|MB|CN|LE|DS|RV|RF|CV)-?\d{1,2}[a-z]?\b|\bV050\b|\bai-context\b|\bvalidation record\b|\bdry run\b|\bcandidate\b|\bevidence folder\b|\bstash\b", RegexOptions.IgnoreCase)
                        .Select(M => Name + ": an internal name: " + M.Value));
                }
            }
            Assert.That(Found, Is.Empty, string.Join("\n", Found));
        }

        // ---- the page's own rules (D87, maintainer-procedures.md §The landing page) ----

        [Test]
        public void TheSite_KeepsItsRules_NoScriptOnePolicyOneHeadingAndHonestMetadata()
        {
            const string Policy = @"<meta http-equiv=""Content-Security-Policy"" content=""default-src 'none'; img-src 'self'; style-src 'self'; base-uri 'none'; form-action 'none'"">";
            foreach ((string Name, string Html) in Pages())
            {
                Assert.That(Html, Does.StartWith("<!doctype html>\n<html lang=\"en\">"), Name);
                Assert.That(Html, Does.Contain(Policy).And.Contain(@"<meta name=""viewport""").And.Contain(@"<meta charset=""utf-8"">"), Name + ": the policy, viewport and charset");
                Assert.That(Regex.Matches(Html, @"<(script|iframe|frame|object|embed|form|video|audio)\b|\sstyle=""|\son[a-z]+=""|javascript:|@import|<base\b", Loose).Select(M => M.Value), Is.Empty,
                    Name + ": no script, frame, form, media, inline style or handler");
                List<int> Levels = Regex.Matches(Html, @"<h([1-6])\b").Select(M => int.Parse(M.Groups[1].Value)).ToList();
                Assert.That(Levels.Count(L => L == 1), Is.EqualTo(1), Name + ": one h1");
                for (int I = 1; I < Levels.Count; I++)
                {
                    Assert.That(Levels[I], Is.LessThanOrEqualTo(Levels[I - 1] + 1), Name + ": no heading level skipped");
                }
                List<string> Ids = AttributeValues(Html, "id");
                Assert.That(Ids, Is.Unique, Name + ": unique ids");
                Assert.That(Visible(Html), Does.Contain("Campertron is not affiliated with or endorsed by Recreation.gov."), Name + ": the non-affiliation");
            }
            string Page_ = Page();
            Assert.That(Regex.Match(Page_, @"<body>\s*<a class=""skip-link"" href=""#main"">").Success, Is.True, "the first thing a keyboard reaches is the skip link to main");
            Assert.That(Page_, Does.Contain(@"<main id=""main"" tabindex=""-1"">"));
            Assert.That(Visible(Page_), Does.Contain("This page uses no cookies, no tracking and no ads."));
            // the metadata: the site's own address, its own image, the title in the preview, the two themes; no structured data
            // (it would be a script element, which the page never has)
            var Meta = Metas(Page_).ToDictionary(M => M.Key + (M.Key == "theme-color" ? "#" + M.Content : ""), M => M.Content);
            Assert.That(Page_, Does.Contain(@"<link rel=""canonical"" href=""" + Site_ + @""">"));
            Assert.That(Meta["og:url"], Is.EqualTo(Site_));
            Assert.That(Meta["og:title"], Is.EqualTo(Title(Page_)));
            Assert.That(Meta["og:image"], Is.EqualTo(Site_ + "img/logo.jpg"));
            Assert.That(File.Exists(DocumentationTests.Repo("site", "img", "logo.jpg")), Is.True);
            Assert.That(Meta["og:image:alt"], Is.EqualTo(WebUtility.HtmlDecode(Regex.Match(Page_, @"class=""hero-image""[^>]*alt=""([^""]*)""").Groups[1].Value)));
            Assert.That(Meta.Keys, Does.Contain("description").And.Contain("og:description").And.Contain("twitter:card").And.Contain("theme-color#" + "#ffffff").And.Contain("theme-color#" + "#111513"));
            // the stylesheet loads nothing from elsewhere, and nothing moves
            string Css = Read("site", "style.css");
            Assert.That(Regex.Matches(Css, @"@import|@font-face|url\(|https?://|animation|transition|scroll-behavior", Loose).Select(M => M.Value), Is.Empty);
            // no file that would change how Pages serves the site, and nothing that blocks a search engine
            foreach (string Absent in new[] { "CNAME", ".nojekyll", "robots.txt", "sitemap.xml" })
            {
                Assert.That(File.Exists(DocumentationTests.Repo("site", Absent)), Is.False, Absent);
            }
        }

        // ---- the publication ----

        [Test]
        public void ThePagesWorkflow_IsTheApprovedOne()
        {
            byte[] Bytes = File.ReadAllBytes(DocumentationTests.Repo(".github", "workflows", "pages.yml"));
            Assert.That(System.Convert.ToHexString(SHA256.HashData(Bytes)).ToLowerInvariant(), Is.EqualTo(PagesWorkflowSha256),
                "pages.yml is the workflow D78 approved; a change of it needs its own approval");
            string Workflow = System.Text.Encoding.UTF8.GetString(Bytes);
            Assert.That(Workflow, Does.Contain("on:\n  push:\n    branches: [master]\n    paths:\n      - \"site/**\"\n      - \".github/workflows/pages.yml\"\n"));
            Assert.That(Regex.Matches(Workflow, @"^\s*(workflow_dispatch|pull_request\w*|schedule|release|workflow_run):", RegexOptions.Multiline).Select(M => M.Value.Trim()), Is.Empty,
                "only a push to master publishes the site");
            Assert.That(Workflow, Does.Contain("path: site/"));
        }

        [Test]
        public void TheRecords_SayTheSitesDeploymentOnlyWhereItIsRecorded()
        {
            // the pull request that changed the site could not know its own deployment: its merge started it. §FN therefore calls
            // nothing done and says it is owed; the record after it, §FO, says how it went, and the current state names that record
            string Current = Read("docs", "ai-context", "current-state.md");
            string Records = Read("docs", "ai-context", "history", "validation", "fk_v0.4.0.md");
            Match Record = Regex.Match(Records, @"\n### FN\. [^\n]*\n(.*?)(?=\n### [A-Z]{2}\. |$)", RegexOptions.Singleline);
            Assert.That(Record.Success, Is.True, "the record §FN exists");
            (string Claim, string Pattern)[] Done =
            {
                ("a later Pages run", @"\bPages (run )?#([3-9]|\d{2,})\b"),
                ("the deployment done", @"\b(the|its|this) (site's |website's )?deployment\b[^.\n]*\b(passed|succeeded|completed|is done|was done|ran)\b"),
                ("the site deployed or verified", @"\b(site|website|campertron\.com|live site)\b[^.\n]*\b(was|is|has been) (deployed|redeployed|verified|checked live)\b"),
                ("the live site serves the update", @"\b(live site|campertron\.com)\b[^.\n]*\b(serves|shows|describes|names)\b[^.\n]*(0\.4\.0|D170|the update)\b"),
            };
            List<string> Found = ClaimsOf(Record.Groups[1].Value, Done);
            Assert.That(Found, Is.Empty, "§FN calls the deployment done before it ran:\n" + string.Join("\n", Found));
            Assert.That(Regex.IsMatch(Record.Groups[1].Value, @"deploy[^.\n]*\bnext record\b|\bnext record\b[^.\n]*deploy"), Is.True, "§FN: the deployment is owed to the next record");
            Assert.That(ClaimsOf("The site was deployed by Pages run #3, and the live site was verified.", Done), Is.Not.Empty, "the check sees the claim");

            // §FO: the one run, at its first attempt, its deployment, the commit it deployed, the live site against the merged tree
            Match After = Regex.Match(Records, @"\n### FO\. [^\n]*\n(.*?)(?=\n### [A-Z]{2}\. |$)", RegexOptions.Singleline);
            Assert.That(After.Success, Is.True, "the record §FO exists");
            string Deployment = After.Groups[1].Value.Split('\n').Single(L => L.StartsWith("**The Pages deployment** [V]:", StringComparison.Ordinal));
            Assert.That(Deployment, Does.Contain("Pages run #3 (47541072197, `push` on `331df33`, attempt 1, never rerun)").And.Contain("Deployment 8312051600")
                .And.Contain("331df3322a860a7c0e5e3c5d4e60eab8a25b1c73").And.Contain("reached `success`").And.Contain("no manual dispatch, rerun, redeployment, revert or recovery"));
            string Live = After.Groups[1].Value.Split('\n').Single(L => L.StartsWith("**The live site** [V]:", StringComparison.Ordinal));
            Assert.That(Live, Does.Contain("byte for byte").And.Contain("933bc45194066fc5179389c24e8b425bed2d5dfc"));
            string Unchanged = After.Groups[1].Value.Split('\n').Single(L => L.StartsWith("**Unchanged and not done** [V]:", StringComparison.Ordinal));
            Assert.That(Unchanged, Does.Contain("the release 470360623").And.Contain("GHCR").And.Contain("Cloudflare and DNS").And.Contain("no announcement"));

            // the current state: recorded in §FO, no longer owed, and no later run or redeployment (since §FY the list of the
            // changes since v0.4.0 is §FY's, moved there at v0.5.0's publication)
            string Changes = PublicationTests.ChangesSince040();
            Assert.That(Changes, Does.Contain("Its merge deployed the site through `pages.yml` (Pages run #3) and the live site was checked against the merged tree: §FO."));
            Assert.That(Regex.IsMatch(Current, @"PR #213's[^.;\n]*\bowed\b"), Is.False, "PR #213's deployment is no longer owed");
            // (a row of §FO's table of negative controls quotes a mutation and is no statement of the record)
            string Stated = string.Join("\n", After.Groups[1].Value.Split('\n').Where(L => !L.StartsWith("| ", StringComparison.Ordinal)));
            // (from §GA to §GJ the current state named v0.5.0's site update's run, #4; since §GJ it names none: #4 is §GA's, and
            // v0.6.0's site update's deployment is owed to the record after §GJ)
            Assert.That(Regex.Matches(Current + Stated, @"\bPages (run )?#(\d+)\b").Select(M => M.Groups[2].Value).Distinct(), Is.EquivalentTo(new[] { "3" }),
                "one Pages run for D170's update, and no other");
            Assert.That(Regex.IsMatch(Current, @"\bredeploy|\bsecond deployment\b", RegexOptions.IgnoreCase), Is.False);

            // §GA, likewise for v0.5.0's site update (§FZ, which calls nothing done): the one run its merge started, at its first
            // attempt, its deployment, and the live site against the merged tree; nothing rerun, recovered or announced
            string[] Ga = Regex.Match(Read("docs", "ai-context", "history", "validation", "fv_v0.5.0.md"), @"\n### GA\. [^\n]*\n(.*?)(?=\n### [A-Z]{2}\. |$)", RegexOptions.Singleline)
                .Groups[1].Value.Split('\n');
            string Deployed = string.Join("\n", Ga.SkipWhile(L => !L.StartsWith("**The Pages deployment and the live site** [V]:", StringComparison.Ordinal)).TakeWhile(L => L.Length > 0));
            Assert.That(Deployed, Does.Contain("Pages run #4 (47730183420, `push` on `3aea8cd`, attempt 1").And.Contain("never a dispatch").And.Contain("deployment 8336209384")
                .And.Contain("byte for byte").And.Contain("f279d0b1682149b3705c49d16d3e4b316e5430e646412aa319e07ec69d0fbf5d").And.Contain("naming `0.5.0` only")
                .And.Contain("No rerun, no second run, no recovery.").And.Contain("Nothing was announced."));
            Assert.That(Regex.IsMatch(Current, @"PR #226's[^.;\n]*\bowed\b"), Is.False, "PR #226's deployment is no longer owed");

            // §GK, likewise for v0.6.0's site update (§GJ, which calls nothing done): PR #235's checks and merge, the one run its
            // merge started, at its first attempt, its artifact against the merged site/, its deployment and the live site against
            // the merged tree; nothing dispatched, rerun, recovered or announced, and no Unraid work
            string[] Gk = PublicationTests.RecordGK().Split('\n');
            string Merged = string.Join("\n", Gk.SkipWhile(L => !L.StartsWith("**PR #235's checks and merge** [V]:", StringComparison.Ordinal)).TakeWhile(L => L.Length > 0));
            Assert.That(Merged, Does.Contain("`222b250ef3984d1bf246049eb1ddd809109008cf`").And.Contain("`fd6b93be11d29f6cc01b3728bbb383f77af18469`").And.Contain("`1e249216d9090c337a179c5b106eed4885962837`")
                .And.Contain("CI #547 (48287690112, `pull_request`, attempt 1").And.Contain("`c527330c9d42f884b6e376ef2b7ae54f913a14b8`").And.Contain("`c092f6b8606d9d12cd4e8964bdbf4783a15ab421`")
                .And.Contain("2026-12-09 at 11:17:26 UTC as `f1ba09c1d77ef570199dbc79c632e7896dfdf947`").And.Contain("Post-merge CI #548 (48289877447, `push`, attempt 1")
                .And.Contain("5,322 passed and 32 skipped of 5,354").And.Contain("873 of 873").And.Contain("862 passed and 2 skipped of 864").And.Contain("Nothing was dispatched or rerun."));
            string DeployedGk = string.Join("\n", Gk.SkipWhile(L => !L.StartsWith("**The Pages deployment** [V]:", StringComparison.Ordinal)).TakeWhile(L => L.Length > 0));
            Assert.That(DeployedGk, Does.Contain("Pages run #5 (48289877510, `push` on `f1ba09c`, attempt 1").And.Contain("never rerun").And.Contain("`Package site/` (148254220654")
                .And.Contain("`Deploy to GitHub Pages` (148254299471").And.Contain("No manual dispatch, no rerun, no second run, no redeployment, no recovery.")
                .And.Contain("artifact 16275602472, `github-pages`, 1,072,704 bytes").And.Contain("exactly the 12 files of the merged `site/`, each byte for byte").And.Contain("and no other file")
                .And.Contain("Deployment 8407632477").And.Contain("commit `f1ba09c1d77ef570199dbc79c632e7896dfdf947`").And.Contain("`success` at 11:17:55 UTC").And.Contain("`https://campertron.com/`"));
            string LiveGk = string.Join("\n", Gk.SkipWhile(L => !L.StartsWith("**The live site** [V]", StringComparison.Ordinal)).TakeWhile(L => L.Length > 0));
            Assert.That(LiveGk, Does.Contain("all 12 files of the merged `site/` are served byte for byte").And.Contain("12 of 12").And.Contain("only in its four permitted places")
                .And.Contain("`" + V060Release + "`").And.Contain("The \"All releases\" link is kept, nothing leads to `/releases/latest`").And.Contain("name no version")
                .And.Contain(Ss18).And.Contain("A missing page answers 404").And.Contain("redirect (301) to `https://campertron.com/`").And.Contain("no unexpected file was found")
                .And.Contain("Cloudflare and DNS are unchanged within these inspection limits"));
            string PublishedGk = string.Join("\n", Gk.SkipWhile(L => !L.StartsWith("**The published state after its merge** [V]", StringComparison.Ordinal)).TakeWhile(L => L.Length > 0));
            Assert.That(PublishedGk, Does.Contain("`977474d17a5f20369d145517d90e351f92ff966f`").And.Contain("474459389 Latest, immutable").And.Contain("`ae86ecf48123bed66cd71b4d1f485e67fd7845cedb331bc152d363e54e4728cb`")
                .And.Contain("`sha256:5d5dcad211729a990763395a4be3d97fdff3de055fdc3cdf02de4da255e94b58`").And.Contain("no manual dispatch or rerun").And.Contain("No Unraid work was done with it, and nothing was announced."));
            Assert.That(string.Join("\n", Gk), Does.Contain("the negative controls WJ01 to WJ23 (§GJ) were each detected").And.Contain("is deleted locally and remotely and the references pruned"));
            // (since §GO the current state says it in one short sentence; the text it replaced is in §GO)
            // (until §HB, which moved the list; since §HB the site is one release behind, its edits owed: G10)
            Assert.That(PublicationTests.ChangesSinceV060UntilHB(), Does.Contain("`site/` (§GJ; deployed and matched live, §GK)").And.Contain("Website sync is met for every published release up to `v0.6.0` (PR #235, §GJ)."));
            // (until §HD the current state named §GK's deployment of the site; since §HD it names the site's update for v0.6.1, whose
            // deployment is owed to the record after §HD, and the text it replaced is in §HD)
            // (from §HD until §HE its deployment's record owed to the next record, as §HE keeps the line; since §HE deployed and
            // matched live)
            // (until §HL, which moved the line; since, it says "since §HD `site/` too, deployed and matched live (§HE)")
            Assert.That(PublicationTests.MovedHL("§Changes on `master` since `v0.6.1`: README and site"), Does.Contain("Since §HD `site/` names it too, in its four places,").And.Contain("the README's again; deployed and matched live (§HE)."));
            // (until §HQ, which moved the list; since §HQ the README and the site were one release behind, their edits owed: G10; since
            // §HS the README is not, from §HS until §HT the site still was)
            Assert.That(PublicationTests.ChangesSinceV061UntilHQ(), Does.Contain("since §HD `site/` too, deployed and matched live (§HE)"));
            Assert.That(PublicationTests.MovedHT("§Changes on `master` since `v0.7.0`: the merges, README and site"), Does.Contain("`site/` still names `v0.6.1`, one release behind since §HQ"));
            // from §HT, whose merge deployed it, the site names v0.7.0; the deployment's record was owed until §HU, which moved the line
            Assert.That(PublicationTests.MovedHU("§Changes on `master` since `v0.7.0`: the merges, README and site"), Does.Contain("Since §HT `site/` names `v0.7.0` too, in its four places,").And.Contain("the deployment's record is owed to the next record."));
            // (until §IJ, which moved the list; since §IJ the README and the site are one release behind again, their edits owed: G10)
            Assert.That(PublicationTests.ChangesSinceV070UntilIJ(), Does.Contain("`site/` names `v0.7.0` too, in its four places,").And.Contain("its merge deployed it (D87), and the live site was checked against it, file by file (§HU)."));
            Assert.That(Current, Does.Not.Contain("Website sync is met for every published release up to `v0.6.1`"));
            Assert.That(PublicationTests.MovedHE("§Changes on `master` since `v0.6.1`: the merges, the README and the site"), Does.Contain("its deployment's record is owed to the next record"));
            Assert.That(PublicationTests.MovedHD("§Changes on `master` since `v0.6.1`: the merges, the README and the site"), Does.Contain("`site/` (§GJ; deployed and matched live, §GK)"));
            Assert.That(PublicationTests.MovedGO("§Changes on `master` since `v0.6.0`: README and site, and Website sync"), Does.Contain("its merge deployed it through `pages.yml`, and the live site matched the merged tree file by file (§GK)").And.Contain("PR #235 (§GJ; its deployment, §GK) `v0.6.0`'s."));
        }
    }
}
