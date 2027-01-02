using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §IF, read as files of the repository: PR #281's completion and the release-readiness corrections' third pull request,
    // v0.7.1's readiness documents, its release notes' draft, the generated notes' providers and the platform guide's Windows evidence.
    // The generated notes themselves are checked by test-release-policy.sh (their exact sentences, the old ones refused); the draft's
    // fragment was composed and validated by the release policy's own functions in this work. Read-only; nothing is run or fetched.
    public class V071ReadinessTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Context(string Name) => Read("docs", "ai-context", Name);
        private static string Current() => Context("current-state.md");
        private static string Assessment() => Context("v0.7.1-readiness.md");
        private static string Draft() => Context("v0.7.1-release-notes-draft.md");
        private static string CandidatePlan() => Context("v0.7.1-candidate-testing.md");
        private static string Platforms() => Read("docs", "platforms.md");
        private static string Policy() => Read(".github", "release-policy", "release-policy.sh");
        private static string PolicyTests() => Read(".github", "release-policy", "test-release-policy.sh");
        private static string Record() => PublicationTests.RecordIF();

        // §IF without the text it moved, and without its controls' table, which names the defects
        private static string Written() => Record()[..Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)];
        private static string Stated() => Regex.Replace(Written(), @"(?m)^\| XH\d{2} \|[^\n]*\n", string.Empty);

        private static string Paragraph(string Lead)
        {
            string Text = Written();
            int From = Text.IndexOf("\n" + Lead, StringComparison.Ordinal);
            Assert.That(From, Is.GreaterThan(0), Lead);
            int To = Text.IndexOf("\n\n", From, StringComparison.Ordinal);
            return To < 0 ? Text[From..] : Text[From..To];
        }

        private static string Part(string Document, string Heading, string Level = "## ")
        {
            Match Found = Regex.Match(Document + "\n" + Level, "\n" + Regex.Escape(Level + Heading) + "\n(.*?)(?=\n" + Regex.Escape(Level) + ")", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, "the section \"" + Heading + "\" exists");
            return Found.Groups[1].Value;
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
            Match Found = Regex.Match(Draft(), "<!-- fragment:start -->\n(.*?)<!-- fragment:end -->", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, "the draft has its two marker lines");
            return Found.Groups[1].Value;
        }

        // what the release notes, the platform guide and the readiness must not claim; a negation or a condition before it in its sentence lets it be
        private const string Not = @"(?<!\b(not|no|nothing|never|until|before|neither|nor|without|none|if|unless|whether)\b[^.\n]{0,80})";
        private static readonly (string What, string Pattern)[] ForbiddenClaims =
        {
            ("the version is published", Not + @"\b(0\.7\.1|this version) (is|was|has been) (now )?(published|released|available)\b|\bnow available\b"),
            ("a real Pushover message", Not + @"\b(real|live) Pushover (service|account|message|notification)s? (was|were|has been|have been) (used|tested|tried|sent|delivered|reached|verified)\b|"
                + Not + @"\b(sent|delivered|received) (a |one |the )?(real|live) (Pushover )?(message|notification)\b|" + Not + @"\bPushover (delivery|messages?) (was|were|has been|is) (verified|tested|confirmed)\b"),
            ("a person tested it", Not + @"\b(the maintainer|a person|Shaun|we|I) (personally )?(tested|checked|tried|confirmed|verified|used)\b|\bby hand\b"),
            ("the forms used on Windows or macOS", Not + @"\b(desktop app|web UI|GUI|forms?)\b[^.\n]{0,60}\b(tested|used|checked|verified) (by a person |by hand |interactively )?on (Windows|macOS)\b|\bfull (native )?(Windows|macOS) (GUI )?(interaction )?testing\b"),
            ("a screen reader used", Not + @"\bscreen reader (was|were|has been) (used|tested|run)\b|\btested with (a )?screen readers?\b"),
            ("two computers exchanged format 2", Not + @"\b(format 2|settings that need (Campertron )?0\.7\.1|(the )?newer notification settings|new settings)\b[^.\n]{0,60}\b(was|were|has been|have been) (exchanged|sent|transferred|tested) between (two|separate) (physical )?computers\b"),
            ("universal backward compatibility", @"\b(fully|completely|always) backwards? compatible\b|\bany (older )?(version|Campertron) can (read|import)\b|\bevery Campertron can read (every|any) package\b"),
            ("an internal name", @"\bD20\d\b|\bPR #\d+|\bER-\d+|\bTD-\d+|§[A-I][A-Z]\b|\bdry run\b|\bsmoke test\b|\bNotificationHttp\b|\bPushoverPublisher\b|\bformat 1\b"),
        };

        // what no evidence of this release shows: a real service's message, the forms used on Windows or macOS, a screen reader, two computers
        private static readonly string[] Unverified = { "a real Pushover message", "the forms used on Windows or macOS", "a screen reader used", "two computers exchanged format 2" };

        internal static List<string> Claims(string Text) => ForbiddenClaims.Where(C => Regex.IsMatch(Text, C.Pattern, Loose)).Select(C => C.What).ToList();

        // ---- the record ----

        [Test]
        public void RecordIF_FollowsIE_NamesItsApprovalAndControls_AndHasNoPlaceholderOrPrivateValue()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "ia_v0.7.1.md");
            Assert.That(Regex.Matches(File_, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value).Take(6), Is.EqualTo(new[] { "IA", "IB", "IC", "ID", "IE", "IF" }));
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(Record(), Does.Not.Match("@[A-Z0-9]+@").And.Not.Contain("/home/").And.Not.Match(@"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").And.Not.Match(@"[\w.+-]+@[\w-]+\.[a-z]{2,}"), "no placeholder, home folder, address or e-mail address");
            string Approval = Paragraph("**The approval** [V]");
            foreach (string Quoted in new[] { "Shaun authorizes readiness correction PR 3 by executing this prompt.", "Do not create a release candidate.", "Do not modify application functionality.",
                "Do not claim real Pushover delivery has been verified.", "Do not publish the notes.", "Correct that outdated description.", "Do not change release workflow behavior.",
                "Do not add publication steps.", "Do not change release permissions.", "Shaun does not currently own a Mac.", "Do not require Mac hardware.",
                "Do not provide scripted manual test instructions.", "Record TD-98's remaining uncertainty accurately.", "Do not weaken documentation or release policy checks." })
            {
                Assert.That(Approval, Does.Contain("\"" + Quoted + "\""), Quoted);
            }
            string[] Controls = Regex.Matches(Record(), @"(?m)^\| (XH\d{2}) \| [^|\n]+ \| [1-9]\d* failed[^|\n]* \|$").Select(M => M.Groups[1].Value).ToArray();
            Assert.That(Controls, Is.EqualTo(Numbered("XH", Controls.Length)).And.Length.GreaterThanOrEqualTo(12), "each control seen");
            Assert.That(Context("history/README.md"), Does.Contain($"XH01 to XH{Controls.Length:00}").And.Contain("\n| §IF, with the text moved from `../current-state.md` and `../README.md` (the router) on "));
            Assert.That(PublicationTests.RecordIE(), Does.Contain("to the next record (§IF)"), "what §IE owed");
            Assert.That(Paragraph("**Owed** [V]"), Does.Contain("to the next record (§IG)").And.Contain("The separate final release-readiness review, the candidate and every later gate, each with the maintainer's own approval."));
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record()), Is.EqualTo(9), "§IF moved nine blocks, each with its bytes and SHA-256");
        }

        [Test]
        public void PR281sCompletion_ItsChecksMergeAndCleanup_AreRecorded()
        {
            string Text = Paragraph("**PR #281's checks and merge** [V]");
            Assert.That(Text, Does.Contain("CI #648 (50303220145, `pull_request`, attempt 1, 13:17:01 to 13:27:12 UTC) passed in both jobs")
                .And.Contain("Its Windows job (155162264938,").And.Contain("\"Total 2326\", none failed").And.Contain("\"Other test classes the job intends: 37; run: 37; classes with results: 80\"")
                .And.Contain("\"A test outside the selection ran: no\"").And.Contain("\"Windows ACL tests passed: 6 of 6\"").And.Contain("the 13 notification classes every case, 241, passed")
                .And.Contain("Its required job (155162265285,").And.Contain("6,831 unit tests passed and 44 skipped, 978 GUI tests passed, 1,075 web tests passed and 6 skipped")
                .And.Contain("Release dry run #269 (50303220107, `pull_request`, attempt 1, 13:17:01 to 13:37:34 UTC) succeeded in its 28 jobs and skipped its two publication jobs")
                .And.Contain("merged on 2026-12-18 at 13:38:10 UTC as `0d125d2462143b5c8ae8c686cfab8c5856e94d05` (parents `008c9ee` and `0886e35`)")
                .And.Contain("Post-merge CI #649 (50306759088, `push`, on `0d125d2`, attempt 1, 13:38:13 to 13:48:34 UTC) passed in both jobs")
                .And.Contain("`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`"));
            Assert.That(Paragraph("**What PR #281 established** [V]"), Does.Contain("TD-100 corrected").And.Contain("the documentation policy reads a technical-debt index row of three digits"));
            Assert.That(Paragraph("**The start** [V]"), Does.Contain("TD-96, TD-97, TD-99 and TD-100 were resolved in the index, TD-79, TD-91, TD-92 and TD-98 open"));
        }

        // ---- the generated notes and the release policy ----

        [Test]
        public void TheGeneratedNotes_NamePushoverAndNotifications_AndThePolicyRefusesTheOldWords()
        {
            string Template = Policy();
            Assert.That(Template, Does.Contain("Each platform has a **console** archive (search, notifications by email, ntfy, Pushover, OpenClaw or a webhook, the interactive console and the web UI) and a **GUI** archive")
                .And.Contain("Without \\`--web\\` it runs the monitoring headless, with \\`outputTo: Email\\`, \\`outputTo: Ntfy\\` or \\`outputTo: Notifications\\`."));
            Assert.That(Template, Does.Not.Contain("notifications by email or ntfy").And.Not.Contain("by email, ntfy or Pushover").And.Not.Contain("with \\`outputTo: Email\\` or \\`outputTo: Ntfy\\`."), "the stale words are gone");
            string Tests = PolicyTests();
            Assert.That(Tests, Does.Contain("grep -qF 'notifications by email or ntfy' \"$work/notes-$1.md\"; expect_rc \"notes for $1 no longer say the console notifies by email or ntfy only (stale since D203, Pushover)\" nonzero $?")
                .And.Contain("expect_rc \"notes for $1 no longer give the container's monitoring Email or Ntfy only (stale since D203, Notifications)\" nonzero $?")
                .And.Contain("web_tamper \"the console archive without Pushover (the template until v0.7.1's readiness)\"")
                .And.Contain("web_tamper \"the container's monitoring without Notifications (the template until v0.7.1's readiness)\""));
            // the generation is as it was: the same generated sections in their order, the release workflow's dispatch without inputs
            Assert.That(Regex.Matches(Template, @"(?m)^  echo ""## ([A-Za-z ]+)""$").Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "Downloads", "Compatibility with older versions", "Docker", "Verify your download" }));
            string Release = Read(".github", "workflows", "release.yml");
            Assert.That(Release, Does.Contain("\n  workflow_dispatch: {}\n").And.Contain("\npermissions:\n  contents: read\n"));
            // the workflow's three permission blocks, as they were: the workflow's, the image's publication and the release's
            Assert.That(Regex.Matches(Release, @"(?m)^\s*permissions:").Count, Is.EqualTo(3), "three permission blocks");
            Assert.That(Release, Does.Contain("\n    permissions:\n      contents: read\n      packages: write\n      id-token: write\n      attestations: write\n    env:\n")
                .And.Contain("\n    permissions:\n      contents: write\n      id-token: write\n      attestations: write\n    env:\n"));
            Assert.That(Context("release-process.md"), Does.Contain("since `v0.7.1`'s readiness, record §IF, the console archive is \"search, notifications by email, ntfy or Pushover, the interactive console and the web UI\"")
                .And.Contain("(`outputTo: Email`, `Ntfy` or `Notifications`; `Notifications` since `v0.7.1`'s readiness, record §IF, D203;"));
            Assert.That(Paragraph("**The generated notes** [V]"), Does.Contain("1,045 cases, 7 more than §IE's 1,038").And.Contain("no step, permission or publication added"));
        }

        // ---- the notes' draft ----

        [Test]
        public void TheNotesDraft_IsADraft_WithEverySection_AndSaysWhatTheReleaseHas_InTheProgramsOwnWords()
        {
            Assert.That(Draft(), Does.StartWith("# `v0.7.1` release notes: the draft\n\nAuthority: current, a **draft**.")
                .And.Contain("It is not the curated fragment, not published and not approved for publication"));
            // the fragment followed the candidate's acceptance: until §II none existed; since §II D210's alone
            V071CuratedNotesTests.OnlyItsFragment();
            string Notes = Fragment();
            Assert.That(Notes, Does.StartWith("## What's new in 0.7.1\n").And.EndWith("\n"));
            Assert.That(Regex.Matches(Notes, @"(?m)^## .*$").Select(M => M.Value), Is.EqualTo(new[] { "## What's new in 0.7.1", "## Upgrading from 0.7.0", "## How this version was checked", "## Known limitations", "## Questions and problems" }));
            Assert.That(Regex.Matches(Notes, @"(?m)^### .*$").Select(M => M.Value), Is.EqualTo(new[] { "### Pushover", "### Several providers at once", "### What stays as it is", "### Export, Import and Beam", "### Corrections", "### Documentation" }));
            Assert.That(Notes, Does.Not.Contain("\r").And.Not.Contain("# Campertron").And.Not.Contain("## Downloads").And.Not.Contain("campertron-gui-0.7.1").And.Not.Match(@"(?m)^\s*\|\s*`"), "a fragment, not a body");
            foreach (string Needed in new[] { "**Settings** > **Pushover.yaml** in the desktop app or the web UI, under **Notifications** > **Pushover** in the interactive console",
                "Campertron brings none", "`CAMPERTRON_PUSHOVER_TOKEN` or `CAMPERTRON_PUSHOVER_USER`", "the Monitoring stops with an error instead of trying the next", "**A saved credential is never shown again**",
                "The backup `Pushover.yaml.bak` doesn't keep the old one.", "**Send a test notification**", "**Output** > **Notifications** (`outputTo: Notifications` in `General.yaml`)",
                "**Enabled** (`enabled: true`) in `Email.yaml`, `Ntfy.yaml` or `Pushover.yaml`", "\"Enabled: send new openings by email with Output Notifications\"", "**Nothing turns itself on.**",
                "**The providers don't depend on each other.**", "The container and `CampertronConsole --monitor` run the Monitoring with **Notifications** too.",
                "`outputTo: Email` and `outputTo: Ntfy` mean what they always did", "The guided setup still sets up email or ntfy.", "left out unless you choose each one",
                "**An imported token or key goes into a new file that only you can read**", "**Campertron 0.7.0 and older can't read these settings.**", "(package format 2, as Import shows it)",
                "an older Campertron refuses the whole package, as a file or by Beam, and changes nothing", "A package without them is written as before", "**A search file named `Pushover.yaml`**",
                "no longer holds a notification beyond the time limit (`timeoutSeconds` in `Ntfy.yaml`, 30 seconds without it)", "The web UI's Beam page now always reaches the end of a send or a receive by itself.",
                "are now said to be encrypted for this one transfer, not with a passphrase", "take the `enabled` line out of `Email.yaml`, and move `Pushover.yaml` to another folder",
                "Its error may suggest that you delete `General.yaml`: don't", "The desktop app's and the web UI's own tests run on Linux only.",
                "No message has been sent through the real Pushover service.", "not yet between two", "**Pushover was not yet tried with the real service.**", "Don't post your `Email.yaml`, `Ntfy.yaml`, `Pushover.yaml`" })
            {
                Assert.That(Notes, Does.Contain(Needed), Needed);
            }
            // the words it gives the programs are the programs'
            Assert.That(Read("CampertronLibrary", "function", "Forms", "EmailSettingsViewModel.cs"), Does.Contain("\"_Enabled: send new openings by email with Output Notifications\""));
            Assert.That(Read("CampertronLibrary", "function", "Transfer", "Apply", "TransferImportWording.cs"), Does.Contain("\" It was encrypted for this one transfer.\""));
            Assert.That(Read("CampertronLibrary", "class", "Base", "Config.cs"), Does.Contain("public int TimeoutSeconds { get; set; } = 30;"));
            Assert.That(Read("CampertronLibrary", "function", "Base", "PushoverPublisher.cs"), Does.Contain("\"Pushover takes no more messages from your account for now\""));
            // its links lead to headings that exist
            foreach ((string File_, string Heading) in new[] { ("notifications.md", "## Pushover"), ("notifications.md", "### Several providers"), ("notifications.md", "## If an older Campertron uses the same settings"),
                ("transfer.md", "### Which Campertron can read a package"), ("troubleshooting.md", "## Known limitations") })
            {
                Assert.That(Read("docs", File_), Does.Contain("\n" + Heading + "\n"), File_ + " " + Heading);
            }
            Assert.That(File.Exists(DocumentationTests.Repo("examples", "notifications", "README.md")), Is.True);
            Assert.That(Paragraph("**The release notes** [V]"), Does.Contain("`validate_curated_fragment` accepted it for 0.7.1").And.Contain("`validate_notes` accepted the body"));
        }

        [Test]
        public void TheNotesDraft_ClaimsNothingThatDidNotHappen_AndNamesNothingInternal()
        {
            Assert.That(Claims(Fragment()), Is.Empty);
            // the rules see what they are for, and let a negation be
            Assert.That(Claims("Version 0.7.1 is now available."), Does.Contain("the version is published"));
            Assert.That(Claims("A real Pushover message was sent to a phone."), Does.Contain("a real Pushover message"));
            Assert.That(Claims("Pushover delivery has been verified."), Does.Contain("a real Pushover message"));
            Assert.That(Claims("No message has been sent through the real Pushover service."), Is.Empty);
            Assert.That(Claims("Its line changes if a real Pushover account was used by then."), Is.Empty, "a condition claims nothing");
            Assert.That(Claims("The maintainer tested the candidate."), Does.Contain("a person tested it"));
            Assert.That(Claims("The desktop app's Pushover form was tested on Windows."), Does.Contain("the forms used on Windows or macOS"));
            Assert.That(Claims("It had full native macOS GUI interaction testing."), Does.Contain("the forms used on Windows or macOS"));
            Assert.That(Claims("A screen reader was used."), Does.Contain("a screen reader used"));
            Assert.That(Claims("Format 2 was exchanged between two computers."), Does.Contain("two computers exchanged format 2"));
            Assert.That(Claims("Campertron is fully backward compatible."), Does.Contain("universal backward compatibility"));
            Assert.That(Claims("TD-94 was fixed by PR #274."), Does.Contain("an internal name"));
            Assert.That(Part(Assessment(), "The release notes' claims"), Does.Contain("The draft claims no publication, no person's test, no real Pushover message, no use of the new forms on Windows or macOS and no exchange between two computers"));
        }

        // ---- the platform guide ----

        [Test]
        public void ThePlatformGuide_SaysWhatRanOnWindows_AsTheJobRunsIt_AndKeepsEveryLimit()
        {
            string Guide = Platforms();
            string Windows = Part(Guide, "The tests on Windows");
            Assert.That(Windows, Does.Contain("for this version 93 test classes with 2,721 tests").And.Contain("Among them are the tests of its notifications that need no window, browser or Linux terminal")
                .And.Contain("the send stops before Pushover's credentials are sent, and the error says that the certificate is not trusted")
                .And.Contain("an imported password, token or Pushover credential file can be read only by your user account")
                .And.Contain("on the seven GUI downloads it starts (`win-x86` as a compatibility run), sees the settings forms of Pushover, OpenClaw and the webhook initialize")
                .And.Contain("Neither is the use of the desktop app or the web UI in a window or a browser: their own tests run on Linux only."));
            // as the job and the tests are: the 13 classes in its filter, the certificate test and the owner-only files where the guide says
            string Workflow = Read(".github", "workflows", "ci.yml");
            foreach (string Added in V071WindowsSelectionTests.Added)
            {
                Assert.That(Workflow, Does.Contain("'FullyQualifiedName~CampertronUnitTests.function." + Added + "'"), Added);
            }
            Assert.That(V071WindowsSelectionTests.Added, Has.Length.EqualTo(13));
            Assert.That(Read("CampertronUnitTests", "function", "Base", "PushoverPublishTests.cs"), Does.Contain("public void ACertificateTheSystemDoesNotTrust_EndsTheSend_BeforeTheCredentialsAreSent()"));
            Assert.That(Read("CampertronUnitTests", "function", "Transfer", "TransferWindowsAclTests.cs"), Does.Contain("\"Pushover.token.\", \"Pushover.user.\""));
            Assert.That(Read("CampertronLibrary", "function", "Base", "PushoverPublisher.cs"), Does.Contain("(its certificate is not trusted)"));
            Assert.That(Read("CampertronGUI", "SmokeTest.cs"), Does.Contain("PushoverEditorProblem").And.Contain("\"the \" + Credential.Noun + \"'s box is not masked and empty\""));
            Assert.That(Guide, Does.Contain("| a selection: the settings-file, notification, settings-transfer and Beam tests ([The tests on Windows](#the-tests-on-windows)); not the desktop, web or terminal tests |")
                .And.Contain("It also checks that its Pushover settings are ready to edit, with both credential boxes masked and empty."));
            // every limit kept
            foreach (string Kept in new[] { "- **macOS beyond the starts.**", "- **A screen reader**, on any platform.", "- **Browsers other than Chrome.**", "No message has been sent through the real Pushover service yet.",
                "The newer notification settings, such as Pushover's, were sent by automated tests on one computer only, not yet between two",
                "- **The desktop app's and the web UI's settings forms for Pushover, for several providers and for email's Enabled setting on Windows and macOS.** Their own automated tests ran on Linux only.",
                "- **32-bit systems.**" })
            {
                Assert.That(Guide, Does.Contain(Kept), Kept);
            }
            Assert.That(Claims(Guide).Where(C => Unverified.Contains(C)), Is.Empty, "no use of the forms there, no screen reader, no real message, no two computers claimed");
            // the site's sentence stays true without a change (D87)
            Assert.That(Read("site", "index.html"), Does.Contain("Campertron's full automated tests run on Linux, and its settings, transfer and Beam tests also on Windows."));
        }

        // ---- the compatibility, security and privacy guides ----

        [Test]
        public void TheCompatibilityAndSecurityGuides_StateTheLimits_AndClaimNoUniversalCompatibility()
        {
            string Transfer = Read("docs", "transfer.md"), Notifications = Read("docs", "notifications.md"), Security = Read("docs", "security.md"), Troubleshooting = Read("docs", "troubleshooting.md");
            Assert.That(Transfer, Does.Contain("An older one refuses the whole package, as a file or by Beam, and changes nothing.")
                .And.Contain("**A package without them** (package format 1) is written as before, and every Campertron that has Import can read it.")
                .And.Contain("a package that holds a **search file named `Pushover.yaml`, `OpenClaw.yaml` or `Webhook.yaml`**").And.Contain("An import never writes one into `Email.yaml` or `Pushover.yaml`, nor a token into `OpenClaw.yaml` or `Webhook.yaml`."));
            Assert.That(Notifications, Does.Contain("If it can't use that one, the Monitoring doesn't start and says why, instead of trying the next:")
                .And.Contain("**`Email` and `Ntfy` mean what they always did.**").And.Contain("**Nothing turns itself on.**")
                .And.Contain("3. Move `Pushover.yaml`, `OpenClaw.yaml` and `Webhook.yaml` to another folder.").And.Contain("Its error may suggest that you delete `General.yaml`. Don't: you would lose your settings.")
                .And.Contain("for ntfy, OpenClaw and a webhook `timeoutSeconds` in their files (30 seconds without it), for Pushover always 30 seconds"));
            Assert.That(Security, Does.Contain("| Pushover application token | a file you name (`appTokenFile`), the variable `CAMPERTRON_PUSHOVER_TOKEN`, or `Pushover.yaml` in plain text | never |")
                .And.Contain("**An imported password, token or user key** is written to a new file only your user account can read"));
            Assert.That(Troubleshooting, Does.Contain("No test has used a real Pushover account yet: send a test notification before you rely on it.")
                .And.Contain("can't be imported by an older Campertron, and they were not yet sent between two computers in a test."));
            foreach ((string Name, string Text) in new[] { ("transfer.md", Transfer), ("notifications.md", Notifications), ("security.md", Security), ("troubleshooting.md", Troubleshooting), ("README.md", Read("README.md")) })
            {
                Assert.That(Claims(Text).Where(C => C == "universal backward compatibility" || Unverified.Contains(C)), Is.Empty, Name);
            }
            Assert.That(Part(Assessment(), "Compatibility"), Does.Contain("Nothing migrates by itself.").And.Contain("`v0.4.0` to `v0.7.0` refuse format 2, as a file or by Beam, and change nothing"));
        }

        // ---- the assessment and the technical debt ----

        [Test]
        public void TheAssessment_ClassifiesEachFindingOnce_NoneABlocker_AndTheDebtKeepsItsStatus()
        {
            string Text = Assessment();
            Assert.That(Text, Does.StartWith("# `v0.7.1`: the readiness assessment\n\nAuthority: current.").And.Contain("It recommends; it authorizes nothing."));
            List<string[]> Findings = Rows(Part(Text, "Findings"), @"YF\d{2}");
            Assert.That(Findings.Select(R => R[0]), Is.EqualTo(Numbered("YF", 10)));
            Assert.That(Findings.Select(R => R[2]), Is.All.Matches<string>(C => C == "B" || C == "C" || C == "D"), "none of class A");
            Assert.That(Findings.Single(R => R[0] == "YF07")[1], Does.StartWith("TD-98:"));
            Assert.That(Rows(Part(Text, "D202's decisions on `master`"), @"YA\d{2}").Select(R => R[0]), Is.EqualTo(Numbered("YA", 11)));
            Assert.That(Rows(Part(Text, "The security and privacy review"), @"YS\d{2}").Select(R => R[0]), Is.EqualTo(Numbered("YS", 10)));
            Assert.That(Rows(Part(Text, "The checklist"), @"YC\d{2}").Select(R => R[0]), Is.EqualTo(Numbered("YC", 18)));
            Assert.That(Rows(Part(Text, "The pull requests"), @"#2\d\d").Select(R => R[0]), Is.EqualTo(Enumerable.Range(271, 11).Select(N => "#" + N)));
            // the technical debt's index says what the assessment says
            string Debt = Context("technical-debt.md");
            foreach ((string Id, string State) in new[] { ("TD-79", "open"), ("TD-91", "open"), ("TD-92", "open"), ("TD-98", "open"), ("TD-96", "resolved"), ("TD-97", "resolved"), ("TD-99", "resolved"), ("TD-100", "resolved") })
            {
                Match Row = Regex.Match(Debt, @"(?m)^\| " + Id + @" \|[^|\n]*\| " + State + @"\b");
                Assert.That(Row.Success, Is.True, Id + " is " + State);
            }
            string Open = Part(Text, "Open items");
            Assert.That(Open, Does.Contain("None blocks a candidate.").And.Contain("this pull request reopens and closes none")
                .And.Contain("seen six times, all in local contained runs (four in PR 6's validation, §IB, two in TD-97's, §IC), never in CI")
                .And.Contain("[I] The cause is a test host whose end took longer than the test platform waits, on a busy computer; which test's work delayed it, and what the process did after the list, are not known"));
            Assert.That(Regex.Matches(Text, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "it grants and claims nothing");
            Assert.That(Claims(Text).Concat(Claims(Stated())).Where(C => Unverified.Contains(C)), Is.Empty, "the assessment and the record claim nothing unverified");
        }

        // ---- the candidate plan ----

        [Test]
        public void TheCandidatePlan_IsAPlan_NothingApproved_AsksNoChecklist_NeedsNoMac_AndKeepsTheBuildsReachable()
        {
            string Text = CandidatePlan();
            Assert.That(Text, Does.StartWith("# `v0.7.1`: the candidate plan\n\nAuthority: current, a **plan**.")
                .And.Contain("It authorizes nothing, and at its writing no candidate of `v0.7.1` existed and no item of it was run;"));
            List<string[]> Gates = Rows(Part(Text, "The gates, in order"), @"G\d{1,2}");
            Assert.That(Gates.Select(R => R[0]), Is.EqualTo(Enumerable.Range(1, 10).Select(N => "G" + N)));
            // (until §IG every gate "not begun", "not approved", "not run" or "not done", and every check "not run"; since §IG G1 done,
            // G2 to G5 done for candidate #272 and owed for a new one, which D208 makes needed, G6 on: V071Candidate272Tests; since §IH G2 to G5
            // done for candidate #274 and G6 next: V071Candidate274Tests; since §II G6 done and G7 next, not approved: V071CuratedNotesTests; since §IJ
            // G7 passed, G8 and G9 done and G10 next, not approved: V071PublicationTests; since §IK G10's README part done and its site part next: V071ReadmeTests; since §IL its site part in PR #288: V071WebsiteTests)
            Assert.That(Gates[6][2], Does.StartWith("**passed**: Release dry run #275"), "G7");
            Assert.That(Gates[9][2], Does.Contain("the site's part: PR #288, approved by the maintainer's instruction of 2026-12-23 (record §IL)"), "G10");
            Assert.That(Gates[1][2], Does.StartWith("**done** for candidate #274: Release dry run #274 on `d6354f1`, D208's merge"));
            List<string[]> Checks = Rows(Part(Text, "Automated candidate validation"), @"YW\d{2}");
            Assert.That(Checks.Select(R => R[0]), Is.EqualTo(Numbered("YW", 11)));
            Assert.That(Checks.Select(R => R[2]), Is.All.EqualTo("passed for candidate #274 (record §IH); before it for candidate #272, superseded (record §IG)"));
            string Create = Part(Text, "Creating the candidate");
            Assert.That(Create, Does.Contain("Done only after G2's approval").And.Contain("`gh workflow run release.yml --ref master` (the workflow has no inputs; `workflow_dispatch: {}`)")
                .And.Contain("Expected: 30 jobs, 28 a success and the two publication jobs (`Publish image to GHCR`, `Create GitHub release`) skipped, at attempt 1.")
                .And.Contain("So the builds are downloaded and prepared within the day of the run").And.Contain("a rerun of the failed jobs alone only with the maintainer's explicit approval"));
            string Builds = Part(Text, "The maintainer's builds");
            foreach (string File_ in new[] { "`campertron-gui-0.0.0-dryrun.<n>-win-x64.zip`", "`campertron-console-0.0.0-dryrun.<n>-win-x64.zip`",
                "`campertron-gui-0.0.0-dryrun.<n>-linux-x64.tar.gz`", "`campertron-console-0.0.0-dryrun.<n>-linux-x64.tar.gz`", "`~/campertron-v071-candidate-<n>`" })
            {
                Assert.That(Builds, Does.Contain(File_), File_);
            }
            Assert.That(Builds, Does.Contain("no testing instructions are given with them").And.Contain("**No Mac is needed:**"));
            string Tests = Part(Text, "The maintainer's tests");
            Assert.That(Tests, Does.Contain("no checklist, no button sequence and no repetition of the automated tests is asked of them").And.Contain("a test is never called passed before they report it")
                .And.Contain("a message through the real Pushover service").And.Contain("a format 2 package by file and by Beam between separate Linux and Windows computers"));
            Assert.That(Regex.IsMatch(Text, @"(?m)^\| PT\d{2} \|"), Is.False, "no personal-test checklist");
            Assert.That(Regex.IsMatch(Text, @"(?m)^\s*\d+\. (Open|Click|Select|Choose|Press|Type|Enter) ", Loose), Is.False, "no scripted steps for a person");
            Assert.That(Regex.Matches(Text, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty);
        }

        // ---- the current state, the plan and the labels ----

        [Test]
        public void TheCurrentState_AuthorizesTheThirdCorrectionAlone_AndNoCandidate()
        {
            // (the current state as §IF wrote it, until §IG, which moved these lines unchanged; since §IG V071Candidate272Tests)
            string State = string.Join("\n", new[] { "Repository: the validation baseline", "§Changes on `master` since `v0.7.0`: the merges", "Roadmap position: `v0.7.1`, after its six pull requests",
                "Roadmap position: authorized now, not authorized and what is next", "Roadmap boundaries: `v0.7.1`" }.Select(PublicationTests.MovedIG));
            Assert.That(State, Does.Contain("- Authorized now (the maintainer's approval, by the instruction of 2026-12-18 UTC, after the review of the second corrections' report): the readiness corrections' third pull request: the readiness assessment,")
                .And.Contain("its pull request and its merge; then stop for Microsoft 365 Copilot's review.")
                .And.Contain("  Not authorized and not begun: the separate final release-readiness review,")
                .And.Contain("a candidate or any later gate, the curated notes' fragment,").And.Contain("any workflow change, any other release-policy change,")
                .And.Contain("Not made: the separate final release-readiness review, a candidate or any release step.")
                .And.Contain("its readiness documents (§IF) are made; its final readiness review and its candidate are not begun.")
                .And.Contain("Before a release also a person's check on Windows, a real Pushover account's and two physical computers'; macOS only by the release's own starts, no Mac needed (§Open risks)."));
            Assert.That(State, Does.Match(@"- The \.NET validation baseline since §IF: [\d,]+ tests \([\d,]+ unit, 978 GUI, 1,081 web;[^\n]*1,045 release-policy cases and 118 documentation-policy tests"));
            Assert.That(State, Does.Contain("PR #281's merge and its post-merge CI #649, which passed, are recorded in §IF;"));
            Assert.That(PublicationTests.MovedIF("Roadmap position: authorized now, not authorized and what is next"), Does.StartWith("- Authorized now (the maintainer's approval, by the instruction of 2026-12-18 UTC, after the review of the first corrections' report): the readiness corrections' second pull request,"));
            // (the plan said "Not made: the separate final release-readiness review, a candidate and every later gate" until §IG; from §IG until §IH a new
            // candidate was owed; from §IH until §II candidate #274 was accepted and the notes' fragment not made; since §II the notes are made, V071CuratedNotesTests)
            // (from §II until §IJ "Not made: the pre-tag dry run, the tag and the publication, and every later gate"; from §IJ until §IK the publication made and G10 not begun, its next step the README's edits; since §IK the README's edits made and the site's update not begun: V071ReadmeTests; since §IL the site's update in PR #288: V071WebsiteTests)
            Assert.That(Context("v0.7.1-plan.md"), Does.Contain("- **The publication** (§IJ): the pre-tag dry run #275 on `5594ee5`").And.Contain("- **The site** (§IL, PR #288): its update (G10's site part), with its own approval:"));
            Assert.That(Regex.Matches(Current(), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty);
        }

        [Test]
        public void TheRoutesAndLabels_NameRecordIF_TheNewDocuments_AndTheNextFreeLabels()
        {
            string Router = Context("README.md");
            // (§IF named §IG next, and its own record last; since §IG the next is §IH: V071Candidate272Tests)
            Assert.That(Router, Does.Contain("validation records §IU, §IV and so on").And.Contain("its evidence: records §HU, §HV, §HX to §IJ | `v0.7.1-plan.md`; `v0.7.1-readiness.md`; `v0.7.1-release-notes-draft.md` (a draft); `v0.7.1-candidate-testing.md` (a plan); `.github/release-notes/v0.7.1.md` (the fragment) |"));
            Assert.That(Context("task-routing.md"), Does.Contain("| `v0.7.1`'s readiness, its candidate and its release notes (since §IF; each gate with its own approval) |")
                .And.Contain("`.github/release-notes/v0.7.1.md` (`v0.7.1`'s fragment, D210, §II) and its draft, `v0.7.1-release-notes-draft.md` (§IF);"), "until §II the draft was the proposed fragment; since §II the fragment is merged");
            Assert.That(Context("history/README.md"), Does.Contain("A new record takes the next free label: §IU, §IV and so on;").And.Contain("§BA to §IT in `validation/`"));
            Assert.That(Context("maintainer-procedures.md"), Does.Contain("with the next free label, §IU or later"));
            Assert.That(Regex.IsMatch(Read("docs", "ai-context", "history", "validation", "ia_v0.7.1.md"), @"(?m)^### IH\. "), Is.False, "§IH is free (§IG was until §IG)");
            Assert.That(PublicationTests.MovedIF("The router's maintenance: the next labels"), Does.Contain("validation records §IF, §IG and so on"));
        }
    }
}
