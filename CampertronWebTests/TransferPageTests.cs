using System.Net;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text;
using System.Xml.Linq;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using CampertronLibrary.function.Transfer.Files;
using CampertronLibrary.function.Transfer.Flow;
using CampertronLibrary.function.RecDotOrg.search;
using CampertronWeb.Pages;
using static CampertronWebTests.SystemPageTests;

namespace CampertronWebTests
{
    // Export and Import in the web UI (v0.4.0's phase 19, D139): the transfer page over the shared transfer core, led to by the
    // system page's card. The real web UI on loopback with a settings folder of its own; packages the shared writer makes in the
    // test; nothing reaches another computer, a real settings folder or the user's home folder. Canaries stand for every secret and
    // passphrase, and every answer, console line and the session's memory are searched for them.
    public partial class TransferPageTests
    {
        internal const string Address = "/settings/transfer";
        internal const string SmtpCanary = "cnry-smtp-password-7731";
        internal const string TopicCanary = "cnry-ntfy-topic-5521";
        internal const string TokenCanary = "cnry-ntfy-token-9043";
        internal const string EnvCanary = "cnry-environment-6650";
        internal const string Passphrase = "cnry-passphrase-correct-horse";
        internal const string WrongPassphrase = "cnry-passphrase-wrong-staple";
        internal static readonly TimeSpan Long = TimeSpan.FromSeconds(30);

        private Action<string, string?> OriginalStep = null!;
        private Func<string, string?> OriginalSmtpEnvironment = null!;
        private Func<string, string?> OriginalNtfyEnvironment = null!;

        [SetUp]
        public void SetUp()
        {
            OriginalStep = TransferApply.Step;
            OriginalSmtpEnvironment = SmtpPassword.GetEnvironment;
            OriginalNtfyEnvironment = NtfyToken.GetEnvironment;
            TransferApply.Step = (Name, Path_) => { };
            SmtpPassword.GetEnvironment = Name => null;
            NtfyToken.GetEnvironment = Name => null;
        }

        [TearDown]
        public void TearDown()
        {
            TransferApply.Step = OriginalStep;
            SmtpPassword.GetEnvironment = OriginalSmtpEnvironment;
            NtfyToken.GetEnvironment = OriginalNtfyEnvironment;
        }

        // ---- the scene ----

        internal const string GeneralText = "outputTo: Console\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: 2026-11-20T00:00:00.0000000Z\nautoRefresh: false\n";
        internal const string EmailText = "smtpServer: mail.example.invalid\nsmtpPort: 587\nsmtpUsername: camper\nsmtpPassword: " + SmtpCanary
            + "\nsendToAddressList:\n  - camper@example.invalid\nsendFromAddress: camper@example.invalid\n";
        internal const string NtfyText = "enabled: true\nserver: https://ntfy.example.invalid\ntopic: " + TopicCanary + "\n";
        internal const string WebText = "passwordProtection: true\n";

        // a web UI with a password, a settings folder with General.yaml, Email.yaml (a plain-text password), Ntfy.yaml (a topic),
        // Web.yaml, two search files and Camp.History, and a signed-in browser
        internal static async Task<(SystemHost S, Browser Owner)> Scene(bool Files = true, Func<SearchRunPlan, IProgress<SearchProgress>?, CancellationToken, SearchHostOptions?, SearchRunResult>? Run = null,
            Action<WebHostSettings>? More = null, string WebYaml = WebText)
        {
            SystemHost S = await SystemHost.Start(WebYaml: WebYaml, Run: Run, More: Settings =>
            {
                //the flows walk through many steps: the rate limits' own tests keep the real numbers
                Settings.TransferActionsPerClient = 1000;
                Settings.PassphraseChecksPerClient = 1000;
                Settings.PassphraseChecksInAll = 1000;
                More?.Invoke(Settings);
            });
            File.WriteAllText(S.In("General.yaml"), GeneralText);
            if (Files)
            {
                File.WriteAllText(S.In("Email.yaml"), EmailText);
                WriteOwnerOnly(S.In("Ntfy.yaml"), NtfyText);
                File.WriteAllText(S.In("Alpha.yaml"), ResultsPageTests.Search("First trip"));
                File.WriteAllText(S.In("Bravo.yaml"), ResultsPageTests.Search("Second trip", AutoRun: false));
                Directory.CreateDirectory(S.In("Camp.History"));
                File.WriteAllText(Path.Join(S.In("Camp.History"), "marker"), "x");
            }
            Browser Owner = await S.Host.SignedIn();
            return (S, Owner);
        }

        internal static void WriteOwnerOnly(string Path_, string Text)
        {
            File.WriteAllText(Path_, Text);
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(Path_, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            }
        }

        // every file and folder of the settings folder (its keys and password file included), by content
        internal static Dictionary<string, string> Snapshot(string Folder) => Directory.GetFileSystemEntries(Folder, "*", SearchOption.AllDirectories)
            .ToDictionary(P => Path.GetRelativePath(Folder, P).Replace('\\', '/'), P => File.Exists(P) ? System.Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(P))) : "folder");

        // the settings and search files by content only (an apply leaves the safe writer's .bak, its backup set and its lock file)
        internal static Dictionary<string, string> Contents(string Folder) => Snapshot(Folder)
            .Where(P => !P.Key.Contains('/') && !P.Key.EndsWith(".bak", StringComparison.Ordinal) && P.Key != TransferApplyLock.FileName && P.Value != "folder")
            .ToDictionary(P => P.Key, P => P.Value);

        // a package the shared writer makes (plain, or encrypted with the test's passphrase)
        internal static byte[] Made(bool Encrypted, params (TransferEntryKind Kind, string Name, string Text)[] Entries)
        {
            TransferPackage? Package_ = TransferPackage.Create("0.4.0-test", Entries, out TransferFailure? Failure);
            Assert.That(Failure, Is.Null, "the test's package");
            TransferWriteResult Written = Encrypted ? TransferPackageWriter.WriteEncrypted(Package_!, Passphrase) : TransferPackageWriter.WritePlain(Package_!);
            Assert.That(Written.Failure, Is.Null);
            return Written.Bytes!;
        }

        internal const string ImportedGeneral = "outputTo: HtmlFile\nrefreshRidbDataDayInterval: 12\nautoRefresh: false\n";
        internal const string ImportedSearch = "displayName: Imported trip\nautoRun: false\ncampgroundID: '232447'\ntotalHumans: 2\nsearchBy: DaysOut\nsearchValue: 10\n";
        internal static (TransferEntryKind, string, string) General(string Text = ImportedGeneral) => (TransferEntryKind.General, "General.yaml", Text);
        internal static (TransferEntryKind, string, string) Email(string Text = "smtpServer: mail.imported.invalid\nsmtpPort: 587\nsmtpUsername: imported\nsendToAddressList:\n  - imported@example.invalid\nsendFromAddress: imported@example.invalid\n") =>
            (TransferEntryKind.Email, "Email.yaml", Text);
        internal static (TransferEntryKind, string, string) Search(string Name, string Text = ImportedSearch) => (TransferEntryKind.Search, Name, Text);
        internal static (TransferEntryKind, string, string) SmtpSecret(string Value = "cnry-imported-password-31") => (TransferEntryKind.SecretSmtpPassword, "smtpPassword", Value);

        // ---- the page ----

        internal static XElement? FormOf(WebPage Page, string Handler) =>
            Page.Xml().Descendants("form").SingleOrDefault(F => (string?)F.Attribute("action") == Address + "?handler=" + Handler);

        internal static string StateOf(WebPage Page, string Handler) =>
            (string)FormOf(Page, Handler)!.Descendants("input").Single(I => (string?)I.Attribute("name") == "state").Attribute("value")!;

        // the check boxes of a form as a browser sends them: every checked one that is not disabled
        internal static List<(string, string)> Checked(WebPage Page, string Handler) => FormOf(Page, Handler)!.Descendants("input")
            .Where(I => (string?)I.Attribute("type") == "checkbox" && (string?)I.Attribute("checked") == "checked" && I.Attribute("disabled") == null)
            .Select(I => ((string)I.Attribute("name")!, (string)I.Attribute("value")!)).ToList();

        internal static string? Notice(WebPage Page) => Page.Xml().Descendants().SingleOrDefault(E => (string?)E.Attribute("id") == "page-notice")?.Value.Trim();
        internal static string? Said(WebPage Page, string Id) => Page.Xml().Descendants().SingleOrDefault(E => (string?)E.Attribute("id") == Id)?.Value.Trim();
        // a list's items, in order
        internal static List<string> Items(WebPage Page, string Id) =>
            Page.Xml().Descendants().Single(E => (string?)E.Attribute("id") == Id).Elements("li").Select(Li => Li.Value.Trim()).ToList();

        internal static string? Focused(WebPage Page) => (string?)Page.Xml().Descendants().SingleOrDefault(E => E.Attribute("autofocus") != null)?.Attribute("id");

        // an action of the page the browser shows now (its form's state unless one is given), then the page the redirect leads to
        internal static async Task<WebPage> Act(Browser Owner, string Handler, params (string, string)[] Fields) => await ActWith(Owner, Handler, null, Fields);

        internal static async Task<WebPage> ActWith(Browser Owner, string Handler, string? State, params (string, string)[] Fields)
        {
            WebPage Page = await Owner.Get(Address);
            string Sent = State ?? StateOf(Page, Handler);
            WebPage Posted = await Owner.Post(Address + "?handler=" + Handler, new[] { ("state", Sent) }.Concat(Fields).ToArray());
            Assert.That((Posted.Status, Posted.Location), Is.EqualTo((HttpStatusCode.Redirect, Address)), Posted.Body);
            return await Owner.Get(Address);
        }

        // the export's choices as the page offers them, then Continue
        internal static async Task<WebPage> ChooseExport(Browser Owner, params (string, string)[] Extra)
        {
            WebPage Choices = await Act(Owner, "export");
            Assert.That(FormOf(Choices, "choose"), Is.Not.Null, Choices.Body);
            return await Act(Owner, "choose", Checked(Choices, "choose").Concat(Extra).Append(("action", "continue")).ToArray());
        }

        // Download the settings package from the review the browser shows now: the answer as it came (no redirect when it is the file)
        internal static async Task<WebPage> Download(Browser Owner, bool Confirm = true, string? First = null, string? Again = null)
        {
            WebPage Review = await Owner.Get(Address);
            var Fields = new List<(string, string)> { ("state", StateOf(Review, "download")) };
            if (Confirm)
            {
                Fields.Add(("confirm", TransferModel.ConfirmValue));
            }
            if (First != null)
            {
                Fields.Add(("passphrase", First));
            }
            if (Again != null)
            {
                Fields.Add(("passphraseAgain", Again));
            }
            return await Owner.Post(Address + "?handler=download", Fields.ToArray());
        }

        // the upload of a file's bytes (null: the field without a file, as a browser sends it when none was chosen), with the page's
        // token and state, the browser's name and type of the file; More adds parts
        internal static async Task<WebPage> Upload(Browser Owner, byte[]? Bytes, string FileName = "Campertron settings.json", string ContentType = "application/json",
            string? State = null, Action<MultipartFormDataContent>? More = null, bool WithFile = true)
        {
            WebPage Page = await Owner.Get(Address);
            var Content = new MultipartFormDataContent();
            Content.Add(new StringContent(Owner.Token!), "__RequestVerificationToken");
            Content.Add(new StringContent(State ?? StateOf(Page, "upload")), "state");
            if (WithFile)
            {
                var File_ = new ByteArrayContent(Bytes ?? Array.Empty<byte>());
                File_.Headers.ContentType = new MediaTypeHeaderValue(Bytes == null ? "application/octet-stream" : ContentType);
                if (Bytes == null)
                {
                    //what a browser sends for a file field with no file chosen: an empty name and nothing in it
                    File_.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data") { Name = "\"package\"", FileName = "\"\"" };
                    Content.Add(File_);
                }
                else
                {
                    Content.Add(File_, "package", FileName);
                }
            }
            More?.Invoke(Content);
            var Request = new HttpRequestMessage(HttpMethod.Post, Address + "?handler=upload") { Content = Content };
            if (Owner.Origin != null)
            {
                Request.Headers.TryAddWithoutValidation("Origin", Owner.Origin);
            }
            return await Owner.Send(Request);
        }

        // Import settings…, the upload, and for an encrypted package its passphrase: the choices' page
        internal static async Task<WebPage> ImportToChoices(Browser Owner, byte[] Bytes, string? WithPassphrase = null)
        {
            await Act(Owner, "import");
            WebPage Uploaded = await Upload(Owner, Bytes);
            Assert.That((Uploaded.Status, Uploaded.Location), Is.EqualTo((HttpStatusCode.Redirect, Address)), Uploaded.Body);
            WebPage After = await Owner.Get(Address);
            if (WithPassphrase != null)
            {
                Assert.That(FormOf(After, "unlock"), Is.Not.Null, "the passphrase's step: " + Notice(After));
                After = await Act(Owner, "unlock", ("passphrase", WithPassphrase));
            }
            Assert.That(FormOf(After, "select"), Is.Not.Null, "the choices: " + Notice(After));
            return After;
        }

        // Show what the import would change, with the check boxes as the page offers them (Change: the boxes to leave out)
        internal static async Task<WebPage> Preview(Browser Owner, params string[] LeaveOut)
        {
            WebPage Choices = await Owner.Get(Address);
            List<(string, string)> Boxes = Checked(Choices, "select").Where(B => !LeaveOut.Contains(B.Item2)).ToList();
            return await Act(Owner, "select", Boxes.Append(("action", "show")).ToArray());
        }

        internal static Task<WebPage> Apply(Browser Owner, bool Confirm = true) =>
            Confirm ? Act(Owner, "apply", ("confirm", TransferModel.ConfirmValue)) : Act(Owner, "apply");

        // every text a page says to a reader or a screen reader: its text and its attributes' values
        internal static string Everything(WebPage Page) => Page.Body + "\n" + string.Join("\n", Page.Response.Headers.Concat(Page.Response.Content.Headers).Select(H => H.Key + ": " + string.Join(",", H.Value)));

        internal static void AssertNoCanary(string What, string Text, params string[] More)
        {
            foreach (string Canary in new[] { SmtpCanary, TopicCanary, TokenCanary, EnvCanary, Passphrase, WrongPassphrase }.Concat(More))
            {
                Assert.That(Text, Does.Not.Contain(Canary), What + " holds a canary");
            }
        }

        internal static void AssertNoPathOrRawContent(SystemHost S, string What, string Text)
        {
            Assert.That(Text, Does.Not.Contain(S.Folder).And.Not.Contain(Path.GetFileName(S.Folder)).And.Not.Contain(Path.GetTempPath().TrimEnd('/', '\\')), What + ": a path");
            Assert.That(Text, Does.Not.Contain("campertronSettingsPackage").And.Not.Contain("smtpServer:").And.Not.Contain("Exception").And.Not.Contain("   at "), What + ": raw content or an exception");
        }

        // the session's memory, searched for a canary: every object reachable from the session's workspace (its fields, lists and
        // dictionaries), to a depth that covers the transfer's state
        internal static List<string> StringsOf(object Root, int Depth = 8)
        {
            var Found = new List<string>();
            var Seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
            void Walk(object? O, int Left)
            {
                if (O == null || Left < 0 || O is Type || O is Delegate || O is Assembly || O is MemberInfo || O is SemaphoreSlim || O is Thread || O is Task)
                {
                    return;
                }
                if (O is string Text)
                {
                    Found.Add(Text);
                    return;
                }
                if (O is byte[] Bytes)
                {
                    Found.Add(Encoding.UTF8.GetString(Bytes));
                    return;
                }
                Type T = O.GetType();
                if (T.IsPrimitive || T.IsEnum || O is decimal || O is DateTime || O is TimeSpan || !Seen.Add(O))
                {
                    return;
                }
                if (O is System.Collections.IEnumerable Many)
                {
                    foreach (object? One in Many)
                    {
                        Walk(One, Left - 1);
                    }
                }
                for (Type? At = T; At != null && At != typeof(object); At = At.BaseType)
                {
                    foreach (FieldInfo F in At.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    {
                        Walk(F.GetValue(O), Left - 1);
                    }
                }
            }
            Walk(Root, Depth);
            return Found;
        }

        internal static WebSettingsWorkspaces.Workspace OnlyWorkspace(SystemHost S)
        {
            var Spaces = (Dictionary<string, WebSettingsWorkspaces.Workspace>)typeof(WebSettingsWorkspaces).GetField("_Spaces", BindingFlags.Instance | BindingFlags.NonPublic)!
                .GetValue(S.Host.Service<WebSettingsWorkspaces>())!;
            return Spaces.Values.Single();
        }

        // ---- the place, the access and a GET ----

        // The system page holds the card after the campground data (no destination of its own in the web UI's navigation); showing the
        // card or the transfer page reads no secret, makes no package, takes no lock and writes nothing; the transfer page is in the
        // settings area, its row's System current
        [Test]
        public async Task TheCard_IsInSettingsSystem_AndShowingItOrThePageChangesNothing()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            Dictionary<string, string> Before = Snapshot(S.Folder);
            WebPage System_ = await Owner.Get("/settings/system");
            XElement Card = System_.Xml().Descendants("section").Single(E => (string?)E.Attribute("id") == "transfer");
            Assert.That(Card.Element("h2")!.Value, Is.EqualTo(WebTransferWording.Heading));
            Assert.That(Card.ElementsBeforeSelf("div").Any(D => (string?)D.Attribute("id") == "live-view"), Is.True, "after the campground data, outside the refresh's live part");
            Assert.That(Card.Descendants("form").Select(F => (string?)F.Attribute("action")), Is.EqualTo(new[] { Address + "?handler=export", Address + "?handler=import",
                Address + "?handler=beamsend", Address + "?handler=beamreceive" }));
            Assert.That(Card.Descendants("button").Select(B => B.Value.Trim()), Is.EqualTo(new[] { WebTransferWording.ExportLabel, WebTransferWording.ImportLabel,
                WebTransferWording.SendBeamLabel, WebTransferWording.ReceiveBeamLabel }));
            Assert.That(System_.Xml().Descendants("nav").Single(N => (string?)N.Attribute("aria-label") == "Campertron").Descendants("a").Select(A => A.Value),
                Is.EqualTo(new[] { "Start", "Searches", "Results", "Monitoring", "Settings", "Campgrounds", "Change password" }), "no new destination of the web UI's own");
            WebPage Page = await Owner.Get(Address);
            Assert.That(Page.Status, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(Page.Xml().Descendants("h1").Single().Value, Is.EqualTo(WebTransferWording.Heading));
            Assert.That(Page.Xml().Descendants("nav").Single(N => (string?)N.Attribute("aria-label") == "Settings").Descendants("a")
                .Single(A => (string?)A.Attribute("aria-current") == "page").Value, Is.EqualTo(SystemWording.Heading), "Settings > System");
            Assert.That(FormOf(Page, "export"), Is.Not.Null);
            Assert.That(FormOf(Page, "import"), Is.Not.Null);
            await Owner.Get(Address);
            Assert.That(Snapshot(S.Folder), Is.EqualTo(Before), "nothing read into, written, locked or backed up");
            Assert.That(S.Host.Service<WebMonitoring>().Controller.View().Phase, Is.EqualTo(MonitoringControlPhase.Idle), "no monitoring started");
            Assert.That(S.Fake.Calls, Is.EqualTo(0), "no refresh");
            Assert.That(S.Host.Lines.Concat(S.Host.Warnings).Concat(S.Host.Errors), Is.Empty, "no console line");
        }

        // The page and every action need the owner (a signed-in session), its antiforgery token and its Origin; no address holds a
        // step, a choice or a package; the step's token is random, not a digest of the package
        [Test]
        public async Task ThePage_NeedsTheOwner_TheAntiforgeryTokenAndTheOrigin_AndNoStateIsInAnAddressOrCookie()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            using Browser Stranger = S.Host.Browser();
            WebPage Asked = await Stranger.Get(Address);
            Assert.That((Asked.Status, Asked.Location), Is.EqualTo((HttpStatusCode.Redirect, "/signin?returnUrl=%2Fsettings%2Ftransfer")));
            await Stranger.Get("/signin");
            foreach (string Handler in new[] { "export", "import", "upload", "unlock", "apply", "download" })
            {
                WebPage Posted = await Stranger.Post(Address + "?handler=" + Handler, ("state", "x"));
                Assert.That((Posted.Status, Posted.Location), Is.EqualTo((HttpStatusCode.Redirect, "/signin")), Handler);
            }
            WebPage Page = await Owner.Get(Address);
            string State = StateOf(Page, "export");
            Assert.That(State, Does.Match("^[0-9a-f]{16}$"), "a random token of the step");
            Assert.That((await Owner.Post(Address + "?handler=export", ("state", State), ("__RequestVerificationToken", "made-up"))).Status, Is.EqualTo(HttpStatusCode.BadRequest), "antiforgery");
            string? Origin = Owner.Origin;
            Owner.Origin = "http://evil.example";
            Assert.That((await Owner.Post(Address + "?handler=export", ("state", State))).Status, Is.EqualTo(HttpStatusCode.Forbidden), "the Origin check");
            Owner.Origin = Origin;
            WebPage Choices = await Act(Owner, "export");
            foreach (XElement Form in Choices.Xml().Descendants("form").Where(F => ((string?)F.Attribute("action"))!.StartsWith(Address, StringComparison.Ordinal)))
            {
                Assert.That((string?)Form.Attribute("action"), Does.Match(@"^/settings/transfer\?handler=[a-z]+$"), "nothing but the handler in an address");
                Assert.That((string?)Form.Attribute("method"), Is.EqualTo("post"));
            }
            Assert.That(Choices.SetCookies.Where(C => !C.StartsWith("campertron-", StringComparison.Ordinal)), Is.Empty, "no cookie of its own");
            //a POST with the step's token in the address and not in the form does nothing (Razor Pages never reads it there)
            WebPage Offered = await Owner.Post(Address + "?handler=choose&state=" + StateOf(Choices, "choose"), ("action", "continue"));
            Assert.That(Offered.Location, Is.EqualTo(Address));
            Assert.That(Notice(await Owner.Get(Address)), Does.Contain(WebTransferWording.Stale));
            //nor does one whose token is not this step's: the step before's, or a made-up one. The page stays at the choices.
            //(Phase 23c: with any token taken as the step's, the control SX24, no test of this page's own steps failed.)
            foreach (string NotThisSteps in new[] { State, "x" })
            {
                WebPage Refused = await Owner.Post(Address + "?handler=choose", ("state", NotThisSteps), ("action", "continue"));
                Assert.That(Refused.Location, Is.EqualTo(Address), NotThisSteps);
                WebPage Shown = await Owner.Get(Address);
                Assert.That(Notice(Shown), Does.Contain(WebTransferWording.Stale), NotThisSteps);
                Assert.That(StateOf(Shown, "choose"), Does.Match("^[0-9a-f]{16}$").And.Not.EqualTo(NotThisSteps), "still at the choices, with their own token");
            }
        }

        // ---- the upload's limits ----

        // The upload alone may be larger than the host's limit: the core's 1 MiB and 64 KiB for its form; the host's own limit is
        // unchanged, for every other request
        [Test]
        public async Task TheUpload_HasItsOwnRequestLimit_AndNoOtherRequestsLimitChanged()
        {
            Assert.That(WebTransferUploads.UploadRequestBytes, Is.EqualTo(1_114_112).And.EqualTo(TransferFormat.MaxPackageBytes + 65_536));
            Assert.That(TransferFormat.MaxPackageBytes, Is.EqualTo(1_048_576));
            Assert.That(CampertronWebHost.MaxRequestBytes, Is.EqualTo(1_048_576), "the host's limit is unchanged");
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            await Act(Owner, "import");
            string Session = Owner.Cookie(S.Host.SessionCookie)!;
            string Form = Owner.Cookie(S.Host.FormCookie)!;
            string Head(string Target, long Length, string Type) => "POST " + Target + " HTTP/1.1\r\nHost: 127.0.0.1:" + S.Host.Port + "\r\nOrigin: http://127.0.0.1:" + S.Host.Port
                + "\r\nCookie: " + S.Host.SessionCookie + "=" + Session + "; " + S.Host.FormCookie + "=" + Form + "\r\nContent-Type: " + Type
                + "\r\nContent-Length: " + Length.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\r\nConnection: close\r\n\r\n";
            //a declared length above the upload's limit is refused before anything is read; one above the host's for any other request
            Assert.That(await RawRequest.Send(S.Host.Port, Head(Address + "?handler=upload", 1_114_113, "multipart/form-data; boundary=b")), Does.StartWith("HTTP/1.1 413"));
            Assert.That(await RawRequest.Send(S.Host.Port, Head(Address + "?handler=unlock", 1_048_577, "application/x-www-form-urlencoded")), Does.StartWith("HTTP/1.1 413"));
            Assert.That(await RawRequest.Send(S.Host.Port, Head("/settings/general", 1_048_577, "application/x-www-form-urlencoded")), Does.StartWith("HTTP/1.1 413"));
            Assert.That(await RawRequest.Send(S.Host.Port, Head(Address + "?handler=upload", 1_048_577, "application/x-www-form-urlencoded")), Does.StartWith("HTTP/1.1 413"),
                "the larger limit is the multipart upload's only");

            //a body of exactly the upload's limit is read (its file is more than the package limit: the core's refusal); one byte more is
            //Kestrel's refusal
            WebPage Page = await Owner.Get(Address);
            string State = StateOf(Page, "upload");
            byte[] Body(int FileBytes, out string Boundary)
            {
                Boundary = "campertron-test-boundary";
                string Start = "--" + Boundary + "\r\nContent-Disposition: form-data; name=\"__RequestVerificationToken\"\r\n\r\n" + Owner.Token + "\r\n--" + Boundary
                    + "\r\nContent-Disposition: form-data; name=\"state\"\r\n\r\n" + State + "\r\n--" + Boundary
                    + "\r\nContent-Disposition: form-data; name=\"package\"; filename=\"p.json\"\r\nContent-Type: application/json\r\n\r\n";
                string End = "\r\n--" + Boundary + "--\r\n";
                return Encoding.ASCII.GetBytes(Start).Concat(Enumerable.Repeat((byte)' ', FileBytes)).Concat(Encoding.ASCII.GetBytes(End)).ToArray();
            }
            async Task<WebPage> Send(byte[] Bytes, string Boundary)
            {
                var Request = new HttpRequestMessage(HttpMethod.Post, Address + "?handler=upload") { Content = new ByteArrayContent(Bytes) };
                Request.Content.Headers.ContentType = MediaTypeHeaderValue.Parse("multipart/form-data; boundary=" + Boundary);
                Request.Headers.TryAddWithoutValidation("Origin", Owner.Origin);
                return await Owner.Send(Request);
            }
            byte[] Probe = Body(0, out string B);
            int Room = (int)WebTransferUploads.UploadRequestBytes - Probe.Length;
            Assert.That(Room, Is.GreaterThan(TransferFormat.MaxPackageBytes), "the test's file is larger than a package can be");
            WebPage AtLimit = await Send(Body(Room, out B), B);
            Assert.That((AtLimit.Status, AtLimit.Location), Is.EqualTo((HttpStatusCode.Redirect, Address)), "a body of exactly the limit is read");
            Assert.That(Notice(await Owner.Get(Address)), Is.EqualTo("Error: " + TransferWording.Package(TransferProblem.TooLarge).Message), "the core's refusal, not the request's");
            State = StateOf(await Owner.Get(Address), "upload");
            //one byte more, written over a socket of its own: Kestrel answers 413 once the limit is passed and may close the connection
            //before the rest is sent, which a client sees as a reset rather than as the answer
            byte[] OverBody = Body(Room + 1, out B);
            string Answer = await SendOver(S, Owner, Encoding.ASCII.GetBytes(Head(Address + "?handler=upload", OverBody.Length, "multipart/form-data; boundary=" + B)).Concat(OverBody).ToArray());
            Assert.That(Answer, Does.StartWith("HTTP/1.1 413"), "one byte more is refused by the request's limit");
            AssertNoPathOrRawContent(S, "413", Answer);
            Assert.That(OnlyWorkspace(S).Transfer.Stage, Is.EqualTo(WebTransferStage.ImportUpload), "nothing kept");
        }

        // a request written over a socket, as much of it as the web UI takes, and its answer's text
        private static async Task<string> SendOver(SystemHost S, Browser Owner, byte[] Request)
        {
            using var Client = new System.Net.Sockets.TcpClient();
            await Client.ConnectAsync(IPAddress.Loopback, S.Host.Port);
            using System.Net.Sockets.NetworkStream Stream = Client.GetStream();
            try
            {
                for (int At = 0; At < Request.Length; At += 64 * 1024)
                {
                    await Stream.WriteAsync(Request.AsMemory(At, Math.Min(64 * 1024, Request.Length - At)));
                }
            }
            catch (IOException)
            {
                //the web UI stopped reading: its answer is already there
            }
            var Answer = new MemoryStream();
            byte[] Buffer = new byte[16 * 1024];
            using var Timeout = new CancellationTokenSource(Long);
            try
            {
                int Read;
                while ((Read = await Stream.ReadAsync(Buffer, Timeout.Token)) > 0)
                {
                    Answer.Write(Buffer, 0, Read);
                }
            }
            catch (IOException)
            {
                //the connection closed after the answer
            }
            return Encoding.UTF8.GetString(Answer.ToArray());
        }

        // The package's limit is the core's: a file of exactly 1 MiB is read (and judged by the reader), one byte more is the core's
        // refusal although the request is within its own limit; no name, extension, type or length the browser gives is trusted
        [Test]
        public async Task ThePackagesLimit_IsTheCoresOwn_AndNoNameExtensionTypeOrLengthIsTrusted()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            await Act(Owner, "import");
            byte[] Exactly = Enumerable.Repeat((byte)' ', TransferFormat.MaxPackageBytes).ToArray();
            Assert.That((await Upload(Owner, Exactly)).Status, Is.EqualTo(HttpStatusCode.Redirect));
            Assert.That(Notice(await Owner.Get(Address)), Is.EqualTo("Error: " + TransferWording.Package(TransferProblem.NotAPackage).Message), "read, then judged by the reader");
            byte[] OneMore = Enumerable.Repeat((byte)' ', TransferFormat.MaxPackageBytes + 1).ToArray();
            await Upload(Owner, OneMore);
            Assert.That(Notice(await Owner.Get(Address)), Is.EqualTo("Error: " + TransferWording.Package(TransferProblem.TooLarge).Message));

            //a package under any name, extension and type is read by its content; the browser's name is never shown
            await Act(Owner, "cancel");
            byte[] Package_ = Made(false, General(), Search("Imported.yaml"));
            foreach ((string Name, string Type) in new[] { ("anything.exe", "text/html"), ("no extension", "application/x-msdownload"), ("../../etc/passwd", "image/png") })
            {
                await Owner.Get(Address);
                WebPage Choices = await ImportToChoicesNamed(Owner, Package_, Name, Type);
                Assert.That(Said(Choices, "package-holds"), Is.EqualTo(TransferFlowWording.Holds(1, 1, 0)), Name);
                Assert.That(Choices.Body, Does.Not.Contain(Name).And.Not.Contain("etc/passwd"), "the browser's file name is never shown");
                await Act(Owner, "cancel");
            }
            //a non-package under the suggested name is not a package
            await Act(Owner, "import");
            await Upload(Owner, Encoding.UTF8.GetBytes("outputTo: Console\n"), TransferPackageFile.SuggestedFileName);
            Assert.That(Notice(await Owner.Get(Address)), Is.EqualTo("Error: " + TransferWording.Package(TransferProblem.NotAPackage).Message));
        }

        private static async Task<WebPage> ImportToChoicesNamed(Browser Owner, byte[] Bytes, string Name, string Type)
        {
            await Act(Owner, "import");
            WebPage Uploaded = await Upload(Owner, Bytes, Name, Type);
            Assert.That(Uploaded.Status, Is.EqualTo(HttpStatusCode.Redirect));
            return await Owner.Get(Address);
        }

        // Exactly one file: none chosen is said in words; a second file, a field the form does not have, a field sent twice, a file
        // name beyond its bound, a text field beyond its bound, a malformed body and a multipart body to another handler are refused
        // (the fixed page) with nothing kept; the upload is read in memory, never into a temporary file of the framework's
        [Test]
        public async Task TheUpload_TakesExactlyOneFile_InMemory_AndRefusesAnythingElseSafely()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            await Act(Owner, "import");
            Assert.That((await Upload(Owner, null)).Status, Is.EqualTo(HttpStatusCode.Redirect));
            Assert.That(Notice(await Owner.Get(Address)), Is.EqualTo("Error: " + WebTransferWording.NoFile), "the field without a file");
            Assert.That((await Upload(Owner, null, WithFile: false)).Status, Is.EqualTo(HttpStatusCode.Redirect));
            Assert.That(Notice(await Owner.Get(Address)), Is.EqualTo("Error: " + WebTransferWording.NoFile), "no file field");
            byte[] Package_ = Made(false, General());
            var Refused = new List<(string What, Action<MultipartFormDataContent> More, string Name)>
            {
                ("a second file", C => C.Add(new ByteArrayContent(Package_), "package", "second.json"), "p.json"),
                ("a file in another field", C => C.Add(new ByteArrayContent(Package_), "other", "other.json"), "p.json"),
                ("a field the form does not have", C => C.Add(new StringContent("x"), "path"), "p.json"),
                ("a field sent twice", C => C.Add(new StringContent("x"), "state"), "p.json"),
                ("a file name beyond its bound", C => { }, new string('n', WebTransferUploads.MaxFileNameLength + 1) + ".json"),
                ("a text field beyond its bound", C => { }, "p.json"),
            };
            foreach ((string What, Action<MultipartFormDataContent> More, string Name) in Refused)
            {
                //a state of one byte more than a text field may hold (the page would call it out of date: a bound refuses it first)
                string? Long = What == "a text field beyond its bound" ? new string('x', WebTransferUploads.MaxFieldBytes + 1) : null;
                WebPage Answer = await Upload(Owner, Package_, Name, State: Long, More: More);
                Assert.That(Answer.Status, Is.EqualTo(HttpStatusCode.BadRequest), What);
                AssertNoPathOrRawContent(S, What, Answer.Body);
                Assert.That(OnlyWorkspace(S).Transfer.Stage, Is.EqualTo(WebTransferStage.ImportUpload), What + ": nothing kept");
            }
            //a malformed body (no closing boundary), and a multipart body to another handler, which is refused before it is read
            WebPage Page = await Owner.Get(Address);
            var Broken = new HttpRequestMessage(HttpMethod.Post, Address + "?handler=upload") { Content = new StringContent("--b\r\nContent-Disposition: form-data; name=\"state\"\r\n\r\nx") };
            Broken.Content.Headers.ContentType = MediaTypeHeaderValue.Parse("multipart/form-data; boundary=b");
            Broken.Headers.TryAddWithoutValidation("Origin", Owner.Origin);
            Assert.That((await Owner.Send(Broken)).Status, Is.EqualTo(HttpStatusCode.BadRequest), "a malformed body");
            foreach (string Handler in new[] { "unlock", "apply", "select", "Upload&handler=upload" })
            {
                var Other = new HttpRequestMessage(HttpMethod.Post, Address + "?handler=" + (Handler == "Upload&handler=upload" ? "apply&handler=upload" : Handler))
                {
                    Content = new MultipartFormDataContent { { new StringContent(Owner.Token!), "__RequestVerificationToken" }, { new ByteArrayContent(Package_), "package", "p.json" } }
                };
                Other.Headers.TryAddWithoutValidation("Origin", Owner.Origin);
                Assert.That((await Owner.Send(Other)).Status, Is.EqualTo(HttpStatusCode.BadRequest), "a multipart body to " + Handler);
            }

            //no temporary file of the framework's while a large upload is read, and nothing new in the settings folder
            Dictionary<string, string> Before = Snapshot(S.Folder);
            var Created = new List<string>();
            using (var Watcher = new FileSystemWatcher(Path.GetTempPath()) { IncludeSubdirectories = false, EnableRaisingEvents = true })
            {
                Watcher.Created += (Sender, E) => { lock (Created) { Created.Add(E.Name ?? string.Empty); } };
                byte[] Large = Made(false, General(), Search("Padded.yaml", ImportedSearch + "# " + new string('p', 60_000) + "\n"), Search("Padded2.yaml", ImportedSearch + "# " + new string('q', 60_000) + "\n"));
                Assert.That(Large.Length, Is.GreaterThan(100_000), "larger than the framework's memory threshold");
                WebPage Read = await Upload(Owner, Large);
                Assert.That(Read.Status, Is.EqualTo(HttpStatusCode.Redirect));
                Assert.That(Said(await Owner.Get(Address), "package-holds"), Is.EqualTo(TransferFlowWording.Holds(1, 2, 0)));
                await Task.Delay(300);
            }
            lock (Created)
            {
                Assert.That(Created.Where(Name => Name.StartsWith("ASPNETCORE_", StringComparison.OrdinalIgnoreCase)), Is.Empty, "no temporary file of the form reader's");
            }
            Assert.That(Snapshot(S.Folder), Is.EqualTo(Before), "nothing written for an upload");
        }

        // A browser that goes away during an upload leaves nothing: the step stays where it was, nothing of the bytes is kept
        [Test]
        public async Task AnUpload_TheBrowserAbandons_KeepsNothing()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            await Act(Owner, "import");
            WebPage Page = await Owner.Get(Address);
            string State = StateOf(Page, "upload");
            using (var Client = new System.Net.Sockets.TcpClient())
            {
                await Client.ConnectAsync(IPAddress.Loopback, S.Host.Port);
                using System.Net.Sockets.NetworkStream Stream = Client.GetStream();
                string Body = "--b\r\nContent-Disposition: form-data; name=\"__RequestVerificationToken\"\r\n\r\n" + Owner.Token + "\r\n--b\r\nContent-Disposition: form-data; name=\"state\"\r\n\r\n"
                    + State + "\r\n--b\r\nContent-Disposition: form-data; name=\"package\"; filename=\"p.json\"\r\n\r\n{\"campertronSettingsPackage\":";
                string Head = "POST " + Address + "?handler=upload HTTP/1.1\r\nHost: 127.0.0.1:" + S.Host.Port + "\r\nOrigin: http://127.0.0.1:" + S.Host.Port + "\r\nCookie: "
                    + S.Host.SessionCookie + "=" + Owner.Cookie(S.Host.SessionCookie) + "; " + S.Host.FormCookie + "=" + Owner.Cookie(S.Host.FormCookie)
                    + "\r\nContent-Type: multipart/form-data; boundary=b\r\nContent-Length: 500000\r\n\r\n";
                await Stream.WriteAsync(Encoding.ASCII.GetBytes(Head + Body));
                await Task.Delay(300);
            }
            await Task.Delay(300);
            WebPage After = await Owner.Get(Address);
            Assert.That(FormOf(After, "upload"), Is.Not.Null, "still the upload's step");
            Assert.That(OnlyWorkspace(S).Transfer.Package, Is.Null);
            Assert.That(OnlyWorkspace(S).Transfer.Locked, Is.Null);
            Assert.That(S.Host.Lines.Concat(S.Host.Warnings).Concat(S.Host.Errors), Is.Empty, "a browser that went away is no failure of the web UI's");
        }
    }
}
