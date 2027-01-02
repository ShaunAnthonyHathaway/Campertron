using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §II and v0.7.1's curated notes (G6, D210), read as files of the repository: PR #284's checks, merge and cleanup; the
    // fragment .github/release-notes/v0.7.1.md, in the curated format, which is the validated draft's text with exactly five changes;
    // the maintainer's report, once and as a report, with no scenario claimed for it; what the notes must cover (the instruction's
    // points, YamlDotNet's fix in proportion, the compatibility as it is) and must not claim; D210, which authorizes no later gate; G7
    // next, not approved and not begun; the published state, unchanged; the current documents, the routes, the labels and the core, with
    // the blocks §II moved out of it. Read-only; nothing is run, fetched or written.
    public class V071CuratedNotesTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Multiline;

        internal const string FragmentHash = "9ea38cfb7b77bfb62877c45ea0366ece3d90a9c20f2b387978674e7691544500";
        private const int FragmentBytes = 8_766;
        private const string DraftHash = "ab7f1c3b7c652411738816ce8b4642f8f50a953864e438985fd7c656d752c18a";
        private const string BodyHash = "43d6c40cd1f2cdd997b4ed22fce58a1a3c54680b0d4e05fc0f447fc349bec250";
        private const string Base_ = "8d05f8f3ddf6bc852e9e5429ae567885d4a910f5";

        // the maintainer's report, as the fragment says it: apart from the automated validation, a report, no scenario
        internal const string Report = "The release candidate passed automated validation, and the project maintainer reported that their personal testing of it passed.";

        // CLAUDE.md's index line of ER-25, the one line of the instructions that names v0.7.1 (D210)
        internal const string Er25Line = "- ER-25 Curated release notes are `.github/release-notes/v<VERSION>.md`, merged through their own pull request before the tag (`v0.4.0`'s by the readiness audit's, D165; `v0.5.0`'s by D179's records pull request; `v0.6.0`'s by D186's; `v0.6.1`'s by D190's; `v0.7.0`'s by D201's; `v0.7.1`'s by D210's; `v0.7.2`'s by D216's); never edit a published body except as approved recovery.";

        // the five changes D210 names, each the draft's words and the fragment's
        private static readonly (string Draft, string Fragment)[] Changes =
        {
            ("Campertron's own way of reading settings, search files and imported packages already refused the kind of file the problem needs.",
             "Campertron doesn't use the part of the library where the problem lies, and the files of that kind tried in its tests were already refused with the older version."),
            ("- The automated tests met recreation.gov, email, ntfy and Pushover only as local stand-ins. No message has been sent through the real Pushover service.\n",
             "- The automated tests met recreation.gov, email, ntfy and Pushover only as local stand-ins, and sent no message through the real Pushover service.\n"),
            ("- Settings that need 0.7.1 were exported, imported and sent by Beam in automated tests on one computer, not yet between two.\n",
             "- Settings that need 0.7.1 were exported, imported and sent by Beam in automated tests on one computer only.\n- " + Report + "\n"),
            ("- **Pushover was not yet tried with the real service.** Send a test notification before you rely on it.\n",
             "- **The automated tests didn't use the real Pushover service.** Send a test notification before you rely on it.\n"),
        };

        // every sentence of the fragment that speaks of a test, a platform, a device, a computer or the real service, exactly: one more is a
        // claim nobody checked (the report is not itemized, D209)
        private static readonly string[] ClaimSentencesAllowed =
        {
            "**Pushover** shows push notifications in its own app on your phone or computer.",
            "**Each credential comes from the first source you set up for it:** a file (recommended, for example a Docker secret), the environment variable `CAMPERTRON_PUSHOVER_TOKEN` or `CAMPERTRON_PUSHOVER_USER`, or `Pushover.yaml` itself in plain text.",
            "**Send a test notification** sends one message with the saved settings and says whether Pushover accepted it.",
            "Campertron doesn't use the part of the library where the problem lies, and the files of that kind tried in its tests were already refused with the older version.",
            "How this version was checked",
            "Every change passed the automated build and tests and a scan for known vulnerable packages.",
            "The tests run on Linux; the settings-file, notification, Export and Import and Beam tests also run on Windows.",
            "The desktop app's and the web UI's own tests run on Linux only.",
            "On each platform the table names as tested, the desktop app's own check now also sees its Pushover settings ready to edit, with both credential boxes masked and empty.",
            "The automated tests met recreation.gov, email, ntfy and Pushover only as local stand-ins, and sent no message through the real Pushover service.",
            "Settings that need 0.7.1 were exported, imported and sent by Beam in automated tests on one computer only.",
            Report,
            "**The automated tests didn't use the real Pushover service.** Send a test notification before you rely on it.",
        };

        private const string ClaimWords = @"real Pushover|two computers|between two|one computer|\bWindows\b|\bmacOS\b|\bLinux\b|\bDocker\b|\bUnraid\b|screen reader|\bdevices?\b|\bphones?\b|personal|maintainer|\btest(s|ed|ing)?\b|\btried\b|\bverified\b|\bchecked\b|\bcandidate\b|automated|by hand|manual";

        internal static List<string> ClaimSentences(string Text) =>
            Text.Split('\n').Select(L => Regex.Replace(L, @"^(- |#+ )", "").Trim())
                .SelectMany(L => Regex.Split(L, @"(?<=[.!?])\s+(?=[A-Z*])"))
                .Where(S => Regex.IsMatch(S, ClaimWords, Loose)).ToList();

        internal static List<string> UnlistedClaims(string Text) => ClaimSentences(Text).Except(ClaimSentencesAllowed).ToList();

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Notes() => Read(".github", "release-notes", "v0.7.1.md");
        private static string CandidatePlan() => Read("docs", "ai-context", "v0.7.1-candidate-testing.md");
        private static string Assessment() => Read("docs", "ai-context", "v0.7.1-readiness.md");
        private static string Plan() => Read("docs", "ai-context", "v0.7.1-plan.md");
        private static string Draft() => Read("docs", "ai-context", "v0.7.1-release-notes-draft.md");
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Record() => PublicationTests.RecordII();
        private static string File_() => Read("docs", "ai-context", "history", "validation", "ih_v0.7.1.md");

        // since §II the version's one notes file: D210's fragment, its bytes exactly (the earlier records' tests call it where they said
        // that no fragment existed)
        internal static void OnlyItsFragment()
        {
            Assert.That(Directory.EnumerateFiles(DocumentationTests.Repo(".github", "release-notes"), "v0.7.1*").Select(Path.GetFileName), Is.EqualTo(new[] { "v0.7.1.md" }));
            Assert.That(Sha256(File.ReadAllBytes(DocumentationTests.Repo(".github", "release-notes", "v0.7.1.md"))), Is.EqualTo(FragmentHash), "D210's fragment");
        }

        // §II without the blocks it moved out of the core and without its controls' table, which names the defects it put in copies
        private static string Written()
        {
            string Record_ = Record();
            int Moved = Record_.IndexOf("**The text moved from the core**", StringComparison.Ordinal);
            int Controls = Record_.IndexOf("**The negative controls** [V]", StringComparison.Ordinal);
            int Validation = Record_.IndexOf("**The validation** [V]", StringComparison.Ordinal);
            Assert.That(new[] { Controls, Validation, Moved }, Is.Ordered.Ascending.And.All.GreaterThan(0));
            return Record_[..Controls] + Record_[Validation..Moved];
        }

        // a paragraph of §II from its bold lead to the next bold lead at a line's start
        private static string Paragraph(string Lead)
        {
            string Record_ = Record();
            int Start = Record_.IndexOf("\n" + Lead, StringComparison.Ordinal);
            Assert.That(Start, Is.GreaterThan(0), Lead);
            Match Next = Regex.Match(Record_[(Start + 1)..], @"\n\*\*[^\n]*\*\*");
            return Next.Success ? Record_[(Start + 1)..(Start + 1 + Next.Index)] : Record_[(Start + 1)..];
        }

        private static string Part(string Document, string Heading, string Level = "## ")
        {
            Match Found_ = Regex.Match(Document + "\n" + Level, "\n" + Regex.Escape(Level + Heading) + "\n(.*?)(?=\n" + Regex.Escape(Level) + ")", RegexOptions.Singleline);
            Assert.That(Found_.Success, Is.True, "the section \"" + Heading + "\" exists");
            return Found_.Groups[1].Value;
        }

        private static List<string[]> Rows(string Text, string FirstCell) =>
            Regex.Matches(Text, @"^\| *(" + FirstCell + @") *\|([^\n]*)\|[ \t]*$", RegexOptions.Multiline)
                .Select(M => new[] { M.Groups[1].Value.Trim() }.Concat(M.Groups[2].Value.Split('|').Select(C => C.Trim())).ToArray()).ToList();

        private static string DraftFragment()
        {
            Match Found_ = Regex.Match(Draft(), "<!-- fragment:start -->\n(.*?)<!-- fragment:end -->", RegexOptions.Singleline);
            Assert.That(Found_.Success, Is.True, "the draft has its two marker lines");
            return Found_.Groups[1].Value;
        }

        private static string Sha256(byte[] Bytes) => Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(Bytes));
        private static string Sha256(string Text) => Sha256(System.Text.Encoding.UTF8.GetBytes(Text));

        private static string D210()
        {
            string Log = Read("docs", "ai-context", "history", "decision-log-d181.md");
            return Log[Log.IndexOf("\n### D210\n", StringComparison.Ordinal)..];
        }

        // ---- the rules the tests use ----

        [TestCase("A real Pushover message was delivered to the maintainer's phone.")]
        [TestCase("The forms were tested on Windows and macOS.")]
        [TestCase("Settings were sent by Beam between two physical computers.")]
        [TestCase("The release candidate passed the maintainer's testing in Docker and on Unraid.")]
        [TestCase("The new forms work with a screen reader, as the maintainer checked.")]
        [TestCase("The release candidate passed automated validation and personal testing on every platform.")]
        public void AClaimOfAScenario_IsSeen(string Sentence)
        {
            Assert.That(UnlistedClaims("- " + Sentence + "\n"), Is.Not.Empty);
        }

        [TestCase(Report)]
        [TestCase("Settings that need 0.7.1 were exported, imported and sent by Beam in automated tests on one computer only.")]
        [TestCase("Pushover messages always have normal priority, and a notification that fails isn't sent again before the next start.")]
        public void TheListedSentences_AndThoseWithoutAClaim_AreNoClaim(string Sentence)
        {
            Assert.That(UnlistedClaims("- " + Sentence + "\n"), Is.Empty);
        }

        // ---- the record ----

        [Test]
        public void RecordII_FollowsIH_NamesItsApprovalsAndControls_AndHasNoPlaceholderOrPrivateValue()
        {
            string File = File_();
            // (§II was the file's last record until §IJ, which follows it: V071PublicationTests)
            Assert.That(Regex.Matches(File, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value).Take(2), Is.EqualTo(new[] { "IH", "II" }), "§II follows §IH in its file");
            Assert.That(File, Does.Contain("\n### II. PR #284's completion, and `v0.7.1`'s curated notes (G6, D210)\n"));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(File), Is.LessThan(250_000));
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "§II's own lines");
            Assert.That(Record(), Does.Not.Contain("TBM-").And.Not.Contain("PENDING").And.Not.Contain("INTERIM"), "every placeholder filled");
            Assert.That(Regex.IsMatch(Record(), "@[A-Z0-9_]+@"), Is.False, "no placeholder");
            List<string> Controls = Regex.Matches(Record(), @"(?m)^\| (XK\d{2}) \| [^|\n]+ \| [^|\n]+ \|$").Select(M => M.Groups[1].Value).ToList();
            Assert.That(Controls, Is.EqualTo(Enumerable.Range(1, Controls.Count).Select(I => $"XK{I:00}")).And.Count.GreaterThanOrEqualTo(12));
            Assert.That(Regex.Matches(Record(), @"(?m)^\| XK\d{2} \| [^|\n]+ \| [1-9]\d* failed: ").Count, Is.EqualTo(Controls.Count), "each seen");
            Assert.That(Read("docs", "ai-context", "history", "README.md"), Does.Contain($"the negative controls XK01 to XK{Controls.Count:00} | `validation/ih_v0.7.1.md` |"));
            // no private value: no address but loopback's own, no e-mail address, no home folder, no code
            Assert.That(Regex.Matches(Record(), @"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").Select(M => M.Value).Where(V => V != "127.0.0.1"), Is.Empty);
            Assert.That(Regex.IsMatch(Record(), @"[\w.+-]+@[\w-]+\.[a-z]{2,}"), Is.False, "no e-mail address");
            Assert.That(Record(), Does.Not.Contain("/home/"));
            Assert.That(Regex.IsMatch(Record(), @"\b[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{4}\b"), Is.False, "no setup or pairing code");
            // nothing it claims beyond what happened
            Assert.That(Regex.Matches(Written(), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value).Concat(V070CuratedNotesTests.GateClaims(Written())), Is.Empty);
            Assert.That(Paragraph("**The approvals** [V]"), Does.Contain("\"CAMPERTRON v0.7.1 G6: FINAL CURATED RELEASE NOTES\"")
                .And.Contain("\"Shaun authorizes G6 by executing this prompt.\" \"Complete the final curated release-notes PR autonomously.\" \"Do not begin G7.\"")
                .And.Contain("\"Make only corrections required by verified candidate evidence or release policy.\"")
                .And.Contain("\"Shaun reported:\", then \"testing passed\" in its own quotation marks;")
                .And.Contain("\"Do not claim that Campertron was proven exploitable through the old dependency.\" \"Do not claim every possible malicious YAML input was tested.\"")
                .And.Contain("\"G6 approval is not G7 or publication approval.\" Not authorized by it, and not done: the pre-tag dry run (G7),"));
        }

        [Test]
        public void PR284sChecks_MergeAndCleanup_AreRecorded_AndIHsOwedEvidenceCompleted()
        {
            Assert.That(Paragraph("**PR #284's checks and merge** [V]"), Does.Contain("PR #284 (branch `v0.7.1/candidate-274-acceptance-records`, base `d6354f134021af86dd352548d3769b1a77d9b7ce`, opened on 2026-12-22 at 11:44:02 UTC;")
                .And.Contain("`71209798e67ec6bc33ad877199e4b11e51e8df27` (the documents) and `29f8eef325d0795d75efa4ed4ecc7fbb290cf928` (the tests, the head)")
                .And.Contain("CI #654 (51048901361, `pull_request`, attempt 1, 11:44:05 to 11:55:15 UTC) passed in both jobs.")
                .And.Contain("\"Total 2326: passed 2261, failed 0, not executed 0\"; \"Other test classes the job intends: 37; run: 37; classes with results: 80\"")
                .And.Contain("6,882 unit tests passed and 44 skipped of 6,926, 978 GUI tests passed of 978, 1,075 web tests passed and 6 skipped of 1,081;")
                .And.Contain("It was merged on 2026-12-22 at 11:56:12 UTC as `" + Base_ + "` (parents `d6354f1` and `29f8eef`), a merge commit whose tree is the head's exactly (`4d671b66c730c3c7ae45c96ff5595284259a5ff3`).")
                .And.Contain("Post-merge CI #655 (51051202928, `push`, on `8d05f8f`, attempt 1, 11:56:15 to 12:10:18 UTC) passed in both jobs")
                .And.Contain("No Release run started for either"));
            Assert.That(Paragraph("**The cleanup** [V]"), Does.Contain("the branch `v0.7.1/candidate-274-acceptance-records`, which held no commit `master` lacked")
                .And.Contain("the one stash of 2026-11-28 (`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`) was kept, and is kept by this work."));
            // §IH said its merge was owed to the next record: this one
            Assert.That(PublicationTests.MovedII("§Changes on `master` since `v0.7.0`: the merges"), Does.Contain("PR #284's merge is owed to the next record."));
            Assert.That(PublicationTests.RecordIH(), Does.Contain("merge, post-merge CI and cleanup, to the next record (§II)."));
            Assert.That(Paragraph("**§IH's owed evidence, completed** [V]"), Does.Contain("its row of `../README.md` §Validation record index lacked the file's cell, which this record adds there")
                .And.Contain("§IH itself stays as written, D207 to D209 with it. Candidate #274 stays accepted under D209."));
            Assert.That(Read("docs", "ai-context", "history", "README.md"), Does.Contain("the negative controls XJ01 to XJ14 | `validation/ih_v0.7.1.md` (its file cell added by §II) |"));
        }

        // ---- the fragment ----

        [Test]
        public void TheFragment_Exists_InTheCuratedFormat_AsEr25sSixthRecordedException()
        {
            byte[] Bytes = File.ReadAllBytes(DocumentationTests.Repo(".github", "release-notes", "v0.7.1.md"));
            Assert.That(Bytes.Length, Is.EqualTo(FragmentBytes));
            Assert.That(Sha256(Bytes), Is.EqualTo(FragmentHash), "the bytes D210 names; a change before the tag is its own pull request, with its record");
            Assert.That(Bytes.Take(3), Is.Not.EqualTo(new byte[] { 0xEF, 0xBB, 0xBF }), "no byte-order mark");
            string Text = System.Text.Encoding.UTF8.GetString(Bytes);
            Assert.That(Text, Does.StartWith("## What's new in 0.7.1\n").And.EndWith(".\n").And.Not.EndWith("\n\n").And.Not.Contain("\r"));
            Assert.That(Regex.Matches(Text, @"(?m)^## (.+)$").Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "What's new in 0.7.1", "Upgrading from 0.7.0", "How this version was checked", "Known limitations", "Questions and problems" }));
            Assert.That(Regex.Matches(Text, @"(?m)^### (.+)$").Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "Pushover", "Several providers at once", "What stays as it is", "Export, Import and Beam", "Corrections", "Documentation" }));
            // only curated sections: no generated one, no status line, no archive name of this version
            Assert.That(Regex.IsMatch(Text, @"(?m)^#{1,3} (Downloads|Compatibility|Docker|Verify your download)\b"), Is.False);
            Assert.That(Regex.IsMatch(Text, @"(?m)^# "), Is.False, "no level-one heading");
            Assert.That(Text, Does.Not.Contain("campertron-console-0.7.1").And.Not.Contain("campertron-gui-0.7.1").And.Not.Contain("Pre-release version").And.Not.Contain("SHA256SUMS").And.Not.Contain("Stable release"));
            Assert.That(Read("docs", "ai-context", "engineering-rules.md"), Does.Contain("- A sixth recorded exception (D210, §II): `v0.7.1`'s fragment was merged by G6's records pull request")
                .And.Contain("the draft's text with the maintainer's reported testing and four points limited to what the evidence shows; the merge approves its bytes, the tag's push stays the separate approval to publish, and the rule is unchanged for later versions."));
            Assert.That(Read("CLAUDE.md").Split('\n'), Does.Contain(Er25Line));
            foreach (string Place in new[] { Paragraph("**The fragment** [V]"), D210(), Part(Assessment(), "The curated notes (G6)") })
            {
                Assert.That(Place, Does.Contain("8,766 bytes, SHA-256 `" + FragmentHash + "`"));
            }
        }

        [Test]
        public void TheFragment_IsTheValidatedDraftsText_WithExactlyTheFiveRecordedChanges()
        {
            string Draft_ = DraftFragment();
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(Draft_), Is.EqualTo(8_615));
            Assert.That(Sha256(Draft_), Is.EqualTo(DraftHash), "the draft stays as §IG left it");
            Assert.That(Draft_, Does.Not.Contain(Report));
            string Made = Draft_;
            foreach ((string From, string To) in Changes)
            {
                Assert.That(Regex.Matches(Made, Regex.Escape(From)).Count, Is.EqualTo(1), From);
                Made = Made.Replace(From, To, StringComparison.Ordinal);
            }
            // the draft with the five changes (the report and the two computers' point one replacement) is the fragment, byte for byte
            Assert.That(Made, Is.EqualTo(Notes()));
            Assert.That(Part("\n" + Notes(), "How this version was checked"), Does.EndWith("on one computer only.\n- " + Report + "\n"), "the report last in its section, a point of its own");
            // the record's table, the readiness and the draft's head name them
            string Table = Paragraph("**The fragment** [V]");
            foreach ((string From, string To) in Changes)
            {
                string FromSentence = From.Split('\n')[0].TrimStart('-', ' ');
                Assert.That(Table, Does.Contain(FromSentence[..40]), FromSentence);
            }
            Assert.That(Table, Does.Contain("| How this version was checked: the maintainer's report, a point of its own after them | none | \"" + Report + "\" |"));
            Assert.That(Draft(), Does.Contain("**Since D210 (record §II) the fragment exists:** `.github/release-notes/v0.7.1.md` is the text between the marker lines below with five changes:")
                .And.Contain("The fragment, not this draft, is what the release publishes; this file's text stays as it was written, and the fragment is validated by the release policy."));
            Assert.That(Part(Assessment(), "The curated notes (G6)"), Does.Contain("\"" + Report + "\"").And.Contain("- **Three points made exact:**").And.Contain("- **The YamlDotNet sentence made proportionate:**"));
        }

        [Test]
        public void TheMaintainersReport_IsSaidOnce_AsAReport_AndNoScenarioIsClaimedForIt()
        {
            string Notes_ = Notes();
            Assert.That(Regex.Matches(Notes_, Regex.Escape(Report)).Count, Is.EqualTo(1));
            Assert.That(Notes_, Does.Contain("\n- " + Report + "\n"), "a point of its own");
            Assert.That(Notes_, Does.Not.Contain(V070CuratedNotesTests.Approved), "not v0.7.0's sentence: this report is the maintainer's \"testing passed\"");
            Assert.That(ClaimSentences(Notes_), Is.EqualTo(ClaimSentencesAllowed), "each sentence on tests, platforms, devices and the real service, and no other");
            Assert.That(V071ReadinessTests.Claims(Notes_.Replace(Report, "")), Is.Empty, "no claim the readiness's rules know, but the report");
            Assert.That(V070CuratedNotesTests.OtherTestingClaims(Notes_.Replace(Report, "")), Is.Empty);
            // what it rests on is recorded: G3's and G4's results for candidate #274
            Assert.That(Paragraph("**The sentence on testing** [V]"), Does.Contain("the maintainer's words \"testing passed\"").And.Contain("said as a report and apart from the automated validation, once.")
                .And.Contain("no real Pushover message, no notification seen on a device, no use of the forms on Windows or macOS, no package between two physical computers, no Docker or Unraid test and no screen reader.")
                .And.Contain("candidate #274's automated validation, YW01 to YW11, and the maintainer's personal tests, as they reported them (§IH, D209)."));
            Assert.That(D210(), Does.Contain("\"" + Report + "\"").And.Contain("the instruction's report of the maintainer's words, \"testing passed\""));
            Assert.That(PublicationTests.RecordIH(), Does.Contain("G4 is recorded as passed, as the maintainer reported it; it was not waived (D179)."));
        }

        [Test]
        public void TheFragment_CoversEveryPointTheInstructionNames()
        {
            string Notes_ = Notes();
            foreach (string Point in new[] {
                "Campertron can now notify you with Pushover, and with several providers at once. Email and ntfy work as before",
                "Set it up under **Settings** > **Pushover.yaml** in the desktop app or the web UI, under **Notifications** > **Pushover** in the interactive console, or in `Pushover.yaml` in the settings folder.",
                "**Output** > **Notifications** (`outputTo: Notifications` in `General.yaml`) sends through every provider you turned on, and no other.",
                "Each provider is turned on by its own file: **Enabled** (`enabled: true`) in `Email.yaml`, `Ntfy.yaml` or `Pushover.yaml`.",
                "**Email has an Enabled setting of its own**", "**Nothing turns itself on.**",
                "`outputTo: Email` and `outputTo: Ntfy` mean what they always did",
                "**Export, Import and Beam carry `Pushover.yaml` and the new settings.**", "Pushover's application token and user key are left out unless you choose each one",
                "**An imported token or key goes into a new file that only you can read**", "(package format 2, as Import shows it)",
                "An ntfy server that sends the start of its answer and then stalls no longer holds a notification beyond the time limit",
                "The web UI's Beam page now always reaches the end of a send or a receive by itself.",
                "Settings with a secret (a password, a token, a key or the ntfy topic) that came by Beam are now said to be encrypted for this one transfer, not with a passphrase.",
                "Campertron now uses version 18.1.2 of YamlDotNet", "(CVE-2026-142212)" })
            {
                Assert.That(Notes_, Does.Contain(Point), Point);
            }
            // each link into the guides and examples leads to a heading or file that exists
            List<Match> Links = Regex.Matches(Notes_, @"https://github\.com/ShaunAnthonyHathaway/Campertron/blob/master/([\w./-]+?)(?:#([a-z0-9-]+))?\)").ToList();
            Assert.That(Links, Has.Count.EqualTo(6));
            foreach (Match Link in Links)
            {
                Assert.That(File.Exists(DocumentationTests.Repo(Link.Groups[1].Value.Split('/'))), Is.True, Link.Value);
                if (Link.Groups[2].Success)
                {
                    IEnumerable<string> Anchors = Regex.Matches(Read(Link.Groups[1].Value.Split('/')), @"(?m)^#+ (.+)$")
                        .Select(H => Regex.Replace(H.Groups[1].Value.Trim().ToLowerInvariant(), @"[^\w\- ]", "").Replace(' ', '-'));
                    Assert.That(Anchors, Does.Contain(Link.Groups[2].Value), Link.Value);
                }
            }
        }

        [Test]
        public void TheYamlDotNetFix_IsSaidInProportion_AndTheCompatibilityAsItIs()
        {
            string Corrections = Part("\n" + Notes(), "Corrections", "### ");
            string Yaml = Corrections.Split('\n').Single(L => L.Contains("YamlDotNet", StringComparison.Ordinal));
            Assert.That(Yaml, Is.EqualTo("- Campertron now uses version 18.1.2 of YamlDotNet, the library that reads its YAML files, which corrects a security problem in that library (CVE-2026-142212). " + Changes[0].Fragment));
            Assert.That(Regex.IsMatch(Yaml, @"exploit|vulnerab|attack|malicious|\bevery\b|\ball\b|\bany\b|\bsafe\b|\bproven\b|16\.3\.0", Loose), Is.False, "no claim of exploitability, completeness or safety");
            Assert.That(Paragraph("**YamlDotNet in the notes** [V]"), Does.Contain("It claims neither that the older version could be exploited through Campertron nor that every such file was tried"));
            Assert.That(PublicationTests.RecordIG(), Does.Contain("No product code uses it:").And.Contain("[I] So the published versions were not open to this advisory through these paths, as far as these forms show"));
            // the compatibility: the older modes as before, format 2 refused by older versions, nothing done by itself where a person must act
            string Notes_ = Notes();
            Assert.That(Notes_, Does.Contain("**Campertron 0.7.0 and older can't read these settings.**").And.Contain("an older Campertron refuses the whole package, as a file or by Beam, and changes nothing.")
                .And.Contain("A package without them is written as before, and every Campertron that has Import can read it.")
                .And.Contain("If you go back to 0.7.0 or older with the same settings folder, first set `outputTo` to `Email`, `Ntfy`, `Console` or `HtmlFile`, take the `enabled` line out of `Email.yaml`, and move `Pushover.yaml` to another folder.")
                .And.Contain("until you rename it. An older package that holds such a search can't be imported: rename the search where the package was made, then export or send it again."));
            Assert.That(Regex.IsMatch(Notes_, @"\bautomatic(ally)?\b[^.\n]{0,40}\b(migrat|convert|upgrad|renam)|\bmigrat", Loose), Is.False, "no migration claimed");
            Assert.That(Regex.IsMatch(Notes_, @"(0\.7\.0|older)[^.\n]{0,40}\b(reads?|understands?|supports?) (package )?format 2", Loose), Is.False, "no older version reads format 2");
        }

        [Test]
        public void TheFragment_NamesNothingInternal_ClaimsNoPublication_AndNoLaterWork()
        {
            string Notes_ = Notes();
            Assert.That(Regex.IsMatch(Notes_, @"\b(D\d{2,3}|TD-\d+|ER-\d+|G[1-9]|Y[WSFA]\d\d|X[A-Z]\d\d|PR #\d+|#27[1-4]|dry run|dryrun|candidate #\d+|d6354f1)\b|§", Loose), Is.False, "nothing internal");
            Assert.That(Regex.IsMatch(Notes_, @"\b(Copilot|Shaun|Claude)\b(?!AnthonyHathaway)", Loose), Is.False, "no name of a person or reviewer");
            Assert.That(Regex.IsMatch(Notes_, @"\b(Gotify|Apprise|Discord|Telegram|Slack|webhooks?|installer)\b", Loose), Is.False, "no later version's work");
            Assert.That(Regex.IsMatch(Notes_, @"\b(is|was|has been) (now )?(published|released|tagged)\b", Loose), Is.False, "no publication claimed");
            Assert.That(Notes_, Does.Contain("Before publishing, the downloads and both container images are started"), "of the release's run, not a claim of a publication");
        }

        [Test]
        public void TheReleasePolicysValidation_IsRecorded_WithTheComposedBody_AndItsFunctionsUnchanged()
        {
            string Validation = Paragraph("**The release policy's validation** [V]");
            Assert.That(Validation, Does.Contain("`validate_curated_fragment` accepts the fragment; `check_curated_notes_dir` accepts the folder, 13 fragments;")
                .And.Contain("14,682 bytes, SHA-256 `" + BodyHash + "`, its fifth line `## What's new in 0.7.1`, and `validate_notes` accepts it against the 16 archives `expected_archives` names;")
                .And.Contain("which are candidate #274's `RELEASE_NOTES.md`'s byte for byte but for the version")
                .And.Contain("This is a local composition, not a release run's"));
            Assert.That(D210(), Does.Contain("the composed body is 14,682 bytes, SHA-256 `" + BodyHash + "`"));
            string Policy = Read(".github", "release-policy", "release-policy.sh");
            foreach (string Function in new[] { "validate_curated_fragment()", "check_curated_notes_dir()", "assemble_release_notes()", "validate_notes()", "expected_archives()" })
            {
                Assert.That(Policy, Does.Contain("\n" + Function), Function);
            }
            Assert.That(Directory.GetFiles(DocumentationTests.Repo(".github", "release-notes"), "v*.md"), Has.Length.EqualTo(14));
            Assert.That(Read(".github", "workflows", "release.yml"), Does.Not.Contain("\".github/release-notes/**\""), "a notes file starts no pull-request dry run (the path filter, unchanged)");
        }

        // ---- the decision, the candidate and the gates ----

        [Test]
        public void D210_IsIndexedAndRecorded_AndAuthorizesNoLaterGate()
        {
            string Index = Read("docs", "ai-context", "decisions.md");
            Assert.That(Index, Does.Contain("This file is the current index of the decisions D1 to D216 and the recommendations R1 to R8:").And.Contain("A new decision takes the next free ID, D217 ("));
            string Row = Index.Split('\n').Single(L => L.StartsWith("| D210 |", StringComparison.Ordinal));
            Assert.That(Row, Does.Contain("`v0.7.1`'s curated notes fragment (G6)").And.Contain("\"" + Report + "\"")
                .And.Contain("the pre-tag dry run (G7) and every later gate keep their own approval; nothing published; §II | 2026-12-22 | current | — |").And.EndWith("| [D210](history/decision-log-d181.md#d210) |"));
            Assert.That(Row.Length, Is.LessThanOrEqualTo(1_000));
            string Log = Read("docs", "ai-context", "history", "decision-log-d181.md");
            Assert.That(Regex.Matches(Log, @"(?m)^### (D\d+)$").Select(M => M.Groups[1].Value).TakeLast(7), Is.EqualTo(new[] { "D210", "D211", "D212", "D213", "D214", "D215", "D216" }), "D210 was the log's last record until D211 (§IN); D213 is since §IQ");
            string Record_ = D210();
            Assert.That(Record_, Does.Contain("A release step only: it publishes nothing.").And.Contain("ER-25's sixth recorded exception (after D165's, D179's, D186's, D190's and D201's)")
                .And.Contain("(5) **Not authorized and not done:** the pre-tag dry run (G7), a dispatch, a rerun, another candidate, the tag, a release, a publication, a GHCR change,")
                .And.Contain("The candidate is #274, its source `d6354f1` (D209); the fragment names no candidate."));
            Assert.That(Regex.Matches(Record_, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value).Concat(V070CuratedNotesTests.GateClaims(Record_)).Concat(V070CuratedNotesTests.GateClaims(Row)), Is.Empty, "D210 grants no later gate");
            // D207 to D209 stay as they were written
            Assert.That(Log, Does.Contain("so it does not authorize G6, the curated notes' fragment.").And.Contain("(5) **The candidate's identity:** its source is `d6354f1`"));
        }

        [Test]
        public void TheCandidate_StaysRun274sBuildOfD6354f1_AndNoLaterCommitReplacesIt()
        {
            Assert.That(Paragraph("**The candidate's identity** [V]"), Does.Contain("Release dry run #274 of `d6354f134021af86dd352548d3769b1a77d9b7ce`, accepted under D209; they name no candidate, run or commit.")
                .And.Contain("Candidate #271 stays a failure and #272 accepted and then superseded (D207, D208).")
                .And.Contain("they make no new candidate, and no build of their commit replaces #274."));
            Assert.That(Part(CandidatePlan(), "Candidate #274"), Does.Contain("G6's adds the notes' fragment; neither makes a new candidate or replaces this one."));
        }

        [Test]
        public void TheGates_SayG6Done_AndG7NextWithItsOwnApproval()
        {
            List<string[]> Gates = Rows(Part(CandidatePlan(), "The gates, in order"), @"G\d+");
            Assert.That(Gates.Select(G => G[0]), Is.EqualTo(Enumerable.Range(1, 10).Select(I => $"G{I}")));
            string State(string Gate) => Gates.Single(G => G[0] == Gate)[2];
            Assert.That(State("G6"), Is.EqualTo("**done**: `.github/release-notes/v0.7.1.md` merged by G6's records pull request (ER-25's sixth recorded exception), approved by the maintainer's instruction of 2026-12-22 (D210, record §II)"));
            // (from §II until §IJ G7 was "**next**; not approved, not begun", G8 "not approved", G9 and G10 "not done"; since §IJ G7 passed,
            // G8 and G9 are done and G10 next: V071PublicationTests; since §IK G10's README part is done and its site part next: V071ReadmeTests; since §IL its site part in PR #288: V071WebsiteTests)
            Assert.That(State("G7"), Does.StartWith("**passed**: Release dry run #275"));
            Assert.That(new[] { State("G8"), State("G9") }, Is.All.StartWith("**done**: "));
            Assert.That(State("G10"), Does.Contain("the site's part: PR #288, approved by the maintainer's instruction of 2026-12-23 (record §IL)"));
            Assert.That(CandidatePlan(), Does.Contain("; since §II its curated notes are merged (G6, D210);"));
        }

        // ---- the current documents ----

        [Test]
        public void ThePlanReadinessAndDraft_SayTheNotesAreWritten_AndClaimNoLaterStep()
        {
            string Stands = Part(Plan(), "Where it stands");
            Assert.That(Stands, Does.Contain("- **The curated notes** (§II, D210): `.github/release-notes/v0.7.1.md`, the draft's fragment with the maintainer's reported testing and four points limited to what the evidence shows")
                // (from §II until §IJ "Not made: the pre-tag dry run, the tag and the publication, and every later gate" and the notes' records,
                // then G7, next; from §IJ until §IK the publication made, G10 not begun and next; since §IK the README's edits made, the site's update next: V071ReadmeTests; from §IL until §IM the site's update in PR #288: V071WebsiteTests; since §IM the closeout: V071SiteDeploymentTests)
                .And.Contain("- **The publication** (§IJ): the pre-tag dry run #275 on `5594ee5`")
                .And.Contain("- **The site** (§IL, PR #288): its update (G10's site part), with its own approval:")
                .And.Contain("- **The next step:** none of this plan's: `v0.7.1` is closed (§IM). What the maintainer approved after it is D211's and D212's, in `v0.7.2-plan.md`."));
            string Section = Part(Assessment(), "The curated notes (G6)");
            // (the readiness's first three sections until §IJ, which put the publication before them: V071PublicationTests)
            Assert.That(Regex.Matches(Assessment(), @"(?m)^## (.+)$").Select(M => M.Groups[1].Value).Take(4), Is.EqualTo(new[] { "The publication", "The curated notes (G6)", "Candidate #274 and its acceptance", "Candidate #272, its acceptance and the YamlDotNet fix" }));
            Assert.That(Section, Does.Contain("**Classification of the curated notes: written and validated; the pre-tag dry run (G7) is next, with its own approval.**")
                .And.Contain("on `master` at `" + Base_ + "`, PR #284's merge.")
                .And.Contain("- **Not authorized:** G7 and every later gate, each with its own approval;"));
            foreach ((string Name, string Text) in new[] { ("the plan", Plan()), ("the candidate plan", CandidatePlan()), ("the readiness", Assessment()), ("the draft", Draft()) })
            {
                Assert.That(System.Text.Encoding.UTF8.GetByteCount(Text), Is.LessThan(60_000), Name);
                Assert.That(Text.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), Name);
            }
            foreach ((string Name, string Text) in new[] { ("the plan's state", Stands), ("the readiness's section", Section) })
            {
                Assert.That(Regex.Matches(Text, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value).Concat(V070CuratedNotesTests.GateClaims(Text)), Is.Empty, Name);
            }
            // (the draft's head says that candidate #274 is accepted, D209, which is so; it claims no later gate)
            Assert.That(V070CuratedNotesTests.GateClaims(Draft()[..Draft().IndexOf("<!-- fragment:start -->", StringComparison.Ordinal)]), Is.Empty, "the draft's head");
        }

        [Test]
        public void TheCurrentState_AuthorizesTheNotesAlone_AndNamesG7Next()
        {
            // the current state as §II left it, in the places §IJ rewrote at the publication (PublicationTests.StateUntilIJ); since §IJ: V071PublicationTests
            string Now = PublicationTests.StateUntilIJ();
            Assert.That(Now, Does.Contain("Last verified: 2026-12-22 UTC (after `v0.7.1`'s curated notes, D210, §II; earlier ones: §IH back to §DE; former text: §II)."));
            Assert.That(Now, Does.Contain("- **`v0.7.1`'s curated notes (G6): D210, the fragment `.github/release-notes/v0.7.1.md` from the draft with the maintainer's reported testing, and PR #284's completion (no product code):** PR #285; §II.\n"));
            Assert.That(Now, Does.Contain("PR #284's merge and its post-merge CI #655, which passed, are recorded in §II; PR #285's merge is owed to the next record. The earlier ones: §GF to §IH."));
            Assert.That(Now, Does.Contain("  **Its gates G1 to G6 are done** (§IG to §II):").And.Contain("Not made: the pre-tag dry run (G7) or any later gate."));
            string Authorized = Now.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal));
            Assert.That(Authorized, Is.EqualTo("- Authorized now (the maintainer's instruction of 2026-12-22 UTC for G6, after Microsoft 365 Copilot's review of G5's report): the curated notes' fragment `.github/release-notes/v0.7.1.md` (D210) and its records (§II): PR #284's completion, the fragment's validation and composition, the record tests and the records, their pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            string NotAuthorized = Now.Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "the pre-tag dry run (G7)", "the tag", "a release, a publication", "any dependency or product change", "a rerun", "another dispatch", "another candidate", "publication recovery",
                "any workflow or release-policy change", "the README's publication-time edits", "a site change", "a DNS, Cloudflare or Pages setting", "a change of the container, of `campertron-unraid`, its template or the listing", "a hosted setting or ruleset", "an announcement" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(NotAuthorized, Does.Not.Contain("(G6)"), "G6 is done");
            string Next = Now.Split('\n').Single(L => L.StartsWith("- Next:", StringComparison.Ordinal));
            Assert.That(Next, Does.StartWith("- Next: the maintainer's review of this pull request's report; then, each with the maintainer's own approval, the pre-tag dry run on its merge (G7, one manual dispatch, preferably between 00:00 and 13:30 UTC), the tag (G8),")
                .And.Contain("the notes say only what the automated tests did of them, and the maintainer's testing in the report's words (D210)."));
            Assert.That(Regex.Matches(Now, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value).Concat(V070CuratedNotesTests.GateClaims(Now)), Is.Empty, "the current state grants no gated step");
            Assert.That(Now, Does.Contain("candidate #274 on the fix's merge, accepted (D209, §IH), and its curated notes (D210, §II) are made; its publication is not begun."));
            // the baseline the current state names is test-coverage's of §II
            Match Baseline = Regex.Match(Now, @"- The \.NET validation baseline since §II: ([\d,]+) tests \(([\d,]+) unit, ([\d,]+) GUI, ([\d,]+) web;");
            Assert.That(Baseline.Success, Is.True);
            Assert.That(Read("docs", "ai-context", "test-coverage.md"), Does.Contain("`v0.7.1`'s curated notes (§II, with PR #284's completion; the branch `v0.7.1/g6-curated-notes`) counted the same way: " + Baseline.Groups[2].Value + ", " + Baseline.Groups[3].Value + " and " + Baseline.Groups[4].Value + " cases"));
        }

        [Test]
        public void ThePublishedState_IsRecordedUnchanged_AndNothingOfV071IsPublished()
        {
            Assert.That(Paragraph("**The published state** [V]"), Does.Contain("20 tags, none `v0.7.1`; 18 releases, no draft; `v0.7.0` Latest (release 483757107, immutable, 17 assets, its body 11,814 bytes, SHA-256 `667ff33d0f3cdc7aded9b8e56dd687b34fa6d6d6d49859a3573321d8594d8a99`)")
                .And.Contain("its tag object `e92cb0244078c26965a369cc22856ed8c0f94c6b` on `d3a5d872d368756e251253c6e960bdc53133fffb`")
                .And.Contain("`latest`, `0.7` and `0.7.0` at `sha256:83a52c568ad840819a3ac30d4a1f6e89dd0d30b3a32af76481f7fa8299274949`")
                .And.Contain("Unchanged since §IH."));
            Assert.That(Paragraph("**Where `v0.7.1` stands** [V]"), Does.Contain("Nothing of `v0.7.1` is tagged, released or published: no tag, release or draft, no GHCR `0.7.1`;")
                .And.Contain("No workflow was dispatched by hand for this record, and nothing was rerun. G7 has not begun."));
            // (v0.7.0 was Latest until §IJ, which moved the section; since §IJ v0.7.1 is: V071PublicationTests)
            Assert.That(PublicationTests.MovedIJ("Latest release: `v0.7.0`"), Does.Contain("- **`v0.7.0`, Latest and immutable:**"));
            Assert.That(Read("README.md"), Does.Contain("0.7.1"), "the README's note on the main branch stays until the publication's edits (G10)");
        }

        // ---- the routes, the labels and the core ----

        [Test]
        public void TheRoutesLabelsAndCore_NameRecordII_D210_TheNextFreeLabels_AndTheMovedTextIsKept()
        {
            string Router = DocumentationTests.Router();
            Assert.That(Router, Does.Contain("`decisions.md` (the index of D1 to D216 and R1 to R8;")
                .And.Contain("since §IH candidate #274 on the fix's merge, accepted (D209); since §II its curated notes (D210); since §IJ its pre-tag dry run, tag and publication; its evidence: records §HU, §HV, §HX to §IJ | `v0.7.1-plan.md`; `v0.7.1-readiness.md`; `v0.7.1-release-notes-draft.md` (a draft); `v0.7.1-candidate-testing.md` (a plan); `.github/release-notes/v0.7.1.md` (the fragment) |")
                .And.Contain("New records take the next free label: decisions D217, technical debt TD-103, open questions #69, validation records §IW, §IX and so on (in `history/validation/in_v0.7.2.md`,"));
            string Routing = Read("docs", "ai-context", "task-routing.md");
            Assert.That(Routing, Does.Contain("`.github/release-notes/v0.7.1.md` (`v0.7.1`'s fragment, D210, §II) and its draft, `v0.7.1-release-notes-draft.md` (§IF);")
                .And.Contain("§II (the curated notes, D210);"));
            Assert.That(Routing.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            string History = Read("docs", "ai-context", "history", "README.md");
            Assert.That(History, Does.Contain("§BA to §IV in `validation/`").And.Contain("decisions D1 to D216 and recommendations R1 to R8")
                .And.Contain("A new record takes the next free label: §IW, §IX and so on; D217; R9; TD-103; #69; ER-58; business rule §60.").And.Contain("| D1 to D216, R1 to R8 |")
                .And.Contain("§II (PR #284's completion and `v0.7.1`'s curated notes, D210, 2026-12-22) follows §IH in `validation/ih_v0.7.1.md`; the file stays under its size recommendation. One new label, D210;"));
            Assert.That(Read("docs", "ai-context", "maintainer-procedures.md"), Does.Contain("with the next free label, §IW or later"));
            Assert.That(Read("docs", "ai-context", "technical-debt.md"), Does.Not.Contain("\n| TD-103 |"), "no new debt");
            Assert.That(Read("docs", "ai-context", "open-questions.md"), Does.Not.Contain("\n| #69 |"), "no new question");
            // the core
            string[] Core = { Read("CLAUDE.md"), Read("docs", "ai-context", "README.md"), Current() };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            // §II's own numbers: the core's size until §IJ, which made it smaller (V071PublicationTests)
            Assert.That(Paragraph("**The core** [V]"), Does.Contain("101,793 characters before, 102,191 after (CLAUDE.md, the router and the current state), 37,809 below the 140,000 limit"));
            // the blocks §II moved, each unchanged and named in its place
            string Moved = Record()[Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)..];
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record()), Is.EqualTo(10), "§II holds six blocks of the current state, three of the router and one of CLAUDE.md");
            Assert.That(Regex.Matches(Moved, @"(?m)^- \*\*[^\n]*; `\.\./\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(6));
            Assert.That(Regex.Matches(Moved, @"(?m)^- \*\*[^\n]*; `\.\./\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(3));
            Assert.That(Regex.Matches(Moved, @"(?m)^- \*\*[^\n]*; `\.\./\.\./\.\./CLAUDE\.md`\*\* \(").Count, Is.EqualTo(1));
            Assert.That(PublicationTests.MovedII("The router's maintenance: the next labels"), Does.Contain("decisions D210, technical debt TD-101, open questions #69, validation records §II, §IJ and so on"));
            Assert.That(PublicationTests.MovedII("Release safeguards: ER-25"), Does.Contain("`v0.7.0`'s by D201's); never edit a published body except as approved recovery."));
            Assert.That(PublicationTests.MovedII("The top: Last verified"), Does.Contain("Last verified: 2026-12-22 UTC (after `v0.7.1`'s candidate #274 and its acceptance, D209, §IH;"));
        }
    }
}
