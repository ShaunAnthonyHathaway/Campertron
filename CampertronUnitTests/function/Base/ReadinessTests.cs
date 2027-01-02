using System.Text.RegularExpressions;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.WebAccess;

namespace CampertronUnitTests.function.Base
{
    // The final readiness audit of v0.4.0 (D165): the image's description label (RL13), the curated release notes' fragment
    // (RL09) and the audit's own record, docs/ai-context/v0.4.0-readiness.md, read as files of the repository.
    // What is checked is what a reader of the audit, of the image's metadata or of the release notes would be misled by:
    // the description saying what the image no longer is or what it never does, the fragment differing from the accepted
    // draft or dropping a change a user must know, a checklist item without its state, an occurrence of TD-67 or TD-79 left
    // out, an open item closed without a word, an accepted risk dropped, an incomplete dry run called complete, a personal
    // test called passed before it was run, a signature, a publication or a site update that does not exist.
    // Read-only on the repository; nothing is run, fetched or written.
    public class ReadinessTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Audit() => Read("docs", "ai-context", "v0.4.0-readiness.md");

        // the text of a second-level section of a document, without its heading
        private static string Part(string Document, string Heading)
        {
            Match Found = Regex.Match(Document + "\n## ", "\n## " + Regex.Escape(Heading) + "\n(.*?)(?=\n## )", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, "the section \"" + Heading + "\" exists");
            return Found.Groups[1].Value;
        }

        // the third-level sections of a text: heading to body
        private static List<(string Heading, string Body)> Blocks(string Text) =>
            Regex.Matches(Text + "\n### ", @"(?<=\n|^)### ([^\n]+)\n(.*?)(?=\n### )", RegexOptions.Singleline)
                .Select(M => (M.Groups[1].Value.Trim(), M.Groups[2].Value)).ToList();

        // the value of a "- **Name:** value" line of a block
        private static List<string> Field(string Body, string Name) =>
            Regex.Matches(Body, @"^- \*\*" + Regex.Escape(Name) + @":\*\* *([^\n]*)$", RegexOptions.Multiline).Select(M => M.Groups[1].Value.Trim()).ToList();

        // the cells of the rows of a table whose first cell matches a pattern
        private static List<string[]> Rows(string Text, string FirstCell) =>
            Regex.Matches(Text, @"^\| *(" + FirstCell + @") *\|([^\n]*)\|[ \t]*$", RegexOptions.Multiline)
                .Select(M => new[] { M.Groups[1].Value.Trim() }.Concat(M.Groups[2].Value.Split('|').Select(C => C.Trim())).ToArray()).ToList();

        // ---- RL13: the image's description ----

        private const string OldDescription = "Polls recreation.gov for campsite availability and notifies you of new matches by email or ntfy (headless, outputTo: Email or Ntfy).";

        // from D165 to v0.7.1's PR 6 (D206): right for an image without Pushover, and no longer what this one does
        private const string DescriptionUntilPushover = "Polls recreation.gov for campsite availability and notifies you of new matches by email or ntfy. Without arguments it monitors unattended (outputTo: Email or Ntfy); with --web it runs the self-hosted web UI on port 8790, which you publish yourself.";

        private static string Dockerfile() => Read("CampertronConsole", "Dockerfile");

        private static string Label(string Dockerfile_, string Key)
        {
            MatchCollection Found = Regex.Matches(Dockerfile_, @"org\.opencontainers\.image\." + Regex.Escape(Key) + "=\"([^\"\n]*)\"");
            Assert.That(Found.Count, Is.EqualTo(1), "the Dockerfile sets org.opencontainers.image." + Key + " once");
            return Found[0].Groups[1].Value;
        }

        // what a reader of the image's metadata would be misled by; empty for a description that says what the image does
        private static List<string> DescriptionProblems(string Description)
        {
            var Problems = new List<string>();
            void Need(string Text, string Why) { if (!Description.Contains(Text, StringComparison.Ordinal)) { Problems.Add("does not say " + Why + " (\"" + Text + "\")"); } }
            Need("by email, ntfy, Pushover, OpenClaw or a webhook", "how it notifies");
            Need("Without arguments it monitors", "what the image does by default");
            Need("outputTo: Email, Ntfy or Notifications", "what the default mode needs");
            Need("--web", "how the web UI is started");
            Need("self-hosted web UI", "that the image runs the web UI");
            Need("port " + WebArguments.DefaultPort.ToString(System.Globalization.CultureInfo.InvariantCulture), "the web UI's port");
            Need("which you publish yourself", "that nothing is published by the image");
            if (Regex.IsMatch(Description, @"\bheadless\b|(ntfy|Pushover|OpenClaw|webhook) \(", Loose)) { Problems.Add("the stale wording (headless, outputTo in brackets)"); }
            foreach (Match Hit in Regex.Matches(Description,
                @"\bBeam\b|\bUnraid\b|Community Applications|\bfirewall\b|\brouter\b|reverse proxy|\bHTTPS\b|\bautomatic(ally)?\b|\bby itself\b|\bby default\b|\blatest\b|\b\d+\.\d+\.\d+\b|\bexposed?\b", Loose))
            {
                Problems.Add("says \"" + Hit.Value + "\"");
            }
            foreach ((string Claim, string Pattern) in DocumentationTests.FalseClaims)
            {
                if (DocumentationTests.Claims(Description, Pattern).Count > 0) { Problems.Add("claims: " + Claim); }
            }
            if (Description.Length > 300) { Problems.Add("longer than 300 characters"); }
            return Problems;
        }

        [Test]
        public void TheImagesDescription_SaysWhatTheImageDoes_AndNothingElse()
        {
            string Description = Label(Dockerfile(), "description");
            Assert.That(DescriptionProblems(Description), Is.Empty, "org.opencontainers.image.description");
            // the checks see what they must: the label as it was, the web UI left out, a claim the image does not keep
            Assert.That(DescriptionProblems(OldDescription), Is.Not.Empty, "the description of 0.3.0's image is stale");
            Assert.That(DescriptionProblems(DescriptionUntilPushover), Has.Count.EqualTo(2), "the description of the images without Pushover: how it notifies and what the default mode needs");
            Assert.That(DescriptionProblems(Description.Replace("; with --web it runs the self-hosted web UI on port 8790, which you publish yourself", "")), Is.Not.Empty);
            Assert.That(DescriptionProblems(Description + " Beam's port is exposed automatically."), Is.Not.Empty);
            Assert.That(DescriptionProblems(Description + " Available in Unraid Community Applications."), Is.Not.Empty);
            // the description is this label and no other: the title would not pass as one
            Assert.That(Label(Dockerfile(), "title"), Is.EqualTo("Campertron console"));
            Assert.That(DescriptionProblems(Label(Dockerfile(), "title")), Is.Not.Empty);
        }

        [Test]
        public void TheImagesDescription_AgreesWithTheDockerfile_TheGuideAndTheReadme()
        {
            string File_ = Dockerfile();
            string Port = WebArguments.DefaultPort.ToString(System.Globalization.CultureInfo.InvariantCulture);
            List<string> Instructions = File_.Split('\n').Select(L => L.Trim()).Where(L => L.Length > 0 && !L.StartsWith('#')).ToList();
            // since v0.6.1 (D188, record §GO) the image names a container's Beam receive port too; an EXPOSE publishes neither
            string BeamPort = CampertronLibrary.function.Transfer.Beam.Network.BeamNetwork.ContainerPort.ToString(System.Globalization.CultureInfo.InvariantCulture);
            Assert.That(Instructions.Where(L => L.StartsWith("EXPOSE", StringComparison.Ordinal)), Is.EqualTo(new[] { "EXPOSE " + Port, "EXPOSE " + BeamPort }), "the web UI's port and a container's Beam receive port, and no other");
            Assert.That(Instructions.Where(L => L.StartsWith("ENTRYPOINT", StringComparison.Ordinal)), Is.EqualTo(new[] { "ENTRYPOINT [\"dotnet\", \"CampertronConsole.dll\"]" }));
            Assert.That(Instructions.Where(L => L.StartsWith("USER", StringComparison.Ordinal)), Is.EqualTo(new[] { "USER app" }));
            Assert.That(Instructions.Where(L => Regex.IsMatch(L, @"^(CMD|VOLUME|HEALTHCHECK|ENV|STOPSIGNAL|ONBUILD|SHELL)\b")), Is.Empty, "no command, volume, health check or environment of the image's own");
            Assert.That(Instructions.Where(L => L.StartsWith("FROM", StringComparison.Ordinal)), Is.EqualTo(new[]
            {
                "FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS base", "FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:11.0 AS build", "FROM build AS publish", "FROM base AS final",
            }));
            Assert.That(Regex.Matches(File_, @"org\.opencontainers\.image\.[a-z]+=").Select(M => M.Value), Is.EqualTo(new[]
            {
                "org.opencontainers.image.title=", "org.opencontainers.image.description=", "org.opencontainers.image.source=",
                "org.opencontainers.image.licenses=", "org.opencontainers.image.version=", "org.opencontainers.image.revision=",
            }), "the description is the only label this audit changed");

            string Guide = Read("docs", "docker.md");
            Assert.That(Guide, Does.Contain("- **Without arguments** it monitors").And.Contain("- **With `--web`** it runs the [web UI]"));
            Assert.That(Guide, Does.Contain("| " + Port + " | the web UI, with `--web` | no: you publish it (`--publish`) |"));
            Assert.That(Guide, Does.Contain("| " + BeamPort + " | a Beam receiver, only while one is on | no: you publish it deliberately |").And.Contain("The image names both ports, which publishes neither.")
                .And.Contain("Campertron publishes no port by itself and changes no firewall, router or container."));
            //since D166 the guide and the README name --monitor first, the explicit unattended start; the start without arguments
            //still monitors, as the description says (since D168 without the aside on earlier versions)
            Assert.That(Guide, Does.Contain("- **With `--monitor`** it monitors"));
            Assert.That(Read("README.md"), Does.Contain("With `--monitor` the container monitors (without an argument it does too); with `--web` it runs the web UI"));
        }

        // ---- RL09: the curated fragment ----

        private static string Fragment()
        {
            Assert.That(File.Exists(DocumentationTests.Repo(".github", "release-notes", "v0.4.0.md")), Is.True, "the curated notes of 0.4.0 are .github/release-notes/v0.4.0.md");
            return Read(".github", "release-notes", "v0.4.0.md");
        }

        [Test]
        public void TheCuratedFragment_IsTheAcceptedDraftsText()
        {
            Assert.That(Fragment(), Is.EqualTo(DocumentationTests.NotesFragment() + "\n"), "the fragment is the draft's text between its two marker lines, and a line end");
            Assert.That(Read("docs", "ai-context", "v0.4.0-release-notes-draft.md"), Does.Contain("`.github/release-notes/v0.4.0.md`"), "the draft says where its text went");
        }

        [Test]
        public void TheCuratedFragment_SaysTheChanges_TheCompatibility_AndTheLimitations()
        {
            string Text = Fragment();
            (string Needed, string Why)[] Parts =
            {
                ("## What's new in 0.4.0", "the heading the release workflow requires"),
                ("### Consecutive stays may now change campsites", "the moving stay"),
                ("\"" + StayWording.MayChange + "\"", "the moving stay's own sentence"),
                ("**" + StayWording.OneCampsite + "** (`stayAtOneCampsite: true`)", "the option for a stay at one campsite"),
                ("### A new search starts blank", "the blank New search"),
                ("It now writes a blank search: not enabled, with no name, no campground and no number of people.", "what a new search is"),
                ("`CampertronConsole --interactive`", "the interactive console"),
                ("**A Monitoring tab.**", "the desktop app's Monitoring"),
                ("### Export and Import", "Export and Import"),
                ("### Beam", "Beam"),
                ("A search of two or more consecutive nights now also finds stays that require changing campsites", "the change of existing search files"),
                ("A search file that has `stayAtOneCampsite` can't be read by 0.3.0.", "the one file-format warning (D168)"),
                ("## Known limitations", "the limitations"),
                ("Beam was tested between a Linux computer and a Windows computer, in both directions", "Beam between two computers (D168)"),
                ("**Beam between two computers was tested only between Linux and Windows:** not on macOS", "Beam's untested platforms and networks"),
                ("The receiving computer's firewall must allow inbound connections on the port the receiver shows, normally 8791", "the receiving computer's firewall"),
                ("the web UI speaks plain HTTP", "the web UI's plain HTTP"),
                ("aren't code-signed", "the unsigned programs"),
                ("There is no Unraid Community Applications template.", "no Unraid template"),
                (DocumentationTests.LinuxArmSentence, "the maintainer's sentence on linux-arm"),
            };
            foreach ((string Needed, string Why) in Parts)
            {
                Assert.That(Text, Does.Contain(Needed), "the fragment says " + Why);
            }
            // since D168 (the pre-1.0 documentation rule) no upgrade steps and no way back
            foreach (string Gone in new[] { "## Upgrading from 0.3.0", "## Going back to 0.3.0", "## Upgrading from an earlier version", "Beam on a real network is untested", "on one computer only" })
            {
                Assert.That(Text, Does.Not.Contain(Gone), "the fragment no longer says " + Gone);
            }
        }

        // a publication, an availability or a passed candidate test said before it exists; an internal name
        private static readonly (string Claim, string Pattern)[] EarlyClaims =
        {
            ("a publication", @"\b(is|are|was|were|has been|have been) (now |already |just )?(published|released)\b|\bnow (available|live|out)\b|\bavailable (now|today|for download)\b|\bis the latest (release|version)\b|\bmarked Latest\b"),
            ("a passed candidate or personal test", @"\bcandidate\b|\bpersonal(ly)? test|\btested (it )?personally\b|\bthe maintainer (has )?(tested|checked|verified|approved)\b"),
            ("a signature", @"\b(are|is) (code-)?signed\b|\bnotarized by\b|\bsigned with\b"),
            ("an updated website", @"\bcampertron\.com\b|\bthe (web)?site (was|is|has been) updated\b"),
        };

        private static readonly Regex InternalNames = new Regex(
            @"\bD\d{2,3}\b|\bTD-\d+\b|\bER-\d+\b|\bSF-\d+\b|\bPA\d{2}\b|\bPR ?#?\d+\b|#\d{2,}|§|\b[Pp]hase \d|\bPT[123]\b|\bCI #|\bdry run\b|run-contained|NoLiveNetwork|\bnegative control|\bwatchdog|\bCopilot\b|\bClaude\b",
            RegexOptions.CultureInvariant);

        [Test]
        public void TheCuratedFragment_ClaimsNothingThatIsNotSo_AndNamesNothingInternal()
        {
            string Text = Fragment();
            foreach ((string Claim, string Pattern) in DocumentationTests.FalseClaims.Concat(EarlyClaims))
            {
                Assert.That(DocumentationTests.Claims(Text, Pattern), Is.Empty, "the fragment claims: " + Claim);
            }
            Assert.That(InternalNames.Matches(Text).Select(M => M.Value), Is.Empty, "no phase, decision, pull request or harness is named to a user");
            // the checks see a false claim when one is made
            (string Sentence, string Claim)[] Tampered =
            {
                ("Beam finds receivers on your network.", "Beam finds receivers"),
                ("The sender applies the settings at the receiver.", "a sender applies"),
                ("The Linux ARM build is tested natively on real hardware.", "linux-arm on native hardware"),
                ("The Linux ARM build was tested on native ARM hardware.", "linux-arm on native hardware"),
                ("Version 0.4.0 is now available for download.", "a publication"),
                ("Campertron is in Unraid's Community Applications.", "an Unraid Community Applications template"),
                ("The maintainer tested the candidate personally.", "a passed candidate or personal test"),
            };
            foreach ((string Sentence, string Claim) in Tampered)
            {
                string Pattern = DocumentationTests.FalseClaims.Concat(EarlyClaims).First(C => C.Claim == Claim).Pattern;
                Assert.That(DocumentationTests.Claims(Text + "\n" + Sentence + "\n", Pattern), Is.Not.Empty, "seen: " + Sentence);
            }
        }

        // ---- the audit's record ----

        private static readonly string[] States = { "passed", "failed", "blocked", "pending personal test" };
        private static readonly string[] ItemFields = { "Requirement", "Evidence", "Source commit", "Test or workflow evidence", "Human evidence", "State", "Residual limitation", "Candidate impact" };

        [Test]
        public void TheAudit_JudgesEveryChecklistItem_WithItsEvidenceAndOneState()
        {
            string Plan = Read("docs", "ai-context", "v0.4.0-candidate-testing.md");
            List<string> Items = Regex.Matches(Plan, @"^\| (RL\d{2}) \|", RegexOptions.Multiline).Select(M => M.Groups[1].Value).ToList();
            Assert.That(Items, Is.EqualTo(Enumerable.Range(1, 19).Select(N => "RL" + N.ToString("00", System.Globalization.CultureInfo.InvariantCulture))), "the plan's checklist");

            string Checklist = Part(Audit(), "The checklist: RL01 to RL19");
            List<string[]> Summary = Rows(Checklist, @"RL\d{2}");
            Assert.That(Summary.Select(R => R[0]), Is.EqualTo(Items), "one row for each item, in order, none twice");
            List<(string Heading, string Body)> Details = Blocks(Checklist);
            Assert.That(Details.Select(B => B.Heading.Split(':')[0]), Is.EqualTo(Items), "one judgement for each item, in order, none twice");
            foreach ((string[] Row, (string Heading, string Body)) in Summary.Zip(Details))
            {
                foreach (string Name in ItemFields)
                {
                    List<string> Value = Field(Body, Name);
                    Assert.That(Value, Has.Count.EqualTo(1), Row[0] + " has one " + Name);
                    Assert.That(Value[0], Has.Length.GreaterThan(3), Row[0] + "'s " + Name + " says something");
                }
                string State = Field(Body, "State")[0];
                Assert.That(States.Any(S => State == S || State.StartsWith(S + ":", StringComparison.Ordinal) || State.StartsWith(S + " (", StringComparison.Ordinal)), Is.True,
                    Row[0] + "'s state is one of passed, failed, blocked, pending personal test: " + State);
                Assert.That(State, Does.StartWith(Row[2]), Row[0] + ": the table's state is the judgement's");
                Assert.That(States, Does.Contain(Row[2]), Row[0] + "'s state in the table");
            }
            string StateOf(string Item) => Summary.Single(R => R[0] == Item)[2];
            Assert.That(StateOf("RL08"), Is.EqualTo("pending personal test"), "no candidate exists, so no personal test was run");
            Assert.That(StateOf("RL11"), Is.EqualTo("blocked"), "the publication-time edits wait for the publication");
            Assert.That(StateOf("RL12"), Is.EqualTo("blocked"), "the site is updated only after the publication, with its own approval");
            Assert.That(Summary.Select(R => R[2]), Has.None.EqualTo("failed"), "an item that failed is a blocker and is not recorded as ready");
        }

        [Test]
        public void TheAudit_SeparatesWhatIsReadyFromWhatIsNotAuthorized()
        {
            string Kinds = Part(Audit(), "What this audit establishes");
            (string Kind, string State)[] Expected =
            {
                ("Repository readiness", "established"),
                ("Candidate creation authorization", "not given"),
                ("Candidate artifact validation", "not started"),
                ("The maintainer's personal candidate testing", "pending personal test"),
                ("Tag authorization", "not given"),
                ("Publication authorization", "not given"),
            };
            List<string[]> Table = Rows(Kinds, @"[A-Z][^|]*");
            foreach ((string Kind, string State) in Expected)
            {
                string[]? Row = Table.SingleOrDefault(R => R[0] == Kind);
                Assert.That(Row, Is.Not.Null, "the audit says where this stands: " + Kind);
                Assert.That(Row![1], Does.StartWith(State), Kind);
            }
        }

        private static readonly string[] OccurrenceFields =
        {
            "Test", "Original symptom", "Date and phase", "Product or tests involved", "Reproduction", "Root cause", "Correction", "Tests only or product",
            "Deterministic guard", "Negative control", "Later stability evidence", "CI and Release evidence", "Recurred",
        };

        [Test]
        public void TheAudit_AccountsForEveryOccurrenceOfTheIntermittentTimingSymptoms()
        {
            string Disposition = Part(Audit(), "TD-67: the final disposition");
            List<(string Heading, string Body)> Occurrences = Blocks(Disposition).Where(B => B.Heading.StartsWith("Occurrence ", StringComparison.Ordinal)).ToList();
            // the six of the item's record, by the run that showed each
            string[] Runs = { "Release dry run #133", "CI #374", "CI #379", "CI #381", "CI #459", "§EX" };
            Assert.That(Occurrences.Select(O => O.Heading.Split(':')[0]), Is.EqualTo(Enumerable.Range(1, 6).Select(N => "Occurrence " + N)), "six occurrences, in order, none twice");
            foreach (((string Heading, string Body), string Run) in Occurrences.Zip(Runs))
            {
                Assert.That(Heading, Does.Contain(Run), "the occurrence of " + Run);
                foreach (string Name in OccurrenceFields)
                {
                    List<string> Value = Field(Body, Name);
                    Assert.That(Value, Has.Count.EqualTo(1), Heading + " has one " + Name);
                    Assert.That(Value[0], Has.Length.GreaterThan(1), Heading + "'s " + Name + " says something");
                }
            }
            // the same six in the item's own record, wherever it is kept
            string Debt = Read("docs", "ai-context", "technical-debt.md") + Read("docs", "ai-context", "history", "technical-debt.md");
            foreach (string Run in Runs)
            {
                Assert.That(Debt, Does.Contain(Run.Replace("§EX", "§EX, D155's stress runs")), "TD-67's record names " + Run);
            }
            Assert.That(Field(Disposition, "Classification"), Has.Count.EqualTo(1));
            Assert.That(Field(Disposition, "Disposition"), Has.Count.EqualTo(1));
            Assert.That(Field(Disposition, "Stop rule"), Has.Count.EqualTo(1));
        }

        [Test]
        public void TheAudit_KeepsTheContainmentsOccurrences_AndItsStopRule()
        {
            string Disposition = Part(Audit(), "TD-79: the final disposition");
            List<(string Heading, string Body)> Occurrences = Blocks(Disposition).Where(B => B.Heading.StartsWith("Occurrence ", StringComparison.Ordinal)).ToList();
            Assert.That(Occurrences, Has.Count.GreaterThanOrEqualTo(2), "phase 25's occurrence and the audit's reproduction");
            Assert.That(Occurrences[0].Heading, Does.Contain("phase 25"));
            foreach ((string Heading, string Body) in Occurrences)
            {
                foreach (string Name in new[] { "Command", "Symptom", "Process", "Parent", "Namespace", "Lifetime", "Traffic", "Evidence" })
                {
                    Assert.That(Field(Body, Name), Has.Count.EqualTo(1), Heading + " has one " + Name);
                }
            }
            string Rule = Field(Disposition, "Stop rule").Single();
            Assert.That(Rule, Does.Contain("required CI").And.Contain("candidate validation").And.Contain("stops progress"));
            Assert.That(Rule, Does.Contain("no unchanged rerun").And.Contain("evidence is kept").And.Contain("classified before"));
            Assert.That(Field(Disposition, "Disposition").Single(), Does.Match(@"^(open|closed)\b"));
            // the check itself is as it was: a process left running still ends the script with 3
            string Script = Read(".github", "test-network", "run-contained.sh");
            Assert.That(Script, Does.Contain("left-processes.txt").And.Contain("exited-unreaped.txt"));
            Assert.That(Regex.IsMatch(Script, @"\bsleep\b[^\n]*\n[^\n]*left-processes"), Is.False, "the check waits for no process");
        }

        // the items the audit must keep open: each open in its own index and in the audit
        [Test]
        public void TheOpenItems_AreOpenInTheirIndexes_AndInTheAudit()
        {
            string Open = Part(Audit(), "Open items");
            string Debt = Read("docs", "ai-context", "technical-debt.md");
            string Questions = Read("docs", "ai-context", "open-questions.md");
            foreach (string Item in new[] { "TD-49", "TD-54", "TD-59", "TD-77", "TD-78" })
            {
                string[] Index = Rows(Debt, Regex.Escape(Item)).Single();
                // TD-59 was open at the audit and for v0.4.0; v0.5.0's PR 2 resolved it afterwards (D172), and the audit keeps its row;
                // so was TD-78, which v0.6.0's PR 3 resolved (D182, §GC)
                Assert.That(Index[3], Does.StartWith(Item == "TD-59" || Item == "TD-78" ? "resolved" : "open"), Item + " in the technical debt's index: open, or resolved after the audit");
                string[] Row = Rows(Open, Regex.Escape(Item)).Single();
                Assert.That(Row[1], Does.StartWith("open"), Item + " is open in the audit");
                Assert.That(Row[2], Does.StartWith("no"), Item + " blocks nothing");
            }
            string[] Question = Rows(Questions, "#?66").Single();
            Assert.That(string.Join(" | ", Question), Does.Match(@"\|\s*\**open\b"), "#66 is open in the open questions' index");
            string[] Sixty = Rows(Open, "#66").Single();
            Assert.That(Sixty[1], Does.StartWith("open"));
            Assert.That(Sixty[2], Does.StartWith("no"));
        }

        [Test]
        public void TheAcceptedResidualRisks_AreAllNamedInTheAudit()
        {
            string Security = Read("docs", "ai-context", "v0.4.0-security-disposition.md");
            string Open = Part(Audit(), "Open items");
            var Kept = new List<string>();
            foreach (Match Finding in Regex.Matches(Security + "\n## ", @"\n### (SF-\d{2}) [^\n]*\n(.*?)(?=\n### |\n## )", RegexOptions.Singleline))
            {
                Match Status = Regex.Match(Finding.Groups[2].Value, @"\*\*Final status:\*\* ([^.\n]*)");
                Assert.That(Status.Success, Is.True, Finding.Groups[1].Value + " has a final status");
                if (Regex.IsMatch(Status.Groups[1].Value, @"^(accepted|open)\b"))
                {
                    Kept.Add(Finding.Groups[1].Value);
                }
            }
            Assert.That(Kept, Has.Count.EqualTo(16), "the findings that are open or accepted (SF-04 to SF-07, SF-09 to SF-17, SF-22 to SF-24; SF-08 closed with TD-67)");
            foreach (string Finding in Kept)
            {
                Assert.That(Regex.IsMatch(Open, @"\b" + Regex.Escape(Finding) + @"\b"), Is.True, "the audit keeps " + Finding);
            }
            // the subjects the audit was asked to keep, each a row with its status and where a user reads it
            foreach (string Subject in new[]
            {
                "The release workflow's verify job outside the containment", "Uneven native UI evidence", "A copied value stays on the clipboard", "Secrets held as text in memory",
                "The web UI speaks HTTP only", "Beam on a local network", "An interrupted import",
            })
            {
                string[] Row = Rows(Open, Regex.Escape(Subject) + @"[^|]*").Single();
                Assert.That(Row[1], Does.Match(@"^(accepted|open)\b"), Subject);
                Assert.That(Row[2], Does.StartWith("no"), Subject + " blocks nothing");
                Assert.That(Row[3], Has.Length.GreaterThan(3), Subject + ": where a user reads it, or why not");
            }
        }

        [Test]
        public void TheAudit_CallsADryRunCompleteOnlyWhenEveryJobRan()
        {
            string Runs = Part(Audit(), "Release dry runs");
            (string Run, string State)[] Expected =
            {
                ("#186", "incomplete"), ("#188", "incomplete"), ("#189", "incomplete"), ("#195", "incomplete"), ("#197", "incomplete"), ("#202", "complete"),
            };
            foreach ((string Run, string State) in Expected)
            {
                string[] Row = Rows(Runs, Regex.Escape(Run)).Single();
                Assert.That(Row[3], Does.StartWith(State), "Release dry run " + Run);
            }
            string[] Latest = Rows(Runs, "#202").Single();
            Assert.That(Latest[2], Does.Contain("28 passed").And.Contain("2 skipped"), "the 28 executable jobs and the two publication jobs a dry run skips");
            string[] Candidate = Rows(Runs, @"the candidate's[^|]*").Single();
            Assert.That(Candidate[3], Does.StartWith("not run"), "the candidate's own dry run is the candidate's creation, which is not authorized");
        }

        [Test]
        public void TheAudit_ClaimsNoCandidate_NoRelease_NoSignature_AndNoSiteUpdate()
        {
            // the audit's own judgement of 88fa182; its section "After the audit" records what happened later (candidate #204's
            // rejection, D166, since D168 candidate #208's accepted personal tests and since record §FM the publication) and is read
            // below on its own
            string Whole = Audit();
            Match After = Regex.Match(Whole, @"\n## After the audit[^\n]*\n(.*?)(?=\n## )", RegexOptions.Singleline);
            Assert.That(After.Success, Is.True, "the audit has its section after the audit");
            string Text = Whole.Remove(After.Index, After.Length);
            Assert.That(After.Groups[1].Value, Does.Contain("Candidate #208").And.Contain("§FL").And.Contain("accepted"), "the later section records candidate #208's personal tests");
            // since record §FM the later section records the publication, by its run and its release, and RL12's disposition (since §FN D170's)
            Assert.That(After.Groups[1].Value, Does.Contain("Release run #210").And.Contain("470360623").And.Contain("§FM").And.Contain("RL12"),
                "the later section records the publication");
            (string Claim, string Pattern)[] NotSo =
            {
                ("0.4.0 is released or Latest", @"(v?0\.4\.0`?)[^.\n]*\b(is|was|has been) (now |already )?(published|released|tagged|Latest|the latest|available)\b|\bLatest (is|:) `?v?0\.4\.0"),
                ("a candidate exists or was tested", @"\bthe candidate (was|has been|is) (created|built|tested|approved|validated)\b|\bpersonal tests? (passed|are complete|were completed|is complete)\b|\bCT\d{2}[^.\n]*\bpassed\b"),
                ("an artifact is signed", @"\b(is|are|was|were) (code-)?signed\b|\b(is|are|was|were) notarized\b|\bsignature (is|was) (valid|verified)\b"),
                ("the site is updated", @"\b(site|website|campertron\.com)\b[^.\n]*\b(was|is|has been) (updated|deployed|published)\b[^.\n]*0\.4\.0|\b(site|website|campertron\.com)\b[^.\n]*\b(describes|shows|announces) (version |`?v?)0\.4\.0"),
                ("something was dispatched, rerun, tagged or published by the audit", @"\bthis audit (dispatched|reran|tagged|released|published|deployed|announced)\b"),
            };
            foreach ((string Claim, string Pattern) in NotSo)
            {
                Assert.That(DocumentationTests.Claims(Text, Pattern), Is.Empty, "the audit claims: " + Claim);
            }
            // after the audit too: nothing is signed, and the site is not updated by the publication
            foreach (int Claim in new[] { 2, 3 })
            {
                Assert.That(DocumentationTests.Claims(After.Groups[1].Value, NotSo[Claim].Pattern), Is.Empty, "the later section claims: " + NotSo[Claim].Claim);
            }
            string State = Part(Text, "The release state");
            Assert.That(State, Does.Contain("`v0.3.0` is the latest release").And.Contain("No `v0.4.0` tag, release, image or candidate exists."));
            Assert.That(State, Does.Contain("No artifact is signed").And.Contain("The site still describes `0.3.0`"));
            // the checks see each claim when it is made
            (string Sentence, int Claim)[] Tampered =
            {
                ("`v0.4.0` is Latest.", 0), ("The personal tests passed.", 1), ("The archives are signed.", 2), ("The site was updated for 0.4.0.", 3),
            };
            foreach ((string Sentence, int Claim) in Tampered)
            {
                Assert.That(DocumentationTests.Claims(Sentence, NotSo[Claim].Pattern), Is.Not.Empty, "seen: " + Sentence);
            }
            // and the current state agrees: since the publication (record §FM) v0.4.0 was Latest, and since v0.5.0's (record §FY)
            // it is published, immutable and no longer Latest; since v0.6.0's (record §GG) the current state names v0.6.0 Latest and
            // v0.5.0's release, and v0.4.0's row stays in the release index
            string Current = Read("docs", "ai-context", "current-state.md");
            // (since v0.6.1's, record §HB, v0.6.1 is Latest and v0.6.0's release is named; the section as it was is in §HB)
            // (since v0.7.0's, record §HQ, v0.7.0 is Latest and v0.6.1's release is named; the section as it was is in §HQ)
            // (since v0.7.1's, record §IJ, v0.7.1 is Latest and v0.7.0's release is named; the section as it was is in §IJ)
            Assert.That(Current, Does.Contain("- **`v0.7.1`, Latest and immutable:**").And.Contain("`v0.7.0` is release 483757107").And.Not.Contain("`v0.4.0`, Latest").And.Not.Contain("`v0.5.0`, Latest").And.Not.Contain("`v0.6.0`, Latest").And.Not.Contain("`v0.6.1`, Latest").And.Not.Contain("`v0.7.0`, Latest"));
            Assert.That(PublicationTests.MovedIJ("Latest release: `v0.7.0`"), Does.Contain("- **`v0.7.0`, Latest and immutable:**").And.Contain("`v0.6.1` is release 479468453"));
            Assert.That(PublicationTests.MovedHQ("Latest release: `v0.6.1`"), Does.Contain("- **`v0.6.1`, Latest and immutable:**").And.Contain("`v0.6.0` is release 474459389"));
            Assert.That(PublicationTests.MovedHB("Latest release"), Does.Contain("- **`v0.6.0`, Latest and immutable:**").And.Contain("`v0.5.0` is release 471572897"));
            Assert.That(Read("docs", "ai-context", "history", "README.md"), Does.Contain("| `v0.4.0` | 2026-12-05 13:48:58 | `e10f7a4a` → `5b501fe` | 47525616394 | 470360623 | §FM |"));
        }

        [Test]
        public void TheArtifactMatrix_HasEveryTargetOfTheReleaseWorkflow()
        {
            string Workflow = Read(".github", "workflows", "release.yml");
            string[] Targets = Regex.Match(Workflow, @"\n\s+rid: \[([^\]]+)\]").Groups[1].Value.Split(',').Select(R => R.Trim()).ToArray();
            Assert.That(Targets, Is.EquivalentTo(new[] { "linux-arm", "linux-arm64", "linux-x64", "osx-arm64", "osx-x64", "win-arm64", "win-x64", "win-x86" }), "the workflow's targets");
            string Matrix = Part(Audit(), "Platform and artifact matrix");
            List<string[]> Table = Rows(Matrix, @"`[a-z0-9/-]+`");
            foreach (string Target in Targets)
            {
                foreach (string Program in new[] { "console", "gui" })
                {
                    string Extension = Target.StartsWith("win-", StringComparison.Ordinal) ? "zip" : "tar.gz";
                    string[]? Row = Table.SingleOrDefault(R => R[0] == "`" + Target + "`" && Regex.IsMatch(R[1], "^`campertron-" + Program + @"-[0-9A-Za-z.]+(-[0-9A-Za-z.]+)?-" + Regex.Escape(Target) + @"\." + Regex.Escape(Extension) + "`$"));
                    Assert.That(Row, Is.Not.Null, "a row for " + Program + " " + Target);
                    string Line = string.Join(" | ", Row!);
                    Assert.That(Regex.IsMatch(Line, @"`[0-9a-f]{64}`"), Is.True, Program + " " + Target + ": its SHA-256");
                    Assert.That(Regex.IsMatch(Line, @"\| \d{2},\d{3},\d{3} \|"), Is.True, Program + " " + Target + ": its size");
                    Assert.That(Line, Does.Contain("unsigned"), Program + " " + Target + ": its signature status");
                    if (Program == "console")
                    {
                        Assert.That(Line, Does.Contain("transfer self-test passed").And.Contain("Beam self-test passed"), "console " + Target + ": the two self-tests");
                    }
                    else
                    {
                        Assert.That(Line, Does.Contain(Target == "linux-arm" ? "not started under emulation" : "GUI smoke test passed"), "gui " + Target + ": its smoke test, or that it was not started");
                    }
                    Assert.That(Line, Does.Contain(Target == "linux-arm" ? "emulated" : Target == "win-x86" ? "64-bit Windows" : "native"), Program + " " + Target + ": how it was run");
                }
            }
            Assert.That(Table.Count(R => Regex.IsMatch(R[1], "^`campertron-")), Is.EqualTo(16), "sixteen archives, no other");
            foreach (string Platform in new[] { "linux/amd64", "linux/arm64" })
            {
                string[]? Row = Table.SingleOrDefault(R => R[0] == "`" + Platform + "`");
                Assert.That(Row, Is.Not.Null, "a row for the image " + Platform);
                string Line = string.Join(" | ", Row!);
                Assert.That(Regex.IsMatch(Line, @"`sha256:[0-9a-f]{64}`"), Is.True);
                Assert.That(Line, Does.Contain("unsigned").And.Contain("transfer self-test passed").And.Contain("Beam self-test passed"));
            }
            Assert.That(Matrix, Does.Contain(DocumentationTests.LinuxArmSentence));
            Assert.That(DocumentationTests.Claims(Matrix, @"(\blinux-arm\b(?!64)|\b32-bit ARM\b).*\b((started|run|runs|tested) natively|on (real|native)( [\w-]+){0,2} hardware)\b"), Is.Empty);
        }

        [Test]
        public void TheSixSaveErrorSentences_AreTheProducts_AndTheGuides()
        {
            string Review = Part(Audit(), "The six save-error sentences");
            string Guide = Read("docs", "troubleshooting.md");
            SettingsFileError.Kind[] Kinds = Enum.GetValues<SettingsFileError.Kind>();
            Assert.That(Kinds, Has.Length.EqualTo(6));
            foreach (SettingsFileError.Kind Kind in Kinds)
            {
                string Sentence = SettingsFileError.Words(Kind, "General.yaml");
                Assert.That(Review, Does.Contain("\"" + Sentence + "\""), "the audit presents the sentence of " + Kind + " exactly");
                // the guide writes the file's name as a placeholder, with a capital where it starts the sentence
                string InGuide = SettingsFileError.Words(Kind, "*the file*");
                InGuide = InGuide.StartsWith("*the file*", StringComparison.Ordinal) ? "*The file*" + InGuide.Substring("*the file*".Length) : InGuide;
                Assert.That(Guide, Does.Contain("\"" + InGuide + "\""), "the troubleshooting guide has the sentence of " + Kind);
            }
            Assert.That(Rows(Review, @"[A-Z][A-Za-z]+").Count(R => Kinds.Any(K => K.ToString() == R[0])), Is.EqualTo(6), "one row for each kind");
            Assert.That(Review, Does.Contain("The maintainer's reading of the six sentences is pending"));
        }

        [Test]
        public void TheStayWording_IsTheProducts_InTheAudit_TheGuides_TheExamplesAndTheNotes()
        {
            string Review = Part(Audit(), "The stay wording");
            foreach (string Words in new[]
            {
                StayWording.OneCampsite, StayWording.OneCampsiteHint, StayWording.ConsecutiveNightsHint, StayWording.MayChange, StayWording.NoStay, StayWording.NightsNotChecked,
                StayWording.NoneEveryNight, StayWording.OneCampsiteFact, StayWording.MayChangeFact,
            })
            {
                Assert.That(Review, Does.Contain(Words), "the audit presents the product's words exactly");
            }
            string[] Readers =
            {
                Read("README.md"), Read("docs", "searches.md"), Read("docs", "troubleshooting.md"), Fragment(), Read("examples", "searches", "README.md"),
            };
            foreach (string Document in Readers)
            {
                Assert.That(Document, Does.Contain(StayWording.OneCampsite).Or.Contain("stayAtOneCampsite"), "the option by its name");
                Assert.That(Document, Does.Contain(StayWording.MayChange).Or.Contain("May require changing campsites between nights").Or.Contain("changing campsites"), "the moving stay in the product's words");
                Assert.That(Regex.Matches(Document, @"\bsame campsite\b|\bswitch(ing)? campsites\b|\bmov(e|ing) between campsites\b|\bhop(ping)?\b", Loose).Select(M => M.Value), Is.Empty,
                    "no other words for it");
            }
        }

        [Test]
        public void TheDocumentationReview_HasItsEightReaders_AndLeavesThePersonalReadingPending()
        {
            string Review = Part(Audit(), "The documentation, read as eight readers");
            foreach (string Reader in new[] { "A new user", "A 0.3.0 user upgrading", "A Linux user", "A Windows user", "A macOS user", "A Docker user", "A web UI user", "A console user" })
            {
                Assert.That(Rows(Review, Regex.Escape(Reader)), Has.Count.EqualTo(1), "the reading as " + Reader);
            }
            Assert.That(Review, Does.Contain("The maintainer's personal reading is pending"));
        }

        [Test]
        public void TheNegativeControls_HaveUniqueIdentifiers_AndTheirOutcomesAddUp()
        {
            string Controls = Part(Audit(), "Negative controls");
            List<string[]> Table = Rows(Controls, @"RD\d{2}");
            Assert.That(Table, Has.Count.GreaterThanOrEqualTo(32));
            Assert.That(Table.Select(R => R[0]), Is.EqualTo(Enumerable.Range(1, Table.Count).Select(N => "RD" + N.ToString("00", System.Globalization.CultureInfo.InvariantCulture))),
                "the identifiers run from RD01 without a gap, none twice");
            string[] Outcomes = { "detected", "not detected", "not applicable", "harness failure" };
            foreach (string[] Row in Table)
            {
                Assert.That(Outcomes.Any(O => Row[^1] == O || Row[^1].StartsWith(O + " (", StringComparison.Ordinal) || Row[^1].StartsWith(O + ";", StringComparison.Ordinal)), Is.True, Row[0] + "'s outcome: " + Row[^1]);
            }
            int Count(string Outcome) => Table.Count(R => R[^1] == Outcome || R[^1].StartsWith(Outcome + " (", StringComparison.Ordinal) || R[^1].StartsWith(Outcome + ";", StringComparison.Ordinal));
            string Total = "By control at its final attempt: " + Count("detected") + " detected, " + Count("not detected") + " not detected, " + Count("not applicable") + " not applicable, "
                + Count("harness failure") + " harness failures.";
            Assert.That(Controls, Does.Contain(Total), "the totals are the rows'");
            // the prefix was free: no earlier record uses it
            foreach (string Earlier in Directory.GetFiles(DocumentationTests.Repo("docs", "ai-context", "history"), "*.md", SearchOption.AllDirectories))
            {
                string Record = File.ReadAllText(Earlier);
                // this audit's own records begin at §FI in the validation file and at D165 in the decision log
                int Before = Record.IndexOf("\n### FI. ", StringComparison.Ordinal);
                if (Before < 0) Before = Record.IndexOf("\n### D165\n", StringComparison.Ordinal);
                string Older = Before < 0 ? Record : Record.Substring(0, Before);
                Assert.That(Regex.IsMatch(Older, @"\bRD\d{2}\b"), Is.False, "no record before this audit's uses the RD identifiers: " + Path.GetFileName(Earlier));
            }
        }
    }
}
