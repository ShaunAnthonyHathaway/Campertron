using CampertronLibrary.function.Base;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using CampertronLibrary.function.Transfer.Flow;
using static CampertronWebTests.SystemPageTests;

namespace CampertronWebTests
{
    // v0.7.1's notification settings on the web UI's transfer page (its PR 5, D205): what a package of format 2 needs is said
    // on the review before its confirmation and in the result, for a download and for a Beam send; Pushover's two credentials
    // are secrets of their own, in no page, header, console line or the session's memory of the transfer; the import says what
    // it turns on before its confirmation; Pushover's settings page then shows stored files only
    public partial class TransferPageTests
    {
        internal const string PushoverToken = "CANARYpushovertokenweb7d204e18";
        internal const string PushoverUser = "CANARYpushoveruserweb8e3154c26";
        internal const string PushoverText = "enabled: true\nappToken: " + PushoverToken + "\nuserKey: " + PushoverUser + "\n";
        internal static readonly string NeedsPushover = TransferFlowWording.NeedsNewer(2, new[] { "Pushover's settings" });
        private Func<string, string?> OriginalPushoverEnvironment = null!;

        [SetUp]
        public void GiveNoPushoverVariable()
        {
            OriginalPushoverEnvironment = PushoverCredentials.GetEnvironment;
            PushoverCredentials.GetEnvironment = Name => null;
        }

        [TearDown]
        public void RestorePushoverVariables() => PushoverCredentials.GetEnvironment = OriginalPushoverEnvironment;

        [Test]
        public async Task TheNotificationSettings_AreDownloadedWithWhatTheyNeedSaid_AndImportedAsStoredFiles_NeverInAPage()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            WebPage Without = await ChooseExport(Owner);
            Assert.That(Said(Without, "needs-newer"), Is.Null, "said only when it is so");
            await Act(Owner, "cancel");
            WriteOwnerOnly(S.In("Pushover.yaml"), PushoverText);
            var Pages = new List<WebPage>();
            WebPage Choices = await Act(Owner, "export");
            Assert.That(FormOf(Choices, "choose")!.Descendants("input").Where(I => (string?)I.Attribute("name") == "secret").Select(I => (string?)I.Attribute("value")),
                Is.EqualTo(new[] { "SmtpPassword", "NtfyToken", "NtfyTopic", "PushoverToken", "PushoverUser" }));
            Assert.That(Choices.Xml().Descendants("label").Single(L => (string?)L.Attribute("for") == "secret-PushoverToken").Value, Is.EqualTo("Secret: The Pushover application token"));
            Pages.Add(Choices);
            WebPage Review = await Act(Owner, "choose", Checked(Choices, "choose").Concat(new[] { ("secret", "PushoverToken"), ("secret", "PushoverUser"), ("action", "continue") }).ToArray());
            Pages.Add(Review);
            Assert.That(Items(Review, "will-hold-secrets"), Is.EqualTo(new[] { "The Pushover application token", "The Pushover user key" }));
            Assert.That(Said(Review, "needs-newer"), Is.EqualTo(NeedsPushover));
            WebPage File_ = await Download(Owner, true, Passphrase, Passphrase);
            Pages.Add(await Owner.Get(Address));
            Assert.That(Said(Pages[^1], "result"), Does.Contain(TransferFlowWording.Made(6, true, 2, 2)).And.Contain("Reading it needs Campertron 0.7.1 or later."));
            Assert.That(System.Text.Encoding.UTF8.GetString(File_.Bytes), Does.Contain("\"campertronSettingsPackage\": 2,").And.Not.Contain(PushoverToken).And.Not.Contain(PushoverUser));
            string Held = string.Join("\n", StringsOf(OnlyWorkspace(S).Transfer));
            Assert.That(Held.Contains(PushoverToken) || Held.Contains(PushoverUser), Is.False, "nothing of them is kept by the export");

            await Act(Owner, "cancel");
            File.Delete(S.In("Pushover.yaml"));
            Pages.Add(await ImportToChoices(Owner, File_.Bytes, Passphrase));
            WebPage Preview_ = await Preview(Owner);
            Pages.Add(Preview_);
            Assert.That(Preview_.Text(), Does.Contain("Pushover.yaml turns Pushover on for this computer. Only Output Notifications looks at that."));
            Assert.That(File.Exists(S.In("Pushover.yaml")), Is.False, "nothing written by the preview");
            WebPage Applied = await Apply(Owner);
            Pages.Add(Applied);
            Assert.That(Said(Applied, "result"), Does.StartWith("Info: " + TransferImportWording.Applied));
            PushoverConfig Saved = Yaml.LoadSettingsFile<PushoverConfig>(S.In("Pushover.yaml"))!;
            Assert.That((Saved.Enabled, Saved.AppToken, Saved.UserKey), Is.EqualTo((true, (string?)null, (string?)null)));
            Assert.That(PushoverCredentials.All.Select(C => PushoverCredentials.Resolve(Saved, C).Value), Is.EqualTo(new[] { PushoverToken, PushoverUser }));
            WebPage Settings = await Owner.Get("/settings/pushover");
            Pages.Add(Settings);
            Assert.That((SettingsForm.Element(Settings, "f-appToken-state")!.Value, (string?)SettingsForm.Element(Settings, "f-appTokenFile")?.Attribute("value")),
                Is.EqualTo(("No application token is stored in Pushover.yaml.", Saved.AppTokenFile)), "the page shows what is saved now");
            foreach (WebPage Page in Pages)
            {
                AssertNoCanary("a page", Everything(Page), PushoverToken, PushoverUser);
            }
            AssertNoCanary("the console", string.Join("\n", S.Host.Lines.Concat(S.Host.Warnings).Concat(S.Host.Errors)), PushoverToken, PushoverUser);
        }

        // the uploaded package a search's name spoils: the core's sentence, no choices, nothing written
        [Test]
        public async Task APackageWithASearchNamedPushoverYaml_IsRefusedWhole_InTheCoresSentence()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            Dictionary<string, string> Before = Contents(S.Folder);
            //the writer makes no such package: one by hand, as v0.7.0 would have, the search's name changed in its text
            byte[] Package = System.Text.Encoding.UTF8.GetBytes(System.Text.Encoding.UTF8.GetString(Made(false, General(), Search("Pushoveq.yaml"))).Replace("Pushoveq", "Pushover"));
            await Act(Owner, "import");
            await Upload(Owner, Package);
            WebPage After = await Owner.Get(Address);
            Assert.That(Notice(After), Is.EqualTo("Error: " + TransferWording.Package(TransferProblem.SearchNamedPushover).Message));
            Assert.That(FormOf(After, "select"), Is.Null);
            Assert.That(Contents(S.Folder), Is.EqualTo(Before));
        }
    }
}
