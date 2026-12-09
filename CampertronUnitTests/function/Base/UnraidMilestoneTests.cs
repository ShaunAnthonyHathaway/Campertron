using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // The Unraid Community Applications milestone's read-only audit and scope lock (D187, record §GL), read as files of the
    // repository: the plan `unraid-ca-plan.md` is the milestone's current authority, routed and indexed; the audit changed
    // nothing, keeps the server's details out and needs no product release; the decisions UCA-D1 to UCA-D8 are what the
    // maintainer approved (the repository not created, the container's user provisional, `latest`, GitHub Issues, not Beta,
    // Tools:Utilities, the icon from the approved drawing); Unraid's image update is by digest, on a check the user starts or a
    // schedule (the audited server's: Never check, unchanged), while an installed container keeps its saved template, which no
    // record claims is refreshed; the template's defaults (web mode, bridge, TCP 8790, the literal WebUI macro, two folders, no
    // secret variable, no Beam port) must be right before the submission; the twelve gates, Phase D without a real ntfy send and
    // Phase E's checks on Unraid 7.4.1 are planned, none done; nothing of the template work exists in the repository. Read-only;
    // nothing is run, fetched or written.
    public class UnraidMilestoneTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Plan() => Read("docs", "ai-context", "unraid-ca-plan.md");
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Gl() => PublicationTests.RecordGL();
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
                .And.Contain("A plan, not an implementation:"));
            string Router = Read("docs", "ai-context", "README.md");
            Assert.That(Router, Does.Contain("the decisions UCA-D1 to UCA-D8, the template's design, persistence, network, secrets and Beam, native image updates, installed templates, the staged testing plan (its Phases A to G), the gates, the blocker classes, the open questions; its evidence: record §GL | `unraid-ca-plan.md` |")
                .And.Contain("| The Unraid Community Applications milestone (D184, D187: the template repository `campertron-unraid`, its template, its tests on Unraid, its submission, the documentation after it) | `unraid-ca-plan.md` (complete);")
                .And.Contain("New records take the next free label: decisions D188, technical debt TD-88, open questions #68, validation records §GM, §GN and so on"));
            Assert.That(Read("docs", "ai-context", "decisions.md"), Does.Contain("| D187 | The Unraid Community Applications milestone's read-only audit accepted, its scope locked and its eight decisions taken")
                .And.Contain("[D187](history/decision-log-d181.md#d187)").And.Contain("A new decision takes the next free ID, D188").And.Not.Contain("| D188 |"));
            Assert.That(D187(), Does.StartWith("**Decision:** **The Unraid Community Applications milestone's read-only audit is accepted, its scope is locked and its eight decisions are taken")
                .And.Contain("A records decision only: it creates no repository, template or asset and tests nothing.").And.Contain("**Evidence:**").And.Contain("**Stated rationale:**"));
            string History = Read("docs", "ai-context", "history", "README.md");
            Assert.That(History, Does.Contain("| §GK | PR #235's completion (CI #547, the tested merge, merge, tree identity, post-merge CI #548, each identity in full)")
                .And.Contain("| §GL, with the text moved from `../current-state.md` on 2026-12-09 UTC at its end (each block with its bytes and SHA-256) | The Unraid Community Applications milestone's read-only audit and scope lock (D187, PR #236)")
                .And.Contain("A new record takes the next free label: §GM, §GN and so on; D188;").And.Contain("decisions D1 to D187"));
            string Records = Read("docs", "ai-context", "history", "validation", "gi_v0.6.0.md");
            Assert.That(Records, Does.Contain("\n### GK. PR #235's completion: the site's update for `v0.6.0`, merged, deployed and checked live\n")
                .And.Contain("\n### GL. The Unraid Community Applications milestone's read-only audit and scope lock (D187)\n").And.Not.Contain("\n### GM."));
            // the current state: the milestone under way with its audit, its scope locked, the next gate the repository's creation
            Assert.That(Current(), Does.Contain("**The Unraid Community Applications milestone is under way with its read-only audit** (2026-12-09, §GL; D184, D187; `unraid-ca-plan.md`)")
                .And.Contain("- **The Unraid Community Applications milestone's read-only audit and scope lock** (D187;").And.Contain("PR #236; §GL."));
            // the text §GL moved is the text it says, and the current state names §GL as its former text
            Assert.That(PublicationTests.VerifiedMovedBlocks(Gl()), Is.EqualTo(7), "§GL moved seven blocks of the current state");
            Assert.That(Regex.Matches(Current(), @"Former (text|lines): [^\n]*§GL\b", Loose).Count, Is.GreaterThanOrEqualTo(5), "each rewritten place names §GL");
        }

        [Test]
        public void TheAudit_WasReadOnly_KeepsTheServersDetailsOut_AndNeedsNoProductRelease()
        {
            string Record_ = Stated(Gl());
            Assert.That(Record_, Does.Contain("**The audit's method, boundary and redaction** [V]: read-only, on 2026-12-09")
                .And.Contain("No image or layer was pulled, no container ran, no file was written outside the session's scratch folder, and nothing was created, edited, submitted or posted anywhere.")
                .And.Contain("with no control used").And.Contain("Kept out of every record (the instruction's redaction):")
                .And.Contain("**The starting state** [V]").And.Contain("`f1ba09c1d77ef570199dbc79c632e7896dfdf947` (tree `c092f6b8606d9d12cd4e8964bdbf4783a15ab421`)")
                .And.Contain("The audit found no product defect (class C: none proven).")
                .And.Contain("A records pull request only: no product, README, site, release-note, workflow, template or icon file changes"));
            Assert.That(Part(Plan(), "Where it stands"), Does.Contain("**No product release is required**").And.Contain("unless later contained testing proves a genuine container defect")
                .And.Contain("**Not begun:** the template repository, the template, the icon assets, every test phase (A to G below), the portal's sign-in, Validate and Scan, the submission"));
            Assert.That(Part(Plan(), "The audit's conclusion"), Does.Contain("can be listed honestly without a Campertron product release").And.Contain("No product change is proven necessary")
                .And.Contain("The audit changed nothing:"));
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
        public void TheDecisions_AreTheApprovedOnes_TheRepositoryNotCreated_TheUserProvisional_AndLatest()
        {
            string Decisions = Part(Plan(), "The decisions (D187, UCA-D1 to UCA-D8)");
            // UCA-D1: the repository's owner and name, public, from the starter, its creation not done and its own approval
            Assert.That(Decisions, Does.Contain("- **UCA-D1, the repository:** owner `ShaunAnthonyHathaway`, name `campertron-unraid`: separate, public, narrow in purpose, made from the official starter. Its creation is separately approved and has not happened."));
            Assert.That(Stated(Gl()), Does.Contain("no template repository (`ShaunAnthonyHathaway/campertron-unraid` answers 404)"));
            Assert.That(Part(Plan(), "Where it stands"), Does.Contain("**The next gate:** the separate approval to create the public repository `ShaunAnthonyHathaway/campertron-unraid` from the official starter."));
            // UCA-D2: provisional until Phase B proves each of its conditions, never final or submitted before
            Match User = Regex.Match(Decisions, @"- \*\*UCA-D2, the container's user:\*\*[^\n]*\n  [^\n]*");
            Assert.That(User.Success, Is.True);
            Assert.That(User.Value, Does.Contain("`--user 99:100`").And.Contain("**Provisional until Phase B proves it**, never final before:").And.Contain("so it is not final and not submitted until proven."));
            foreach (string Condition in new[] { "web mode starts", "`/config` and `/cache` are writable", "the database's preparation works", "SQLite works", "the monitoring lock works",
                "the password and key files work", "a restart and a recreation keep a usable ownership", "nothing unexpectedly needs `/home/app` to be writable" })
            {
                Assert.That(User.Value, Does.Contain(Condition), Condition);
            }
            Assert.That(Current(), Does.Contain("`--user 99:100` stays provisional until Phase B"));
            // UCA-D3: latest, for the reasons given; the exact tags stay for a pin
            Assert.That(Decisions, Does.Contain("- **UCA-D3, the image's tag:** `ghcr.io/shaunanthonyhathaway/campertronconsole:latest`. `latest` moves only to validated stable releases (D59, ER-29); Unraid compares the installed digest with `latest`'s")
                .And.Contain("a later change of the template's `Repository` would never reach an existing installation"));
            // UCA-D4 to UCA-D8
            Assert.That(Decisions, Does.Contain("- **UCA-D4, support:** `Support` is the Campertron repository's GitHub Issues and `Project` the Campertron repository. No Unraid forum topic unless")
                .And.Contain("- **UCA-D5, Beta:** the first listing is not marked Beta.").And.Contain("- **UCA-D6, the category:** `Tools:Utilities`.")
                .And.Contain("Campertron is not affiliated with or endorsed by Recreation.gov.")
                .And.Contain("- **UCA-D8, the icon:** the source is the approved canonical drawing `assets/icon/campertron-icon.svg` (ER-41)").And.Contain("512 by 512").And.Contain("Not created by D187."));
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
            Assert.That(Current(), Does.Contain("Unraid finds a new image by comparing the installed image's digest with `latest`'s, on Check for Updates or its scheduled Docker update notification (on the audited server: Never check, observed and not changed)"));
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
                .And.Contain("Leaving Beam out means an existing installation goes on without a Beam mapping unless its user edits or reinstalls it.")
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
            Assert.That(Current(), Does.Contain("an installed container keeps its saved user template, so a later template change reaches only new installations"));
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
        public void TheTemplatesDesign_IsWebModeOnBridgeAndTcp8790_WithTheLiteralMacro_TwoFolders_AndNoSecretBeamHostOrPrivilege()
        {
            string Design = Part(Plan(), "The template's design");
            Assert.That(Design, Does.StartWith("\nInstallation-time defaults: an existing installation keeps its saved template (§Installed templates), so every value below must be proven before the submission;"));
            Assert.That(Field(Design, "`Repository`"), Is.EqualTo("`ghcr.io/shaunanthonyhathaway/campertronconsole:latest` (UCA-D3)"));
            Assert.That(Field(Design, "`Network`"), Is.EqualTo("`bridge`; no host networking"));
            Assert.That(Field(Design, "`Privileged`"), Is.EqualTo("`false`"));
            Assert.That(Field(Design, "`Shell`"), Does.StartWith("`bash`, pending Phase B"));
            Assert.That(Field(Design, "`Support`"), Is.EqualTo("`https://github.com/ShaunAnthonyHathaway/Campertron/issues` (UCA-D4)"));
            Assert.That(Field(Design, "`Project`"), Is.EqualTo("`https://github.com/ShaunAnthonyHathaway/Campertron`"));
            Assert.That(Field(Design, "`Category`"), Is.EqualTo("`Tools:Utilities` (UCA-D6); not Beta (UCA-D5)"));
            Assert.That(Field(Design, "`ExtraParams`"), Is.EqualTo("`--user 99:100` (UCA-D2, provisional)"));
            Assert.That(Field(Design, "`PostArgs`"), Does.StartWith("`--web`"));
            Assert.That(Field(Design, "Port"), Is.EqualTo("one: TCP 8790 to 8790, \"Web UI port\""));
            Assert.That(Field(Design, "Paths"), Is.EqualTo("two sibling folders, read-write: `/mnt/user/appdata/campertron/config` to `/config`, `/mnt/user/appdata/campertron/cache` to `/cache`"));
            Assert.That(Field(Design, "Variables"), Is.EqualTo("none (§Secrets)"));
            // the WebUI macro, literally, never a Markdown link; Unraid's [IP] and [PORT:n]
            Assert.That(Design, Does.Contain("The WebUI macro, literally: `http://[IP]:[PORT:8790]/`."));
            List<string> Links = Matches(Statements(), @"\]\(http://\[|\[http://\[IP\]|(?<!`)http://\[(IP\]:)?\[?PORT");
            Assert.That(Links, Is.Empty, "the macro is code, never a link:\n" + string.Join("\n", Links));
            Assert.That(Regex.IsMatch("[http://[IP]:[PORT:8790]/](http://[IP]:[PORT:8790]/)", @"\]\(http://\[|\[http://\[IP\]|(?<!`)http://\[(IP\]:)?\[?PORT", Loose), Is.True);
            Assert.That(Stated(Gl()), Does.Contain("The instruction gave the WebUI's literal as `http://[PORT:8790]/`").And.Contain("keep the accepted audit's `http://[IP]:[PORT:8790]/`"));
            Assert.That(Design, Does.Contain("no Beam port in the first template; no Docker socket; no broad host mount and no Unraid management path; no hard-coded pool path"));
            // no secret variable and no Beam port, for the reasons recorded; Beam documented, not mapped
            string Secrets = Part(Plan(), "Persistence, network, secrets and Beam");
            Assert.That(Secrets, Does.Contain("the first template has no `CAMPERTRON_EMAIL_PASSWORD`, no `CAMPERTRON_NTFY_TOKEN` and no other optional secret variable. Unraid passes an empty variable (`-e NAME=''`)")
                .And.Contain("so an empty field would shadow a password file or the web UI's saved password").And.Contain("`Mask` hides a value only on Unraid's page")
                .And.Contain("A later correction of the source template would never remove or repair such a variable in an existing installation.")
                .And.Contain("**Beam:** not in the first template, and no Beam port published by default.").And.Contain("sending needs no inbound port")
                .And.Contain("Export and Import through the browser are the reliable default").And.Contain("a later addition to the source template never adds a Beam port to an existing installation")
                .And.Contain("**Persistence and FUSE:** the default stays under `/mnt/user/appdata/campertron/`, never a direct pool path."));
            Assert.That(Regex.Matches(Design, @"CAMPERTRON_(EMAIL_PASSWORD|NTFY_TOKEN)|\b879[1-9]\b|--privileged|--net(work)?[= ]host|docker\.sock").Select(M => M.Value), Is.Empty,
                "the design maps no secret, no Beam port, no host network, no socket and no privilege");
            Assert.That(D187(), Does.Contain("web mode (`PostArgs` `--web`); bridge; TCP 8790; the WebUI macro `http://[IP]:[PORT:8790]/`; not privileged;").And.Contain("no secret variable; no Beam port; no host networking, Docker socket"));
        }

        [Test]
        public void TheGates_AreTwelve_InOrder_EachItsOwnApproval_WithPhaseDSendingNoRealNtfyAndTestingFuse()
        {
            string Gates = Part(Plan(), "The gates, in order");
            string[] Steps = Regex.Matches(Gates, @"^(\d+)\. ([^\n]*)$", RegexOptions.Multiline).Select(M => M.Groups[1].Value + ". " + M.Groups[2].Value).ToArray();
            string[] Starts =
            {
                "1. The Campertron records pull request", "2. The separate approval to create the public `campertron-unraid` repository from the official starter",
                "3. The template's implementation pull request and Phase A's static validation", "4. The separate approval of Phase B", "5. A template correction pull request, only if needed",
                "6. The separate approval of Phase C", "7. The separate approval of Phases D and E on the real Unraid server", "8. The Campertron evidence-record pull request",
                "9. The separate approval of the portal's sign-in, Validate and Scan", "10. The separate, explicit approval of the submission",
                "11. The Campertron documentation pull request after the listing", "12. A separate site pull request, only if",
            };
            Assert.That(Steps, Has.Length.EqualTo(12));
            for (int I = 0; I < 12; I++)
            {
                Assert.That(Steps[I], Does.StartWith(Starts[I]), "gate " + (I + 1));
            }
            Assert.That(Gates, Does.StartWith("\nEach is its own approval; none is merged with another."));
            // the testing plan: seven phases, none done; Phase D's real installation with no real ntfy send, FUSE tested
            string Testing = Part(Plan(), "The staged testing plan");
            Assert.That(Regex.Matches(Testing, @"^- \*\*Phase ([A-G]),", RegexOptions.Multiline).Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "A", "B", "C", "D", "E", "F", "G" }));
            Assert.That(Testing, Does.StartWith("\nPhases A to G are this milestone's own, unrelated to `v0.1.1`'s Phases A to D. Each needs its own approval; none is done.")
                .And.Contain("SQLite and the monitoring lock through the FUSE path").And.Contain("**No real ntfy send is required:** notifications are judged by automated or loopback evidence.")
                .And.Contain("the first start's setup-code flow, the sign-in to the web UI, the web UI's basic practical use, and one manual search only if a real search is needed")
                .And.Contain("- **Phase G, the submission:** only with the maintainer's explicit approval."));
            Assert.That(Part(Plan(), "Persistence, network, secrets and Beam"), Does.Contain("Phase D tests SQLite and the monitoring lock through this server's FUSE-backed appdata path.")
                .And.Contain("recommend a server-specific direct-pool path only with a warning that it does not carry to other servers; a pool's name is never made universal"));
            // the scope, and what stays out of it
            string Scope = Part(Plan(), "The milestone's scope (D187)");
            Assert.That(Scope, Does.Contain("Out of scope unless proven a genuine requirement: `v0.7.0`'s desktop-managed web hosting; `v0.8.0`'s installers; `v0.9.0`'s operational resilience;")
                .And.Contain("Beam in the first default template; PUID and PGID support in Campertron; a new notification provider; ConsoleCalendarGenerator's work; `v1.0` stabilization; the public announcement."));
            // the blocker classes, and no product defect
            string Classes = Part(Plan(), "The blocker classes");
            Assert.That(Regex.Matches(Classes, @"^- \*\*([A-F]), ", RegexOptions.Multiline).Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "A", "B", "C", "D", "E", "F" }));
            Assert.That(Classes, Does.Contain("- **C, product defects:** none proven."));
        }

        [Test]
        public void TheOpenQuestions_AreGates_NotNewDebt_AndNothingOfTheTemplateWorkExists()
        {
            string Questions = Part(Plan(), "Open questions and evidence limits");
            Assert.That(Questions, Does.StartWith("\nGates to settle, not assumptions; no technical-debt item is opened for them."));
            foreach (string Question in new[] { "Where the 2FA acknowledgement is given", "umask", "UID 99's compatibility; SQLite and the lock on FUSE", "Whether Scan accepts `--user 99:100` and `PostArgs` unchanged",
                "whether the moderators ask for a forum topic", "Whether the host-network container already holds a proposed port", "The Unraid account's own 2FA state was not checked",
                "Receiving by Beam stays untested", "the interactive console inside the container stays untested", "seen as Never check and not changed" })
            {
                Assert.That(Questions, Does.Contain(Question), Question);
            }
            Assert.That(Read("docs", "ai-context", "technical-debt.md"), Does.Contain("\n| TD-87 |").And.Not.Contain("\n| TD-88 |"), "no new technical-debt item");
            Assert.That(Read("docs", "ai-context", "open-questions.md"), Does.Contain("\n| #67 |").And.Not.Contain("\n| #68 |"), "no new open question");
            // no template, profile or icon derivative in this repository, nothing that says one exists, and the guides unchanged
            string[] Files = Directory.GetFiles(DocumentationTests.Repo(), "*", SearchOption.AllDirectories).Where(F => !Regex.IsMatch(F.Replace('\\', '/'), "/(bin|obj|node_modules|\\.git|\\.claude)/"))
                .Select(F => Path.GetRelativePath(DocumentationTests.Repo(), F).Replace('\\', '/')).ToArray();
            Assert.That(Files.Where(F => Regex.IsMatch(F, @"(^|/)(ca_profile\.xml|templates/[^/]+\.xml|images/campertron\.png|campertron\.xml)$", Loose)), Is.Empty, "no template, profile or icon derivative");
            Assert.That(Read("docs", "troubleshooting.md"), Does.Contain("There is no Unraid Community Applications template."));
            Assert.That(Read("README.md"), Does.Not.Contain("Community Applications"));
            Assert.That(File.ReadAllText(DocumentationTests.Repo("site", "index.html")), Does.Not.Contain("Unraid"));
            // nothing of the milestone's later work is called done: a phase, the template, the submission or the listing
            const string Done = @"\b(Phase [A-G]|the template( repository)?|the submission|the listing|Unraid (testing|work|milestone))\b[^.\n]{0,40}\b(is|was|has been|are|were) (complete|completed|done|passed|finished)\b";
            List<string> Completed = Matches(Statements(), Done);
            Assert.That(Completed, Is.Empty, string.Join("\n", Completed));
            Assert.That(Regex.IsMatch("Phase D is complete.", Done, Loose), Is.True);
            List<string> Exists = Matches(Statements(), @"\b(the|our|its) (template repository|template|`campertron-unraid`) (exists|was created|is published|is listed)\b|\b(was|is|has been) (submitted|listed) (to|in) (Unraid )?Community Applications\b");
            Assert.That(Exists, Is.Empty, string.Join("\n", Exists));
            Assert.That(Regex.IsMatch("The template repository was created yesterday.", @"\b(the|our|its) (template repository|template|`campertron-unraid`) (exists|was created|is published|is listed)\b", Loose), Is.True);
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
