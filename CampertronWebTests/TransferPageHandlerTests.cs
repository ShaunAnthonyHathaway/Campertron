using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Http;
using CampertronWeb.Pages;
using static CampertronWebTests.SystemPageTests;

namespace CampertronWebTests
{
    // Export and Import's limits and steps under TD-71's correction (D139 unchanged): the transfer page's own limits count every form
    // of an address, a refused one too (by the handler a page would run, the same rule they always had); an address that names its
    // handler twice is refused before the step: no step begins, no upload is read, no passphrase is tried, nothing is applied. The
    // upload's larger body is still its own alone, in every form of its address.
    public partial class TransferPageTests
    {
        // the upload's multipart body, as Upload sends it, to an address of the test's choice
        private static async Task<WebPage> UploadTo(Browser Owner, string Query, byte[] Bytes)
        {
            WebPage Page = await Owner.Get(Address);
            var Content = new MultipartFormDataContent();
            Content.Add(new StringContent(Owner.Token!), "__RequestVerificationToken");
            Content.Add(new StringContent(StateOf(Page, "upload")), "state");
            var File_ = new ByteArrayContent(Bytes);
            File_.Headers.ContentType = new MediaTypeHeaderValue("application/json");
            Content.Add(File_, "package", "Campertron settings.json");
            var Request = new HttpRequestMessage(HttpMethod.Post, Address + Query) { Content = Content };
            Request.Headers.TryAddWithoutValidation("Origin", Owner.Origin);
            return await Owner.Send(Request);
        }

        private static void AssertRefusedHandler(WebPage Page, string What)
        {
            Assert.That(Page.Status, Is.EqualTo(HttpStatusCode.BadRequest), What);
            Assert.That(Page.Text(), Does.Contain(WebFixedPages.For(400).Text), What);
            AssertNoCanary(What, Everything(Page));
        }

        // An address that repeats its handler begins no step, reads no upload, tries no passphrase and applies nothing; the page's own
        // address in another case still takes each step, as before
        [Test]
        public async Task ARepeatedHandler_BeginsNoStep_ReadsNoUpload_TriesNoPassphrase_AndAppliesNothing()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            Dictionary<string, string> Before = Contents(S.Folder);
            WebPage Start = await Owner.Get(Address);
            AssertRefusedHandler(await Owner.Post(Address + "?handler=export&handler=export", ("state", StateOf(Start, "export"))), "an export begun twice");
            AssertRefusedHandler(await Owner.Post(Address + "?handler=import&handler=", ("state", StateOf(Start, "import"))), "an import with an empty name");
            Assert.That(OnlyWorkspaces(S).All(W => W.Transfer.Stage == WebTransferStage.Start), Is.True, "no step began");

            byte[] Bytes = Made(true, General(), Email(), SmtpSecret());
            await Act(Owner, "import");
            AssertRefusedHandler(await UploadTo(Owner, "?handler=upload&handler=upload", Bytes), "an upload named twice");
            AssertRefusedHandler(await UploadTo(Owner, "?handler=upload&handler=unlock", Bytes), "an upload and a passphrase");
            Assert.That(FormOf(await Owner.Get(Address), "upload"), Is.Not.Null, "still the upload's step: nothing was read");
            WebPage Uploaded = await UploadTo(Owner, "?handler=UPLOAD", Bytes);
            Assert.That((Uploaded.Status, Uploaded.Location), Is.EqualTo((HttpStatusCode.Redirect, Address)), "the upload's own address in another case");

            WebPage Asked = await Owner.Get(Address);
            Assert.That(FormOf(Asked, "unlock"), Is.Not.Null);
            AssertRefusedHandler(await Owner.Post(Address + "?handler=unlock&handler=unlock", ("state", StateOf(Asked, "unlock")), ("passphrase", Passphrase)), "a passphrase named twice");
            Assert.That(FormOf(await Owner.Get(Address), "unlock"), Is.Not.Null, "still the passphrase's step: nothing was tried");
            WebPage Unlocked = await Owner.Post(Address + "?handler=%75nlock", ("state", StateOf(await Owner.Get(Address), "unlock")), ("passphrase", Passphrase));
            Assert.That((Unlocked.Status, Unlocked.Location), Is.EqualTo((HttpStatusCode.Redirect, Address)), "the passphrase's own address, encoded");
            Assert.That(FormOf(await Owner.Get(Address), "select"), Is.Not.Null, "the choices");

            WebPage Shown = await Preview(Owner);
            Assert.That(FormOf(Shown, "apply"), Is.Not.Null);
            AssertRefusedHandler(await Owner.Post(Address + "?handler=apply&handler=apply", ("state", StateOf(Shown, "apply")), ("confirm", TransferModel.ConfirmValue)), "an apply named twice");
            AssertRefusedHandler(await Owner.Post(Address + "?handler=cancel&handler=apply", ("state", StateOf(Shown, "apply")), ("confirm", TransferModel.ConfirmValue)), "a cancel and an apply");
            Assert.That(Contents(S.Folder), Is.EqualTo(Before), "nothing applied");
            Assert.That(FormOf(await Owner.Get(Address), "apply"), Is.Not.Null, "the preview is still the session's, once");
            WebPage Applied = await Apply(Owner);
            Assert.That(Said(Applied, "result"), Is.EqualTo("Info: " + CampertronLibrary.function.Transfer.Apply.TransferImportWording.Applied), "the page's own Apply, once");
            AssertNoCanary("the console", string.Join("\n", S.Host.Lines.Concat(S.Host.Warnings).Concat(S.Host.Errors)));
        }

        // The passphrase's limit (each a key derivation of 600,000 iterations) and the page's own count every form of their addresses,
        // a refused one as the handler it names first: no form gives a passphrase or an action a partition of its own. (Each on a web
        // UI of its own: a request one limit refuses is counted again by the limits before it, ASP.NET Core's own second attempt)
        [Test]
        public async Task TheTransferLimits_CountEveryFormOfTheirAddresses_ARefusedOneToo()
        {
            await using (SystemHost S = await SystemHost.Start(More: Settings => Settings.RateWindow = Window))
            {
                using Browser First = await S.Host.SignedIn();
                using Browser Second = await S.Host.SignedIn();
                string[] Derivations = { "?handler=UNLOCK", "?handler=%75nlock", "?handler=unlock&handler=unlock", "?handler=Download", "?handler=download&handler=x" };
                Assert.That(Derivations, Has.Length.EqualTo(CampertronWebHost.PassphraseChecksPerClient));
                for (int i = 0; i < Derivations.Length; i++)
                {
                    WebPage Posted = await (i % 2 == 0 ? First : Second).Post(Address + Derivations[i], ("state", "x"), ("passphrase", WrongPassphrase));
                    Assert.That(Posted.Status, Is.Not.EqualTo(HttpStatusCode.TooManyRequests), Derivations[i]);
                }
                foreach (string Query in new[] { "?handler=unlock", "?handler=DOWNLOAD", "?handler=unlock&handler=apply" })
                {
                    Assert.That((await First.Post(Address + Query, ("state", "x"), ("passphrase", Passphrase))).Status, Is.EqualTo(HttpStatusCode.TooManyRequests), "the passphrases' limit: " + Query);
                }
                Assert.That((await Second.Post(Address + "?handler=cancel", ("state", "x"))).Status, Is.Not.EqualTo(HttpStatusCode.TooManyRequests), "the page's other actions are not the passphrases'");
            }
            await using (SystemHost S = await SystemHost.Start(More: Settings => Settings.RateWindow = Window))
            {
                using Browser First = await S.Host.SignedIn();
                using Browser Second = await S.Host.SignedIn();
                string[] Others = { "?handler=cancel", "?handler=CHOOSE", "?handler=back&handler=back", "?handler=&handler=export", "?handler=made-up", "?handler=%65xport", "?handler=apply&handler=apply" };
                for (int i = 0; i < CampertronWebHost.TransferActionsPerClient; i++)
                {
                    Assert.That((await (i % 2 == 0 ? Second : First).Post(Address + Others[i % Others.Length], ("state", "x"))).Status, Is.Not.EqualTo(HttpStatusCode.TooManyRequests), Others[i % Others.Length]);
                }
                Assert.That((await Second.Post(Address + "?handler=export", ("state", "x"))).Status, Is.EqualTo(HttpStatusCode.TooManyRequests), "the page's own limit, every form counted");
                Assert.That(OnlyWorkspaces(S).All(W => W.Transfer.Stage == WebTransferStage.Start), Is.True, "nothing began");
                await First.Get("/settings/system");
                Assert.That((await First.Post("/settings/system?handler=theme", ("theme", "dark"))).Status, Is.EqualTo(HttpStatusCode.Redirect), "another page's limit is its own");
            }
        }

        // The larger body is the upload's alone: a multipart POST to the transfer page whose handler (its first name, any case) is
        // upload; every other request keeps the host's 1 MiB
        [TestCase("POST", "/settings/transfer", "?handler=upload", true, 1_114_112L)]
        [TestCase("POST", "/settings/transfer", "?handler=UPLOAD", true, 1_114_112L)]
        [TestCase("POST", "/settings/transfer", "?handler=%75pload", true, 1_114_112L)]
        [TestCase("POST", "/settings/transfer", "?handler=upload&handler=x", true, 1_114_112L)]
        [TestCase("POST", "/settings/transfer", "?handler=x&handler=upload", true, 1_048_576L)]
        [TestCase("POST", "/settings/transfer", "?handler=export", true, 1_048_576L)]
        [TestCase("POST", "/settings/transfer", "?handler=upload", false, 1_048_576L)]
        [TestCase("POST", "/settings/general", "?handler=upload", true, 1_048_576L)]
        [TestCase("GET", "/settings/transfer", "?handler=upload", true, 1_048_576L)]
        public void TheUploadsLimit_IsTheUploadsAlone(string Method, string Path_, string Query, bool Multipart, long Limit)
        {
            HttpContext Context = WebHandlerTests.Request(Method, Path_, Query).HttpContext;
            Context.Request.ContentType = Multipart ? "multipart/form-data; boundary=x" : "application/x-www-form-urlencoded";
            Assert.That(WebTransferUploads.RequestLimit(Context), Is.EqualTo(Limit));
        }
    }
}
