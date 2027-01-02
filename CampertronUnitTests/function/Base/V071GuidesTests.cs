using System.Security.Cryptography;
using System.Text.RegularExpressions;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;

namespace CampertronUnitTests.function.Base
{
    // Record §IB and v0.7.1's PR 6, read as files of the repository: PR #277's completion; D206 in the instruction's words, with D202
    // to D205 as they were written; the README, the guides and the examples on email, ntfy and Pushover, outputTo: Notifications, the
    // credentials, the interfaces and the settings package, compared with the code; what no test has shown, said and never claimed;
    // the current state, which authorizes PR 6 alone; the labels, the core and the text §IB moved.
    // The examples as settings folders are DocumentedExamplesTests', the screenshots DocumentationTests', the image's label
    // ReadinessTests'. Read-only but for a temporary folder; nothing is sent or fetched.
    public class V071GuidesTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        private static readonly string[] GuideNames =
            { "console.md", "desktop.md", "docker.md", "getting-started.md", "notifications.md", "platforms.md", "searches.md", "security.md", "transfer.md", "troubleshooting.md", "web-ui.md" };
        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Context(string Name) => Read("docs", "ai-context", Name);
        private static string Guide(string Name) => Read("docs", Name);
        private static string Current() => Context("current-state.md");
        private static string Plan() => Context("v0.7.1-plan.md");
        private static string Record() => PublicationTests.RecordIB();

        // §IB without the text it moved, and without its controls' tables, which name the defects
        private static string Written() => Record()[..Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)];
        private static string Stated() => Regex.Replace(Written(), @"(?m)^\| (GX|UX)\d{2} \|[^\n]*\n", string.Empty);

        // what a reader of the program reads: the README, the guides, the settings reference and the examples
        private static IEnumerable<(string Name, string Text)> UserDocuments() => GuideNames.Select(N => (N, Guide(N))).Append(("README.md", Read("README.md")))
            .Append(("examples/0.1/README.md", Read("examples", "0.1", "README.md")))
            .Concat(Directory.GetFiles(DocumentationTests.Repo("examples", "notifications"), "*", SearchOption.AllDirectories)
                .Select(F => (Path.GetRelativePath(DocumentationTests.Repo("examples"), F), File.ReadAllText(F))));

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
            Match Found = Regex.Match(Document + "\n## ", "\n" + Level + Regex.Escape(Heading) + "\n(.*?)(?=\n##" + (Level.Length > 3 ? "#? )" : " )"), RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, Heading);
            return Found.Groups[1].Value;
        }

        private static string Decision(string Id)
        {
            Match Found = Regex.Match(Read("docs", "ai-context", "history", "decision-log-d181.md") + "\n### D", "\n### " + Id + "\n(.*?)(?=\n### D)", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, Id);
            return Found.Groups[1].Value;
        }

        private static string Hash(string Text) => System.Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(Text.TrimEnd('\n'))));

        // ---- which provider sends ----

        // each cell of the guide's table is what the code decides, with the provider's own switch on and off
        [Test]
        public void TheProvidersTable_SaysWhoSends_AsTheCodeDecides()
        {
            string Table = Part(Guide("notifications.md"), "Several providers", "### ");
            (string Provider, OutputType Output, bool Enabled, bool Sends)[] Cells = new[] { "Email", "ntfy", "Pushover", "OpenClaw", "Webhook" }.SelectMany(P => new[] { OutputType.Notifications, OutputType.Email, OutputType.Ntfy }
                .SelectMany(O => new[] { true, false }.Select(E => (P, O, E, Sends(P, O, E))))).ToArray();
            foreach (string Provider in new[] { "Email", "ntfy", "Pushover", "OpenClaw", "Webhook" })
            {
                string[] Row = Table.Split('\n').Single(L => L.StartsWith("| " + Provider + " |", StringComparison.Ordinal)).Split('|').Select(C => C.Trim()).ToArray();
                foreach ((OutputType Output, int At) in new[] { (OutputType.Notifications, 2), (OutputType.Email, 3), (OutputType.Ntfy, 4) })
                {
                    bool On = Cells.Single(C => C.Provider == Provider && C.Output == Output && C.Enabled).Sends, Off = Cells.Single(C => C.Provider == Provider && C.Output == Output && !C.Enabled).Sends;
                    string Expected = (On, Off) switch { (true, true) => "always sends, whatever `enabled` says", (true, false) => "`enabled: true`", _ => "not used" };
                    Assert.That(Row[At], (On, Off) == (true, false) ? Does.Contain(Expected).And.Contain("sends") : Is.EqualTo(Expected), Provider + ", " + Output);
                }
            }
            Assert.That(Cells.Where(C => C.Output == OutputType.Notifications && !C.Enabled).Select(C => C.Sends), Is.All.False, "nothing turns itself on");
        }

        private static bool Sends(string Provider, OutputType Output, bool Enabled)
        {
            var Config = new CampertronInternalConfig
            {
                GeneralConfig = new GeneralConfig { OutputTo = Output }, EmailConfig = new EmailConfig { Enabled = Enabled }, NtfyConfig = new NtfyConfig { Enabled = Enabled }, PushoverConfig = new PushoverConfig { Enabled = Enabled },
                OpenClawConfig = new OpenClawConfig { Enabled = Enabled }, WebhookConfig = new WebhookConfig { Enabled = Enabled }
            };
            return Provider switch { "Email" => Notifications.EmailEnabled(Config), "ntfy" => Notifications.NtfyEnabled(Config), "Pushover" => Notifications.PushoverEnabled(Config),
                "OpenClaw" => Notifications.Of(NotificationProvider.OpenClaw).Enabled(Config), _ => Notifications.Of(NotificationProvider.Webhook).Enabled(Config) };
        }

        [Test]
        public void EveryDocumentThatNamesTheMonitoringsOutputs_NamesAllThree()
        {
            string[] Monitoring = Enum.GetValues<OutputType>().Where(O => OutputTypes.IsMonitoring(O)).Select(O => O.ToString()).ToArray();
            Assert.That(Monitoring, Is.EquivalentTo(new[] { "Email", "Ntfy", "Notifications" }));
            // "outputTo: Email or Ntfy" and its variants, as the guides said until v0.7.1
            const string OnlyTwo = @"outputTo(: |</code> (is|to) <code>|` is `)Email(`|</code>)? or (`|<code>)?(outputTo: )?Ntfy\b";
            Assert.That(Regex.IsMatch("It needs `outputTo: Email` or `Ntfy`.", OnlyTwo), Is.True);
            Assert.That(UserDocuments().SelectMany(D => Regex.Matches(D.Text, OnlyTwo).Select(M => D.Name + ": " + M.Value)), Is.Empty);
            foreach (string Name in new[] { "console.md", "desktop.md", "docker.md", "getting-started.md", "notifications.md", "transfer.md", "troubleshooting.md", "web-ui.md" })
            {
                Assert.That(Guide(Name), Does.Match(@"`(outputTo: )?Email`, `Ntfy` or `Notifications`"), Name);
            }
            // the settings reference and the guide's table name every value a user can write
            string Reference = Read("examples", "0.1", "README.md").Split('\n').Single(L => L.StartsWith("| `outputTo` |", StringComparison.Ordinal)), Where = Part(Guide("notifications.md"), "Choose where results go");
            foreach (string Value in Enum.GetNames<OutputType>().Where(V => V != nameof(OutputType.UnitTest)))
            {
                Assert.That(Reference, Does.Contain("`" + Value + "`"), Value);
                Assert.That(Where, Does.Match(@"(?m)^\| `" + Value + @"`( \(default\))? \| \S"), Value);
            }
        }

        // ---- the credentials ----

        [Test]
        public void TheCredentialsSources_AreInTheOrderTheCodeTakesThem_EverywhereTheyAreListed()
        {
            string Notifications_ = Guide("notifications.md"), Pushover = Part(Notifications_, "Pushover"), Reference = Part(Read("examples", "0.1", "README.md"), "Pushover.yaml (optional)", "### ");
            foreach (PushoverCredential Credential in PushoverCredentials.All)
            {
                string[] Order = { PushoverCredentials.FileKey(Credential), PushoverCredentials.Variable(Credential), PushoverCredentials.Key(Credential) };
                string[] Lines = Pushover.Split('\n').Where(L => Regex.IsMatch(L, @"^\d\. ")).ToArray();
                Assert.That(Lines, Has.Length.EqualTo(3));
                for (int I = 0; I < 3; I++)
                {
                    Assert.That(Lines[I], Does.StartWith(I + 1 + ". ").And.Contain("`" + Order[I] + "`"), Order[I]);
                }
                string Row = Reference.Split('\n').Single(L => L.StartsWith("| `" + Order[0] + "`", StringComparison.Ordinal));
                Assert.That(Row.IndexOf(Order[1], StringComparison.Ordinal), Is.GreaterThan(0).And.LessThan(Row.IndexOf("else `" + Order[2] + "`", StringComparison.Ordinal)), Order[0]);
                string Security = Guide("security.md").Split('\n').Single(L => L.StartsWith("| Pushover " + (Credential == PushoverCredential.AppToken ? "application token" : "user key") + " |", StringComparison.Ordinal));
                Assert.That(Security, Does.Contain("`" + Order[0] + "`").And.Contain("`" + Order[1] + "`").And.EndWith("| never |"));
            }
            Assert.That(Pushover, Does.Contain("If it can't use that one, the Monitoring doesn't start and says why, instead of trying the next"), "no fallback");
            Assert.That(Reference, Does.Contain("a source that is set up and can't be used is an error, never skipped.").And.Contain("Both are " + PushoverCredentials.Length + " letters and digits."));
            string Yaml_ = Regex.Match(Pushover, "```yaml\n(.*?)```", RegexOptions.Singleline).Groups[1].Value;
            Assert.That(Yaml_, Does.Not.Match("(?m)^(appToken|userKey):"), "the example names files");
        }

        [Test]
        public void NoUserDocument_HoldsOrAsksForACredentialWhereItWouldShow_OrNamesARecord()
        {
            foreach ((string Name, string Text) in UserDocuments())
            {
                Assert.That(Regex.Matches(Text, @"(?<![\w/.-])(?=[A-Za-z0-9]*\d)(?=[A-Za-z0-9]*[A-Za-z])[A-Za-z0-9]{30}(?![\w/-])").Select(M => M.Value), Is.Empty, Name + ": nothing of a credential's form");
                Assert.That(Regex.Matches(Text, @"(?m)^\s*(appToken|userKey): *[^\s'#][^\n]*").Select(M => M.Value), Is.Empty, Name + ": no plain-text credential to copy");
                Assert.That(Regex.Matches(Text, @"--env CAMPERTRON_\w+=|CAMPERTRON_\w+=\S").Select(M => M.Value), Is.Empty, Name + ": no value on a command line");
                Assert.That(Regex.Matches(Text, @"§[A-Z]{2}\b|\b(TD|ER|PS|SF|PA|RL)-?\d{2}\b|\bD\d{2,3}\b|\bPR #?\d").Select(M => M.Value), Is.Empty, Name + ": no label of the project's own records");
            }
        }

        // ---- the monitoring ----

        [Test]
        public void TheMonitoringsWords_AreTheCodes_TheTimeLimitsTheRefusalAndTheQuotedErrors()
        {
            string Where = Guide("notifications.md"), Trouble = Guide("troubleshooting.md"), Reference = Read("examples", "0.1", "README.md");
            int Ntfy = new NtfyConfig().TimeoutSeconds;
            Assert.That((Ntfy, PushoverPublisher.TimeoutSeconds, NtfyEndpoint.MinTimeoutSeconds, NtfyEndpoint.MaxTimeoutSeconds), Is.EqualTo((30, 30, 1, 120)));
            Assert.That(Where, Does.Contain("for ntfy, OpenClaw and a webhook `timeoutSeconds` in their files (" + Ntfy + " seconds without it), for Pushover always " + PushoverPublisher.TimeoutSeconds + " seconds. That counts as a failed notification."));
            Assert.That(Reference, Does.Contain("the server's answer included: " + NtfyEndpoint.MinTimeoutSeconds + " to " + NtfyEndpoint.MaxTimeoutSeconds + "; " + Ntfy + " without it."));
            Assert.That(Where, Does.Contain("**A server that doesn't answer can't hold a notification for long.**").And.Not.Match(@"(?i)\bemails?\b[^.\n]{0,80}\b\d+ seconds\b"), "no limit claimed for email");
            // the errors the troubleshooting page quotes are the program's
            string Pushover(PushoverFailure Failure) => string.Join(" ", PushoverPublisher.Describe(Failure, null, PushoverPublisher.TimeoutSeconds, null));
            foreach ((string Quoted, PushoverFailure Failure) in new[]
            {
                ("Pushover refused the credentials", PushoverFailure.Unauthorized), ("Pushover refused the application token, the user key or the message", PushoverFailure.Refused),
                ("Pushover takes no more messages from your account for now", PushoverFailure.RateLimited), ("Pushover did not answer within 30 seconds", PushoverFailure.Timeout)
            })
            {
                Assert.That(Trouble, Does.Contain("\"" + Quoted), Quoted);
                Assert.That(Pushover(Failure), Does.StartWith("the Pushover notification could not be sent: " + Quoted), Quoted);
            }
            Assert.That(CampertronLibrary.function.Interactive.ConsoleArguments.MonitorNeedsNotifications, Does.StartWith("--monitor needs outputTo: Email, Ntfy or Notifications"));
            Assert.That(Trouble, Does.Contain("**`--monitor` stops at once with \"--monitor needs outputTo: Email, Ntfy or Notifications\".**"));
            Assert.That(Trouble, Does.Contain("\"" + TransferWording.Package(TransferProblem.NewerFormat).Message.TrimEnd('.') + "\"").Or.Contain("\"This settings package was made by a newer version of Campertron\""));
            Assert.That(TransferWording.Package(TransferProblem.SearchNamedPushover).Message, Does.StartWith("This settings package holds a search file named Pushover.yaml"));
            Assert.That(Trouble, Does.Contain("**\"This settings package holds a search file named Pushover.yaml\", \"OpenClaw.yaml\" or \"Webhook.yaml\".**"));
            foreach (string Rule in new[] { "A provider that is on is never left out quietly.", "An opening that nobody could deliver is sent once a provider works again, if it is still free then.", "**Stop waits for a notification that is being sent:**",
                "An opening counts as notified once one of them delivered it, so the one that failed doesn't send it later." })
            {
                Assert.That(Where, Does.Contain(Rule), Rule);
            }
        }

        // ---- the interfaces (D204) ----

        [Test]
        public void TheInterfaces_AreDescribedAsTheyAre_TheClassicConsoleWithoutAnEditor_TheGuidedSetupWithTwoMethods()
        {
            Assert.That(Enum.GetNames<GuidedSetupMethod>(), Is.EqualTo(new[] { "Email", "Ntfy" }));
            Assert.That(Guide("getting-started.md"), Does.Contain("It sets up email or ntfy. For Pushover, OpenClaw or a webhook, or for several providers at once, use the settings forms instead"));
            Assert.That(Guide("troubleshooting.md"), Does.Contain("- The guided setup sets up email or ntfy, not Pushover, OpenClaw or a webhook."));
            Assert.That(Guide("notifications.md"), Does.Contain("The guided setup has them for email and ntfy."));
            Assert.That(Guide("console.md"), Does.Contain("It edits no settings or search file, so it can't set up email, ntfy, Pushover, OpenClaw or a webhook,"));
            const string Claimed = @"guided setup[^.\n|]{0,60}\b(sets up|offers|configures|has|with) (email, ntfy (and|or) )?Pushover|classic console[^.\n|]{0,60}\b(edits|sets up|configures)\b[^.\n|]{0,40}(Pushover|settings)";
            Assert.That(Regex.IsMatch("The guided setup sets up Pushover too.", Claimed, Loose) && Regex.IsMatch("In the classic console, which edits the settings,", Claimed, Loose), Is.True);
            Assert.That(UserDocuments().SelectMany(D => Regex.Matches(D.Text, Claimed, Loose).Select(M => D.Name + ": " + M.Value)), Is.Empty);
            string Folder = Directory.CreateTempSubdirectory("campertron-v071-guides-").FullName;
            try
            {
                File.WriteAllText(Path.Join(Folder, "General.yaml"), "outputTo: Notifications\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: '2026-01-02T03:04:05.0000000Z'\nautoRefresh: false\n");
                var Forms = new SettingsViewModel(Folder);
                foreach (string Name in new[] { "desktop.md", "web-ui.md", "notifications.md" })
                {
                    foreach (CredentialSettings Each in Forms.Pushover.Credentials)
                    {
                        Assert.That(Guide(Name), Does.Contain("**" + Each.RemoveLabel + "**"), Name);
                    }
                    Assert.That(Guide(Name), Does.Contain("**Enabled"), Name + " names each provider's switch");
                }
                Assert.That(Guide("notifications.md"), Does.Contain("(**" + Forms.Email.Enabled.AccessibleName + "**)"), "email's switch by its label");
            }
            finally
            {
                Directory.Delete(Folder, true);
            }
            Assert.That(Guide("desktop.md"), Does.Contain("<img src=\"ss23.png\" width=\"787\"").And.Contain("(example data)"));
        }

        // ---- the settings package ----

        [Test]
        public void TheTransferGuide_SaysWhichPackageAnOlderCampertronReads_AsTheFormatsAre()
        {
            string Which = Part(Guide("transfer.md"), "Which Campertron can read a package", "### ");
            Assert.That(Which, Does.Contain("only by Campertron " + TransferFormat.Needs(TransferFormat.NotificationsVersion) + " or newer: `outputTo: Notifications`, `enabled` in `Email.yaml` (on or off) and `Pushover.yaml`."));
            (string Text, int Format)[] Made =
            {
                ("outputTo: Notifications\n", TransferFormat.VersionFor(new[] { (TransferEntryKind.General, "outputTo: Notifications\n") })),
                ("enabled: true\n", TransferFormat.VersionFor(new[] { (TransferEntryKind.Email, "enabled: true\n") })), ("enabled: false\n", TransferFormat.VersionFor(new[] { (TransferEntryKind.Email, "enabled: false\n") })),
                ("Pushover", TransferFormat.VersionFor(new[] { (TransferEntryKind.Pushover, "enabled: false\n") }))
            };
            Assert.That(Made.Select(M => M.Format), Is.All.EqualTo(2));
            Assert.That(TransferFormat.VersionFor(new[] { (TransferEntryKind.General, "outputTo: Email\n"), (TransferEntryKind.Email, "smtpPort: 25\n"), (TransferEntryKind.Ntfy, "enabled: true\n") }), Is.EqualTo(1));
            Assert.That(Which, Does.Contain("(package format 2, as Import shows it)").And.Contain("(package format 1)").And.Contain("An older one refuses the whole package, as a file or by Beam, and changes nothing.").And.Contain("Campertron chooses this by itself from what you include"));
            Assert.That(Which, Does.Contain("with one exception: a package that holds a **search file named `Pushover.yaml`, `OpenClaw.yaml` or `Webhook.yaml`**.").And.Contain("so none of the package can be read, and nothing is changed. Rename the search file where the package was made, then export or send it again."));
            foreach (string Prefix in new[] { TransferImport.PushoverTokenFilePrefix, TransferImport.PushoverUserFilePrefix })
            {
                Assert.That(Guide("transfer.md"), Does.Contain("`" + Prefix + "<id>`"), Prefix);
            }
            Assert.That(Guide("transfer.md"), Does.Contain("this computer's own password, token or key is kept, and the preview says so.").And.Contain("The path of a password, token or key file is never transferred either"));
            // never that an older one reads format 2, or that every package fits every version
            const string Universal = @"\bolder (Campertron|versions?|one)s?\b[^.\n]{0,40}\b(can|could|also) (still )?(read|import)s? (it|them|every|all|format 2)|\b(fully|universally|completely) (backward|forward)s?[- ]compatible|\bevery (Campertron|version) can (read|import) (every|any) package";
            Assert.That(Regex.IsMatch("An older Campertron can still import them.", Universal, Loose) && Regex.IsMatch("Packages are fully backward-compatible.", Universal, Loose), Is.True);
            Assert.That(UserDocuments().SelectMany(D => Regex.Matches(D.Text, Universal, Loose).Select(M => D.Name + ": " + M.Value)), Is.Empty);
        }

        // the steps for a Campertron that doesn't know the new settings: each undoes one of the three, and none deletes a file
        [Test]
        public void TheStepsForAnOlderCampertron_UndoEachNewSetting_AndDeleteNothing()
        {
            string Steps = Part(Guide("notifications.md"), "If an older Campertron uses the same settings");
            Assert.That(Regex.Matches(Steps, @"(?m)^\d\. (.*)$").Select(M => M.Groups[1].Value), Is.EqualTo(new[]
            {
                "Set `outputTo` in `General.yaml` to `Email`, `Ntfy`, `Console` or `HtmlFile`.", "Take the `enabled` line out of `Email.yaml`.", "Move `Pushover.yaml`, `OpenClaw.yaml` and `Webhook.yaml` to another folder. For version 0.7.1, move only the last two, and change `outputTo` only if no other provider is turned on."
            }));
            Assert.That(Steps, Does.Contain("Its error may suggest that you delete `General.yaml`. Don't: you would lose your settings."));
            // the settings left after them are ones format 1 has, so a Campertron before them reads them
            Assert.That(new[] { "Email", "Ntfy", "Console", "HtmlFile" }.Select(O => TransferFormat.NotInFormatOne(TransferEntryKind.General, "outputTo: " + O + "\n")), Is.All.Null);
            Assert.That(Paragraph("**With the published `v0.7.0` program** [V]"), Does.Contain("after the three steps").And.Contain("exit code 1"));
        }

        // ---- what no test has shown ----

        // a claim no document may make before a person has done it
        private const string Claim = @"\bPushover\b[^.\n]{0,80}\b(was|were|has been|have been|is) (successfully )?(tested|verified|confirmed|proven) (with|against|on|through) (a real|the real|real)\b" +
            @"|\b(tested|verified) on (Windows, macOS and Linux|every platform|all platforms)\b|\bformat 2\b[^.\n]{0,60}\b(was|were) (exchanged|sent|tested) between two (physical )?computers\b";

        [TestCase("Pushover was tested with a real account.", true)]
        [TestCase("Pushover notifications were verified against the real service.", true)]
        [TestCase("The forms were tested on Windows, macOS and Linux.", true)]
        [TestCase("Format 2 was exchanged between two physical computers.", true)]
        [TestCase("Pushover was tested with a local stand-in only, not yet with the real service.", false)]
        [TestCase("No test has used a real Pushover account yet.", false)]
        public void TheRule_SeesAClaimNoTestSupports(string Sentence, bool Expected) => Assert.That(Regex.IsMatch(Sentence, Claim, Loose), Is.EqualTo(Expected));

        [Test]
        public void WhatWasNotTested_IsSaidToTheUser_AndNeverClaimed()
        {
            // (until §IK the README said "Pushover was tested with a local stand-in only, not yet with the real service."; since §IK the published
            // notes' words, V071ReadmeTests; the guides' sentences below are owed, §IK's D)
            Assert.That(Read("README.md"), Does.Contain("The automated tests didn't use the real Pushover service."));
            Assert.That(Guide("troubleshooting.md"), Does.Contain("No test has used a real Pushover account yet: send a test notification before you rely on it.").And.Contain("they were not yet sent between two computers in a test."));
            Assert.That(Guide("platforms.md"), Does.Contain("No message has been sent through the real Pushover service yet.").And.Contain("- **The desktop app's and the web UI's settings forms for Pushover, for several providers and for email's Enabled setting on Windows and macOS.** Their own automated tests ran on Linux only."));
            // (until §IF "The settings forms for Pushover, … Their automated tests ran on Linux only."; since §IF the line names the
            // desktop app's and the web UI's forms, and the guide's section The tests on Windows what the Windows job runs, V071ReadinessTests)
            Assert.That(Guide("transfer.md"), Does.Contain("were sent by automated tests on one computer only, not yet between two."));
            Assert.That(UserDocuments().Append(("§IB", Stated())).Append(("plan", Plan())).Append(("state", Current())).SelectMany(D => Regex.Matches(D.Item2, Claim, Loose).Select(M => D.Item1 + ": " + M.Value)), Is.Empty);
            string Job = Read(".github", "workflows", "ci.yml");
            // (until §IE no workflow named them; since §IE the Windows job does, by the workflow change the maintainer approved, and
            // their run there is the job's: CI #647's, which §IE records (V071WindowsSelectionTests))
            Assert.That(new[] { "PushoverFormTests", "NotificationsFormsTests", "InteractivePushoverTests" }.Where(C => Job.Contains("'FullyQualifiedName~CampertronUnitTests.function." + (C == "InteractivePushoverTests" ? "Interactive." : "Forms.") + C + "'", StringComparison.Ordinal)).ToArray(), Has.Length.EqualTo(3), "named since §IE");
            Assert.That(PublicationTests.RecordIE(), Does.Contain("the Windows job ran the 13 classes with the corrected stand-in"), "their run there is the job's, as §IE records it");
        }

        // ---- the records ----

        [Test]
        public void RecordIB_NamesItsApprovalItsLimitsAndItsControls_AndHasNoPlaceholderOrPrivateValue()
        {
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(Record(), Does.Not.Match("@[A-Z0-9]+@").And.Not.Contain("/home/").And.Not.Match(@"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").And.Not.Match(@"[\w.+-]+@[\w-]+\.[a-z]{2,}"), "no placeholder, home folder, address or e-mail address");
            Assert.That(Paragraph("**The approval** [V]"), Does.Contain("\"Shaun authorizes PR 6 by executing this prompt. PR 6 must follow the exact approved scope in docs/ai-context/v0.7.1-plan.md. Do not begin release candidate creation.\""));
            foreach ((string Set, int AtLeast) in new[] { ("GX", 20), ("UX", 12) })
            {
                string[] Controls = Regex.Matches(Record(), @"(?m)^\| (" + Set + @"\d{2}) \| [^|\n]+ \| [1-9]\d* failed[^|\n]* \|$").Select(M => M.Groups[1].Value).ToArray();
                Assert.That(Controls, Is.EqualTo(Enumerable.Range(1, Controls.Length).Select(I => $"{Set}{I:00}")).And.Length.GreaterThanOrEqualTo(AtLeast), "each control seen");
                Assert.That(Context("history/README.md"), Does.Contain($"{Set}01 to {Set}{Controls.Length:00}"), "the index's number of them");
            }
            Assert.That(Context("history/README.md"), Does.Contain("\n| §IB, with the text moved from `../current-state.md` and `../README.md` (the router) on "));
            Assert.That(Paragraph("**What PR 6 leaves for the readiness** [V]"), Does.Contain("a real Pushover account").And.Contain("two physical computers").And.Contain("Windows and macOS").And.Contain("`release-policy.sh`"));
            Assert.That(Paragraph("**Owed** [V]"), Does.Contain("to the next record (§IC)"));
        }

        [Test]
        public void PR277sCompletion_IsRecorded()
        {
            Assert.That(Paragraph("**PR #277's checks and merge** [V]"), Does.Contain("107 files, 2,805 lines added and 588 removed").And.Contain("the head `05467efe70f75edc1d483dbfee1a5f6d897397ab`")
                .And.Contain("CI #637 (50051914048, `pull_request`, attempt 1,").And.Contain("Release dry run #262 (50051914258, `pull_request`, attempt 1,")
                .And.Contain("as `78cb9f9b21eeccc36dd234df7dace007a430da7c` (parents `9efabd4` and `05467ef`), a merge commit whose tree is the head's exactly (`b3991199fd50de5bb6706fbcacd4ea9bb49e6683`)")
                .And.Contain("Post-merge CI #638 (50055180026, `push`, on `78cb9f9`, attempt 1,").And.Contain("(`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`) was kept"));
            Assert.That(PublicationTests.MovedIC("§Changes on `master` since `v0.7.0`: the merges"), Does.StartWith("PR #277's merge and its post-merge CI #638, which passed, are recorded in §IB; PR #278's merge is owed to the next record."));
        }

        [Test]
        public void D206_QuotesTheInstruction_AndD202ToD205StayAsTheyWereWritten()
        {
            string Text = Decision("D206");
            foreach (string Quoted in new[]
            {
                "Shaun authorizes PR 6 by executing this prompt.", "Do not begin release candidate creation.", "The current behavior is accepted as a documented compatibility limitation.",
                "Explain that the search must be renamed before creating a compatible transfer.", "Do not implement a new migration system. Do not change the importer in PR 6.",
                "The release candidate must eventually be tested with real Pushover credentials and the actual service.", "Record the outstanding coverage requirement for release readiness.",
                "Do not begin release readiness unless the approved PR 6 plan explicitly includes a specific non-publication preparation activity."
            })
            {
                Assert.That(Text, Does.Contain("\"" + Quoted + "\""), Quoted);
            }
            Assert.That(Text.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(new[] { "D202", "D203", "D204", "D205" }.Select(I => Hash(Decision(I))), Is.EqualTo(new[] { "4d998fbefbd89dd8eb12c8608add757de31ad5edfad2106eef2d140d3e9287c8", "cc285060d6ce621c0fdb012557f83d11b2b902329708846c3a765e9949697583",
                "a37184a7dbaeedd07f304a62433be41e3b408f409ee3e5c39cacf3631bd40722", "5e21da4fc5905350df1b8421bb8a34fe24ae800d4d86ac234239ac50eb0f0343" }), "the four records, byte for byte");
            string Index = Context("decisions.md"), Row = Index.Split('\n').Single(L => L.StartsWith("| D206 |", StringComparison.Ordinal));
            Assert.That(Row, Does.Contain("| 2026-12-17 | current (extends D202 to D205) |").And.EndWith("[D206](history/decision-log-d181.md#d206) |"));
            Assert.That(Index, Does.Contain("the current index of the decisions D1 to D214 and").And.Contain("A new decision takes the next free ID, D215"));
        }

        // (as the current state said it from §IB until §IC, which moved each line it rewrote; V071BeamEndTests reads it since)
        [Test]
        public void TheCurrentState_AuthorizedPR6Alone_AndReadinessWaitedForItsOwnApproval()
        {
            string Now = PublicationTests.MovedIC("The top: Last verified") + "\n" + PublicationTests.MovedIC("Repository: `master`") + "\n" + PublicationTests.MovedIC("Repository: the validation baseline");
            string Position = PublicationTests.MovedIC("Roadmap position: authorized now, not authorized and what is next");
            Assert.That(Now, Does.Contain(" UTC (after `v0.7.1`'s PR 6, its user documentation, examples and integration check, §IB;"));
            Assert.That(PublicationTests.ChangesSinceV070UntilIJ(), Does.Contain("- **`v0.7.1`'s PR 6: ").And.Contain("PR #278; §IB.\n"));
            Assert.That(Position.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal)), Is.EqualTo(
                "- Authorized now (the maintainer's approval, by the instruction of 2026-12-17 UTC, after Microsoft 365 Copilot's review and acceptance of PR #277): `v0.7.1`'s PR 6, the user documentation, the examples, the screenshots, the image's description label and the final integration check, its tests and its records (D206, §IB), its pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            string NotAuthorized = Position.Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "`v0.7.1`'s release readiness", "a further change of the settings transfer, of its format or of Beam", "another provider", "any other product code", "a rerun", "another dispatch", "publication recovery", "a replaced asset",
                "a moved or recreated tag", "a candidate, another version", "a workflow change", "a site change", "a hosted setting or ruleset", "installer work" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(Position, Does.Contain("- Next: Microsoft 365 Copilot's review of PR 6's report; then, with the maintainer's own approval, `v0.7.1`'s release readiness"));
            Assert.That(Regex.Matches(Position, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
            Assert.That(V070PublicationTests.Claims(Current()).Concat(V070PublicationTests.Claims(Stated())), Is.Empty);
            Assert.That(V071PlanTests.Found(Current()).Concat(V071PlanTests.Found(Stated())).Concat(V071PlanTests.Found(Plan())), Is.Empty);
            string Left = Part(Plan(), "What PR 6 leaves for the readiness");
            foreach (string Needed in new[] { "- **A real Pushover account** [V]: no message was ever sent through the service.", "- **The new forms on Windows and macOS** [V]: nothing of them ran there", "- **Two physical computers** [V]: a format 2 package was exchanged on one computer only." })
            {
                Assert.That(Left, Does.Contain(Needed), Needed);
            }
            Assert.That(Part(Plan(), "Where it stands"), Does.Contain("- **PR 6** (§IB, PR #278, D206):").And.Not.Contain("Copilot's review of PR 6, then the approval"));
            // (TD-96 resolved since §ID)
            foreach (string Open in new[] { "| TD-79 |", "| TD-91 |", "| TD-92 |", "| TD-98 |" })
            {
                Assert.That(Context("technical-debt.md").Split('\n').Single(L => L.StartsWith(Open, StringComparison.Ordinal)), Does.Match(@"\bopen\b"), Open);
            }
            Assert.That(Directory.EnumerateFiles(DocumentationTests.Repo("docs", "ai-context"), "v0.7.1-*").Select(Path.GetFileName), Is.EquivalentTo(new[] { "v0.7.1-plan.md", "v0.7.1-readiness.md", "v0.7.1-release-notes-draft.md", "v0.7.1-candidate-testing.md" }), "no readiness, notes' draft or candidate plan until §IF; since §IF those three, no other");
            Match Baseline = Regex.Match(Now, @"- The \.NET validation baseline since §IB: ([\d,]+) tests \(([\d,]+) unit, ([\d,]+) GUI, ([\d,]+) web;");
            Assert.That(Baseline.Success, Is.True);
            Assert.That(Context("test-coverage.md"), Does.Contain("counted the same way: " + Baseline.Groups[2].Value + ", " + Baseline.Groups[3].Value + " and " + Baseline.Groups[4].Value + " cases in 264, 53 and 70 classes;"), "test-coverage's account of §IB");
        }

        [Test]
        public void TheLabelsAndTheRoutes_NameRecordIBAndD206_AndTheMovedTextIsKept()
        {
            Assert.That(Context("README.md"), Does.Contain("decisions D215, technical debt TD-102, open questions #69, validation records §IU, §IV and so on (in `history/validation/in_v0.7.2.md`,"));
            Assert.That(Context("history/README.md"), Does.Contain("§BA to §IT in `validation/`").And.Contain("A new record takes the next free label: §IU, §IV and so on; D215; R9; TD-102; #69; ER-58; business rule §60."));
            string[] Routes = Context("task-routing.md").Split('\n');
            // (until §IJ also "PR #278's completion"; since §IJ shorter, the row within 1,000 characters: history/README's index keeps it)
            Assert.That(Routes.Single(L => L.StartsWith("| `v0.7.1`: the shared notification infrastructure and Pushover", StringComparison.Ordinal)), Does.Contain("§IB (PR 6: the user documentation), §IC (TD-97)"));
            string Claude = Read("CLAUDE.md");
            Assert.That(Claude.Length + Context("README.md").Length + Current().Length, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Match Sizes = Regex.Match(Written(), @"has ([\d,]+) characters, 93,278 before: ([\d,]+) below the tests' cap of 126,000 and ([\d,]+) below the policy's limit of 140,000\.");
            Assert.That(Sizes.Success, Is.True);
            int[] Numbers = Sizes.Groups.Cast<Group>().Skip(1).Select(G => int.Parse(G.Value.Replace(",", ""))).ToArray();
            Assert.That(new[] { Numbers[0] + Numbers[1], Numbers[0] + Numbers[2] }, Is.EqualTo(new[] { 126_000, 140_000 }), "the record's numbers agree");
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record()), Is.EqualTo(12), "§IB holds ten blocks of the current state and two of the router");
        }
    }
}
