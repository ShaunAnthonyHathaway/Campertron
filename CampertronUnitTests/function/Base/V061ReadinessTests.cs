using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // v0.6.1's readiness (D188, record §GP), read as files of the repository: the readiness assessment classifies the release
    // once, audits the merged implementation against D188 point by point, gives every finding one class and authorizes
    // nothing; the release notes' draft is a draft that says what a user of a container needs (the published port, the mapped
    // host port, the trusted network, never the router) and claims no publication, no Unraid result, no listing and no template
    // change; the candidate plan is a plan in which nothing is run or approved; no fragment, tag or project file names 0.6.1;
    // nothing of v0.7.0 entered; the current state authorizes the readiness work alone; record §GP holds PR #239's completion,
    // its failed Release dry run as a stale release-policy archive expectation, and the validation of artifacts built locally
    // and never uploaded; and the core the tools always load keeps its headroom. Read-only; nothing is run, fetched or written.
    public class V061ReadinessTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Assessment() => Read("docs", "ai-context", "v0.6.1-readiness.md");
        private static string Draft() => Read("docs", "ai-context", "v0.6.1-release-notes-draft.md");
        private static string Plan() => Read("docs", "ai-context", "v0.6.1-candidate-testing.md");
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Record_() => PublicationTests.RecordGP();

        // the text of a second-level section of a document, without its heading
        private static string Part(string Document, string Heading)
        {
            Match Found = Regex.Match(Document + "\n## ", "\n## " + Regex.Escape(Heading) + "\n(.*?)(?=\n## )", RegexOptions.Singleline);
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
        private static string Fragment(string Draft_)
        {
            Match Found = Regex.Match(Draft_, "<!-- fragment:start -->\n(.*?)<!-- fragment:end -->", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, "the draft has its two marker lines");
            return Found.Groups[1].Value;
        }

        // what would grant or claim a gated action: a candidate, a dispatch, a tag, a release or a publication as done or approved
        // a text without the current state's line of the maintainer's G8 instruction (since §HB: the tag, its publication, its
        // verification and its records, approved and done; V061PublicationTests reads it)
        internal static string WithoutG8(string Text) => string.Join("\n", Text.Split('\n').Where(L => !L.Contains("the maintainer's G8 instruction", StringComparison.Ordinal)));

        internal const string GrantsOrClaims =
            @"\b(candidate|dispatch|tag|release|publication) (is|was|has been) (now )?(created|approved|authorized|pushed|published|accepted|dispatched)\b" +
            @"|\b(is|are) (hereby |now )?(approved|authorized) (to|for) (create|tag|publish|release|dispatch)\w*\b" +
            @"|\bauthorized now[^.\n]*\b(the candidate's dispatch|a candidate|the tag|a tag|the publication|a publication|a release)\b" +
            @"|\bmay (now )?(be )?(tag|tagged|publish|published|release|released|dispatch|dispatched)\b" +
            @"|\b(personal tests?|the maintainer's tests?) (is|are|were) (waived|skipped|not (needed|required))\b";

        // what the release notes must not claim: that the version is published, that the template changed, that a listing
        // exists, that anything ran or passed on Unraid, that a person tested it, or that a later version's work is in it
        private static readonly (string What, string Pattern)[] ForbiddenClaims =
        {
            ("the version is published", @"\b(0\.6\.1|this version) (is|was|has been) (now )?(published|released|available)\b|\bnow available\b"),
            ("the template is updated", @"\b(the )?(Unraid )?template (now )?(has|publishes|includes|adds|gained|was updated|is updated|has been updated)\b|\bcampertron-unraid\b"),
            ("a Community Applications listing exists", @"\b(is|are) (now )?(listed|available) (in|on|through) (Unraid )?Community Applications\b|\binstall (it |Campertron )?from Community Applications\b|\bCommunity Applications (listing|template) (is|exists)\b"),
            ("an Unraid validation passed", @"\b(tested|validated|verified|checked|confirmed|passed|works|worked) (on|with) Unraid\b|\bUnraid (validation|test|tests|testing) (passed|succeeded|is complete|was completed)\b|\bPhases? D\b"),
            ("a person tested it", @"\b(the maintainer|a person|we|I) (personally )?(tested|checked|tried|confirmed|verified)\b"),
            ("a later version's work", @"\b0\.[7-9]\.0\b|\bdesktop-managed\b|\binstaller\b|\bbackup and restore\b"),
            ("an internal name", @"\bD1\d\d\b|\bPR #\d+|\bER-\d+|\bTD-\d+|§G[A-Z]\b|\brv\.py\b|web-smoke|\bNoLiveNetwork\b|\bdry run\b")
        };

        private static List<string> Claims(string Text) =>
            ForbiddenClaims.Where(C => Regex.IsMatch(Text, C.Pattern, Loose)).Select(C => C.What).ToList();

        // the same rules for another text (since D190 the curated fragment's, outside its one sentence on the tests by hand)
        internal static List<string> NotesClaims(string Text) => Claims(Text);

        // ---- the release notes' draft ----

        [Test]
        public void TheNotesDraft_IsADraft_WithEverySection_AndEverythingAContainersUserNeeds()
        {
            string Draft_ = Draft();
            Assert.That(Draft_, Does.StartWith("# `v0.6.1` release notes: the draft\n\nAuthority: current, a **draft**.")
                .And.Contain("It is not the curated fragment, not published and not approved for publication: `v0.6.1` is not released, no candidate of it can be released (candidate #240 is superseded, record §GQ),")
                .And.Contain("is added only by its own pull request before the tag, or as the maintainer decides then (ER-25;"));
            string Notes = Fragment(Draft_);
            Assert.That(Notes, Does.StartWith("## What's new in 0.6.1\n"), "the fragment's first line, as the release policy wants it");
            Assert.That(Notes.EndsWith("It finds openings; you book them on recreation.gov.\n", StringComparison.Ordinal), Is.True, "one final newline after the last line");
            Assert.That(Regex.Matches(Notes, @"(?m)^#{2,3} [^\n]+$").Select(M => M.Value), Is.EqualTo(new[]
            {
                "## What's new in 0.6.1", "### Receiving by Beam in a container", "### Sending by Beam", "### The container image", "### What stays as it is", "### Keep Beam on your home network", "### Documentation",
                "## How this version was checked", "## Known limitations", "## Questions and problems"
            }));
            // what the instruction requires the notes to explain, each in a user's words
            foreach (string Needed in new[]
            {
                "This version makes receiving settings by Beam work when Campertron runs in a container.",
                "**A container's receiver is reached through a port you publish.** Inside the container a receiver always listens on TCP port 8791.",
                "publish that port when you start the container, for example `--publish 8791:8791` beside the web UI's port. Without it a sender on another computer can't reach the receiver.",
                "**The receiver asks what the sender will type:** the address of the computer that runs the container, as other computers on your network reach it, and the host port.",
                "The web UI proposes the address when you opened the web UI by it; otherwise the field is empty and you type it. The port starts as 8791.",
                "**If you mapped another host port,** for example `--publish 9000:8791`, type that port, here 9000, when you receive. Campertron can't see the mapping.",
                "**An address inside Docker is no longer offered to the sender.** The receiver shows and copies only the address and the port you gave it.",
                "**The interactive console in a container** (started with `--interactive` and a terminal, `docker run -it`) asks for the same address and port.",
                "Neither is saved, and there is no setting, environment variable or command-line option for them.",
                "The image now names port 8791, for Beam, beside the web UI's port 8790. Naming a port publishes nothing:",
                "**Beam's protections are unchanged:** a one-use pairing code, one transfer for each receiver, a receiver that stops by itself after 10 minutes, and settings that arrive are shown first and change nothing until you confirm them.",
                "**Outside a container receiving is unchanged.**",
                "Publish the Beam port only on a network you trust. **Never forward it from your router.**",
                "**Receiving in a container from another computer was not part of the tests, and no test ran on Unraid.**",
                "**There is no Unraid Community Applications template.**",
                "Campertron is not affiliated with or endorsed by Recreation.gov."
            })
            {
                Assert.That(Notes, Does.Contain(Needed));
            }
            Assert.That(Notes, Does.Not.Contain("\r").And.Not.Contain("\t"));
            Assert.That(Notes.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(Notes), Is.InRange(3_000, 8_000), "concise: v0.6.0's fragment is larger");
        }

        [Test]
        public void TheNotesDraft_ClaimsNoPublication_NoUnraidResult_NoListing_NoTemplateChange_AndNoLaterVersionsWork()
        {
            string Notes = Fragment(Draft());
            Assert.That(Claims(Notes), Is.Empty, "the fragment claims nothing it cannot");
            Assert.That(Notes, Does.Not.Contain("campertron-unraid").And.Not.Contain("0.7").And.Not.Contain("Phases"));
            // the rules see each claim when it is there (what each of them is for), and only then
            (string Added, string What)[] Proofs =
            {
                ("Campertron 0.6.1 is now available.", "the version is published"),
                ("The Unraid template now has a Beam receive port.", "the template is updated"),
                ("The campertron-unraid repository publishes the Beam port.", "the template is updated"),
                ("Campertron is now listed in Unraid Community Applications.", "a Community Applications listing exists"),
                ("Install it from Community Applications.", "a Community Applications listing exists"),
                ("This version was tested on Unraid.", "an Unraid validation passed"),
                ("The Unraid validation passed.", "an Unraid validation passed"),
                ("The maintainer tested a transfer from another computer.", "a person tested it"),
                ("The desktop-managed web interface starts the web UI for you.", "a later version's work"),
                ("See D188 for the design.", "an internal name")
            };
            foreach ((string Added, string What) in Proofs)
            {
                Assert.That(Claims(Notes + "- " + Added + "\n"), Is.EqualTo(new[] { What }), Added);
            }
            // without a warning the notes are not the notes: each required sentence is one whose absence a rule above or the
            // test before this one sees (the trusted network, the router, the mapped host port)
            foreach (string Required in new[] { "Publish the Beam port only on a network you trust.", "**Never forward it from your router.**", "type that port, here 9000, when you receive." })
            {
                Assert.That(Notes.Split(Required).Length, Is.EqualTo(2), "said once: " + Required);
            }
            // the draft's own instructions say the same limits
            Assert.That(Draft(), Does.Contain("It names no pull request, decision, audit finding, test harness or internal incident, and no archive file name of this version. It claims no platform's test that did not run, no Unraid result and no Community Applications listing."));
        }

        [Test]
        public void NoFragmentTagOrProjectFileNamesV061_AndTheUserDocumentsStayWithThePublishedVersion()
        {
            string Root = DocumentationTests.RepositoryRoot();
            Assert.That(File.Exists(Path.Combine(Root, ".github", "release-notes", "v0.6.1.md")), Is.True, "the fragment is merged before the tag (ER-25): since D190 (§GT) with the records, ER-25's fourth recorded exception");
            Assert.That(File.Exists(Path.Combine(Root, ".github", "release-notes", "v0.6.0.md")), Is.True);
            // the version comes only from the tag: no project file, workflow, Dockerfile or policy script names it
            foreach (string Path_ in Directory.EnumerateFiles(Root, "*.csproj", SearchOption.AllDirectories).Where(P => !P.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar) && !P.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar))
                .Concat(Directory.EnumerateFiles(Path.Combine(Root, ".github", "workflows")))
                .Concat(new[] { Path.Combine(Root, "CampertronConsole", "Dockerfile"), Path.Combine(Root, "global.json"), Path.Combine(Root, ".github", "release-policy", "release-policy.sh"), Path.Combine(Root, ".github", "release-policy", "web-smoke.py") }))
            {
                // (a note may say since which version something is there, as "v0.6.1"; nothing sets or expects the number itself)
                Assert.That(Regex.IsMatch(File.ReadAllText(Path_), @"(?<!v)0\.6\.1(?![\w.])"), Is.False, Path.GetFileName(Path_));
                Assert.That(Regex.IsMatch("-p:Version=0.6.1", @"(?<!v)0\.6\.1(?![\w.])"), Is.True);
            }
            // the README, the site and the guides name no unpublished version (D87, D170): until §HB 0.6.1 was one, and until the
            // README's edits for it (§HC) none named it; since §HC the README names the published 0.6.1 only in its note and its
            // Docker command, the Docker guide and the examples page only as the example of a published version; the site named it
            // nowhere until its own update for it (§HD), and since it names it only as the published release in its four places
            Assert.That(Regex.Matches(Read("README.md"), @"[^\n]*0\.6\.1[^\n]*").Select(M => M.Value.Trim()), Is.EqualTo(new[]
            {
                "> **Current release:** [Campertron 0.6.1](https://github.com/ShaunAnthonyHathaway/Campertron/releases/tag/v0.6.1), the [latest release](https://github.com/ShaunAnthonyHathaway/Campertron/releases/latest).",
                "ghcr.io/shaunanthonyhathaway/campertronconsole:0.6.1 --web",
            }), "the README names 0.6.1 only as the published release");
            Assert.That(Regex.Matches(Read("site", "index.html"), @"[^\n]*0\.6\.1[^\n]*").Select(M => M.Value.Trim()), Is.EqualTo(new[]
            {
                "<p class=\"release\">Current release: <a href=\"https://github.com/ShaunAnthonyHathaway/Campertron/releases/tag/v0.6.1\">Campertron 0.6.1</a></p>",
                "<a class=\"button button-primary\" href=\"https://github.com/ShaunAnthonyHathaway/Campertron/releases/tag/v0.6.1\">Download Campertron 0.6.1</a>",
                "<p>Open the <a href=\"https://github.com/ShaunAnthonyHathaway/Campertron/releases/tag/v0.6.1\">current release on GitHub</a>, download the archive for your computer and extract it. Then start <code>CampertronGUI</code>, the desktop app, or <code>CampertronConsole</code> in a terminal for the interactive console, or with <code class=\"nowrap\">--web</code> for the web UI. You don't need to install anything else, and the guided setup takes you from there.</p>",
                "<a class=\"button button-primary\" href=\"https://github.com/ShaunAnthonyHathaway/Campertron/releases/tag/v0.6.1\">Download Campertron 0.6.1</a>",
            }), "since §HD the site names 0.6.1 only as the published release, in its four places");
            foreach (string Guide in Directory.EnumerateFiles(Path.Combine(Root, "docs"), "*.md"))
            {
                List<string> Lines = Regex.Matches(File.ReadAllText(Guide), @"[^\n]*0\.6\.1[^\n]*").Select(M => M.Value.Trim()).ToList();
                Assert.That(Lines, Is.EqualTo(Path.GetFileName(Guide) == "docker.md" ? new[] { Lines.FirstOrDefault(L => L.EndsWith("replace `<version>` with a published version, such as `0.6.1`.", StringComparison.Ordinal)) ?? "(missing)" } : Array.Empty<string>()),
                    Path.GetFileName(Guide) + " names 0.6.1 only as the example of a published version");
            }
            Assert.That(Regex.Matches(Read("examples", "notifications", "README.md"), @"[^\n]*0\.6\.1[^\n]*").Select(M => M.Value.Trim()), Is.EqualTo(new[] { "- `<version>` in `compose.yaml`: the image's version, such as `0.6.1`." }));
        }

        [Test]
        public void TheWebUiGuide_UsesNoBeamPortAsAnExampleOfAnotherWebUiPort()
        {
            // 8791 is the port a container's Beam receiver listens on since D188: the guide's examples of another web UI port
            // use 8795 (the readiness finding RF01)
            string Guide = Read("docs", "web-ui.md");
            Assert.That(Guide, Does.Contain("`--listen=127.0.0.1`, `--port=8795`.").And.Contain("./CampertronConsole --healthcheck --port 8795"));
            Assert.That(Regex.IsMatch(Guide, @"--port[= ]8791\b"), Is.False);
            Assert.That(Assessment(), Does.Contain("| RF01 | The web UI guide's two examples of another web UI port used 8791, which is now the port a container's Beam receiver listens on | documentation correction | Corrected in this pull request: both examples use 8795 (`docs/web-ui.md`) |"));
        }

        // ---- the candidate plan ----

        [Test]
        public void TheCandidatePlan_IsAPlan_EveryGateTheMaintainers_AndSinceD190OnlyTheAcceptedCandidatesGatesAreDone()
        {
            string Plan_ = Plan();
            // until D190 no item of it was run or approved; since D190 (§GT) candidate #242's gates G2 to G6 are done and G7 onward
            // not approved (V061CandidateAcceptanceTests reads the states)
            Assert.That(Plan_, Does.StartWith("# `v0.6.1`: the candidate validation and personal-test plan\n\nAuthority: current, a **plan**.")
                .And.Contain("The plan authorizes nothing. At its writing no item of it was passed and no candidate of `v0.6.1` could still be released (candidate #240 is superseded, §Candidate #240); since D190 candidate #242 is accepted (§Candidate #242), and since D191 it is superseded for the release, a new candidate needed (§After candidate #242)")
                .And.Contain("; since §GX candidate #245 is that candidate, its automated validation passed (§Candidate #245)."));
            List<string[]> Gates = Rows(Part(Plan_, "The gates, in order"), @"G\d{1,2}");
            Assert.That(Gates.Select(Row => Row[0]), Is.EqualTo(Enumerable.Range(1, 15).Select(N => "G" + N.ToString(System.Globalization.CultureInfo.InvariantCulture))));
            // (until §HB G7 to G15; since §HB G7 passed, G8 and G9 done: V061PublicationTests reads them; since §HC G10's README
            // part done, which V061ReadmeTests reads, its site part not approved until §HD and approved since, which
            // V061WebsiteTests reads, so G11 to G15 here; until §HF not passed, since §HF each done with its own approval, which
            // UnraidMilestoneCompleteTests reads)
            Assert.That(Gates[9][2], Does.StartWith("**the README's part done** (record §HC)").And.Contain("**the site's update approved**"), "G10");
            UnraidMilestoneCompleteTests.G11ToG15Done(Gates.Skip(10).Select(Gate => Gate[2]), "G11 to G15, since §HF");
            Assert.That(Gates[1][2], Does.EndWith("for candidate #242 done: Release dry run #242 on `8b251f5`"), "G2, the candidate's dispatch (until D190 not approved, not created; since D191 again not approved, for a new candidate)");
            Assert.That(Gates[3][2], Does.Contain("for candidate #242 closed with its limits (D190)"), "G4, the personal tests (until D190 not run, required unless waived explicitly for that candidate, D179; since D191 the maintainer's again)");
            Assert.That(Gates[7][2], Does.StartWith("**done**: approved by the maintainer's instruction of 2026-12-12;"), "G8, the tag (until §HB not approved; since §HB done)");
            // (until §HF "**not approved, not begun**" and "**not approved**"; since §HF done: UnraidMilestoneCompleteTests)
            Assert.That(Gates[10][2], Does.StartWith("**done** (record §HF):"), "G11, the template");
            Assert.That(Gates[14][2], Does.StartWith("**done** (record §HF):"), "G15, the submission");
            List<string[]> Checks = Rows(Part(Plan_, "Automated candidate validation"), @"CB\d{2}");
            Assert.That(Checks.Select(Row => Row[0]), Is.EqualTo(Numbered("CB", 12)));
            Assert.That(Checks.Select(Row => Row[2]), Is.All.StartWith("**passed**"), "on candidate #242 (until D190 not run)");
            List<string[]> Tests = Rows(Part(Plan_, "The personal tests"), @"PT\d{2}");
            // since §GR five focused tests in place of the eight (V061RevalidationTests reads them)
            Assert.That(Tests.Select(Row => Row[0]), Is.EqualTo(Numbered("PT", 5)), "since §GR the five focused tests");
            Assert.That(Tests[1][1], Does.Contain("**Container Receive from another physical computer** (no automation ran it)"));
            Assert.That(Regex.Matches(Plan_, GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the plan grants and claims nothing");
            // the rule sees a grant when one is written
            foreach (string Grant in new[] { "The candidate was created.", "The tag is approved.", "Authorized now: the candidate's dispatch.", "The release may now be published.", "The personal tests were waived.", "The publication has been approved." })
            {
                Assert.That(Regex.IsMatch(Grant, GrantsOrClaims, Loose), Is.True, Grant);
            }
        }

        // ---- the readiness assessment ----

        [Test]
        public void TheReadinessAssessment_ClassifiesOnce_AuditsD188PointByPoint_AndAuthorizesNothing()
        {
            string Assessment_ = Assessment();
            Assert.That(Assessment_, Does.StartWith("# `v0.6.1`: the readiness assessment\n\nAuthority: current.").And.Contain("It recommends; it authorizes nothing."));
            // exactly one of the instruction's six classifications
            string[] Classes =
            {
                "ready for separately approved candidate dispatch", "requires a focused readiness correction PR", "blocked by a product defect", "blocked by release infrastructure",
                "blocked by an unvalidated required platform", "unresolved"
            };
            string Outcome = Part(Assessment_, "Outcome");
            Assert.That(Regex.Matches(Outcome, @"\*\*Classification: ([^*]+)\.\*\*").Select(M => M.Groups[1].Value), Is.EqualTo(new[] { Classes[0] }));
            Assert.That(Classes.Skip(1).Where(C => Assessment_.Contains(C, StringComparison.OrdinalIgnoreCase)), Is.Empty, "no second classification");
            Assert.That(Outcome, Does.Contain("No candidate exists, and none is created by this assessment: a candidate is a Release dry run started by hand, which needs the maintainer's own approval")
                .And.Contain("**It does not rest on** a person's test, a candidate, a sender on another computer, the Unraid server, the template,")
                .And.Contain("The maintainer's personal tests are required for a candidate unless they are waived explicitly and for it (D179)."));
            // D188, point by point: sixteen, each held
            List<string[]> Audit = Rows(Part(Assessment_, "The implementation against D188"), @"RA\d{2}");
            Assert.That(Audit.Select(Row => Row[0]), Is.EqualTo(Numbered("RA", 16)));
            Assert.That(Audit.Select(Row => Row[2]), Is.All.EqualTo("**Yes**"));
            Assert.That(Audit.Select(Row => Row[3]), Is.All.Not.Empty);
            foreach (string Point in new[]
            {
                "Only in a container a receiver binds a wildcard, on the fixed TCP port 8791", "A native wildcard stays refused", "The bound endpoint and the advertised endpoint are two things",
                "The safe automatic candidate", "The manual override", "The mapped host port", "No saved setting, no environment variable and no command-line option", "Native behavior preserved",
                "The web UI's container flow", "The interactive console's container flow", "The desktop GUI never enters the container scope", "The image's metadata names 8791 beside 8790 and publishes neither",
                "The release smoke test receives by Beam in a container", "The security invariants", "The documentation says the container flow and its limits", "`campertron-unraid` is not changed"
            })
            {
                Assert.That(Audit.Count(Row => Row[1].StartsWith(Point, StringComparison.Ordinal)), Is.EqualTo(1), Point);
            }
            // the checklist: what is done, and what is owed stays owed
            List<string[]> Checklist = Rows(Part(Assessment_, "The checklist"), @"RC\d{2}");
            Assert.That(Checklist.Select(Row => Row[0]), Is.EqualTo(Numbered("RC", 20)));
            Assert.That(Checklist.Skip(15).Select(Row => Regex.Match(Row[2], @"^\*\*[^*]+\*\*").Value), Is.EqualTo(new[] { "**Owed**", "**Not run**", "**Owed**", "**Owed**", "**Owed**" }), "the candidate's run, the personal tests, the fragment, the README and site, the template and Unraid");
            // every finding has one of the instruction's seven classes, and none blocks
            string[] FindingClasses = { "release blocker", "required readiness correction", "documentation correction", "evidence gap", "later Unraid-template work", "later server validation", "explicitly out of scope" };
            List<string[]> Findings = Rows(Part(Assessment_, "Findings"), @"RF\d{2}");
            Assert.That(Findings.Select(Row => Row[0]), Is.EqualTo(Numbered("RF", 9)));
            Assert.That(Findings.Select(Row => Row[2]), Is.All.AnyOf(FindingClasses));
            Assert.That(Findings.Select(Row => Row[2]), Has.None.EqualTo("release blocker").And.None.EqualTo("required readiness correction"));
            Assert.That(Part(Assessment_, "Findings"), Does.StartWith("\nEach finding has one class. None is a release blocker or a product defect.\n"));
            Assert.That(Regex.Matches(Assessment_, GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the assessment grants and claims nothing");
            // the failed Release dry run is said, and as what it was
            Assert.That(Part(Assessment_, "The release state"), Does.Contain("PR #239's first Release dry run, #238, failed on a stale release-policy archive expectation (the archive check still expected only `8790/tcp`); it was corrected by a commit before the merge and proven by the automatic Release dry run #239 (records §GO, §GP). It was not a product defect.")
                .And.Contain("**Nothing was dispatched by hand and nothing was rerun**").And.Contain("**`campertron-unraid` is unchanged** (`main` at `20b2584`, no Beam port)"));
        }

        [Test]
        public void NothingOfV070OrAnyOtherFeatureEnteredV061_AndItStaysMuchSmallerThanV040()
        {
            string Scope = Part(Assessment(), "The scope");
            Assert.That(Scope, Does.StartWith("\n`v0.6.1` did what D188 locked and nothing else.\n")
                .And.Contain("- **Not in it, and not begun:** the template's change; the Unraid validation; the Community Applications submission; the README's and the site's edits; the desktop-managed web interface (`v0.7.0`); installers; operational resilience; a setting, a variable or an argument for Beam;")
                .And.Contain("- **Its size:** 19 product files changed, 988 product lines added and 67 removed from `v0.6.0` to `master` at `5d9f96a`, against 190 files and 34,008 lines for `v0.4.0`"));
            string InScope = Scope.Split('\n').Single(L => L.StartsWith("- **In it:**", StringComparison.Ordinal));
            Assert.That(Regex.IsMatch(InScope, @"v0\.[7-9]\.0|desktop-managed|installer|backup|notification provider", Loose), Is.False, "nothing of a later version is in the scope");
            // the programs: the desktop GUI still starts no web UI (v0.7.0's work), and Beam has no setting, variable or argument
            string Root = DocumentationTests.RepositoryRoot();
            // (until v0.7.0's PR C, D197, §HI, which made the desktop GUI the web UI's host; the reference is that one, so nothing of it
            // came before: V070DesktopWebTests reads it)
            Assert.That(Regex.Matches(File.ReadAllText(Path.Combine(Root, "CampertronGUI", "CampertronGUI.csproj")), @"<!-- v0\.7\.0's PR C \(D195 M1, D197\)[^>]*-->\s*<ProjectReference Include=""\.\.\\CampertronWeb\\CampertronWeb\.csproj"" />").Count, Is.EqualTo(1), "the desktop GUI references the web host only since D197");
            string Arguments = File.ReadAllText(Path.Combine(Root, "CampertronLibrary", "function", "Interactive", "ConsoleArguments.cs"));
            Assert.That(Regex.IsMatch(Arguments, @"""--beam-(host|port|address|listen)""", Loose), Is.False, "no command-line option for Beam's address or port");
            foreach (string Path_ in Directory.EnumerateFiles(Path.Combine(Root, "CampertronLibrary", "function", "Transfer", "Beam"), "*.cs", SearchOption.AllDirectories)
                .Concat(Directory.EnumerateFiles(Path.Combine(Root, "CampertronWeb"), "*.cs", SearchOption.AllDirectories).Where(P => Path.GetFileName(P).Contains("Beam", StringComparison.Ordinal))))
            {
                Assert.That(Regex.IsMatch(File.ReadAllText(Path_), @"GetEnvironmentVariable\(""CAMPERTRON_BEAM"), Is.False, Path.GetFileName(Path_) + ": no environment variable for Beam");
            }
            // the notes and the plan name no later version's work either
            Assert.That(Regex.IsMatch(Fragment(Draft()), @"0\.[7-9]\.0|desktop-managed", Loose), Is.False);
            Assert.That(Part(Read("docs", "ai-context", "v0.6.1-plan.md"), "The release's scope"), Does.Contain("It is not `v0.7.0` work, and nothing of a later version is pulled in."));
        }

        // ---- the current state and the routes ----

        [Test]
        public void TheCurrentState_AuthorizesTheReadinessAlone_AndNoCandidateDispatchTagOrPublication()
        {
            // as the current state said it from §GP until the Send correction (§GQ moved each block; V061SendDestinationTests reads
            // the state since)
            string Now = Current();
            string Position = string.Join("\n", new[] { "Roadmap position: the readiness assessed, none of it published", "Roadmap position: authorized now", "Roadmap position: next" }.Select(PublicationTests.MovedGQ));
            Assert.That(Position, Does.Contain("  **Its readiness is assessed** (§GP; `v0.6.1-readiness.md`): ready for a separately approved candidate dispatch, on the evidence of one Linux x64 computer: every release artifact built locally and never uploaded, and the image's receive through ports published on loopback only. None of it is published: no candidate exists, `v0.6.0` stays the latest release and keeps the defect,")
                .And.Contain("- Authorized now (the maintainer's approval of 2026-12-10 UTC, after Microsoft 365 Copilot accepted PR #239): `v0.6.1`'s release-readiness preparation and final contained validation alone (the first part of `v0.6.1-plan.md` §The pull requests, in order: step 4), with its documents, tests, record §GP, checks, merge, post-merge check and cleanup; then stop before a candidate's dispatch.")
                .And.Contain("  Not authorized and not begun: a candidate, a manual dispatch, a rerun, a tag, a release, a publication, a GHCR tag's move, a site change or deployment, the README's publication-time edits, a change of `campertron-unraid`, of the Unraid server, of the portal or of the GitHub App, Validate or Scan, a submission, a forum post, a hosted setting or ruleset, `v0.7.0` or later work and an announcement.")
                .And.Contain("- Next: Microsoft 365 Copilot's review of this pull request's report, then the maintainer's separate approval of the candidate's dispatch, the one next step (`v0.6.1-candidate-testing.md` §The gates, in order: G2;")
                .And.Contain("each is its own approval. `v0.7.0` stays next after the Unraid milestone completes, and nothing later is pulled forward."));
            string Authorized = Position.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal));
            Assert.That(Regex.IsMatch(Authorized, @"\b(tag|publication|publish|GHCR|release candidate|the candidate's dispatch is)\b", Loose), Is.False, "the authorized line named the readiness work only: " + Authorized);
            Assert.That(Authorized, Does.EndWith("then stop before a candidate's dispatch."));
            Assert.That(Regex.Matches(Position, GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the position granted and claimed nothing");
            // (until §HB, which moved the section at `v0.6.1`'s publication; V061PublicationTests reads it since)
            Assert.That(PublicationTests.StateUntilHB(), Does.Contain("- **`v0.6.0`, Latest and immutable:**").And.Not.Contain("`v0.6.1`, Latest").And.Not.Contain("v0.6.1` is published").And.Not.Contain("Tag `v0.6.1`"));
            Assert.That(PublicationTests.MovedGQ("Roadmap boundaries: `v0.6.1`"), Does.Contain("its readiness assessed (§GP), no candidate made and nothing of it published; it renumbers no later version and redefines none."));
            // the plans say the readiness is assessed
            Assert.That(Part(Read("docs", "ai-context", "v0.6.1-plan.md"), "Where it stands"), Does.Contain("- **The readiness is assessed** (2026-12-10, §GP; the first part of §The pull requests, in order: step 4):").And.Contain("No candidate existed then."));
            // the router sends a release operation and the v0.6.1 route to the three documents (the rows as they said it until §GT,
            // moved unchanged there; since §GT the fragment beside them, V061CandidateAcceptanceTests)
            Assert.That(PublicationTests.MovedGT("The router's authority map: `v0.6.1`"), Does.Contain("| `v0.6.1-plan.md`; `v0.6.1-readiness.md`; `v0.6.1-release-notes-draft.md` (a draft); `v0.6.1-candidate-testing.md` (a plan) |"));
            Assert.That(PublicationTests.MovedGT("The router's task routing: Release operation"), Does.Contain("`v0.6.1-candidate-testing.md` (`v0.6.1`'s gates, automated validation and personal tests: a plan) and `v0.6.1-readiness.md`;"));
            string Router = Read("docs", "ai-context", "README.md");
            Assert.That(Router, Does.Contain("| `v0.6.1-plan.md` (records §GM to §HE); `v0.6.1-readiness.md`; `v0.6.1-release-notes-draft.md` (a draft); `v0.6.1-candidate-testing.md` (a plan); `.github/release-notes/v0.6.1.md` (the fragment) |")
                .And.Contain("validation records §HP, §HQ and so on (in `history/validation/hi_v0.7.0.md`, started when `hb_v0.6.1.md` neared its size recommendation;"), "since §GU the labels after it, in its new file; since §GV after §GV; since §GW after §GW; since §GX after §GX; since §GZ after §GZ; since §HB after §HB, in its new file; since §HG after §HG; since §HJ after §HJ; since §HK after §HK; since §HL after §HL; since §HM after §HM; since §HO after §HO, the row shorter");
            // (from §GX until §HM the release operation's route named v0.6.1's documents, moved unchanged to §HM; since §HM v0.7.0's, v0.6.1's among the earlier ones)
            Assert.That(PublicationTests.MovedHM("The router's routes: release notes and release operation"), Does.Contain("`v0.6.1-candidate-testing.md` (`v0.6.1`'s gates; candidates #242's and #245's validation, #242's personal tests) and `v0.6.1-readiness.md`;"));
            Assert.That(PublicationTests.MovedGX("The router's task routing: Release operation"), Does.Contain("`v0.6.1-candidate-testing.md` (`v0.6.1`'s gates; candidate #242's validation and personal tests) and `v0.6.1-readiness.md`;"), "until §GX");
        }

        // ---- record §GP ----

        [Test]
        public void RecordGP_HoldsPr239sCompletion_WithItsFailedDryRunAsAStalePolicyExpectation_NotAProductDefect()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "gp_v0.6.1.md");
            Assert.That(File_, Does.StartWith("# Validation records from §GP: `v0.6.1`'s readiness and release\n\n> **Historical record — not current authority.**")
                .And.Contain("\n### GP. `v0.6.1`'s readiness: the assessment, the release notes' draft, the candidate plan and the contained validation of artifacts built locally (D188), with PR #239's completion\n"));
            string Record = Record_();
            string Completion = Record.Split('\n').Single(L => L.StartsWith("**A. PR #239's completion** [V]", StringComparison.Ordinal));
            foreach (string Identity in new[]
            {
                "the branch `v0.6.1/beam-container-adapters`", "aad0b902d2c11d87543c5500ff883c2968f5308d", "3cb424a09dfbd7cd262d3232d58d50ee6fb94d1e", "ef042e3366980261944d9c6627237e5db6c7ecc2", "99fdd9bc739699968a3c7cc6ffeef1713111e723",
                "58d6c9c0de245e05fbc4d5ba5d28922c64ce0e2f", "ec84124ad818bea16fb0d873a557e2756db8f70b", "ac2571cf2a37199648a8ae0c4d9a8e64962b38a6", "8de768f885cb402b02548fc8ec1b2684288b7ccb"
            })
            {
                Assert.That(Completion, Does.Contain(Identity));
            }
            string Runs = string.Join("\n", Record.Split('\n').SkipWhile(L => !L.StartsWith("**A. PR #239's completion** [V]", StringComparison.Ordinal)).TakeWhile(L => L.Length > 0));
            Assert.That(Runs, Does.Contain("CI #555 (48473342615,").And.Contain("`20912777c6e7c5afd38b4a6dc13dde4b18dc8cf5`")
                .And.Contain("Release dry run #238 (48473342702,").And.Contain("**failed** in the `docker` job's step \"Check both platform images\"")
                .And.Contain("It was a stale release-policy archive expectation, found and corrected before the merge, not a product defect:")
                .And.Contain("Nothing was rerun: the correction is the commit `ec84124ad818bea16fb0d873a557e2756db8f70b`")
                .And.Contain("CI #556 (48478148538,").And.Contain("`b433043601229e12b19efbc64a5cbb302ce72126`").And.Contain("Release dry run #239 (48478148339,")
                .And.Contain("merged on 2026-12-10 at 05:33:36 UTC as `5d9f96a71442c32bb962d93701835b146db14803`").And.Contain("the tree `2294ce31f4a3d277e4dd015cdf14e5dd09bbe7bd`, which is the tested merge's tree")
                .And.Contain("CI #557 (48480470194, `push`,").And.Contain("`sha256:82144c5b6032fdb36923219725d993b8681cf7f5ff91749cb1464c1068c3bc8c`")
                .And.Contain("the `linux/arm64` image natively").And.Contain("opened no connection and sent no datagram")
                .And.Contain("Nothing was dispatched by hand and nothing was rerun."));
            Assert.That(Regex.IsMatch(Runs, @"#238[^\n]*\b(product defect|defect of the product)\b(?<!not a product defect)", Loose) && !Runs.Contains("not a product defect", StringComparison.Ordinal), Is.False);
            // §GO owed it here, and this record owes its own pull request's completion to the next
            Assert.That(PublicationTests.RecordGO(), Does.Contain("this pull request's checks, merge, post-merge check and cleanup, to the next record (§GP);"));
            Assert.That(Record, Does.Contain("what happened to this pull request afterwards is owed to the next record (§GQ)."));
        }

        [Test]
        public void RecordGP_HoldsTheLocalArtifacts_TheContainedValidation_TheControls_AndPublishesNothing()
        {
            string Record = Record_();
            string[] Paragraphs = Record.Split('\n');
            string Start(string Title) => Paragraphs.Single(L => L.StartsWith("**" + Title + "** [", StringComparison.Ordinal));
            Assert.That(Start("The approval"), Does.Contain("\"Perform Campertron v0.6.1 release-readiness preparation and final contained validation, then stop before candidate dispatch.\""));
            Assert.That(Start("The artifacts built locally"), Does.Contain("a clean clone of the readiness commit `a4adb07a079cfe80bccca97c92aa0c141689e9c0`").And.Contain("in a temporary folder outside the repository")
                .And.Contain("Nothing was uploaded, pushed, tagged or published"));
            Assert.That(Record, Does.Contain("All 16 expected archives present exactly once.").And.Contain("`8790/tcp` and `8791/tcp` and no other port")
                .And.Contain("`sha256:f03e71d1803c9be3b1fbd394c0a6673b5b35f62a2128aefea885a6236fda289e`").And.Contain("the `linux/arm64` image was not started here")
                .And.Contain("published on 127.0.0.1 only").And.Contain("published on `::1` only").And.Contain("as user 99:100"));
            // the thirty-four controls, each detected
            List<string[]> Controls = Rows(Record, @"RN\d{2}");
            Assert.That(Controls.Select(Row => Row[0]), Is.EqualTo(Numbered("RN", 34)));
            Assert.That(Controls.Select(Row => Row[3]), Is.All.Not.Empty.And.All.Not.EqualTo("not detected"));
            Assert.That(Record, Does.Contain("each was detected, each was put back, and none was committed"));
            // the one classification, and what stays owed
            Assert.That(Start("The readiness"), Does.StartWith("**The readiness** [V]: ready for separately approved candidate dispatch."));
            Assert.That(Start("Where `v0.6.1` stands"), Does.Contain("No candidate exists; no workflow was dispatched and none was rerun; nothing of `v0.6.1` is tagged, released or published;")
                .And.Contain("`campertron-unraid` is unchanged and has no Beam port;"));
            Assert.That(Regex.Matches(Record, GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the record grants and claims nothing");
            Assert.That(Record, Does.Not.Match(@"\b192\.168\.(?!1\.(50|x)\b)\d+\.\d+\b").And.Not.Match(@"\b10\.\d+\.\d+\.\d+\b"), "no private address of a real network");
        }

        [Test]
        public void TheAlwaysLoadedCore_KeepsItsHeadroom_AndRecordGPHoldsTheTextItMovedFirst()
        {
            string[] Core = { Read("CLAUDE.md"), Read("docs", "ai-context", "README.md"), Read("docs", "ai-context", "current-state.md") };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_400), "more margin below the cap than before this pull request (3,176), for the candidate's records after it");
            Assert.That(Total, Is.LessThan(122_824), "the readiness state was added to a core that ended smaller than it began");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            string Record = Record_();
            string First = Record.Split('\n').Single(L => L.StartsWith("**The core's headroom, first** [V]:", StringComparison.Ordinal));
            Assert.That(First, Does.Contain("At `5d9f96a` the core was 122,824 characters (`CLAUDE.md` 44,789, the router 49,731, `current-state.md` 28,304): 3,176 below the tests' cap of 126,000, 7,176 below the policy's warning at 130,000 and 17,176 below its limit of 140,000."));
            string After = Record.Split('\n').Single(L => L.StartsWith("**The core's headroom, after** [V]:", StringComparison.Ordinal));
            // (as §GP wrote it; since §GQ the core is what V061SendDestinationTests reads, and it stays below where §GP left it)
            Assert.That(After, Does.Contain("is 122,333 after it (44,789, 49,829 and 27,715)")
                .And.Contain("That is 491 fewer than before").And.Contain("3,667 below the tests' cap of 126,000, 7,667 below the policy's warning at 130,000 and 17,667 below its limit of 140,000"));
            // the blocks it moved or replaced are the text it says, each with its line, bytes and SHA-256 as it stood at 5d9f96a
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record), Is.EqualTo(14), "§GP holds ten blocks of the current state and four rows of the router");
            Assert.That(Regex.Matches(Record, @"(?m)^- \*\*[^\n]*; `\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(10));
            Assert.That(Regex.Matches(Record, @"(?m)^- \*\*[^\n]*; `\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(4));
            Assert.That(PublicationTests.MovedGP("The router's task routing: `v0.6.1`"), Does.StartWith("| `v0.6.1`: container-aware Beam (D188; the container receive scope, the advertised endpoint, the image's port 8791, the template's Beam receive port; its library pull request, then its adapters, container metadata and documentation) | `v0.6.1-plan.md` (complete); ER-49, ER-50, ER-51 (each with its D188 paragraph);"));
            Assert.That(Record, Does.Contain("\n**The text moved from the core** (2026-12-10 UTC, by this pull request, before it added anything to the core;"));
            Assert.That(PublicationTests.MovedGP("§Changes on `master` since `v0.6.0`: the lines of PR #233 to PR #239"), Does.Contain("no adapter, presentation, Dockerfile, workflow, README, site or template change): PR #238 (`f6f2607`, merged as `8de768f`); §GN.")
                .And.Contain("no README, site, workflow or template change): PR #239; §GO."));
            Assert.That(PublicationTests.MovedGP("Roadmap position: `v0.6.1`, none of it published"), Does.Contain("Readiness is not claimed."));
            Assert.That(PublicationTests.MovedGP("Roadmap position: authorized now"), Does.StartWith("- Authorized now (the maintainer's approval of 2026-12-10 UTC, after Microsoft 365 Copilot accepted PR #238): `v0.6.1`'s pull request for the adapters, the container metadata, the documentation and the release Beam smoke test alone"));
            Assert.That(PublicationTests.MovedGP("Open risks: the Unraid milestone and container Beam"), Does.Contain("the `linux/arm64` image's receive before a release run, the IPv6 wildcard in a real container,"));
            // (counted in the lines §GQ moved: the current state as it stood from §GP until §GQ)
            string AsItStood = string.Join("\n", PublicationTests.RecordGQ().Split('\n').Where(L => L.StartsWith("  > ", StringComparison.Ordinal)));
            Assert.That(Regex.Matches(AsItStood, @"(Former (text|lines|line)|former text|until §GP): [^\n]*§GP\b", Loose).Count, Is.GreaterThanOrEqualTo(9), "each rewritten place named §GP");
            // the new documents are routed, not imported, and within their budgets
            Assert.That(Read("CLAUDE.md"), Does.Not.Contain("v0.6.1-readiness.md").And.Not.Contain("v0.6.1-candidate-testing.md").And.Not.Contain("v0.6.1-release-notes-draft.md"));
            foreach (string Document in new[] { "v0.6.1-readiness.md", "v0.6.1-candidate-testing.md", "v0.6.1-release-notes-draft.md", "v0.6.1-plan.md" })
            {
                Assert.That(System.Text.Encoding.UTF8.GetByteCount(Read("docs", "ai-context", Document)), Is.LessThan(60_000), Document);
                Assert.That(Read("docs", "ai-context", Document).Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), Document);
            }
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(Read("docs", "ai-context", "history", "validation", "gp_v0.6.1.md")), Is.LessThan(250_000));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(Read("docs", "ai-context", "history", "validation", "gi_v0.6.0.md")), Is.LessThan(250_000), "§GI to §GO stay in their file, under its recommendation");
        }
    }
}
