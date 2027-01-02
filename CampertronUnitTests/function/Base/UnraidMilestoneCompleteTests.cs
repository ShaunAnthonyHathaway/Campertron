using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §HF, read as files of the repository: PR #255's checks, merge and cleanup; the Unraid Community Applications
    // milestone's completion in the template repository (G11 to G15), with D194, which makes the template's Beam port optional
    // and supersedes D188 (12) beside D188's kept record; Phases D and E with their limits and the maintainer's report as given;
    // the submission, the listing and the Official designation kept apart; the Docker and troubleshooting guides' Unraid lines;
    // the current state, the plans, the gates and the roadmap; the routes and labels; and the core's headroom with the blocks §HF
    // moved out of it first. Read-only; nothing is run, fetched or written.
    public class UnraidMilestoneCompleteTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Multiline;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Record() => PublicationTests.RecordHF();
        private static string Plan() => Read("docs", "ai-context", "unraid-ca-plan.md");
        private static string Listing => "https://ca.unraid.net/apps/campertron-0z9097h0yswtsh";

        // the claims of the v0.6.1 records' lists that the Unraid milestone's gates made true (§HF): the template's Beam port, the
        // submission and the listing, the Unraid validation, Phases D and E; every other claim of those lists stays false
        internal static readonly string[] TrueSinceHF =
        {
            "the template has its Beam port", "a submission happened", "the Unraid validation passed", "Phases D and E are complete",
            "a Community Applications submission happened", "campertron-unraid is corrected", "Campertron is listed in Community Applications",
        };

        internal static IEnumerable<string> StillFalse(IEnumerable<string> Claims) => Claims.Where(C => !TrueSinceHF.Contains(C)).ToList();

        // the same for a text by its name: a record (§..) or a decision's record (D..) keeps every claim false, as it was written
        internal static IEnumerable<string> StillFalse(string Name, IEnumerable<string> Claims) =>
            Name.StartsWith('§') || System.Text.RegularExpressions.Regex.IsMatch(Name, @"^D\d+$") ? Claims.ToList() : StillFalse(Claims);

        // G11 to G15, which every v0.6.1 record from §GT's to §HE's kept "not approved": since §HF each done, with its own approval
        internal static void G11ToG15Done(IEnumerable<string> Cells, string Because)
        {
            List<string> Done = Cells.ToList();
            Assert.That(Done, Has.Count.EqualTo(5), Because);
            Assert.That(Done, Is.All.StartsWith("**done** (record §HF):"), Because);
            Assert.That(Done.Where(C => !Regex.IsMatch(C, @"\b(approved by the maintainer|the maintainer's (separate |combined )?approval)\b")), Is.Empty, Because + ": each with its own approval");
        }

        // what no current document or §HF may claim after the milestone, each by a rule a sentence says it is seen by
        private static readonly (string What, string Pattern)[] StillUntrue =
        {
            ("the Official designation is granted", @"(?<!\bnot\b[^.\n]{0,30})\b(Campertron|it|the app|the listing) (is|was|has been) (now )?(designated |marked |flagged )?(an )?Official( Container)?\b|\bOfficial (Container )?(designation|status|badge) (is|was|has been) (now )?(granted|given|approved|set)\b"),
            ("the maintainer installed from the listing", @"(?<!\b(no|not|never|intends to)\b[^.\n]{0,40})\b(the maintainer|Shaun|they) (has |have )?(installed|reinstalled) (Campertron )?(from|through) (the listing|Community Applications|the Apps tab)\b"),
            ("a refresh on Unraid passed", @"(?<!\b(no|not|never)\b[^.\n]{0,40})\b(a |the )?refresh( of the campground data)? (on Unraid|on the FUSE path|there) (passed|ran|worked|succeeded)\b|\bPhase D (refreshed|ran a refresh)\b"),
            ("an update between versions was tested", @"(?<!\b(no|not|never)\b[^.\n]{0,40})\b(an )?(update|upgrade) (from one (Campertron )?version to another|between (two )?versions) (passed|was tested|worked|ran)\b|\bupgraded from `?0\.6\.0`? to `?0\.6\.1`?\b"),
            ("an announcement happened", @"(?<!\b(no|not|nothing|never)\b[^.\n]{0,30})\b(was|has been|is now) announced\b|\bpublicly announced\b"),
            ("the Beam port is required", @"(?<!\b(not|no longer|never)\b[^.\n]{0,40})\bBeam (receiving|receive) (port )?(is|stays) (a )?required\b|\bthe Beam port is required\b"),
        };

        private static List<string> Untrue(string Text) => StillUntrue.Where(C => Regex.IsMatch(Text, C.Pattern, Loose)).Select(C => C.What).ToList();

        // §HF without the blocks it moved out of the core, which keep the former text as it was
        private static string Written()
        {
            string Record_ = Record();
            int Moved = Record_.IndexOf("**The text moved from the core**", StringComparison.Ordinal);
            Assert.That(Moved, Is.GreaterThan(0));
            return Record_[..Moved];
        }

        // a paragraph of §HF from its bold lead to the next bold lead at a line's start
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

        private static string Under(string Text, string Heading)
        {
            Match Found_ = Regex.Match(Text + "\n## ", @"\n#{2,3} " + Regex.Escape(Heading) + @"\n(.*?)(?=\n#{2,3} )", RegexOptions.Singleline);
            Assert.That(Found_.Success, Is.True, "the section \"" + Heading + "\" exists");
            return Found_.Groups[1].Value;
        }

        private static List<string[]> Rows(string Text, string FirstCell) =>
            Regex.Matches(Text, @"^\| *(" + FirstCell + @") *\|([^\n]*)\|[ \t]*$", RegexOptions.Multiline)
                .Select(M => new[] { M.Groups[1].Value.Trim() }.Concat(M.Groups[2].Value.Split('|').Select(C => C.Trim())).ToArray()).ToList();

        // ---- the rules the tests use ----

        [TestCase("The Official designation has been granted.", "the Official designation is granted")]
        [TestCase("Campertron is now an Official Container.", "the Official designation is granted")]
        [TestCase("The maintainer installed Campertron from the listing.", "the maintainer installed from the listing")]
        [TestCase("A refresh of the campground data on Unraid passed.", "a refresh on Unraid passed")]
        [TestCase("An update between two versions was tested.", "an update between versions was tested")]
        [TestCase("Campertron was announced.", "an announcement happened")]
        [TestCase("Beam receiving is required.", "the Beam port is required")]
        public void TheStillUntrueClaims_AreSeen(string Sentence, string What)
        {
            Assert.That(Untrue(Sentence), Does.Contain(What));
        }

        [TestCase("The Official designation is pending, not granted.")]
        [TestCase("No installation from the listing itself has been made or observed: the maintainer intends to install from it.")]
        [TestCase("No refresh of the campground data ran there, so a refresh on the FUSE path is untested.")]
        [TestCase("An update from one version to another was not tested.")]
        [TestCase("Nothing was announced.")]
        [TestCase("Beam receiving is not required, and the Web UI port is required.")]
        public void TheirDenials_AreNoClaims(string Sentence)
        {
            Assert.That(Untrue(Sentence), Is.Empty);
        }

        // ---- the record ----

        [Test]
        public void RecordHF_FollowsHE_InItsFile_WithItsLabel_AndHasNoPlaceholderOrPrivateValue()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "hb_v0.6.1.md");
            Assert.That(Regex.Matches(File_, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value).Take(5), Is.EqualTo(new[] { "HB", "HC", "HD", "HE", "HF" }), "§HF follows §HE in its file (since §HG §HG after it: V070PlanTests)");
            Assert.That(File_, Does.Contain("\n### HF. PR #255's completion, and the Unraid Community Applications milestone's completion: D194 (the template's Beam port optional), Phases D and E, the submission and the listing\n"));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(File_), Is.LessThan(250_000), "the file stays under its size recommendation");
            Assert.That(File_.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_004), "no line over 1,000 characters but a quoted core line's");
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "§HF's own lines");
            string Record_ = Record();
            Assert.That(Record_, Does.Not.Contain("@@").And.Not.Contain("PENDING").And.Not.Contain("INTERIM"), "every placeholder filled");
            Assert.That(Regex.Matches(Record_, @"(?m)^\| (UF\d{2}) \| [^|\n]+ \| [^|\n]+ \|$").Select(M => M.Groups[1].Value), Is.EqualTo(Enumerable.Range(1, 13).Select(I => $"UF{I:00}")));
            Assert.That(Regex.Matches(Record_, @"(?m)^\| UF\d{2} \| [^|\n]+ \| (\d+ failed|`check-docs\.sh`)").Count, Is.EqualTo(13), "each seen");
            Assert.That(Read("docs", "ai-context", "history", "README.md"), Does.Contain("the tests; the negative controls UF01 to UF13; the validation;").And.Contain("| §HF, with the text moved from `../current-state.md`"));
            // no private value: no address, no e-mail address, no home folder, no code; the portal's default name is not repeated
            Assert.That(Regex.Matches(Record_, @"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").Select(M => M.Value).Where(V => V != "127.0.0.1"), Is.Empty);
            Assert.That(Regex.IsMatch(Record_, @"[\w.+-]+@[\w-]+\.[a-z]{2,}"), Is.False, "no e-mail address");
            Assert.That(Record_, Does.Not.Contain("/home/"));
            Assert.That(Regex.IsMatch(Record_, @"\b[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{4}\b"), Is.False, "no setup or pairing code");
            Assert.That(Paragraph("**The submission** [V]"), Does.Contain("changed from its default, made from the account's forum name, to `Campertron`"), "the default named by what it was, never by its value");
            Assert.That(Paragraph("**The evidence**"), Does.Contain("`~/campertron-unraid-evidence/`").And.Contain("No password, cookie, token, setup code or browser profile is kept."));
            // nothing it claims beyond what happened
            Assert.That(Untrue(Written()), Is.Empty);
            Assert.That(V061PublicationTests.Claims(Written()), Does.Not.Contain("an announcement happened").And.Not.Contain("a person tested the published release"));
            Assert.That(Paragraph("**The approval** [V]"), Does.Contain("a documentation-only task").And.Contain("Not authorized by it, and not done: a product change, `v0.7.0` work,")
                .And.Contain("a change of `campertron-unraid`, its template or the listing, contact with Community Applications' moderators, a comment on #210, a hosted setting and a public announcement."));
        }

        [Test]
        public void PR255sChecksMergeAndCleanup_AreRecorded_WithItsTreeTheHeadsAndNoReleaseOrPagesRun()
        {
            string Merge = Paragraph("**PR #255's checks and merge** [V]");
            Assert.That(Merge, Does.Contain("`710eac10b8ac98f1342ead23ff8fa7b4c3c01c16` the tests and `aeb21a7bb06a613b5500f518631180f7b022b76c` the records, its head")
                .And.Contain("CI #589 (49013779759, `pull_request`, attempt 1, 19:03:48 to 19:14:31 UTC)").And.Contain("the tested merge `e9eeb1a2741d35a41bd985c2faad765477951ac8` (parents `d0d910f` and `aeb21a7`, tree `bf70b4b834ceb50f3c716fbe2729a603673c526d`)")
                .And.Contain("`CampertronUnitTests` 6,054 passed and 44 skipped of 6,098, `CampertronGUITests` 880 of 880, `CampertronWebTests` 955 passed and 5 skipped of 960")
                .And.Contain("\"Total 1950: passed 1887, failed 0, not executed 0\"")
                .And.Contain("merged on 2026-12-12 at 19:14:54 UTC as `13c30c361e004cfc8161efa1f687def67f4281b9` (parents `d0d910f` and `aeb21a7`), a merge commit whose tree is the tested merge's and the head's exactly (`bf70b4b834ceb50f3c716fbe2729a603673c526d`)")
                .And.Contain("Post-merge CI #590 (49014922332, `push`, on `13c30c3`, attempt 1,")
                .And.Contain("No Release dry run (its path filter) and no Pages run").And.Contain("Nothing was dispatched or rerun."));
            Assert.That(Paragraph("**The cleanup** [V]"), Does.Contain("`v0.6.1/website-deployment-records`").And.Contain("is deleted locally and remotely and the references pruned").And.Contain("the one stash of 2026-11-28 kept"));
            // §HE owed it to this record
            Assert.That(PublicationTests.RecordHE(), Does.Contain("this pull request's checks, merge, post-merge CI and cleanup, to the next record"));
            Assert.That(Paragraph("**The published state** [V]"), Does.Contain("`6376b3cb0b1806cefb890b53c3c372dbaefa92be`").And.Contain("`f924961cd31d716e5c082fa614b7e86be909957a65e32c1ba85a2a36bee5361b`")
                .And.Contain("`0.6.1`, `0.6` and `latest` at `sha256:61f32d4afc3219bc905baef44dc281a03917ba872637655d2c87f8544274fff8`").And.Contain("the last Release run still #247. This pull request changes none of them."));
        }

        // ---- the milestone ----

        [Test]
        public void TheMilestone_IsRecordedFromTheTemplateRepository_ByItsPullRequests_WithD194AndThePhasesLimits()
        {
            string Milestone = Paragraph("**The milestone in the template repository** [V]");
            Assert.That(Milestone, Does.Contain("`main` `8544b8632db0e92039515b57c023da229d30d60a`, tree `fcfb87fe133479b2b047d12d230320cf6cbcc4b4`").And.Contain("nothing there was changed from here"));
            List<string[]> Prs = Rows(Milestone, @"#\d+");
            Assert.That(Prs.Select(P => P[0]), Is.EqualTo(new[] { "#5", "#6", "#7", "#8", "#9", "#10", "#12" }), "the template repository's pull requests after Phase C, in order");
            Assert.That(Prs.Select(P => P[1]), Is.All.Match(@"^`[0-9a-f]{40}`$"), "each merge by its full commit");
            Assert.That(Prs[0][1], Is.EqualTo("`2af803044ea4f130a6a78348768467a1c59ddaa6`"));
            Assert.That(Prs[6][1], Is.EqualTo("`8544b8632db0e92039515b57c023da229d30d60a`"));
            Assert.That(Milestone, Does.Contain("#12's checks: CI 49051942868 (`pull_request`, its head `3476dc0`) and 49051980223 (`push`, `8544b86`), both a success."));
            Assert.That(Paragraph("**G11 and D194** [V]"), Does.Contain("superseding D188 (12)'s required \"Beam receive port\" (D194; D188's record is kept, with a dated note beside it")
                .And.Contain("\"Allows other computers on your home network to send Campertron settings to this installation. The receiver listens only during a transfer session and stops after one transfer or a timeout. Not needed for normal Campertron use.\"")
                .And.Contain("`Required` `false`").And.Contain("a blank field uses the `Default` and Remove leaves the entry out of the saved template").And.Contain("The image's `EXPOSE` of 8790 and 8791 publishes neither"));
            Assert.That(Paragraph("**The private template on Unraid 7.4.1** [V]"), Does.Contain("inside its network namespace only 8790 listened, so a published Beam port starts no receiver")
                .And.Contain("With Remove chosen, only 8790 was published. With the field cleared, 8791 was still published, from the `Default`."));
            string PhaseD = Paragraph("**Phase D** [V]");
            Assert.That(PhaseD, Does.Contain("passed within its approved scope, with no Campertron or template defect").And.Contain("its setup code never seen by Claude")
                .And.Contain("Not run: a refresh of the campground data, so the cache stage and a refresh on the FUSE path are untested there.")
                .And.Contain("a second `--monitor` refused with exit code 1").And.Contain("a send to 8791 was refused and one to 9791 delivered"));
            string PhaseE = Paragraph("**Phase E** [V]");
            Assert.That(PhaseE, Does.Contain("a forced update re-pulled the same `0.6.1` image (0 bytes)").And.Contain("An update from one version to another was not tested")
                .And.Contain("Docker's behavior, not Campertron's").And.Contain("`chown -R 99:100` on the test folder alone repaired it").And.Contain("The sign-in was checked by its redirect only."));
            // the maintainer's report, as given: no scenario or platform added
            Assert.That(Paragraph("**The maintainer's own tests** [V]"), Does.Contain("the maintainer reported that the Unraid installation passed their own testing against their Linux and Windows computers, in every combination they tested")
                .And.Contain("The report names no further scenario or platform, and this record adds none."));
            Assert.That(Paragraph("**Limitations:**"), Does.Contain("No refresh of the campground data ran there, so a refresh on the FUSE path is untested; the image update was a re-pull of the same image, not an update between two versions")
                .And.Contain("No installation from the listing itself has been made or observed: the maintainer intends to install from it; it is not recorded as made."));
        }

        [Test]
        public void TheSubmissionTheListingAndTheOfficialDesignation_AreFourStatesKeptApart_TheDesignationPending()
        {
            Assert.That(Paragraph("**The submission** [V]"), Does.Contain("Submit for Review, pressed once at 22:36:20 UTC, returned submission 1133 with the status `auto_approved`")
                .And.Contain("Confirm Submission asked for no 2FA acknowledgement").And.Contain("Nothing was resubmitted."));
            string Listed = Paragraph("**The listing** [V]");
            Assert.That(Listed, Does.Contain("the page `" + Listing + "` answers 200, titled \"Campertron for Unraid\"")
                .And.Contain("exactly one Campertron entry, first seen in that build: `Repo` \"Campertron\"").And.Contain("`--web` as `PostArgs`, `--user 99:100` as `ExtraParams`")
                .And.Contain("no `Official` key").And.Contain("Beam receiving 8791 (`Required` false, `Display` always, the approved description)")
                .And.Contain("Four states kept apart: the submission (made once), its auto-approval (the portal's answer), the catalog's publication (the listing above) and the Official Container designation (not granted). A listing needs no designation."));
            Assert.That(Paragraph("**The Official Container designation** [V]"), Does.Contain("`unraid/community.applications` #210, \"Request Official Container designation for Campertron\", created on 2026-12-13 at 01:16:36 UTC")
                .And.Contain("pending, not granted").And.Contain("It is optional and blocks nothing.").And.Contain("it is left unanswered"));
            Assert.That(Part(Plan(), "The portal, the GitHub App and the submission's boundary"), Does.Contain("These are four separate states: the submission (made), its auto-approval (the portal's), the catalog's publication (the listing) and the Official Container designation (not granted). The designation is not needed for a listing")
                .And.Contain("A comment, a follow-up or other contact needs its own approval."));
            foreach ((string Name, string Text) in new[] { ("current-state.md", Current()), ("unraid-ca-plan.md", Plan()), ("docs/docker.md", Read("docs", "docker.md")), ("docs/troubleshooting.md", Read("docs", "troubleshooting.md")) })
            {
                Assert.That(Untrue(Text), Is.Empty, Name);
            }
        }

        [Test]
        public void TheSecretsPrecedence_IsReviewedAgainstTheCode_AndNothingChanged()
        {
            string Review = Paragraph("**The secrets' precedence, reviewed** [V]");
            Assert.That(Review, Does.Contain("`SmtpPassword` (`CampertronLibrary/function/Base/SmtpPassword.cs`) chooses `smtpPasswordFile` when `Email.yaml` has that key, with any value; else `CAMPERTRON_EMAIL_PASSWORD` when it is set, even to nothing")
                .And.Contain("No discrepancy in Campertron's documents; nothing changed; no secret's value was read.").And.Contain("its correction is that repository's, with its own approval."));
            // the plan's order, corrected by §GM, is the one the record names
            Assert.That(Plan(), Does.Contain("a configured `smtpPasswordFile` or `tokenFile` is read before the environment variable, so an empty environment variable does not shadow a configured secret file."));
            Assert.That(File.ReadAllText(DocumentationTests.Repo("CampertronLibrary", "function", "Base", "SmtpPassword.cs")), Does.Contain("SmtpPasswordProblem.EnvironmentEmpty"));
        }

        // ---- D194 and D188 ----

        [Test]
        public void D194_IsIndexedAndRecorded_AndD188sRecordIsKept_WithItsSupersessionBesideIt()
        {
            string Index = Read("docs", "ai-context", "decisions.md");
            string Row = Index.Split('\n').Single(L => L.StartsWith("| D194 |", StringComparison.Ordinal));
            Assert.That(Row, Does.Contain("The Unraid template's Beam port is optional").And.Contain("supersedes D188 (12)'s required \"Beam receive port\"").And.Contain("[D194](history/decision-log-d181.md#d194)"));
            string D188 = Index.Split('\n').Single(L => L.StartsWith("| D188 |", StringComparison.Ordinal));
            Assert.That(D188, Does.Contain("| current (published, §HB; amends D148, D154, D187; (12) superseded by D194) | D189 (the Send step); D194 (the port optional) |"));
            Assert.That(Index, Does.Contain("A new decision takes the next free ID, D215").And.Contain("the decisions D1 to D214 and").And.Not.Contain("| D215 |"));
            string Log = Read("docs", "ai-context", "history", "decision-log-d181.md");
            Assert.That(Log.IndexOf("\n### D194\n", StringComparison.Ordinal), Is.GreaterThan(Log.IndexOf("\n### D193\n", StringComparison.Ordinal)), "D194's record after D193's");
            string Record194 = Log[Log.IndexOf("\n### D194\n", StringComparison.Ordinal)..];
            Assert.That(Record194, Does.Contain("A records decision here: it changes no Campertron product file, image, protocol, setting or default.")
                .And.Contain("`Required` `false`").And.Contain("Not needed for normal Campertron use.\"").And.Contain("D188's other points stand"));
            // D188's record unchanged, (12)'s required port kept; the note beside it, after it and before D189
            int Start = Log.IndexOf("\n### D188\n", StringComparison.Ordinal), Note = Log.IndexOf("\n**Note, 2026-12-13 UTC (recorded by `validation/hb_v0.6.1.md` §HF; the record above is unchanged):**", StringComparison.Ordinal), Next = Log.IndexOf("\n### D189\n", StringComparison.Ordinal);
            Assert.That(Start, Is.GreaterThan(0).And.LessThan(Note));
            Assert.That(Note, Is.LessThan(Next));
            Assert.That(Log[Start..Note], Does.Contain("named \"Beam receive port\"").And.Contain("`Required` `true`"), "D188 (12) as it was approved");
            Assert.That(Log[Note..Next], Does.Contain("is superseded by D194").And.Contain("The rest of D188 stands."));
        }

        // ---- the guides ----

        [Test]
        public void TheDockerGuide_NamesTheListingAndTheAppsTab_TheBeamPortOptional_AndKeepsTheManualGuidance()
        {
            string Guide = Read("docs", "docker.md");
            string Unraid = Under(Guide, "Unraid");
            Assert.That(Unraid, Does.StartWith("\nCampertron is in Unraid's Community Applications ([its listing](" + Listing + ")): in Unraid's **Apps** tab, search for Campertron and install it."));
            Assert.That(Unraid, Does.Contain("- **Beam receiving** `8791`, optional: only to receive settings by Beam from another computer ([Beam in a container](#beam-in-a-container)). Campertron listens on it only while a receiver is on, and needs it for nothing else.")
                .And.Contain("To leave it out, choose **Remove** beside it before you apply; a field left empty still maps `8791`. If you map another host port, type that one when you receive.")
                .And.Contain("- **Web UI port** `8790`, required.").And.Contain("`/mnt/user/appdata/campertron/config` for `/config`").And.Contain("`/mnt/user/appdata/campertron/cache` for `/cache`")
                .And.Contain("Keep both ports on your trusted home network, and never forward them from your router.")
                .And.Contain("`chown -R 99:100` on Campertron's own `appdata` folder, never on `appdata` itself")
                .And.Contain("[The template's guide](https://github.com/ShaunAnthonyHathaway/campertron-unraid#readme)"));
            Assert.That(Unraid, Does.Not.Contain("not yet listed"));
            // the template sets no secret variable: the recommended file first, the web UI's SMTP password named as plain text (TD-49), no token in the web UI
            Assert.That(Unraid, Does.Contain("The template sets no password or token variable: use a password or token file ([Secrets and environment variables](#secrets-and-environment-variables)), or enter the SMTP password, Pushover's credentials or a token for OpenClaw or the webhook in the web UI, which keeps them in plain text in the provider's file."));
            // the manual guidance stays for everyone else: the ports' table, EXPOSE publishing nothing, Beam in a container, the two users
            Assert.That(Guide, Does.Contain("| 8791 | a Beam receiver, only while one is on | no: you publish it deliberately |").And.Contain("The image names both ports, which publishes neither.")
                .And.Contain("A container you start yourself runs as user ID 1654 (the image's own user)"));
            Assert.That(Under(Guide, "Beam in a container"), Does.Contain("Publish the Beam port when you start the container"));
            // never required, never forwarded from a router, nothing said of EXPOSE as publishing
            const string Forward = @"(?<!\b(never|don't|do not|not)\b[^.\n]{0,40})\bforward(ing)? (it|them|the (Beam )?ports?|8791)\b[^.\n]{0,30}\b(router|internet)\b";
            Assert.That(Regex.Matches(Guide, Forward, Loose).Select(M => M.Value), Is.Empty);
            Assert.That(Regex.IsMatch("Forward the Beam port from your router.", Forward, Loose), Is.True);
            Assert.That(Untrue(Guide), Is.Empty);
            Assert.That(Regex.IsMatch(Guide, @"\bEXPOSE\b[^.\n]{0,60}\bpublish(es)? (the |a )?(host )?port", Loose), Is.False);
            Assert.That(Read("docs", "troubleshooting.md"), Does.Contain("- On Unraid, install Campertron from Community Applications ([Docker guide](docker.md#unraid)). A refresh of the campground data on Unraid's `appdata` share, and an update from one Campertron version to another there, were not tested."));
            // the README leads there, unchanged; the published notes keep their words; the site names no Unraid
            Assert.That(Read("README.md"), Does.Contain("[The Docker guide](docs/docker.md) covers the folders and their permissions,").And.Contain("[Beam in a container](docs/docker.md#beam-in-a-container) and Unraid.").And.Not.Contain("Community Applications"));
            Assert.That(Read(".github", "release-notes", "v0.6.1.md"), Does.Contain("**Campertron is not yet listed in Unraid Community Applications.**"), "the published notes are immutable");
            Assert.That(Directory.GetFiles(DocumentationTests.Repo("site"), "*.html", SearchOption.AllDirectories).Select(File.ReadAllText).Where(T => T.Contains("Unraid", StringComparison.Ordinal)), Is.Empty);
        }

        // ---- the current state, the plans, the gates and the roadmap ----

        [Test]
        public void TheCurrentState_SaysTheMilestoneIsComplete_V070Next_AndAuthorizesTheseRecordsAlone()
        {
            string Now = Current();
            // (until §HG the top, the master line, PR #255's merge, the authorization and the next step said what follows; since
            // §HG v0.7.0's PR A: those lines moved unchanged to §HG, V070PlanTests reads their successors)
            Assert.That(PublicationTests.MovedHG("The top: Last verified"), Does.Contain("Last verified: 2026-12-13 UTC (after the Unraid Community Applications milestone's completion, §HF;"));
            Assert.That(PublicationTests.MovedHG("Repository: `master`"), Does.Contain("its deployment's record (§HE) and the Unraid milestone's closing records with the Docker guide's Unraid section (§HF); no product file changed."));
            // (from §HG until §HH the master line named §HF and §HG and the merges line PR #256's; both moved unchanged to §HH)
            Assert.That(PublicationTests.MovedHH("Repository: `master`"), Does.Contain("the Unraid milestone's closing records with the Docker guide's Unraid section (§HF) and `v0.7.0`'s decisions and plan (§HG); no product file changed."));
            Assert.That(PublicationTests.MovedHH("§Changes on `master` since `v0.6.1`: the merges"), Is.EqualTo("PR #256's merge is recorded in §HG; PR #257's is owed to the next record. The earlier ones: §GF to §HF."));
            // (until §HQ, which moved the line when `v0.7.0` was published)
            Assert.That(PublicationTests.MovedHQ("Repository: `master` and its account"), Does.Contain("plus the records, README, guides and site since its publication (§HB to §HG)"));
            string Changes = PublicationTests.ChangesSinceV061UntilHQ();
            Assert.That(Changes, Does.Contain("- **The Unraid Community Applications milestone complete: its records, D194 (the template's Beam port optional) and the Docker guide's Unraid section:** PR #256; §HF.")
                .And.Contain("since §HF the guides name the Unraid listing."));
            // (the line as it stood until §HL, which moved it)
            Assert.That(PublicationTests.MovedHL("§Changes on `master` since `v0.6.1`: README and site"), Does.Contain("Since §HF the Docker and troubleshooting guides name the Unraid listing; the README leads there, and the site names no Unraid, so neither changed."));
            string Position = Part(Now, "Roadmap position");
            Assert.That(Position, Does.Contain("- **The Unraid Community Applications milestone is complete** (2026-12-13, §HF; D184, D187, D188, D194; `unraid-ca-plan.md`): Campertron is listed in Community Applications (submission 1133, `auto_approved`; `" + Listing + "`)")
                .And.Contain("The Official Container designation, not needed for a listing, is requested (#210) and pending."));
            Assert.That(PublicationTests.MovedHG("Roadmap position: authorized now, and not authorized").Split('\n')[0], Is.EqualTo(
                "- Authorized now (the maintainer's instruction of 2026-12-13 UTC: the Unraid milestone's documentation and record reconciliation): its records (§HF, D194) and the Docker and troubleshooting guides' Unraid lines, their pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            string NotAuthorized = PublicationTests.MovedHG("Roadmap position: authorized now, and not authorized").Split('\n')[1];
            Assert.That(NotAuthorized, Does.StartWith("  Not authorized and not begun:"));
            foreach (string Closed in new[] { "a rerun", "another dispatch", "publication recovery", "another candidate or version", "a change of the notes or the product", "a change of `campertron-unraid`, its template or the listing",
                "a resubmission", "a comment on #210 or other contact with Community Applications", "a hosted setting or ruleset", "`v0.7.0` or later work and an announcement" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(PublicationTests.MovedHG("Roadmap position: what is next"), Does.Contain("- Next: Microsoft 365 Copilot's review of this report. `v0.7.0`, the desktop-managed web interface (D144, D169), is the next release; it starts only with its own approval, and nothing later is pulled forward. The public announcement stays deferred (no version assigned, D169)."));
            Assert.That(Regex.Matches(Position, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
            Assert.That(Part(Now, "Open risks"), Does.Contain("- **The Unraid milestone and container Beam (D187 to D194; §GL to §HF):**")
                .And.Contain("untested there: a refresh of the campground data on its FUSE path, an update between two versions and a real notification."));
            // (from §HF until §HM, moved unchanged to §HM)
            Assert.That(PublicationTests.MovedHM("Open risks: the Unraid milestone and container Beam"), Does.Contain("Untested on Unraid: a refresh of the campground data on its FUSE path, an update between two versions and a real notification;"));
            Assert.That(Part(Now, "Roadmap boundaries"), Does.Contain("it is **COMPLETE** since 2026-12-13 (§HF): Campertron is listed.").And.Contain("`v0.7.0` Desktop-managed Web interface"));
            // what stays false: no announcement, no designation, no installation from the listing, no version after v0.6.1
            foreach ((string Name, string Text) in new[] { ("current-state.md", Now), ("v0.6.1-plan.md", Read("docs", "ai-context", "v0.6.1-plan.md")), ("unraid-ca-plan.md", Plan()),
                ("v0.6.1-readiness.md", Part(Read("docs", "ai-context", "v0.6.1-readiness.md"), "The publication")), ("v0.6.1-candidate-testing.md", Read("docs", "ai-context", "v0.6.1-candidate-testing.md")),
                ("roadmap-plans.md", Read("docs", "ai-context", "roadmap-plans.md")) })
            {
                Assert.That(StillFalse(V061PublicationTests.Claims(Text).Where(C => C is not ("the site names v0.6.1" or "the site was deployed"))), Is.Empty, Name);
                Assert.That(Untrue(Text), Is.Empty, Name);
            }
            Assert.That(Regex.IsMatch(Now, @"`v0\.7\.0` (is|was) (begun|started|in work|implemented)\b", Loose), Is.False, "v0.7.0 not begun");
        }

        [Test]
        public void ThePlanTheGatesAndTheRoadmap_SayTheMilestoneIsComplete_EachGateWithItsOwnApproval()
        {
            string Plan_ = Plan();
            Assert.That(Part(Plan_, "Where it stands"), Does.StartWith("\n- **The milestone is complete** (2026-12-13 UTC, §HF; D194): Campertron is listed in Unraid's Community Applications, `" + Listing + "`")
                .And.Contain("Until §HF it stood as follows, each bullet as it was last written:").And.Contain("**The milestone is paused**"));
            string Design = Part(Plan_, "The template's design");
            Assert.That(Design, Does.Contain("| Ports | two: TCP 8790 to 8790, \"Web UI port\", required; TCP 8791 to 8791, \"Beam receiving\", optional (D194;")
                .And.Contain("Beam receiving (D194): a `Config` named \"Beam receiving\" with `Type` `Port`, `Target` 8791, `Default` 8791, `Mode` `tcp`, `Display` `always`, `Required` `false`, `Mask` `false`")
                .And.Contain("Until D194 the entry was D188 (12)'s: named \"Beam receive port\", `Required` `true`, in this section's words until §HF:\n  The Beam receive port (D188 (12)):"));
            Assert.That(Record(), Does.Contain("its Ports row until §HF \"two: TCP 8790 to 8790, \"Web UI port\"; TCP 8791 to 8791, \"Beam receive port\" (D188; not in the merged template until `v0.6.1` is published)\""));
            string Testing = Part(Plan_, "The staged testing plan");
            Assert.That(Testing, Does.Contain("Since §HF all seven are passed or done.").And.Contain("Not run: a refresh of the campground data.")
                .And.Contain("**Done** on 2026-12-12 (§HF): made once, submission 1133, `auto_approved`; listed by the next catalog build."));
            Assert.That(Part(Plan_, "Open questions and evidence limits"), Does.Contain("- Still open after §HF, none of them part of the milestone:")
                .And.Contain("Only a re-pull of the same image ran; an update from one Campertron version to another on Unraid is untested."));
            List<string[]> Gates = Rows(Part(Read("docs", "ai-context", "v0.6.1-candidate-testing.md"), "The gates, in order"), @"G\d{1,2}");
            Assert.That(Gates.Select(G => G[0]), Is.EqualTo(Enumerable.Range(1, 15).Select(N => "G" + N.ToString(System.Globalization.CultureInfo.InvariantCulture))));
            Assert.That(Gates[9][2], Does.EndWith("**G10 done**"), "G10");
            G11ToG15Done(Gates.Skip(10).Select(G => G[2]), "G11 to G15");
            Assert.That(Gates[10][2], Does.Contain("pull request #5 (`2af80304`)").And.Contain("(D194, which supersedes D188 (12)'s required port)"), "G11");
            Assert.That(Gates[14][2], Does.Contain("submission 1133, `auto_approved`"), "G15");
            Assert.That(Read("docs", "ai-context", "v0.6.1-plan.md"), Does.Contain("  Since §HF G11 to G15 are done, each with its own approval, and the Unraid milestone is complete:")
                .And.Contain("Since D194 (§HF) the template's entry is \"Beam receiving\", `Required` `false`"));
            Assert.That(Part(Read("docs", "ai-context", "v0.6.1-readiness.md"), "The publication"), Does.Contain("  Since §HF (2026-12-13) G11 to G15 are done, each with its own approval, and the Unraid milestone is complete"));
            Assert.That(Read("docs", "ai-context", "roadmap-plans.md"), Does.Contain("**Complete** since 2026-12-13 (record §HF):").And.Contain("`v0.7.0` is next."));
        }

        // ---- the routes, the labels and the core ----

        [Test]
        public void TheRoutesAndLabels_NameRecordHF_D194_AndTheNextFreeLabels()
        {
            string Router = DocumentationTests.Router();
            Assert.That(Router, Does.Contain("`decisions.md` (the index of D1 to D214 and R1 to R8;")
                .And.Contain("since D194 the optional Beam port, the phases passed, the submission, the listing and the completion; its evidence: records §GL, §GM, §HF | `unraid-ca-plan.md` |")
                .And.Contain("§HF (the completion), §GK; decisions D59, D184, D187, D188, D194;")
                .And.Contain("New records take the next free label: decisions D215, technical debt TD-102, open questions #69, validation records §IU, §IV and so on (in `history/validation/in_v0.7.2.md`, started when `ih_v0.7.1.md` neared"));
            string History = Read("docs", "ai-context", "history", "README.md");
            Assert.That(History, Does.Contain("§BA to §IT in `validation/`").And.Contain("decisions D1 to D214 and recommendations R1 to R8").And.Contain("A new record takes the next free label: §IU, §IV and so on; D215; R9; TD-102;")
                .And.Contain("| D1 to D214, R1 to R8 |")
                .And.Contain("§HF (PR #255's completion and the Unraid Community Applications milestone's completion, with D194, 2026-12-13) follows §HE; the file stays under its size recommendation."));
            Assert.That(Read("docs", "ai-context", "maintainer-procedures.md"), Does.Contain("with the next free label, §IU or later"));
            Assert.That(Read("docs", "ai-context", "open-questions.md"), Does.Not.Contain("\n| #69 |"), "no new question");
            Assert.That(Read("docs", "ai-context", "technical-debt.md"), Does.Not.Contain("| TD-102 |"), "no new item");
        }

        [Test]
        public void TheCore_KeepsItsHeadroom_AndRecordHFHoldsTheTextItMovedFirst()
        {
            string[] Core = { Read("CLAUDE.md"), Read("docs", "ai-context", "README.md"), Read("docs", "ai-context", "current-state.md") };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_850), "at least the margin §GS left (3,850)");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            Assert.That(Paragraph("**The core's headroom** [V]"), Does.Contain("At `13c30c3` the core was 119,873 characters (`CLAUDE.md` 44,915, the router 50,714, `current-state.md` 24,244): 6,127 below the tests' cap of 126,000")
                .And.Contain("is 120,800 after it (44,915, 50,849 and 25,036)")
                .And.Contain("5,200 below the tests' cap of 126,000, 9,200 below the policy's warning at 130,000 and 19,200 below its limit of 140,000"), "as the core was after §HF's pull request; since §HG V070PlanTests reads it");
            string Record_ = Record();
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record_), Is.EqualTo(13), "§HF holds nine blocks of the current state and four rows of the router");
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(9));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(4));
            Assert.That(PublicationTests.MovedHF("Roadmap position: the Unraid milestone, `v0.6.1` and candidate #245"), Does.StartWith("- **The Unraid Community Applications milestone is paused on a proven container Beam defect**"));
            Assert.That(PublicationTests.MovedHF("Repository: the validation baseline"), Does.StartWith("- The .NET validation baseline since §HE: 7,938 tests (6,098 unit,"));
            Assert.That(PublicationTests.MovedHF("The router's maintenance: the next labels"), Does.Contain("decisions D194, technical debt TD-91, open questions #68, validation records §HF, §HG and so on"));
            // each rewritten place of the current state names §HF
            // (since §HH a place it rewrote names §HH alone, and §HH keeps the line it replaced, with the records that line named)
            Assert.That(Regex.Matches(Current() + "\n" + PublicationTests.StateUntilHH(), @"(Former (text|lines|line)|former text|The full text): [^\n]*§HF\b", Loose).Count, Is.GreaterThanOrEqualTo(10));
        }
    }
}
