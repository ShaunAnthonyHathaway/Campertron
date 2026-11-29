using System.Net;
using System.Xml.Linq;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Files;
using CampertronLibrary.function.Transfer.Flow;
using CampertronWeb.Pages;
using static CampertronWebTests.SystemPageTests;

namespace CampertronWebTests
{
    // Export in the web UI (D139): the core's choices from the saved folder, the review, the passphrase twice with a secret, a
    // confirmation unchecked by default, then the core's package made in memory and answered as a download that no browser or proxy
    // keeps; nothing is written on the server
    public partial class TransferPageTests
    {
        // Export settings…: every saved settings file and offered search file checked, every secret unchecked and apart; the topic a
        // secret; a secret only from an environment variable disabled with the core's note and its value never in an answer; a search
        // file whose name the rules refuse said by name and not offered; Web.yaml, Camp.History and every other file never offered
        [Test]
        public async Task Export_OffersTheSavedFiles_EverySecretLeftOut_AndTheCoresNotes()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            File.WriteAllText(S.In("bad!name.yaml"), "displayName: x\n");
            NtfyToken.GetEnvironment = Name => EnvCanary;
            WebPage Choices = await Act(Owner, "export");
            XElement Form = FormOf(Choices, "choose")!;
            List<XElement> Boxes = Form.Descendants("input").Where(I => (string?)I.Attribute("type") == "checkbox").ToList();
            Assert.That(Boxes.Select(B => (string?)B.Attribute("name") + "=" + (string?)B.Attribute("value")), Is.EqualTo(new[]
            {
                "file=General.yaml", "file=Email.yaml", "file=Ntfy.yaml", "search=Alpha.yaml", "search=Bravo.yaml", "secret=SmtpPassword", "secret=NtfyToken", "secret=NtfyTopic"
            }), "the core's choices, in its order; nothing else");
            Assert.That(Boxes.Where(B => (string)B.Attribute("name")! != "secret").All(B => (string?)B.Attribute("checked") == "checked"), Is.True, "every file at first");
            Assert.That(Boxes.Where(B => (string)B.Attribute("name")! == "secret").Any(B => B.Attribute("checked") != null), Is.False, "every secret left out at first");
            XElement Token = Boxes.Single(B => (string?)B.Attribute("value") == "NtfyToken");
            Assert.That(Token.Attribute("disabled"), Is.Not.Null, "only an environment variable: not available");
            Assert.That(Said(Choices, "secret-NtfyToken-note"), Is.EqualTo(TransferExport.Offer(S.Folder).SecretNote(TransferSecretKind.NtfyToken)!.Message));
            Assert.That(Choices.Xml().Descendants("label").Single(L => (string?)L.Attribute("for") == "secret-NtfyTopic").Value, Is.EqualTo("Secret: Ntfy's topic"), "the topic is a secret");
            Assert.That(Choices.Text(), Does.Contain(TransferFlowWording.SearchNotOffered("bad!name.yaml")));
            Assert.That(Choices.Body, Does.Not.Contain("Web.yaml\"").And.Not.Contain("value=\"Camp.History"), "never offered");
            Assert.That(Choices.Text(), Does.Contain(TransferFlowWording.NeverExported).And.Contain(TransferFlowWording.SecretsExplanation));
            AssertNoCanary("the choices", Everything(Choices));
            AssertNoPathOrRawContent(S, "the choices", Choices.Body);

            //a secret goes only with its file: Email.yaml left out and its password checked is the core's note
            WebPage Refused = await Act(Owner, "choose", ("file", "General.yaml"), ("file", "Ntfy.yaml"), ("secret", "SmtpPassword"), ("action", "continue"));
            Assert.That(Notice(Refused), Is.EqualTo("Error: " + TransferWording.ExportSecret(TransferProblem.ExportSecretWithoutFile, TransferSecretKind.SmtpPassword).Message));
            Assert.That(FormOf(Refused, "choose")!.Descendants("input").Single(I => (string?)I.Attribute("value") == "SmtpPassword").Attribute("checked"), Is.Null);
            //Leave every search file out, Include every search file
            WebPage None = await Act(Owner, "choose", Checked(Refused, "choose").Append(("action", "none")).ToArray());
            Assert.That(Checked(None, "choose").Where(C => C.Item1 == "search"), Is.Empty);
            Assert.That(Focused(None), Is.EqualTo("searches-heading"));
            WebPage All = await Act(Owner, "choose", Checked(None, "choose").Append(("action", "all")).ToArray());
            Assert.That(Checked(All, "choose").Where(C => C.Item1 == "search").Select(C => C.Item2), Is.EqualTo(new[] { "Alpha.yaml", "Bravo.yaml" }));
            //nothing chosen is the core's sentence; an environment-only secret can't be chosen by a crafted POST either
            WebPage Nothing = await Act(Owner, "choose", ("action", "continue"));
            Assert.That(Notice(Nothing), Is.EqualTo("Error: " + TransferWording.Export(TransferProblem.ExportNothingChosen).Message));
            WebPage Crafted = await Act(Owner, "choose", ("file", "Ntfy.yaml"), ("secret", "NtfyToken"), ("action", "continue"));
            Assert.That(Notice(Crafted), Is.EqualTo("Error: " + TransferExport.Offer(S.Folder).SecretNote(TransferSecretKind.NtfyToken)!.Message));
            Assert.That(FormOf(Crafted, "choose"), Is.Not.Null, "still the choices");
        }

        // A plain package: the review, the confirmation unchecked by default (Download without it makes nothing), then the core's
        // package as a download: an attachment of an opaque type with the shared suggested name, no-store, no validator, no range, no
        // compression; the bytes the core's reader reads, without a secret, Web.yaml or Camp.History; nothing written on the server
        [Test]
        public async Task Export_APlainPackage_IsAnAttachmentThatNoBrowserOrProxyKeeps_AndNothingIsWritten()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            Dictionary<string, string> Before = Snapshot(S.Folder);
            WebPage Review = await ChooseExport(Owner);
            Assert.That(Items(Review, "will-hold"), Is.EqualTo(new[] { "General.yaml", "Email.yaml", "Ntfy.yaml", "Alpha.yaml", "Bravo.yaml" }));
            Assert.That(Said(Review, "package-kind"), Is.EqualTo(TransferFlowWording.PlainPackage));
            Assert.That(Said(Review, "download-name"), Is.EqualTo(WebTransferWording.WillDownloadAs(TransferPackageFile.SuggestedFileName)));
            Assert.That(FormOf(Review, "download")!.Descendants("input").Where(I => (string?)I.Attribute("type") == "password"), Is.Empty, "no passphrase without a secret");
            XElement Confirm = FormOf(Review, "download")!.Descendants("input").Single(I => (string?)I.Attribute("name") == "confirm");
            Assert.That(Confirm.Attribute("checked"), Is.Null, "the confirmation is unchecked by default");

            WebPage Unconfirmed = await Download(Owner, Confirm: false);
            Assert.That((Unconfirmed.Status, Unconfirmed.Location), Is.EqualTo((HttpStatusCode.Redirect, Address)));
            Assert.That(Notice(await Owner.Get(Address)), Is.EqualTo("Error: " + WebTransferWording.DownloadNotConfirmed));

            Owner.Headers["Accept-Encoding"] = "gzip, deflate, br";
            Owner.Headers["Range"] = "bytes=0-10";
            WebPage File_ = await Download(Owner);
            Owner.Headers.Remove("Accept-Encoding");
            Owner.Headers.Remove("Range");
            Assert.That(File_.Status, Is.EqualTo(HttpStatusCode.OK), "the whole package, never a range");
            Assert.That(File_.Header("Content-Type"), Is.EqualTo("application/octet-stream"));
            Assert.That(File_.Response.Content.Headers.ContentDisposition!.DispositionType, Is.EqualTo("attachment"));
            Assert.That(File_.Response.Content.Headers.ContentDisposition!.FileName?.Trim('"'), Is.EqualTo("Campertron settings.json"));
            Assert.That(File_.Response.Content.Headers.ContentDisposition!.FileNameStar, Is.EqualTo("Campertron settings.json"));
            Assert.That(File_.Header("Cache-Control"), Is.EqualTo("no-store"));
            Assert.That(File_.Header("Pragma"), Is.EqualTo("no-cache"));
            Assert.That(File_.Header("X-Content-Type-Options"), Is.EqualTo("nosniff"));
            foreach (string Header in new[] { "ETag", "Last-Modified", "Accept-Ranges", "Content-Range", "Content-Encoding" })
            {
                Assert.That(File_.Header(Header), Is.Empty, Header);
            }
            Assert.That(File_.Response.Content.Headers.ContentLength, Is.EqualTo(File_.Bytes.Length));
            TransferPackage Read = TransferPackageReader.Open(File_.Bytes).Package!;
            Assert.That(Read.Encrypted, Is.False);
            Assert.That(Read.Entries.Select(E => E.Name), Is.EqualTo(new[] { "General.yaml", "Email.yaml", "Ntfy.yaml", "Alpha.yaml", "Bravo.yaml" }), "no Web.yaml, Camp.History or other file");
            AssertNoCanary("a plain package", System.Text.Encoding.UTF8.GetString(File_.Bytes));
            Assert.That(Snapshot(S.Folder), Is.EqualTo(Before), "nothing written in the settings folder (no package, lock or backup)");
            WebPage Done = await Owner.Get(Address);
            Assert.That(Said(Done, "result"), Does.Contain(TransferFlowWording.Made(5, false, 0)).And.Contain(WebTransferWording.DownloadedNote));
            Assert.That(Focused(Done), Is.EqualTo("result"));
            Assert.That(OnlyWorkspace(S).Transfer.Choices, Is.Null, "nothing of the export is kept");
            Assert.That(S.Host.Lines.Concat(S.Host.Warnings).Concat(S.Host.Errors), Is.Empty);
        }

        // With a secret: the passphrase twice (password fields the page never fills in), the core's rules (too short) and the two the
        // same (else the core's sentence), each refusal making nothing; then an encrypted package whose secrets only the passphrase
        // opens. No passphrase or secret in any page, header, console line or the session's memory
        [Test]
        public async Task Export_AnEncryptedPackage_NeedsThePassphraseTwice_AndKeepsItOutOfEverything()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            WebPage Review = await ChooseExport(Owner, ("secret", "SmtpPassword"), ("secret", "NtfyTopic"));
            Assert.That(Items(Review, "will-hold-secrets"), Is.EqualTo(new[] { "The SMTP password", "Ntfy's topic" }));
            Assert.That(Said(Review, "package-kind"), Is.EqualTo(TransferFlowWording.EncryptedPackage));
            List<XElement> Fields = FormOf(Review, "download")!.Descendants("input").Where(I => (string?)I.Attribute("type") == "password").ToList();
            Assert.That(Fields.Select(F => (string?)F.Attribute("name")), Is.EqualTo(new[] { "passphrase", "passphraseAgain" }));
            Assert.That(Fields.All(F => F.Attribute("value") == null && (string?)F.Attribute("autocomplete") == "new-password"), Is.True);
            var Answers = new List<WebPage>();
            foreach ((string First, string Again, string Words) in new[]
            {
                ("short", "short", TransferWording.Passphrase(TransferProblem.PassphraseTooShort).Message),
                (Passphrase, WrongPassphrase, TransferFlowWording.PassphrasesDiffer)
            })
            {
                WebPage Posted = await Download(Owner, true, First, Again);
                Answers.Add(Posted);
                WebPage Again_ = await Owner.Get(Address);
                Answers.Add(Again_);
                Assert.That(Notice(Again_), Is.EqualTo("Error: " + Words));
                Assert.That(FormOf(Again_, "download")!.Descendants("input").Where(I => (string?)I.Attribute("type") == "password").All(F => F.Attribute("value") == null), Is.True, "never filled in again");
            }
            WebPage File_ = await Download(Owner, true, Passphrase, Passphrase);
            Assert.That(File_.Status, Is.EqualTo(HttpStatusCode.OK));
            Answers.Add(File_);
            Answers.Add(await Owner.Get(Address));
            TransferReadResult Opened = TransferPackageReader.Open(File_.Bytes);
            Assert.That(Opened.Locked, Is.Not.Null, "encrypted");
            Assert.That(TransferPackageReader.Unlock(Opened.Locked!, WrongPassphrase).Package, Is.Null);
            TransferPackage Unlocked = TransferPackageReader.Unlock(Opened.Locked!, Passphrase).Package!;
            Assert.That(Unlocked.Entries.Single(E => E.Kind == TransferEntryKind.SecretSmtpPassword).Text, Is.EqualTo(SmtpCanary));
            Assert.That(Unlocked.Entries.Single(E => E.Kind == TransferEntryKind.SecretNtfyTopic).Text, Is.EqualTo(TopicCanary));
            AssertNoCanary("the encrypted package's bytes", System.Text.Encoding.UTF8.GetString(File_.Bytes));
            foreach (WebPage Answer in Answers)
            {
                AssertNoCanary("an answer", Answer == File_ ? string.Join("\n", Answer.Response.Headers.Concat(Answer.Response.Content.Headers).Select(H => H.Key + ": " + string.Join(",", H.Value))) : Everything(Answer));
            }
            AssertNoCanary("the console", string.Join("\n", S.Host.Lines.Concat(S.Host.Warnings).Concat(S.Host.Errors)));
            string Memory = string.Join("\n", StringsOf(OnlyWorkspace(S)));
            Assert.That(Memory, Does.Not.Contain(Passphrase).And.Not.Contain(WrongPassphrase), "no passphrase in the session's memory");
            AssertNoCanary("the transfer's state", string.Join("\n", StringsOf(OnlyWorkspace(S).Transfer)));
        }

        // An unsaved change in the session's settings or search forms refuses the export at its start and again at the download, in the
        // core's words; the saved files are what an export holds
        [Test]
        public async Task Export_AnUnsavedChange_RefusesIt_AtItsStartAndAgainAtTheDownload()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            WebPage Review = await ChooseExport(Owner);
            await Owner.Post("/settings/general", SettingsForm.Fields(await Owner.Get("/settings/general"), "check", ("f.refreshRidbDataDayInterval", "12")).ToArray());
            Assert.That(OnlyWorkspace(S).HasUnsavedChanges, Is.True);
            WebPage Refused = await Download(Owner);
            Assert.That(Refused.Status, Is.EqualTo(HttpStatusCode.Redirect));
            Assert.That(Notice(await Owner.Get(Address)), Is.EqualTo("Error: " + TransferFlowWording.ExportUnsaved));
            await Act(Owner, "cancel");
            WebPage AtStart = await Act(Owner, "export");
            Assert.That(Notice(AtStart), Is.EqualTo("Error: " + TransferFlowWording.ExportUnsaved));
            Assert.That(FormOf(AtStart, "choose"), Is.Null);
            await Owner.Post("/settings/general", SettingsForm.Fields(await Owner.Get("/settings/general"), "revert").ToArray());
            Assert.That(OnlyWorkspace(S).HasUnsavedChanges, Is.False);
            await ChooseExport(Owner);
            WebPage File_ = await Download(Owner);
            Assert.That(TransferPackageReader.Open(File_.Bytes).Package!.Entries.Single(E => E.Name == "General.yaml").Text,
                Does.Contain("refreshRidbDataDayInterval: 30").And.Not.Contain("refreshRidbDataDayInterval: 12"), "the saved file, never the unsaved change");
        }
    }
}
