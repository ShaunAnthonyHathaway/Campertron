using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // The Unraid Community Applications milestone's read-only audit and scope lock (D187, record §GL), read as files of the
    // repository, as D188 corrected the plan after Phases D and E stopped (record §GM; `BeamContainerScopeTests` reads the
    // correction itself): the plan `unraid-ca-plan.md` is the milestone's current authority, routed and indexed; the audit
    // changed nothing and keeps the server's details out, and its "no product release" held until D188; the decisions UCA-D1 to
    // UCA-D8 are what the maintainer approved (the repository since created, the container's user proven with its condition,
    // `latest`, GitHub Issues, not Beta, Tools:Utilities, the icon from the approved drawing); Unraid's image update is by
    // digest, on a check the user starts or a schedule (the audited server's: Never check, unchanged), while an installed
    // container keeps its saved template, which no record claims is refreshed; the template's defaults (web mode, bridge, TCP
    // 8790, since D188 the Beam receive port, the literal WebUI macro, two folders, no secret variable) must be right before the
    // submission; the sequence from here is D188's twelve steps, Phase D without a real ntfy send and Phase E's checks on Unraid
    // 7.4.1 planned, neither done; no template file is in this repository. Read-only; nothing is run, fetched or written.
    public class UnraidMilestoneTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Plan() => Read("docs", "ai-context", "unraid-ca-plan.md");
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Gl() => PublicationTests.RecordGL();
        // the current state's lines as they stood before D188, which §GM moved
        private static string Before(string Title) => PublicationTests.MovedGM(Title);
        private static string D187()
        {
            Match Found = Regex.Match(Read("docs", "ai-context", "history", "decision-log-d181.md"), @"\n### D187\n(.*?)(?=\n### D\d+\n|$)", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, "D187's record exists");
            return Found.Groups[1].Value;
        }

        // the text of a second-level section of a document, without its heading
        private static string Part(string Document, string Heading)
        {
            Match Found = Regex.Match(Document + "\n## ", "\n## " + Regex.Escape(Heading) + "\n(.*?)(?=\n## )", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, "the section \"" + Heading + "\" exists");
            return Found.Groups[1].Value;
        }

        // the stated text of a record: its own lines, not the blocks it quotes as moved
        private static string Stated(string Record_) => string.Join("\n", Record_.Split('\n').Where(L => !L.StartsWith("  >", StringComparison.Ordinal)));

        // every text that states the milestone's current facts or its decision
        private static IEnumerable<(string Name, string Text)> Statements() => new[]
        {
            ("unraid-ca-plan.md", Plan()), ("§GL", Stated(Gl())), ("D187", D187()), ("current-state.md", Current()), ("roadmap-plans.md", Read("docs", "ai-context", "roadmap-plans.md")),
        };

        private static List<string> Matches(IEnumerable<(string Name, string Text)> Texts, string Pattern) =>
            Texts.SelectMany(T => Regex.Matches(T.Text, Pattern, Loose).Select(M => T.Name + ": " + M.Value)).ToList();

        [Test]
        public void ThePlan_IsTheMilestonesCurrentAuthority_RoutedIndexedAndRecordedInGlWithD187()
        {
            string Plan_ = Plan();
            Assert.That(Plan_, Does.StartWith("# The Unraid Community Applications milestone: its audit, scope, decisions and plan\n\nAuthority: current.")
                .And.Contain("A plan and a status, not an authorization. Since §HF the milestone is complete").And.Contain("Until §HF this line said that the template repository, its template and Phases A to C existed as §GM records them"));
            string Router = DocumentationTests.Router();
            // (the authority row as it was until §HF, moved unchanged to §HF; since §HF it names D194 and §HF: UnraidMilestoneCompleteTests)
            Assert.That(PublicationTests.MovedHF("Authority map: the Unraid milestone"), Does.Contain("the decisions UCA-D1 to UCA-D8, the template's design, persistence, network, secrets and Beam, native image updates, installed templates, the staged testing plan (its Phases A to G), the gates, the blocker classes, the open questions; since D188 the proven defect, the phases' state, the portal and the GitHub App; its evidence: records §GL, §GM | `unraid-ca-plan.md` |"));
            Assert.That(Router, Does.Contain("since D188 the proven defect, the phases' state, the portal and the GitHub App; since D194 the optional Beam port, the phases passed, the submission, the listing and the completion; its evidence: records §GL, §GM, §HF | `unraid-ca-plan.md` |")
                .And.Contain("| The Unraid Community Applications milestone (D184, D187: the template repository `campertron-unraid`, its template, its tests on Unraid, its submission, the documentation after it) | `unraid-ca-plan.md` (complete); `v0.6.1-plan.md`;")
                .And.Contain("New records take the next free label: decisions D211, technical debt TD-101, open questions #69, validation records §IK, §IL and so on"));
            // (from §GW until §GX §GX was next, the router's line moved unchanged to §GX)
            Assert.That(PublicationTests.MovedGX("The router's maintenance: the next labels"), Does.Contain("New records take the next free label: decisions D193, technical debt TD-90, open questions #68, validation records §GX, §GY and so on"));
            // (from §GV until §GW TD-89 and §GW were next, the router's line moved unchanged to §GW)
            Assert.That(PublicationTests.MovedGW("The router's maintenance: the next labels"), Does.Contain("New records take the next free label: decisions D193, technical debt TD-89, open questions #68, validation records §GW, §GX and so on"));
            Assert.That(Read("docs", "ai-context", "decisions.md"), Does.Contain("| D187 | The Unraid Community Applications milestone's read-only audit accepted, its scope locked and its eight decisions taken")
                .And.Contain("[D187](history/decision-log-d181.md#d187)").And.Contain("A new decision takes the next free ID, D211").And.Contain("| D188 |").And.Contain("| D189 |").And.Contain("| D191 |").And.Contain("| D192 |").And.Not.Contain("| D211 |"));
            Assert.That(D187(), Does.StartWith("**Decision:** **The Unraid Community Applications milestone's read-only audit is accepted, its scope is locked and its eight decisions are taken")
                .And.Contain("A records decision only: it creates no repository, template or asset and tests nothing.").And.Contain("**Evidence:**").And.Contain("**Stated rationale:**"));
            string History = Read("docs", "ai-context", "history", "README.md");
            Assert.That(History, Does.Contain("| §GK | PR #235's completion (CI #547, the tested merge, merge, tree identity, post-merge CI #548, each identity in full)")
                .And.Contain("| §GL, with the text moved from `../current-state.md` on 2026-12-09 UTC at its end (each block with its bytes and SHA-256) | The Unraid Community Applications milestone's read-only audit and scope lock (D187, PR #236)")
                .And.Contain("A new record takes the next free label: §IK, §IL and so on; D211;").And.Contain("decisions D1 to D210"));
            string Records = Read("docs", "ai-context", "history", "validation", "gi_v0.6.0.md");
            Assert.That(Records, Does.Contain("\n### GK. PR #235's completion: the site's update for `v0.6.0`, merged, deployed and checked live\n")
                .And.Contain("\n### GL. The Unraid Community Applications milestone's read-only audit and scope lock (D187)\n").And.Contain("\n### GM. ").And.Contain("\n### GN. ").And.Contain("\n### GO. ").And.Not.Contain("\n### GP."));
            // the current state: the milestone paused since D188; as D187 left it (under way with its audit, the next gate the
            // repository's creation) it is read in the blocks §GM moved
            // (until §HF, the line moved unchanged to §HF; since §HF complete: UnraidMilestoneCompleteTests)
            Assert.That(PublicationTests.MovedHF("Roadmap position: the Unraid milestone, `v0.6.1` and candidate #245"), Does.Contain("**The Unraid Community Applications milestone is paused on a proven container Beam defect** (2026-12-09, §GM; D184, D187, D188; `unraid-ca-plan.md`)"));
            // (the list of the changes since v0.6.0, until §HB, which moved it at v0.6.1's publication)
            Assert.That(PublicationTests.ChangesSinceV060UntilHB(), Does.Contain("- **The Unraid Community Applications milestone's read-only audit and scope lock** (D187;").And.Contain("PR #236 (`bfd43fd`, merged as `b53bd50`); §GL."));
            Assert.That(Before("Roadmap position: the Unraid milestone"), Does.StartWith("- **The Unraid Community Applications milestone is under way with its read-only audit** (2026-12-09, §GL; D184, D187; `unraid-ca-plan.md`)"));
            Assert.That(Before("§Changes on `master` since `v0.6.0`: PR #236's line"), Does.EndWith("PR #236; §GL."));
            Assert.That(Before("Roadmap position: authorized now and next"), Does.Contain("then the separate approval to create the public repository"));
            // the text §GL moved is the text it says, and the places D188 rewrote name §GM as their former text
            Assert.That(PublicationTests.VerifiedMovedBlocks(Gl()), Is.EqualTo(7), "§GL moved seven blocks of the current state");
            // (since §HJ also in the lines §HJ moved: its shorter risk line names §HJ, which keeps the one that named §GO)
            Assert.That(Regex.Matches(Current() + "\n" + PublicationTests.StateUntilHJ() + "\n" + PublicationTests.StateUntilHQ(), @"Former (text|lines): [^\n]*§G[LMO]\b", Loose).Count, Is.GreaterThanOrEqualTo(7), "each rewritten place names §GL or §GM, or since §GO that record");
        }

        [Test]
        public void TheAudit_WasReadOnly_KeepsTheServersDetailsOut_AndItsNoProductReleaseHeldUntilD188()
        {
            string Record_ = Stated(Gl());
            Assert.That(Record_, Does.Contain("**The audit's method, boundary and redaction** [V]: read-only, on 2026-12-09")
                .And.Contain("No image or layer was pulled, no container ran, no file was written outside the session's scratch folder, and nothing was created, edited, submitted or posted anywhere.")
                .And.Contain("with no control used").And.Contain("Kept out of every record (the instruction's redaction):")
                .And.Contain("**The starting state** [V]").And.Contain("`f1ba09c1d77ef570199dbc79c632e7896dfdf947` (tree `c092f6b8606d9d12cd4e8964bdbf4783a15ab421`)")
                .And.Contain("The audit found no product defect (class C: none proven).")
                .And.Contain("A records pull request only: no product, README, site, release-note, workflow, template or icon file changes"));
            // the audit's "no product release" as D187 took it, with its own condition; D188 met the condition and superseded it
            Assert.That(Part(Plan(), "Where it stands"), Does.Contain("- **The read-only audit is done** (2026-12-09 UTC, §GL), and D187 locked the scope and the decisions below. D188 (2026-12-09, §GM) corrects them where a proven defect requires it.")
                .And.Contain("D187's \"No product release is required\" is superseded; it held only until contained testing proved a defect.").And.Not.Contain("**No product release is required**"));
            Assert.That(Part(Plan(), "The audit's conclusion"), Does.Contain("could be listed honestly without a Campertron product release. Superseded by D188.").And.Contain("It found no product change proven necessary, every finding solved in the template or the documentation. Superseded by D188:")
                .And.Contain("The audit changed nothing:"));
            Assert.That(Before("Roadmap position: the Unraid milestone"), Does.Contain("the published `v0.6.0` image can be listed without a product release unless contained testing proves a genuine container defect;"));
            Assert.That(D187(), Does.Contain("(2) **No product release:** the milestone proceeds without a Campertron product release unless later contained testing proves a genuine container defect"));
            // the server's facts: only what the template needs, nothing that identifies it or its other uses
            string Facts = Part(Plan(), "Server facts");
            Assert.That(Facts, Does.Contain("Unraid 7.4.1 on x86-64").And.Contain("no address, name, serial, key, user, share content, other container or other application"));
            List<string> Sensitive = Matches(Statements().Concat(new (string Name, string Text)[] { ("§GK", PublicationTests.RecordGK()) }).Where(T => T.Name != "current-state.md" && T.Name != "roadmap-plans.md"),
                @"\b(10\.\d{1,3}|172\.(1[6-9]|2\d|3[01])|192\.168)\.\d{1,3}\.\d{1,3}\b|\b([0-9a-f]{2}:){5}[0-9a-f]{2}\b|\b(serial|GUID|registration key)\s*[:=]|\bAsia/|\bAmerica/|\bEurope/|\bAustralia/|\b\d+ ?GiB\b|\bpassword\s*[:=]\s*\S");
            Assert.That(Sensitive, Is.Empty, "no private address, MAC, serial, registration, time zone, memory or password:\n" + string.Join("\n", Sensitive));
            List<string> Paths = Matches(new (string Name, string Text)[] { ("unraid-ca-plan.md", Plan()), ("§GL", Gl()), ("D187", D187()) }, @"/mnt/[^\s`)]*")
                .Where(P => !Regex.IsMatch(P, @": /mnt/(user/appdata(/(campertron(-test)?/?(config|cache)?)?)?|cache/…)$")).ToList();
            Assert.That(Paths, Is.Empty, "no server path but the appdata defaults:\n" + string.Join("\n", Paths));
            // the check finds what it is for
            Assert.That(Regex.IsMatch("the server at 192.168.1.20 or 10.0.0.5", @"\b(10\.\d{1,3}|172\.(1[6-9]|2\d|3[01])|192\.168)\.\d{1,3}\.\d{1,3}\b"), Is.True);
            Assert.That(Regex.IsMatch("MAC 3c:7c:3f:aa:bb:cc", @"\b([0-9a-f]{2}:){5}[0-9a-f]{2}\b", Loose), Is.True);
            Assert.That(Regex.IsMatch(": /mnt/user/media/Movies", @": /mnt/(user/appdata(/(campertron(-test)?/?(config|cache)?)?)?|cache/…)$"), Is.False);
        }

        [Test]
        public void TheDecisions_AreTheApprovedOnes_TheRepositorySinceCreated_TheUserProvenWithItsCondition_AndLatest()
        {
            string Decisions = Part(Plan(), "The decisions (D187, UCA-D1 to UCA-D8)");
            // UCA-D1: the repository's owner and name, public, from the starter; not created when D187 was taken (§GL), created
            // since with its own approval (§GM)
            Assert.That(Decisions, Does.Contain("- **UCA-D1, the repository:** owner `ShaunAnthonyHathaway`, name `campertron-unraid`: separate, public, narrow in purpose, made from the official starter. Created on 2026-12-09 with its own approval (§GM)."));
            Assert.That(Stated(Gl()), Does.Contain("no template repository (`ShaunAnthonyHathaway/campertron-unraid` answers 404)"));
            Assert.That(D187(), Does.Contain("its creation separately approved and not done;"), "D187's record is as it was written");
            // (until §GU the next gate was the pre-tag dry run after candidate #242's records, §GT; since D191 a new candidate)
            Assert.That(Part(Plan(), "Where it stands"), Does.Contain("- **The next gate:** a new candidate of `v0.6.1` with the console's correction, its dispatch with the maintainer's separate approval, after Microsoft 365 Copilot's review of that correction (D191, §GU; `v0.6.1-candidate-testing.md` G2). Until §GU it was the pre-tag dry run after candidate #242's records (§GT); until §GT it was the review of the Send correction (D189, §GQ), the readiness's revalidation and a new candidate's dispatch.")
                .And.Contain("The template's change, the portal, the private validation and the combined Phases D and E come only after the corrected image is published."));
            // UCA-D2: provisional in D187, proven by Phases B and C with one condition, each thing D187 asked for
            Match User = Regex.Match(Decisions, @"- \*\*UCA-D2, the container's user:\*\*[^\n]*\n  [^\n]*");
            Assert.That(User.Success, Is.True);
            Assert.That(User.Value, Does.Contain("`--user 99:100`").And.Contain("**Proven by Phases B and C, with one condition** (§GM): the two folders and everything already in them must be writable by UID 99 and GID 100.")
                .And.Contain("Folders owned by root or by 1654 are refused; that is the condition, and the template and its README say it."));
            foreach (string Condition in new[] { "web mode starts", "`/config` and `/cache` are writable", "the database's preparation works", "SQLite works", "the monitoring lock works",
                "the password and key files work", "a restart and a recreation keep a usable ownership", "nothing needs `/home/app` to be writable" })
            {
                Assert.That(User.Value, Does.Contain(Condition), Condition);
            }
            Assert.That(D187(), Does.Contain("UCA-D2, `--user 99:100`, provisional until Phase B proves web mode"), "D187's record is as it was written");
            Assert.That(Before("Roadmap position: the Unraid milestone"), Does.Contain("`--user 99:100` stays provisional until Phase B"));
            // (from §GL until §HM in the current state's risk, moved unchanged to §HM; since §HM `unraid-ca-plan.md` states the proven user)
            Assert.That(PublicationTests.MovedHM("Open risks: the Unraid milestone and container Beam"), Does.Contain("Proven since §GL: `--user 99:100`, with its folder-ownership condition."));
            Assert.That(Plan(), Does.Contain("the Unraid template runs as 99:100 (`--user 99:100`), proven on the fresh folders Unraid 7.4.1 creates (Phase C)"));
            // UCA-D3: latest, for the reasons given; the exact tags stay for a pin
            Assert.That(Decisions, Does.Contain("- **UCA-D3, the image's tag:** `ghcr.io/shaunanthonyhathaway/campertronconsole:latest`. `latest` moves only to validated stable releases (D59, ER-29); Unraid compares the installed digest with `latest`'s")
                .And.Contain("a later change of the template's `Repository` would never reach an existing installation"));
            // UCA-D4 to UCA-D8
            Assert.That(Decisions, Does.Contain("- **UCA-D4, support:** `Support` is the Campertron repository's GitHub Issues and `Project` the Campertron repository. No Unraid forum topic unless")
                .And.Contain("- **UCA-D5, Beta:** the first listing is not marked Beta.").And.Contain("- **UCA-D6, the category:** `Tools:Utilities`.")
                .And.Contain("Campertron is not affiliated with or endorsed by Recreation.gov.")
                .And.Contain("- **UCA-D8, the icon:** the source is the approved canonical drawing `assets/icon/campertron-icon.svg` (ER-41)").And.Contain("512 by 512").And.Contain("Not created by D187. Created by the template repository's pull request #1 (§GM)."));
            Assert.That(File.Exists(DocumentationTests.Repo("assets", "icon", "campertron-icon.svg")), Is.True, "the icon's source exists");
            Assert.That(Regex.Matches(Decisions, @"^- \*\*UCA-D\d, ", RegexOptions.Multiline).Select(M => M.Value), Is.EqualTo(Enumerable.Range(1, 8).Select(N => "- **UCA-D" + N + ", ")), "UCA-D1 to UCA-D8, in order");
            Assert.That(D187(), Does.Contain("(4) **The decisions, UCA-D1 to UCA-D8** (prefixed, because D1 to D8 are earlier decisions' labels)"));
        }

        [Test]
        public void NativeImageUpdates_AreByDigest_OnACheckOrTheSchedule_WhichStaysNeverCheck()
        {
            string Updates = Part(Plan(), "Native image updates");
            Assert.That(Updates, Does.Contain("The template's image is `ghcr.io/shaunanthonyhathaway/campertronconsole:latest`, and `latest` is an OCI image index.")
                .And.Contain("with an `Accept` list that includes the OCI index type").And.Contain("an anonymous pull token")
                .And.Contain("returned `200`, the OCI index type and the digest `sha256:5d5dcad211729a990763395a4be3d97fdff3de055fdc3cdf02de4da255e94b58`")
                .And.Contain("Unraid compares the digest the installed image was pulled by (`inspectLocalVersion`) with the tag's remote digest.")
                .And.Contain("recreates the container from the installation's own saved user template")
                .And.Contain("never moves `latest` to a pre-release").And.Contain("An exact tag such as `0.6.0` is immutable").And.Contain("The planned default stays `latest`."));
            Assert.That(Updates, Does.Contain("**What starts a check:** the user's Check for Updates in Unraid's Docker page, or Unraid's scheduled \"Docker update notification\".")
                .And.Contain("On the audited server that schedule is **Never check** (observed, not changed)")
                .And.Contain("There is no automatic background check on that server, and installing a Community Applications entry does not change the schedule."));
            Assert.That(Stated(Gl()), Does.Contain("`docker-content-digest: sha256:5d5dcad211729a990763395a4be3d97fdff3de055fdc3cdf02de4da255e94b58`")
                .And.Contain("(line 592)").And.Contain("\"Docker update notification\" **Never check**, read and not changed").And.Contain("Not confirmed on the installed Unraid 7.4.1"));
            Assert.That(Before("Roadmap position: the Unraid milestone"), Does.Contain("Unraid finds a new image by comparing the installed image's digest with `latest`'s, on Check for Updates or its scheduled Docker update notification (on the audited server: Never check, observed and not changed)"),
                "the current state's summary of it, until §GM; the plan keeps the rule");
            // (until §GV the risk's words; since §GV shorter, the same item)
            Assert.That(PublicationTests.MovedGV("Open risks: the Unraid milestone, also untested"), Does.Contain("Unraid 7.4.1's own image-update and saved-template behavior (Phase E)"), "untested until §GV");
            // (until §GX the risk named it in the core; since §GX it names its untested parts in §GX, where that line moved unchanged)
            Assert.That(PublicationTests.MovedGX("Open risks: the Unraid milestone and container Beam"), Does.Contain("Unraid 7.4.1's image updates and saved templates;"), "still untested");
            // (until §HF; since §HF Phase E confirmed both on Unraid 7.4.1, and the risk names what stays untested: UnraidMilestoneCompleteTests)
            Assert.That(PublicationTests.MovedHF("Open risks: the Unraid milestone and container Beam"), Does.Contain("Untested: the corrected template and what the full text names.").And.Contain("The full text: §GX; former text: §HA, then §HB."), "still untested until §HF, its full text in §GX (since §HA the line's former text in §HA, since §HB also in §HB)");
            Assert.That(Part(Plan(), "Native image updates"), Does.Contain("Phase E did (§HF): Check for Updates compared the digests"));
            // no text claims that updates are checked by themselves on that server, or that the schedule was or will be changed
            List<string> Claims = Matches(Statements(), @"\b(checks?|detects?) (for updates |new images )?automatically\b|\bschedule (was|is|has been|will be) (changed|set|enabled)\b|\b(changed|set|enabled) the (update-check |Docker update )?schedule\b|\bautomatic(ally)? (background )?(update )?checks? (run|runs|is on|are on)\b");
            Assert.That(Claims, Is.Empty, string.Join("\n", Claims));
            Assert.That(Regex.IsMatch("Unraid checks automatically for new images.", @"\b(checks?|detects?) (for updates |new images )?automatically\b", Loose), Is.True);
            Assert.That(Regex.IsMatch("The schedule was changed to daily.", @"\bschedule (was|is|has been|will be) (changed|set|enabled)\b", Loose), Is.True);
        }

        // what a template change cannot do to an installation, as no record may claim it
        private const string TemplateRefresh = @"\b(installed|existing|saved) (user )?templates? (are|is|get|gets|will be) (automatically |silently )?(updated|refreshed|rewritten|synchronized|merged)\b"
            + @"|\b(Support|Overview|Category|Project|Icon|ReadMe|Config)\b[^.\n]{0,60}\b(are|is|get|gets|will be) (automatically )?(refreshed|rewritten|updated|appended) (in|on|for) (existing|installed)\b"
            + @"|\bnew (`?Config`? )?(entries|variables|ports)\b[^.\n]{0,40}\b(appear|are appended|are added|get added)\b[^.\n]{0,40}\b(existing|installed)\b"
            + @"|\bBeam (port )?(is|will be|gets) (added|appended) to (existing|installed)\b"
            + @"|\b(template|repository) changes? (rewrites?|updates?|reconfigures?) (the )?(installed|existing) containers?\b"
            + @"|\b(installed|existing) (containers?|installations?) (pick up|receive|get) (the )?(template|template's) changes?\b";

        [Test]
        public void InstalledTemplates_AreKept_AndNoRecordClaimsTheyRefreshThemselves()
        {
            string Installed = Part(Plan(), "Installed templates");
            Assert.That(Installed, Does.Contain("An installation keeps its saved user template (commonly `my-*.xml` on Unraid's boot device); Unraid rebuilds the container from it, never from the author's template.")
                .And.Contain("`updateUserTemplate()` returns at once in the current source and has since 2022")
                .And.Contain("does not alter an existing installation's `Repository`, `PostArgs`, `ExtraParams`, ports, paths, variables, descriptions, defaults or any other saved value")
                .And.Contain("The image's update and the template's source are two separate mechanisms.")
                .And.Contain("A template change governs new installations; an existing user gets changed template values only by a deliberate action")
                .And.Contain("and, since D188, the Beam receive port in. An installation made from a template without it would go on without a Beam mapping unless its user edits or reinstalls it, so the port is added before the submission.")
                .And.Contain("A later correction never repairs an existing installation silently")
                .And.Contain("a compromised template repository can affect new installations and a user's deliberate later use of its material; it would not silently rewrite the containers already installed")
                .And.Contain("creating one is a separately approved hosted setting"));
            foreach (string Default in new[] { "`--web` right", "`--user 99:100` proven", "`/config` and `/cache` right", "TCP 8790 and the WebUI macro right", "the secret variables left out" })
            {
                Assert.That(Installed, Does.Contain(Default), Default);
            }
            // the source's evidence, by its commits, pull request and issue
            Assert.That(Stated(Gl()), Does.Contain("`updateUserTemplate()` (`DockerClient.php` line 718 at `61000cd`) begins with \"Don't update templates, but leave code in place for future reference\" and returns")
                .And.Contain("`357b0bb92ade7d6f48d9fabbe96022ede424dc46` (2016-03-20)").And.Contain("`0e50d4eb634399e28ba0469c19aecbe4898edbfe` (2022-01-16, \"Don't update templates\")")
                .And.Contain("pull request #1004 (2022-01-17").And.Contain("The open issue #2765"));
            Assert.That(Part(Plan(), "Sources, by kind"), Does.Contain("`https://github.com/unraid/webgui/pull/1004`").And.Contain("`https://github.com/unraid/webgui/issues/2765`")
                .And.Contain("`https://github.com/unraid/webgui` at `61000cd2f40d49c406c15102116e88c1bc834fa9`"));
            Assert.That(Before("Roadmap position: the Unraid milestone"), Does.Contain("an installed container keeps its saved user template, so a later template change reaches only new installations"),
                "the current state's summary of it, until §GM; the plan keeps the rule");
            // the scan for false claims, over every text that states the milestone, and the check sees what it is for
            List<string> Claims = Matches(Statements(), TemplateRefresh);
            Assert.That(Claims, Is.Empty, "no record claims that installed templates refresh themselves:\n" + string.Join("\n", Claims));
            foreach (string Claim in new[] { "Existing templates are automatically updated from the repository.", "The Overview and Icon are refreshed in existing installations.",
                "New Config entries are appended to existing installations.", "A Beam port will be added to existing installations later.", "A repository change rewrites the installed containers.",
                "Existing installations pick up the template changes." })
            {
                Assert.That(Regex.IsMatch(Claim, TemplateRefresh, Loose), Is.True, "seen: " + Claim);
            }
            Assert.That(Regex.IsMatch("A later change of the template repository does not alter an existing installation's `Repository`.", TemplateRefresh, Loose), Is.False, "a denial is no claim");
        }

        [Test]
        public void PhaseE_VerifiesTheImageUpdateAndTheSavedTemplateOnUnraid741_AndNoRecordClaimsItWasTested()
        {
            Match PhaseE = Regex.Match(Part(Plan(), "The staged testing plan"), @"- \*\*Phase E, lifecycle, update and the saved template:\*\*[^\n]*(\n  [^\n]*)*");
            Assert.That(PhaseE.Success, Is.True);
            Assert.That(PhaseE.Value, Does.Contain("And on the installed Unraid 7.4.1:").And.Contain("the installed image's digest").And.Contain("`latest` resolved through Unraid's own check")
                .And.Contain("the decision by digest").And.Contain("the production `latest` never altered, and no test image published without its own approval")
                .And.Contain("a harmless field changed in the private source template").And.Contain("the existing installation's saved template unchanged")
                .And.Contain("a new installation seeing the changed source where it should").And.Contain("every test object restored and removed").And.Contain("the actual 7.4.1 behavior recorded")
                .And.Contain("stop if it would need a submission, a publication or an unsafe server change"));
            Assert.That(Part(Plan(), "Open questions and evidence limits"), Does.Contain("Phase E must confirm the whole behavior on the installed Unraid 7.4.1")
                .And.Contain("Phase E must confirm the saved template's result there.").And.Contain("no controlled change of a digest was made during the read-only audit"));
            List<string> Tested = Matches(Statements(), @"\b(was|were|has been|have been|is) (tested|confirmed|verified|proven) on (the installed )?Unraid 7\.4\.1\b|\bUnraid 7\.4\.1 (confirmed|showed|verified)\b");
            Assert.That(Tested, Is.Empty, string.Join("\n", Tested));
            Assert.That(Regex.IsMatch("The saved template was confirmed on Unraid 7.4.1.", @"\b(was|were|has been|have been|is) (tested|confirmed|verified|proven) on (the installed )?Unraid 7\.4\.1\b", Loose), Is.True);
        }

        // a row of the template's design: its value cell
        private static string Field(string Design, string Name)
        {
            Match Row = Regex.Match(Design, @"^\| " + Regex.Escape(Name) + @" \| ([^\n]*) \|$", RegexOptions.Multiline);
            Assert.That(Row.Success, Is.True, "the template's field " + Name);
            return Row.Groups[1].Value;
        }

        [Test]
        public void TheTemplatesDesign_IsWebModeOnBridgeAndTcp8790_WithTheLiteralMacro_TwoFolders_TheBeamPortSinceD188_AndNoSecretHostOrPrivilege()
        {
            string Design = Part(Plan(), "The template's design");
            Assert.That(Design, Does.StartWith("\nInstallation-time defaults: an existing installation keeps its saved template (§Installed templates), so every value below must be proven before the submission;"));
            Assert.That(Field(Design, "`Repository`"), Is.EqualTo("`ghcr.io/shaunanthonyhathaway/campertronconsole:latest` (UCA-D3)"));
            Assert.That(Field(Design, "`Network`"), Is.EqualTo("`bridge`; no host networking"));
            Assert.That(Field(Design, "`Privileged`"), Is.EqualTo("`false`"));
            Assert.That(Field(Design, "`Shell`"), Is.EqualTo("`bash` (Phase C's Console ran it)"));
            Assert.That(Field(Design, "`Support`"), Is.EqualTo("`https://github.com/ShaunAnthonyHathaway/Campertron/issues` (UCA-D4)"));
            Assert.That(Field(Design, "`Project`"), Is.EqualTo("`https://github.com/ShaunAnthonyHathaway/Campertron`"));
            Assert.That(Field(Design, "`Category`"), Is.EqualTo("`Tools:Utilities` (UCA-D6); not Beta (UCA-D5)"));
            Assert.That(Field(Design, "`ExtraParams`"), Is.EqualTo("`--user 99:100` (UCA-D2)"));
            Assert.That(Field(Design, "`PostArgs`"), Does.StartWith("`--web`"));
            // (until §HF D188's required "Beam receive port", the row's former text in record §HF; since D194 optional)
            Assert.That(Field(Design, "Ports"), Is.EqualTo("two: TCP 8790 to 8790, \"Web UI port\", required; TCP 8791 to 8791, \"Beam receiving\", optional (D194; merged by the template repository's pull request #5 after `v0.6.1` was published; D188's required \"Beam receive port\" until it)"));
            Assert.That(Field(Design, "Paths"), Is.EqualTo("two sibling folders, read-write: `/mnt/user/appdata/campertron/config` to `/config`, `/mnt/user/appdata/campertron/cache` to `/cache`"));
            Assert.That(Field(Design, "Variables"), Is.EqualTo("none (§Secrets)"));
            // the WebUI macro, literally, never a Markdown link; Unraid's [IP] and [PORT:n]
            Assert.That(Design, Does.Contain("The WebUI macro, literally: `http://[IP]:[PORT:8790]/`."));
            List<string> Links = Matches(Statements(), @"\]\(http://\[|\[http://\[IP\]|(?<!`)http://\[(IP\]:)?\[?PORT");
            Assert.That(Links, Is.Empty, "the macro is code, never a link:\n" + string.Join("\n", Links));
            Assert.That(Regex.IsMatch("[http://[IP]:[PORT:8790]/](http://[IP]:[PORT:8790]/)", @"\]\(http://\[|\[http://\[IP\]|(?<!`)http://\[(IP\]:)?\[?PORT", Loose), Is.True);
            Assert.That(Stated(Gl()), Does.Contain("The instruction gave the WebUI's literal as `http://[PORT:8790]/`").And.Contain("keep the accepted audit's `http://[IP]:[PORT:8790]/`"));
            Assert.That(Design, Does.Contain("no Docker socket; no broad host mount and no Unraid management path; no hard-coded pool path")
                .And.Contain("Until D188 the design had no Beam port (\"no Beam port in the first template\", D187 (5)): superseded."));
            // no secret variable, for the reasons recorded and with the precedence Phase B proved; the Beam receive port since D188
            string Secrets = Part(Plan(), "Persistence, network, secrets and Beam");
            Assert.That(Secrets, Does.Contain("the first template has no `CAMPERTRON_EMAIL_PASSWORD`, no `CAMPERTRON_NTFY_TOKEN` and no other optional secret variable. Unraid passes an empty variable (`-e NAME=''`)")
                .And.Contain("The reason to leave the variables out stands: an empty field would still break a password saved in the web UI's form or an ntfy server that needs no token.").And.Contain("`Mask` hides a value only on Unraid's page")
                .And.Contain("A later correction of the source template would never remove or repair such a variable in an existing installation.")
                .And.Contain("- **Beam:** the template publishes a Beam receive port, TCP 8791, by default (D188; §The template's design). Sending needs no inbound port.")
                .And.Contain("Export and Import through the browser are separate from Beam, need no port and no host path, and are no substitute for it.").And.Contain("A later addition to the source template never adds a Beam port to an existing installation")
                .And.Contain("**Persistence and FUSE:** the default stays under `/mnt/user/appdata/campertron/`, never a direct pool path."));
            Assert.That(Regex.Matches(Design, @"CAMPERTRON_(EMAIL_PASSWORD|NTFY_TOKEN)|\b879[2-9]\b|--privileged|--net(work)?[= ]host|docker\.sock").Select(M => M.Value), Is.Empty,
                "the design maps no secret, no port but 8790 and 8791, no host network, no socket and no privilege");
            Assert.That(D187(), Does.Contain("web mode (`PostArgs` `--web`); bridge; TCP 8790; the WebUI macro `http://[IP]:[PORT:8790]/`; not privileged;").And.Contain("no secret variable; no Beam port; no host networking, Docker socket"));
        }

        [Test]
        public void TheGates_AreD188sTwelveSteps_InOrder_EachItsOwnApproval_WithPhaseDSendingNoRealNtfyAndTestingFuse()
        {
            string Gates = Part(Plan(), "The gates, in order");
            string[] Steps = Regex.Matches(Gates, @"^(\d+)\. ([^\n]*)$", RegexOptions.Multiline).Select(M => M.Groups[1].Value + ". " + M.Groups[2].Value).ToArray();
            string[] Starts =
            {
                "1. This Campertron records pull request (D188, §GM).", "2. The Campertron library pull request.", "3. The Campertron pull request for the adapters, the container metadata and the documentation.",
                "4. `v0.6.1`'s readiness and release sequence", "5. The corrected `v0.6.1` image published and verified.", "6. The `campertron-unraid` pull request that adds the Beam port and updates its validation.",
                "7. The portal's Validate and Scan after the template change.", "8. The corrected private template's validation on the Unraid server.", "9. The combined Phases D and E, restarted.",
                "10. The final Campertron evidence records.", "11. The final portal re-scan.", "12. The separate, explicit approval of the submission.",
            };
            Assert.That(Steps, Has.Length.EqualTo(12));
            for (int I = 0; I < 12; I++)
            {
                Assert.That(Steps[I], Does.StartWith(Starts[I]), "gate " + (I + 1));
            }
            Assert.That(Gates, Does.StartWith("\nEach is its own approval; none is merged with another. D187 set twelve gates; this is what became of them, and then the sequence D188 sets from here.")
                .And.Contain("- D187's gates 1 to 6 are passed:").And.Contain("- D187's gate 9 (the portal's sign-in, Validate and Scan) ran ahead of gate 7 by the maintainer's choice, twice")
                .And.Contain("- D187's gate 7 (Phases D and E) stopped on the proven defect; gates 8 and 10 to 12").And.Contain("are not reached."));
            // D187's own twelve gates are in its record, as it was written
            Assert.That(D187(), Does.Contain("(8) **The gates, in order, each its own approval:** this records pull request; the repository's creation; the template's pull request with Phase A; Phase B; a correction pull request if needed; Phase C; Phases D and E; the evidence-record pull request; the portal's sign-in, Validate and Scan; the submission; the documentation after the listing; a site pull request only if needed."));
            // the testing plan: seven phases, A to C passed, D and E stopped; Phase D's real installation with no real ntfy send, FUSE tested
            string Testing = Part(Plan(), "The staged testing plan");
            Assert.That(Regex.Matches(Testing, @"^- \*\*Phase ([A-G]),", RegexOptions.Multiline).Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "A", "B", "C", "D", "E", "F", "G" }));
            Assert.That(Testing, Does.StartWith("\nPhases A to G are this milestone's own, unrelated to `v0.1.1`'s Phases A to D. Each needs its own approval. Their state on 2026-12-09 (§GM): A, B and C passed; D and E were stopped and are not judged;")
                .And.Contain("SQLite and the monitoring lock through the FUSE path").And.Contain("**No real ntfy send is required:** notifications are judged by automated or loopback evidence.")
                .And.Contain("the first start's setup-code flow, the sign-in to the web UI, the web UI's basic practical use, one manual search only if a real search is needed")
                .And.Contain("- **Phase G, the submission:** only with the maintainer's explicit approval."), "until §HF \"Not happened.\" after it; since §HF done");
            Assert.That(Part(Plan(), "Persistence, network, secrets and Beam"), Does.Contain("Phase D tests SQLite and the monitoring lock through this server's FUSE-backed appdata path; it did, and both worked (§HF).")
                .And.Contain("recommend a server-specific direct-pool path only with a warning that it does not carry to other servers; a pool's name is never made universal"));
            // the scope, and what stays out of it
            string Scope = Part(Plan(), "The milestone's scope (D187)");
            Assert.That(Scope, Does.Contain("Out of scope unless proven a genuine requirement: `v0.7.0`'s desktop-managed web hosting; `v0.8.0`'s installers; `v0.9.0`'s operational resilience;")
                .And.Contain("built-in HTTPS; PUID and PGID support in Campertron; a new notification provider; ConsoleCalendarGenerator's work; `v1.0` stabilization; the public announcement.")
                .And.Contain("Until D188 \"Beam in the first default template\" was in this list; D188 moved it into the scope."));
            // the blocker classes: one product defect proven since D188, none when the audit ended
            string Classes = Part(Plan(), "The blocker classes");
            Assert.That(Regex.Matches(Classes, @"^- \*\*([A-F]), ", RegexOptions.Multiline).Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "A", "B", "C", "D", "E", "F" }));
            Assert.That(Classes, Does.Contain("- **C, product defects:** one proven (2026-12-09, D188):").And.Contain("Until Phases D and E this class read \"none proven\"."));
            Assert.That(Stated(Gl()), Does.Contain("The audit found no product defect (class C: none proven)."));
        }

        [Test]
        public void TheOpenQuestions_AreGates_NotNewDebt_AndNoTemplateFileIsInThisRepository()
        {
            string Questions = Part(Plan(), "Open questions and evidence limits");
            Assert.That(Questions, Does.StartWith("\nGates to settle, not assumptions; no technical-debt item is opened for them."));
            foreach (string Question in new[] { "Where the 2FA acknowledgement is given", "Settled: the permissions when Unraid creates the folders", "UID 99's compatibility (UCA-D2)", "SQLite and the lock on FUSE: Phase D's, not judged.",
                "How the feed handles `PostArgs`, `ExtraParams` and the `Config` entries: unconfirmed", "Whether the moderators ask for a forum topic", "Whether the host-network container already holds a proposed port", "The Unraid account's own 2FA state was not checked",
                "Receiving by Beam in a container is implemented as D188 approves it, in the library (§GN) and in the web UI and the interactive console (§GO), on `master` only", "and never from another computer", "the corrected behavior on Unraid remains to be tested after `v0.6.1`",
                "The interactive console inside the container stays untested", "seen as Never check and not changed", "No Community Applications submission has occurred." })
            {
                Assert.That(Questions, Does.Contain(Question), Question);
            }
            Assert.That(Read("docs", "ai-context", "technical-debt.md"), Does.Contain("\n| TD-87 |").And.Not.Contain("\n| TD-101 |"), "no new technical-debt item");
            // (TD-88 is §GS's, a Windows Beam test helper's race found by PR #242's post-merge CI, not the milestone's; resolved by §GT;
            // TD-89 is §GW's, a browser-guard test's NetLog cut in its end found by Release dry run #244, not the milestone's either;
            // resolved by §GX; TD-90 is §GY's, a Beam listener test's refusal asserted before the cap's close, found by PR #248's
            // post-merge CI #576, not the milestone's either; resolved by §GZ; TD-91 and TD-92 are `v0.7.0`'s, §HL's and §HM's)
            Assert.That(Read("docs", "ai-context", "technical-debt.md").Split('\n').Single(L => L.StartsWith("| TD-89 |", StringComparison.Ordinal)), Does.Contain("| resolved (§GX, 2026-12-11; tests only):").And.Contain("| D152, D153; ER-51; TD-83; §FR, §GW, §GX |"), "TD-89 is §GW's, since §GX resolved");
            Assert.That(Read("docs", "ai-context", "technical-debt.md").Split('\n').Single(L => L.StartsWith("| TD-88 |", StringComparison.Ordinal)), Does.Contain("| D148, D149; TD-73; §GR, §GS, §GT |"), "since §GT resolved");
            Assert.That(Read("docs", "ai-context", "technical-debt.md").Split('\n').Single(L => L.StartsWith("| TD-90 |", StringComparison.Ordinal)), Does.Contain("| resolved (§GZ, 2026-12-12; tests only):").And.Contain("| D148; ER-49, ER-51; TD-88; §GS, §GX, §GY, §GZ |"), "TD-90 is §GY's, since §GZ resolved");
            // (#68 is §HM's, the roadmap after `v0.7.0`, not the milestone's)
            Assert.That(Read("docs", "ai-context", "open-questions.md"), Does.Contain("\n| #67 |").And.Not.Contain("\n| #69 |"), "no new open question");
            // no template, profile or icon derivative in this repository, nothing that says one exists, and the guides unchanged
            string[] Files = Directory.GetFiles(DocumentationTests.Repo(), "*", SearchOption.AllDirectories).Where(F => !Regex.IsMatch(F.Replace('\\', '/'), "/(bin|obj|node_modules|\\.git|\\.claude)/"))
                .Select(F => Path.GetRelativePath(DocumentationTests.Repo(), F).Replace('\\', '/')).ToArray();
            Assert.That(Files.Where(F => Regex.IsMatch(F, @"(^|/)(ca_profile\.xml|templates/[^/]+\.xml|images/campertron\.png|campertron\.xml)$", Loose)), Is.Empty, "no template, profile or icon derivative");
            // (until §HF the guide said Campertron was not yet listed; since §HF it is, and the guide says so)
            Assert.That(Read("docs", "troubleshooting.md"), Does.Contain("- On Unraid, install Campertron from Community Applications ([Docker guide](docker.md#unraid))."));
            Assert.That(Read("README.md"), Does.Not.Contain("Community Applications"));
            Assert.That(File.ReadAllText(DocumentationTests.Repo("site", "index.html")), Does.Not.Contain("Unraid"));
            // nothing of the milestone's later work is called done: Phase D to G, the submission, the listing or the milestone
            const string Done = @"\b(Phase [D-G]|the submission|the listing|Unraid (testing|work|milestone))\b[^.\n]{0,40}\b(is|was|has been|are|were) (complete|completed|done|passed|finished)\b";
            // (until §HF none was; since §HF Phases D to G, the submission and the listing are done, record §HF, so only the
            // pattern is checked, and what stays untrue after it is UnraidMilestoneCompleteTests')
            Assert.That(PublicationTests.RecordHF(), Does.Contain("**Phase D** [V]").And.Contain("**Phase E** [V]").And.Contain("**The submission** [V]").And.Contain("**The listing** [V]"));
            Assert.That(Regex.IsMatch("Phase D is complete.", Done, Loose), Is.True);
            Assert.That(Regex.IsMatch("The template is listed since yesterday.", @"\b(the|our|its) (template repository|template|`campertron-unraid`) (is published|is listed)\b", Loose), Is.True);
        }

        [Test]
        public void TheCore_KeepsItsHeadroom_AsGlRecords()
        {
            int Core = new[] { Read("CLAUDE.md"), Read("docs", "ai-context", "README.md"), Read("docs", "ai-context", "current-state.md") }.Sum(T => T.Length);
            Assert.That(Core, Is.LessThan(126_000), "the core stays below the tests' cap");
            string Headroom = Stated(Gl()).Split('\n').Single(L => L.StartsWith("**The core's headroom** [V]:", StringComparison.Ordinal));
            Assert.That(Headroom, Does.Contain("118,867 characters before this pull request").And.Contain("121,757 after it").And.Contain("adds 2,890")
                .And.Contain("4,243 below the tests' cap of 126,000, 8,243 below the policy's warning at 130,000 and 18,243 below its limit of 140,000"));
            Assert.That(PublicationTests.RecordGK(), Does.Contain("118,867 after it"), "§GK's after is §GL's before");
        }
    }
}
