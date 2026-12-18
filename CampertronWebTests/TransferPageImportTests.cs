using System.Net;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using CampertronLibrary.function.Transfer.Flow;
using CampertronWeb.Pages;
using static CampertronWebTests.SystemPageTests;

namespace CampertronWebTests
{
    // Import in the web UI (D139): one file uploaded into memory, the passphrase of an encrypted one, the core's selection, the
    // core's preview in its order and words, a confirmation unchecked by default, and the core's apply of the preview shown, once,
    // with this session's facts; an apply that has begun is never abandoned
    public partial class TransferPageTests
    {
        // the preview's sentences as the page shows them, part by part (each part's list or messages, in the page's order)
        internal static List<string> PreviewLines(WebPage Page)
        {
            XElement Step = Page.Xml().Descendants("section").First(E => (string?)E.Attribute("aria-labelledby") == "step-heading");
            var Out = new List<string>();
            foreach (XElement E in Step.Elements())
            {
                if (E.Name == "ul")
                {
                    Out.AddRange(E.Elements("li").Select(Li => Li.Value));
                }
                else if (E.Name == "div" && ((string?)E.Attribute("class") ?? "").StartsWith("message", StringComparison.Ordinal) && (string?)E.Attribute("id") != "cant-apply")
                {
                    string Text = E.Value.Trim();
                    Out.Add(Text.Substring(Text.IndexOf(": ", StringComparison.Ordinal) + 2));
                }
            }
            return Out;
        }

        internal static string Refused(TransferImportProblem Problem) => TransferImportWording.Apply(Problem).Message;

        // A plain package: the choices (every entry checked), the core's preview in its order and words (the Results tab's words of
        // the web UI), Apply without the confirmation writing nothing, then the apply of that preview, once: the files the package
        // holds written, the others, Web.yaml, Camp.History and the campground data untouched; a replay of the page does nothing
        [Test]
        public async Task Import_APlainPackage_IsPreviewedInTheCoresWords_AndAppliedOnceOnlyAfterTheConfirmation()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            File.WriteAllText(S.In("RecreationDotOrg.db"), "the campground data");
            byte[] Bytes = Made(false, General(), Email(), Search("Imported.yaml"));
            Dictionary<string, string> Before = Snapshot(S.Folder);
            WebPage Choices = await ImportToChoices(Owner, Bytes);
            Assert.That(Said(Choices, "package-words"), Is.EqualTo(TransferImportWording.PackageWords(TransferPackageReader.Open(Bytes).Package!)));
            Assert.That(Checked(Choices, "select").Select(C => C.Item1 + "=" + C.Item2), Is.EqualTo(new[] { "file=General.yaml", "file=Email.yaml", "search=Imported.yaml" }), "every entry at first");
            WebPage Shown = await Preview(Owner);
            TransferPreview Core = TransferImport.Preview(S.Folder, TransferPackageReader.Open(Bytes).Package!, TransferImportChoices.Everything, SearchPlace.Tab);
            Assert.That(PreviewLines(Shown), Is.EqualTo(Core.Lines()), "the core's preview, in its order and words");
            Assert.That(Shown.Xml().Descendants("h3").Select(H => H.Value).Take(3), Is.EqualTo(new[] { WebTransferWording.PackageHeading, WebTransferWording.FilesPart, WebTransferWording.KeptPart }));
            Assert.That(Shown.Body, Does.Not.Contain(Core.Revision), "the core's revision never leaves the server");
            Assert.That(Shown.Body, Does.Not.Contain("Results menu"));
            XElement Confirm = FormOf(Shown, "apply")!.Descendants("input").Single(I => (string?)I.Attribute("name") == "confirm");
            Assert.That(Confirm.Attribute("checked"), Is.Null, "unchecked by default");
            Assert.That(Snapshot(S.Folder), Is.EqualTo(Before), "an upload and a preview write nothing");

            WebPage Unconfirmed = await Apply(Owner, Confirm: false);
            Assert.That(Notice(Unconfirmed), Is.EqualTo("Error: " + WebTransferWording.ApplyNotConfirmed));
            Assert.That(Snapshot(S.Folder), Is.EqualTo(Before), "nothing written without the confirmation");
            string Showing = StateOf(Unconfirmed, "apply");
            WebPage Applied = await Apply(Owner);
            Assert.That(Said(Applied, "result"), Is.EqualTo("Info: " + TransferImportWording.Applied));
            Assert.That(Focused(Applied), Is.EqualTo("result"));
            Assert.That(Items(Applied, "after"), Is.EqualTo(TransferImportWording.RestartWords));
            Assert.That(File.ReadAllText(S.In("General.yaml")), Does.Contain("outputTo: HtmlFile").And.Contain("refreshRidbDataDayInterval: 12"));
            Assert.That(File.ReadAllText(S.In("General.yaml")), Does.Contain("lastRidbDataRefresh: 2026-11-20"), "kept from this computer");
            Assert.That(File.ReadAllText(S.In("Imported.yaml")), Is.EqualTo(ImportedSearch));
            Assert.That(File.ReadAllText(S.In("Email.yaml")), Does.Contain("mail.imported.invalid").And.Contain(SmtpCanary), "the receiver's own password kept");
            foreach (string Kept in new[] { "Alpha.yaml", "Bravo.yaml", "Ntfy.yaml", "Web.yaml", "Web.password", "Web.keys", "Camp.History/marker", "RecreationDotOrg.db" })
            {
                Assert.That(Snapshot(S.Folder)[Kept], Is.EqualTo(Before[Kept]), Kept + " untouched");
            }
            //a replay of the preview's page does nothing: the preview was taken once
            Dictionary<string, string> AfterApply = Contents(S.Folder);
            WebPage Replay = await ActWith(Owner, "apply", Showing, ("confirm", TransferModel.ConfirmValue));
            Assert.That(Notice(Replay), Is.EqualTo("Warning: " + WebTransferWording.Stale));
            Assert.That(Contents(S.Folder), Is.EqualTo(AfterApply));
            //the settings page shows the imported file
            Assert.That((await Owner.Get("/settings/general")).Body, Does.Contain("12"));
            Assert.That(S.Host.Service<WebMonitoring>().Controller.View().Phase, Is.EqualTo(MonitoringControlPhase.Idle), "no monitoring started");
            Assert.That(S.Fake.Calls, Is.EqualTo(0), "no refresh");
        }

        // An encrypted package asks its passphrase (a password field never filled in); a wrong passphrase and a changed package are the
        // core's one sentence; the right one opens it, with its secret checked. No passphrase or secret in an answer, a console line
        // or the session's memory
        [Test]
        public async Task Import_AnEncryptedPackage_OneSentenceForAWrongPassphraseOrAChangedPackage_AndNothingOfItIsKept()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            const string Imported = "cnry-imported-password-31";
            byte[] Bytes = Made(true, General(), Email(), SmtpSecret(Imported));
            var Answers = new List<WebPage>();
            await Act(Owner, "import");
            Answers.Add(await Upload(Owner, Bytes));
            WebPage Asked = await Owner.Get(Address);
            Answers.Add(Asked);
            Assert.That(Said(Asked, "encrypted-note"), Is.EqualTo(TransferFlowWording.Encrypted));
            XElement Field = FormOf(Asked, "unlock")!.Descendants("input").Single(I => (string?)I.Attribute("type") == "password");
            Assert.That((Field.Attribute("value"), (string?)Field.Attribute("autocomplete")), Is.EqualTo(((XAttribute?)null, "new-password")));
            WebPage Wrong = await Act(Owner, "unlock", ("passphrase", WrongPassphrase));
            Answers.Add(Wrong);
            string OneSentence = "Error: " + TransferWording.Package(TransferProblem.WrongPassphraseOrChanged).Message;
            Assert.That(Notice(Wrong), Is.EqualTo(OneSentence));

            //a changed ciphertext, with the right passphrase: the same sentence
            JsonNode Envelope = JsonNode.Parse(Bytes)!;
            string Cipher = Envelope["ciphertext"]!.GetValue<string>();
            Envelope["ciphertext"] = (Cipher[0] == 'A' ? 'B' : 'A') + Cipher.Substring(1);
            byte[] Changed = System.Text.Encoding.UTF8.GetBytes(Envelope.ToJsonString());
            await Act(Owner, "cancel");
            await Act(Owner, "import");
            Answers.Add(await Upload(Owner, Changed));
            WebPage ChangedAnswer = await Act(Owner, "unlock", ("passphrase", Passphrase));
            Answers.Add(ChangedAnswer);
            Assert.That(Notice(ChangedAnswer), Is.EqualTo(OneSentence), "a changed package is the wrong passphrase's sentence");

            await Act(Owner, "cancel");
            WebPage Choices = await ImportToChoices(Owner, Bytes, Passphrase);
            Answers.Add(Choices);
            //an exported file keeps its passphrase's words (TD-96: only what came by Beam is said to be encrypted for this one transfer)
            Assert.That(Said(Choices, "package-words"), Does.EndWith(TransferImportWording.EncryptedWithAPassphrase));
            Assert.That(Checked(Choices, "select").Select(C => C.Item2), Does.Contain("SmtpPassword"), "a carried secret is checked at first");
            Answers.Add(await Preview(Owner));
            WebPage Applied = await Apply(Owner);
            Answers.Add(Applied);
            Assert.That(Said(Applied, "result"), Is.EqualTo("Info: " + TransferImportWording.Applied));
            string SecretFile = Directory.GetFiles(S.Folder, TransferImport.PasswordFilePrefix + "*").Single();
            Assert.That(File.ReadAllText(SecretFile), Is.EqualTo(Imported));
            foreach (WebPage Answer in Answers)
            {
                AssertNoCanary("an answer", Everything(Answer), Imported);
                AssertNoPathOrRawContent(S, "an answer", Answer.Body);
            }
            AssertNoCanary("the console", string.Join("\n", S.Host.Lines.Concat(S.Host.Warnings).Concat(S.Host.Errors)), Imported);
            //the session's memory: no passphrase or imported secret anywhere in its workspace (its settings forms hold this computer's own
            //Email.yaml, with its plain-text password, as before), and nothing of the import's secrets in its transfer state
            string Memory = string.Join("\n", StringsOf(OnlyWorkspace(S)));
            foreach (string Canary in new[] { Passphrase, WrongPassphrase, Imported })
            {
                Assert.That(Memory, Does.Not.Contain(Canary), "the session's memory");
            }
            AssertNoCanary("the transfer's state", string.Join("\n", StringsOf(OnlyWorkspace(S).Transfer)), Imported);
        }

        // Every entry and carried secret is checked at first; a file, a search file and a secret left out are not written; a secret
        // follows its settings file (left out with it, disabled with the core's note, and refused when chosen without it); a choice
        // nothing is left of is the core's refusal, with no Apply
        [Test]
        public async Task Import_WhatIsLeftOut_IsNotWritten_ASecretFollowsItsFile_AndARefusedPreviewHasNoApply()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            byte[] Bytes = Made(true, General(), Email(), Search("Imported.yaml"), Search("Other.yaml"), SmtpSecret());
            await ImportToChoices(Owner, Bytes, Passphrase);
            //Email.yaml left out and its secret still checked: the core's note
            WebPage Note = await Act(Owner, "select", ("file", "General.yaml"), ("search", "Imported.yaml"), ("search", "Other.yaml"), ("secret", "SmtpPassword"), ("action", "show"));
            Assert.That(Notice(Note), Is.EqualTo("Error: " + TransferFlowWording.ImportSecretNeedsItsFile(TransferSecretKind.SmtpPassword)));
            XElement Secret = FormOf(Note, "select")!.Descendants("input").Single(I => (string?)I.Attribute("value") == "SmtpPassword");
            Assert.That((Secret.Attribute("disabled") != null, Secret.Attribute("checked")), Is.EqualTo((true, (XAttribute?)null)), "disabled while its file is left out");
            Assert.That(Said(Note, "secret-SmtpPassword-note"), Is.EqualTo(TransferFlowWording.ImportSecretNeedsItsFile(TransferSecretKind.SmtpPassword)));
            Dictionary<string, string> Before = Contents(S.Folder);
            WebPage Shown = await Preview(Owner, "Other.yaml");
            Assert.That(PreviewLines(Shown), Does.Contain(TransferImportWording.LeftOut("Email.yaml")).And.Contain(TransferImportWording.LeftOut("Other.yaml")));
            await Apply(Owner);
            Assert.That(File.Exists(S.In("Other.yaml")), Is.False, "a search file left out is not written");
            Assert.That(Contents(S.Folder)["Email.yaml"], Is.EqualTo(Before["Email.yaml"]), "a settings file left out is not written");
            Assert.That(Directory.GetFiles(S.Folder, TransferImport.PasswordFilePrefix + "*"), Is.Empty, "its secret went with it");
            Assert.That(File.Exists(S.In("Alpha.yaml")) && File.Exists(S.In("Bravo.yaml")), Is.True, "no search file is ever deleted");

            //everything left out: the core's refusal and no Apply
            await Act(Owner, "cancel");
            await ImportToChoices(Owner, Bytes, Passphrase);
            WebPage Nothing = await Act(Owner, "select", ("action", "show"));
            Assert.That(FormOf(Nothing, "apply"), Is.Null, "no Apply");
            Assert.That(Said(Nothing, "cant-apply"), Is.EqualTo("Error: " + WebTransferWording.CantApply));
            Assert.That(PreviewLines(Nothing), Does.Contain(TransferImportWording.Preview(TransferImportProblem.NothingChosen).Message));
            //a crafted Apply of it is refused too
            WebPage Crafted = await ActWith(Owner, "apply", StateOf(Nothing, "back"), ("confirm", TransferModel.ConfirmValue));
            Assert.That(Said(Crafted, "result"), Does.Contain(Refused(TransferImportProblem.NotApplicable)));
            //Change what is imported: the choices again
            await Act(Owner, "cancel");
            await ImportToChoices(Owner, Bytes, Passphrase);
            await Preview(Owner);
            WebPage Back = await Act(Owner, "back");
            Assert.That(FormOf(Back, "select"), Is.Not.Null);
        }

        // The web UI shows exactly the core's preview, whatever it says: outputTo accepted, or excluded by the gate with the rest
        // applied; the topic imported only into an owner-only Ntfy.yaml, refused into one others can read, and ntfy incomplete without
        // one; receiver-kept values never shown
        [Test]
        public async Task Import_ThePreview_IsTheCoresForOutputToTheTopicAndTheKeptValues()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            const string ImportedTopic = "cnry-imported-topic-88";
            var Cases = new List<(string What, byte[] Bytes, Action Prepare)>
            {
                ("outputTo accepted", Made(false, General("outputTo: HtmlFile\nrefreshRidbDataDayInterval: 30\nautoRefresh: false\n")), () => { }),
                ("outputTo excluded", Made(false, General("outputTo: Email\nrefreshRidbDataDayInterval: 30\nautoRefresh: false\n")), () => File.Delete(S.In("Email.yaml"))),
                ("the topic into an owner-only Ntfy.yaml", Made(true, (TransferEntryKind.Ntfy, "Ntfy.yaml", "enabled: true\nserver: https://ntfy.imported.invalid\n"),
                    (TransferEntryKind.SecretNtfyTopic, "ntfyTopic", ImportedTopic)), () => WriteOwnerOnly(S.In("Ntfy.yaml"), NtfyText)),
                ("ntfy incomplete", Made(false, (TransferEntryKind.Ntfy, "Ntfy.yaml", "enabled: true\nserver: https://ntfy.imported.invalid\n")), () => File.Delete(S.In("Ntfy.yaml"))),
                ("the Results tab's words", Made(false, General("outputTo: Email\nrefreshRidbDataDayInterval: 30\nautoRefresh: false\n"), Email(), Search("Off.yaml")),
                    () => File.WriteAllText(S.In("Email.yaml"), EmailText)),
            };
            if (!OperatingSystem.IsWindows())
            {
                Cases.Add(("the topic refused into a Ntfy.yaml others can read", Made(true, (TransferEntryKind.Ntfy, "Ntfy.yaml", "enabled: true\nserver: https://ntfy.imported.invalid\n"),
                    (TransferEntryKind.SecretNtfyTopic, "ntfyTopic", ImportedTopic)), () =>
                    {
                        File.WriteAllText(S.In("Ntfy.yaml"), NtfyText);
                        if (!OperatingSystem.IsWindows())
                        {
                            File.SetUnixFileMode(S.In("Ntfy.yaml"), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
                        }
                    }));
            }
            foreach ((string What, byte[] Bytes, Action Prepare) in Cases)
            {
                Prepare();
                bool Encrypted = TransferPackageReader.Open(Bytes).Locked != null;
                await ImportToChoices(Owner, Bytes, Encrypted ? Passphrase : null);
                WebPage Shown = await Preview(Owner);
                TransferPackage Package_ = Encrypted ? TransferPackageReader.Unlock(TransferPackageReader.Open(Bytes).Locked!, Passphrase).Package! : TransferPackageReader.Open(Bytes).Package!;
                TransferPreview Core = TransferImport.Preview(S.Folder, Package_, TransferImportChoices.Everything, SearchPlace.Tab);
                Assert.That(PreviewLines(Shown), Is.EqualTo(Core.Lines()), What);
                Assert.That(PreviewLines(Shown).Any(L => L.Contains("Results menu", StringComparison.Ordinal)), Is.False, What + ": the web UI's place is its Results tab");
                if (What == "the Results tab's words")
                {
                    Assert.That(PreviewLines(Shown).Any(L => L.Contains("Results tab", StringComparison.Ordinal)), Is.True, What);
                }
                Assert.That(FormOf(Shown, "apply") != null, Is.EqualTo(Core.CanApply), What + ": Apply only where the core can apply it");
                AssertNoCanary(What, Everything(Shown), ImportedTopic);
                await Act(Owner, "cancel");
            }
        }

        // A preview that is out of date under the lock (a file changed on disk) is the core's stale refusal, with Show the preview again;
        // the new preview applies once; the lock another apply holds refuses; no request of the page ever queues an apply
        [Test]
        public async Task Import_AStalePreview_OrAHeldLock_IsRefused_AndAPreviewIsAppliedOnce()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            byte[] Bytes = Made(false, General(), Search("Imported.yaml"));
            await ImportToChoices(Owner, Bytes);
            await Preview(Owner);
            File.AppendAllText(S.In("General.yaml"), "# changed on disk\n");
            Dictionary<string, string> Before = Contents(S.Folder);
            WebPage Stale = await Apply(Owner);
            Assert.That(Said(Stale, "result"), Is.EqualTo("Error: " + Refused(TransferImportProblem.Stale)));
            Assert.That(Contents(S.Folder), Is.EqualTo(Before), "nothing written");
            Assert.That(FormOf(Stale, "again"), Is.Not.Null, "Show the preview again");
            await Act(Owner, "again");
            WebPage Applied = await Apply(Owner);
            Assert.That(Said(Applied, "result"), Is.EqualTo("Info: " + TransferImportWording.Applied));

            //the lock held by another apply (another process): refused, nothing written
            await Act(Owner, "cancel");
            await ImportToChoices(Owner, Made(false, General("outputTo: Console\nrefreshRidbDataDayInterval: 7\nautoRefresh: false\n")));
            await Preview(Owner);
            Before = Contents(S.Folder);
            using (FileStream? Held = TransferApplyLock.TryAcquire(S.Folder, out TransferLockProblem? Problem))
            {
                Assert.That(Held, Is.Not.Null);
                WebPage Locked = await Apply(Owner);
                Assert.That(Said(Locked, "result"), Is.EqualTo("Error: " + Refused(TransferImportProblem.LockHeld)));
            }
            Assert.That(Contents(S.Folder), Is.EqualTo(Before));
        }

        // The preview is the session's own: another signed-in session sees its own start and applies nothing of it; a sign-out discards
        // it; an uploaded package and its preview are kept 15 minutes, then gone (said once), and nothing is applied
        [Test]
        public async Task Import_ThePreview_IsTheSessionsOwn_EndsWithItsSession_AndExpires()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            string ExpiredWords = WebTransferWording.Expired;
            Assert.That(ExpiredWords, Does.Contain(((int)WebTransferSession.HeldFor.TotalMinutes).ToString(System.Globalization.CultureInfo.InvariantCulture) + " minutes"), "the words say how long");
            byte[] Bytes = Made(false, General(), Search("Imported.yaml"));
            await ImportToChoices(Owner, Bytes);
            WebSettingsWorkspaces.Workspace Mine = OnlyWorkspace(S);
            WebPage Shown = await Preview(Owner);
            string State = StateOf(Shown, "apply");
            Dictionary<string, string> Before = Contents(S.Folder);
            using (Browser Other = await S.Host.SignedIn())
            {
                WebPage Theirs = await Other.Get(Address);
                Assert.That(FormOf(Theirs, "export"), Is.Not.Null, "another session is at its own start");
                WebPage Posted = await Other.Post(Address + "?handler=apply", ("state", State), ("confirm", TransferModel.ConfirmValue));
                Assert.That(Posted.Location, Is.EqualTo(Address));
                Assert.That(Notice(await Other.Get(Address)), Is.EqualTo("Warning: " + WebTransferWording.Stale), "another session's page token does nothing here");
            }
            Assert.That(Contents(S.Folder), Is.EqualTo(Before));
            //15 minutes later the package and its preview are gone; the page says so once; an apply of the old page does nothing
            S.Host.Now += WebTransferSession.HeldFor;
            WebPage LatePost = await Owner.Post(Address + "?handler=apply", ("state", State), ("confirm", TransferModel.ConfirmValue));
            Assert.That(LatePost.Location, Is.EqualTo(Address));
            WebPage Late = await Owner.Get(Address);
            Assert.That(Notice(Late), Is.EqualTo("Warning: " + WebTransferWording.Expired));
            Assert.That(FormOf(Late, "export"), Is.Not.Null, "the start again");
            Assert.That(Contents(S.Folder), Is.EqualTo(Before));
            Assert.That(Mine.Transfer.Package, Is.Null);
            //a sign-out discards the session's import
            await ImportToChoices(Owner, Bytes);
            await Preview(Owner);
            WebTransferSession Transfer = Mine.Transfer;
            await Owner.Post("/signout");
            Assert.That((Transfer.Package, Transfer.Preview, Transfer.Stage), Is.EqualTo(((TransferPackage?)null, (TransferPreview?)null, WebTransferStage.Start)), "discarded with the session");
            Assert.That(Contents(S.Folder), Is.EqualTo(Before));
            //a restart keeps nothing: a new web UI on the same folder starts at the start
        }

        // An apply asks this session's facts: an unsaved change in its forms, a refresh that runs and the monitoring while it starts each
        // refuse it before the lock, in the core's words, with nothing written; a manual search that runs is no reason
        [Test]
        public async Task Import_IsRefusedByAnUnsavedChange_ARefresh_AndAStartingMonitoring_NotByAManualSearch()
        {
            var Seams = new MonitoringPageTests();
            Seams.SetUp();
            try
            {
                var Hold = new ManualResetEventSlim(true);
                var InSearch = new ManualResetEventSlim(false);
                var LetSearch = new ManualResetEventSlim(false);
                var (S, Owner) = await Scene(Run: (Plan, Progress, Token, Options) =>
                {
                    InSearch.Set();
                    LetSearch.Wait(Long);
                    return ResultsPageTests.Returns()(Plan, Progress, Token, Options);
                }, More: Settings => Settings.PrepareCampgroundData = () => Hold.Wait(Long));
                await using SystemHost _ = S;
                using Browser __ = Owner;
                byte[] Bytes = Made(false, General("outputTo: Console\nrefreshRidbDataDayInterval: 9\nautoRefresh: false\n"));
                Dictionary<string, string> Before = Contents(S.Folder);

                //an unsaved change in the session's settings form
                await ImportToChoices(Owner, Bytes);
                await Preview(Owner);
                await Owner.Post("/settings/general", SettingsForm.Fields(await Owner.Get("/settings/general"), "check", ("f.refreshRidbDataDayInterval", "12")).ToArray());
                Assert.That(Said(await Apply(Owner), "result"), Is.EqualTo("Error: " + Refused(TransferImportProblem.UnsavedChanges)));
                await Owner.Post("/settings/general", SettingsForm.Fields(await Owner.Get("/settings/general"), "revert").ToArray());
                Assert.That(Contents(S.Folder), Is.EqualTo(Before));

                //a refresh that runs
                await Act(Owner, "again");
                await StartRefresh(Owner);
                S.Fake.Await(S.Fake.Downloading, "downloading");
                Assert.That(Said(await Apply(Owner), "result"), Is.EqualTo("Error: " + Refused(TransferImportProblem.RefreshRunning)));
                S.Fake.LetDownload.Set();
                S.Fake.LetInstall.Set();
                await RefreshEnded(Owner);
                Assert.That(Contents(S.Folder).Where(P => P.Key != "General.yaml"), Is.EqualTo(Before.Where(P => P.Key != "General.yaml")), "nothing of the import written");

                //the monitoring while it starts (held in its campground data's preparation), then while it runs
                Before = Contents(S.Folder);
                await Act(Owner, "again");
                File.WriteAllText(S.In("General.yaml"), "outputTo: Email\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: 2026-11-20T00:00:00.0000000Z\nautoRefresh: false\n");
                ResultsPageTests.WriteCampground(S.Cache);
                File.WriteAllText(S.In("RecreationDotOrg.db"), string.Empty);
                Hold.Reset();
                WebMonitoring Monitoring = S.Host.Service<WebMonitoring>();
                WebPage Idle = await Owner.Get("/monitoring");
                await MonitoringPageTests.Act(Owner, "start", Idle);
                await MonitoringPageTests.Until(Owner, P => Monitoring.Controller.View().Busy == MonitoringControlBusy.Starting, "the monitoring is starting");
                await Act(Owner, "cancel");
                await ImportToChoices(Owner, Bytes);
                await Preview(Owner);
                Assert.That(Said(await Apply(Owner), "result"), Is.EqualTo("Error: " + Refused(TransferImportProblem.MonitoringStarting)));
                Hold.Set();
                await MonitoringPageTests.Until(Owner, P => Monitoring.Controller.View().Phase == MonitoringControlPhase.Running, "the monitoring runs");
                long Generation = Monitoring.Controller.View().Generation;

                //a manual search that runs, and the running monitoring, are no reason
                WebPage Results = await Owner.Get("/results");
                await ResultsPageTests.Act(Owner, "/results?handler=start", ResultsPageTests.Fields(Results));
                Assert.That(InSearch.Wait(Long), Is.True, "the manual search runs");
                await Act(Owner, "again");
                WebPage Applied = await Apply(Owner);
                Assert.That(Said(Applied, "result"), Is.EqualTo("Info: " + TransferImportWording.Applied));
                LetSearch.Set();
                Assert.That(Monitoring.Controller.View().Phase, Is.EqualTo(MonitoringControlPhase.Running), "the import neither stops nor starts the monitoring");
                Assert.That(Monitoring.Controller.View().Generation, Is.EqualTo(Generation));
            }
            finally
            {
                Seams.TearDown();
            }
        }

        // While an import applies, no refresh begins (the system page says why) and no second step of any session begins (fixed
        // words); a browser that goes away does not abandon the apply, and web mode's stop waits for it to its end
        [Test]
        public async Task AnApply_IsNeverAbandoned_AndHoldsOffARefreshAndASecondStep()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            var InApply = new ManualResetEventSlim(false);
            var Release = new ManualResetEventSlim(false);
            TransferApply.Step = (Name, Path_) =>
            {
                if (Name == "stale-check")
                {
                    InApply.Set();
                    Release.Wait(Long);
                }
            };
            byte[] Bytes = Made(false, General(), Search("Imported.yaml"));
            await ImportToChoices(Owner, Bytes);
            WebPage Shown = await Preview(Owner);
            using var Gone = new CancellationTokenSource();
            var Request = new HttpRequestMessage(HttpMethod.Post, Address + "?handler=apply")
            {
                Content = new FormUrlEncodedContent(new[] { KeyValuePair.Create("state", StateOf(Shown, "apply")), KeyValuePair.Create("confirm", TransferModel.ConfirmValue),
                    KeyValuePair.Create("__RequestVerificationToken", Owner.Token!) })
            };
            Task<HttpResponseMessage> Applying = Owner.SendCancellable(Request, Gone.Token);
            Assert.That(InApply.Wait(Long), Is.True, "the apply holds its lock");

            //no refresh begins, and the system page says why
            using (Browser Other = await S.Host.SignedIn())
            {
                WebPage System_ = await Other.Get("/settings/system?confirm=refresh");
                Assert.That(System_.Text(), Does.Contain(RefreshWording.ImportApplyingReason));
                WebPage Started = await Other.Post("/settings/system?handler=start", ("state", SystemPageTests.StateOf(StartForm(System_)!)));
                Assert.That(Started.Location, Is.EqualTo("/settings/system"));
                Assert.That((await Other.Get("/settings/system")).Text(), Does.Contain(RefreshWording.ImportApplyingReason));
                Assert.That(S.Fake.Calls, Is.EqualTo(0), "no refresh began");
                //another session's step is refused in fixed words
                WebPage Review = await ChooseExport(Other);
                WebPage Busy = await Download(Other);
                Assert.That(Busy.Status, Is.EqualTo(HttpStatusCode.Redirect));
                Assert.That(Notice(await Other.Get(Address)), Is.EqualTo("Error: " + WebTransferWording.Busy));
            }
            //the browser goes away; the apply goes on to its end
            Gone.Cancel();
            Assert.That(async () => await Applying, Throws.InstanceOf<OperationCanceledException>());
            Release.Set();
            WebPage After = await Owner.Get(Address);
            Assert.That(Said(After, "result"), Is.EqualTo("Info: " + TransferImportWording.Applied), "the apply ended applied; a fresh page says so");
            Assert.That(File.ReadAllText(S.In("Imported.yaml")), Is.EqualTo(ImportedSearch));

            //web mode's stop waits for an apply that runs
            Release.Reset();
            InApply.Reset();
            await Act(Owner, "cancel");
            await ImportToChoices(Owner, Made(false, General("outputTo: Console\nrefreshRidbDataDayInterval: 5\nautoRefresh: false\n")));
            WebPage Again = await Preview(Owner);
            var Second = new HttpRequestMessage(HttpMethod.Post, Address + "?handler=apply")
            {
                Content = new FormUrlEncodedContent(new[] { KeyValuePair.Create("state", StateOf(Again, "apply")), KeyValuePair.Create("confirm", TransferModel.ConfirmValue),
                    KeyValuePair.Create("__RequestVerificationToken", Owner.Token!) })
            };
            Task<HttpResponseMessage> Applying2 = Owner.SendCancellable(Second, CancellationToken.None);
            Assert.That(InApply.Wait(Long), Is.True);
            //web mode's stop runs its stopping callbacks on the thread that asks for it, as a signal's does
            Task Stopping = Task.Run(() => S.Host.App.StopAsync());
            //longer than the host's own 5 seconds for the requests that still run (HostOptions.ShutdownTimeout), after which Kestrel
            //would close their connections: only web mode's own wait for the apply keeps the stop from ending
            await Task.Delay(TimeSpan.FromSeconds(6.5));
            Assert.That(Stopping.IsCompleted, Is.False, "web mode waits for the apply");
            Release.Set();
            await Stopping.WaitAsync(Long);
            Assert.That(File.ReadAllText(S.In("General.yaml")), Does.Contain("refreshRidbDataDayInterval: 5"), "the apply ended applied before web mode stopped");
            try
            {
                await Applying2.WaitAsync(Long);
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is OperationCanceledException)
            {
                //the connection may close with web mode
            }
        }

        // A failure after the first write is the core's rollback, said in its words; one the rollback can't undo is a manual recovery
        // under its own heading in an Error block that takes the focus, naming files only; an applied import that leaves an earlier
        // secret file is said as a warning, and stays applied
        [Test]
        public async Task Import_AFailedApply_RollsBack_ANotRestoredOneIsAManualRecovery_AndACleanupWarningIsAWarning()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            byte[] Bytes = Made(false, General(), Search("Imported.yaml"));
            Dictionary<string, string> Before = Contents(S.Folder);
            TransferApply.Step = (Name, Path_) =>
            {
                if (Name == "commit")
                {
                    throw new IOException("injected at " + Name + " " + S.Folder);
                }
            };
            await ImportToChoices(Owner, Bytes);
            await Preview(Owner);
            WebPage Back = await Apply(Owner);
            Assert.That(Said(Back, "result"), Does.StartWith("Error: The import failed, and nothing was changed"));
            Assert.That(Back.Xml().Descendants().Any(E => (string?)E.Attribute("id") == "manual-recovery"), Is.False);
            Assert.That(Contents(S.Folder), Is.EqualTo(Before), "every file as before");
            AssertNoPathOrRawContent(S, "a rolled-back apply", Back.Body);
            Assert.That(Back.Body, Does.Not.Contain("injected"));

            int Seen = 0;
            TransferApply.Step = (Name, Path_) =>
            {
                if (Name == "commit" || (Name == "rollback:General.yaml" && ++Seen == 1))
                {
                    throw new IOException("injected at " + Name);
                }
            };
            await Act(Owner, "cancel");
            await ImportToChoices(Owner, Bytes);
            await Preview(Owner);
            WebPage Recovery = await Apply(Owner);
            XElement Block = Recovery.Xml().Descendants().Single(E => (string?)E.Attribute("id") == "result");
            Assert.That((string?)Block.Attribute("class"), Is.EqualTo("message error"));
            Assert.That((string?)Block.Attribute("role"), Is.EqualTo("alert"));
            Assert.That(Block.Element("h3")?.Value, Is.EqualTo(TransferFlowWording.ManualRecovery), "the heading first, in the Error block");
            Assert.That(Block.Element("p")!.Value, Does.StartWith("Error: The import failed, and not everything could be put back.").And.Contain("General.yaml"));
            Assert.That(Focused(Recovery), Is.EqualTo("result"));
            Assert.That(FormOf(Recovery, "again"), Is.Null, "no success claimed, no preview again");
            AssertNoPathOrRawContent(S, "a manual recovery", Recovery.Body);

            //an earlier secret file of Campertron's that can't be proven unneeded: applied, with the core's warning
            TransferApply.Step = (Name, Path_) => { };
            await Act(Owner, "cancel");
            byte[] WithSecret = Made(true, General(), Email(), SmtpSecret("cnry-first-password-18"));
            await ImportToChoices(Owner, WithSecret, Passphrase);
            await Preview(Owner);
            await Apply(Owner);
            string First = Directory.GetFiles(S.Folder, TransferImport.PasswordFilePrefix + "*").Single();
            TransferApply.Step = (Name, Path_) =>
            {
                if (Name == "commit")
                {
                    File.AppendAllText(First, "x");
                }
            };
            await Act(Owner, "cancel");
            await ImportToChoices(Owner, WithSecret, Passphrase);
            await Preview(Owner);
            WebPage Warned = await Apply(Owner);
            Assert.That(Said(Warned, "result"), Is.EqualTo("Info: " + TransferImportWording.Applied), "applied, never a failure");
            Assert.That(Warned.Xml().Descendants("div").Where(D => (string?)D.Attribute("class") == "message warning").Select(D => D.Value.Trim()),
                Is.EqualTo(new[] { "Warning: " + TransferImportWording.CleanupWarning }));
        }
    }
}
