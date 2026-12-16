using System.Text.Json;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using CampertronLibrary.function.Transfer.Files;
using static CampertronWebTests.TransferPageTests;
using SystemHost = CampertronWebTests.SystemPageTests.SystemHost;

namespace CampertronWebTests
{
    // Export and Import (D139) in a real browser: headless Chrome (Chrome.cs: a profile of its own, nothing beyond the loopback
    // address, its downloads into a temporary folder of the test's). The whole workflow with the keyboard alone, in Light and Dark:
    // each step's heading takes the focus, every action is reached with Tab in the page's order, its focus ring seen; the package
    // downloaded under the shared suggested name, then uploaded by the browser's own form and applied. A narrow and a wide window:
    // nothing scrolls sideways, no control is cut off, a long list and a long preview scroll with the page.
    public class TransferBrowserTests
    {
        private TransferPageTests Seams = null!;

        [SetUp]
        public void SetUp()
        {
            Seams = new TransferPageTests();
            Seams.SetUp();
        }

        [TearDown]
        public void TearDown() => Seams.TearDown();

        private sealed class Scene : LiveScene
        {
            internal SystemHost S = null!;
            internal string Downloads = string.Empty;
            protected override WebTestHost? Web => S?.Host;
            protected override async ValueTask DisposeWeb()
            {
                await S.DisposeAsync();
                if (Directory.Exists(Downloads))
                {
                    Directory.Delete(Downloads, true);
                }
            }
            internal string Root => S.Host.Root.ToString();

            internal static Task<Scene> Start(int Width = 1024, int Height = 768, string? Theme = null)
            {
                Chrome.Require();
                return Build(new Scene(), async Sc =>
                {
                    (SystemHost Host, Browser Owner) = await TransferPageTests.Scene();
                    Owner.Dispose();
                    Sc.S = Host;
                    Sc.Downloads = Path.Join(Path.GetTempPath(), "CampertronTransferDownloads-" + Guid.NewGuid().ToString("N"));
                    Directory.CreateDirectory(Sc.Downloads);
                    await Sc.Browse(Width: Width, Height: Height, Theme: Theme, Prefers: Theme == "dark" ? "light" : "dark");
                    await Sc.B.Send("Browser.setDownloadBehavior", new { behavior = "allow", downloadPath = Sc.Downloads, eventsEnabled = true }, OfBrowser: true);
                    await Sc.SignIn();
                });
            }
        }

        private static async Task Key(Chrome B, string Name, string Code, int KeyCode, string Text = "")
        {
            await B.Send("Input.dispatchKeyEvent", new { type = Text.Length > 0 ? "keyDown" : "rawKeyDown", key = Name, code = Code, windowsVirtualKeyCode = KeyCode, nativeVirtualKeyCode = KeyCode, text = Text });
            if (Text.Length == 0 && Name == " ")
            {
                await B.Send("Input.dispatchKeyEvent", new { type = "char", key = Name, code = Code, windowsVirtualKeyCode = KeyCode, nativeVirtualKeyCode = KeyCode, text = " " });
            }
            await B.Send("Input.dispatchKeyEvent", new { type = "keyUp", key = Name, code = Code, windowsVirtualKeyCode = KeyCode, nativeVirtualKeyCode = KeyCode });
        }

        private static Task Tab(Chrome B) => Key(B, "Tab", "Tab", 9);

        // the element a page gives the focus when it opens: a browser applies autofocus on a task of its own after the load, so
        // the check waits for it (bounded) instead of reading the focus at once
        private static async Task Focused(Chrome B, string Id, string What = "the focus where the page puts it")
        {
            await B.Until("document.activeElement && document.activeElement.id === '" + Id + "'", What + ": " + Id, 10);
        }

        // Tab until the element with the id has the focus (the stops on the way, in order); a stop that is not reached fails
        private static async Task<List<string>> TabTo(Chrome B, string Id, int Most = 40)
        {
            var Stops = new List<string>();
            for (int i = 0; i < Most; i++)
            {
                await Tab(B);
                string? Now = await B.Text("document.activeElement.id || document.activeElement.tagName");
                Stops.Add(Now ?? string.Empty);
                if (Now == Id)
                {
                    Assert.That(await B.Is("document.activeElement.matches(':focus-visible')"), Is.True, Id + " shows its focus");
                    Assert.That(await B.Text("getComputedStyle(document.activeElement).outlineStyle"), Is.EqualTo("solid"), Id + "'s focus ring");
                    return Stops;
                }
            }
            Assert.Fail(Id + " was not reached with Tab: " + string.Join(", ", Stops));
            return Stops;
        }

        // Enter on the focused button: its form is sent and the next page is loaded, with the focus where the page puts it
        private static async Task Enter(Chrome B)
        {
            await B.Evaluate("window.__left = true");
            await Key(B, "Enter", "Enter", 13, "\r");
            await B.Until("!window.__left && document.readyState === 'complete'", "the next page");
        }

        private static async Task Space(Chrome B, string Id)
        {
            await Key(B, " ", "Space", 32);
            await B.Until("document.getElementById('" + Id + "').checked", Id + " checked with the keyboard");
        }

        private static async Task Upload(Chrome B, string File_)
        {
            JsonElement Document = await B.Send("DOM.getDocument", new { depth = -1 });
            JsonElement Node = await B.Send("DOM.querySelector", new { nodeId = Document.GetProperty("root").GetProperty("nodeId").GetInt32(), selector = "#upload-file" });
            await B.Send("DOM.setFileInputFiles", new { files = new[] { File_ }, nodeId = Node.GetProperty("nodeId").GetInt32() });
        }

        [TestCase("light")]
        [TestCase("dark")]
        public async Task ExportAndImport_WorkWithTheKeyboardAlone_InEitherTheme(string Theme)
        {
            await using Scene Sc = await Scene.Start(Theme: Theme);
            Chrome B = Sc.B;
            await B.Open(Sc.Root + "settings/system");
            await B.Evaluate("document.getElementById('theme-apply').focus()");
            await TabTo(B, "transfer-export");
            await Enter(B);
            Assert.That(await B.Text("location.pathname + location.search"), Is.EqualTo(Address), "no state in the address");
            await Focused(B, "step-heading", "the step's heading has the focus");
            await ThemeLook.Check(B, Theme, Theme, "the export's choices");
            await TabTo(B, "export-continue");
            await Enter(B);
            await Focused(B, "step-heading");
            List<string> Stops = await TabTo(B, "confirm-download");
            await Space(B, "confirm-download");
            Stops.AddRange(await TabTo(B, "download", 2));
            Assert.That(Stops.IndexOf("confirm-download"), Is.LessThan(Stops.IndexOf("download")), "the confirmation before the button");
            await Key(B, "Enter", "Enter", 13, "\r");
            string Saved = Path.Join(Sc.Downloads, TransferPackageFile.SuggestedFileName);
            await B.Until("true", "the download");
            var Clock = System.Diagnostics.Stopwatch.StartNew();
            while (!File.Exists(Saved) && Clock.Elapsed < TimeSpan.FromSeconds(20))
            {
                await Task.Delay(50);
            }
            Assert.That(File.Exists(Saved), Is.True, "the browser saved the attachment under the shared suggested name: " + string.Join(", ", Directory.GetFiles(Sc.Downloads).Select(Path.GetFileName)));
            Assert.That(TransferPackageReader.Open(File.ReadAllBytes(Saved)).Package, Is.Not.Null, "the core reads what the browser saved");
            await B.Open(Sc.Root + "settings/transfer");
            await Focused(B, "result");
            await TabTo(B, "cancel");
            await Enter(B);
            await Focused(B, "transfer-heading");

            //the import: the browser's own form uploads the file it downloaded, then the preview and the apply with the keyboard
            await TabTo(B, "import-start");
            await Enter(B);
            await Focused(B, "step-heading");
            await Upload(B, Saved);
            await TabTo(B, "upload");
            await Enter(B);
            await Focused(B, "step-heading");
            Assert.That(await B.Text("document.getElementById('package-holds').textContent"), Does.StartWith("It holds 3 settings files, 2 search files"), "the browser's multipart upload read");
            await TabTo(B, "show-preview");
            await Enter(B);
            await Focused(B, "step-heading");
            await TabTo(B, "confirm-apply", 60);
            await Space(B, "confirm-apply");
            await TabTo(B, "apply", 2);
            await Enter(B);
            await Focused(B, "result");
            Assert.That(await B.Text("document.getElementById('result').textContent.trim()"), Is.EqualTo("Info: " + TransferImportWording.Applied));
            await ThemeLook.Check(B, Theme, Theme, "the import's result");
            await Sc.NoErrorsOrViolations();
        }

        [TestCase(320, 640)]
        [TestCase(1280, 800)]
        public Task TheTransferPage_FitsNarrowAndWide_AndALongListAndPreviewScroll(int Width, int Height) => FitsAndScrolls(Width, Height);

        // CI #626 (TD-95): the same steps with the preview's own focus held back, so that it comes as late as it can: only once
        // somebody asks where the focus is, or right after a scroll that did not ask, which it then takes back to the top
        [TestCase(320, 640)]
        [TestCase(1280, 800)]
        public Task TheTransferPage_ReachesApply_HoweverLateThePagesOwnFocusComes(int Width, int Height) => FitsAndScrolls(Width, Height, HeldFocus);

        // in a page opened after it: the element the page marks with autofocus can't take the focus until it is put there, by an
        // event and never by a time: a question for document.activeElement, or a scrollIntoView. __put says which one it was
        private const string HeldFocus =
            "(function () { var held = null, scroll = Element.prototype.scrollIntoView, active = Object.getOwnPropertyDescriptor(Document.prototype, 'activeElement').get;" +
            "function put(by) { if (held) { var e = held; held = null; window.__put = by; e.setAttribute('tabindex', '-1'); e.focus(); } }" +
            "document.addEventListener('DOMContentLoaded', function () { held = document.querySelector('[autofocus]'); if (held) { held.blur(); held.removeAttribute('tabindex'); } });" +
            "Element.prototype.scrollIntoView = function () { scroll.apply(this, arguments); put('after the scroll'); };" +
            "Object.defineProperty(document, 'activeElement', { get: function () { var now = active.call(document); put('when asked'); return now; } }); })();";

        private static async Task FitsAndScrolls(int Width, int Height, string? Held = null)
        {
            await using Scene Sc = await Scene.Start(Width, Height);
            Chrome B = Sc.B;
            for (int i = 0; i < 30; i++)
            {
                File.WriteAllText(Sc.S.In("Trip " + i.ToString("00", System.Globalization.CultureInfo.InvariantCulture) + ".yaml"), ResultsPageTests.Search("Trip " + i));
            }
            const string Fits = "Array.from(document.querySelectorAll('main button, main input:not([type=hidden]), main label, main h1, main h2, main h3'))"
                + ".filter(function (e) { var r = e.getBoundingClientRect(); return r.width > 0 && (r.left < -1 || r.right > document.documentElement.clientWidth + 1); })"
                + ".map(function (e) { return e.id || e.tagName; })";
            //a text wider than its own box (a long name that does not wrap): whatever the fonts, it would push a narrower window sideways
            const string Overflows = "Array.from(document.querySelectorAll('main li, main p, main label, main h1, main h2, main h3, main legend, main .message'))"
                + ".filter(function (e) { return e.scrollWidth > e.clientWidth + 1; }).map(function (e) { return (e.id || e.tagName) + ': ' + (e.textContent || '').trim().slice(0, 60); })";
            async Task Check(string What)
            {
                Assert.That(await B.Number("document.documentElement.scrollWidth"), Is.LessThanOrEqualTo(Width), What + ": nothing sideways");
                Assert.That((await B.Evaluate(Fits)).EnumerateArray().Select(E => E.GetString()), Is.Empty, What + ": no control cut off");
                Assert.That((await B.Evaluate(Overflows)).EnumerateArray().Select(E => E.GetString()), Is.Empty, What + ": no text wider than its box");
            }
            await B.Open(Sc.Root + "settings/transfer");
            await Check("the start");
            await B.Press("#export-start");
            await Check("the export's choices");
            Assert.That(await B.Text("getComputedStyle(document.getElementById('search-choices')).overflowY"), Is.EqualTo("auto"), "a long list in its own scroll area");
            Assert.That(await B.Number("document.getElementById('search-choices').scrollHeight"), Is.GreaterThan(await B.Number("document.getElementById('search-choices').clientHeight")));
            await B.Evaluate("document.getElementById('secret-SmtpPassword').checked = true");
            await B.Press("#export-continue");
            await Check("the encrypted review");
            await B.Evaluate("document.getElementById('passphrase').value = " + JsonSerializer.Serialize(Passphrase) + "; document.getElementById('passphrase-again').value = " + JsonSerializer.Serialize(Passphrase)
                + "; document.getElementById('confirm-download').checked = true");
            await B.Evaluate("document.getElementById('download').click()");
            string Saved = Path.Join(Sc.Downloads, TransferPackageFile.SuggestedFileName);
            var Clock = System.Diagnostics.Stopwatch.StartNew();
            while (!File.Exists(Saved) && Clock.Elapsed < TimeSpan.FromSeconds(30))
            {
                await Task.Delay(50);
            }
            Assert.That(File.Exists(Saved), Is.True);
            await B.Open(Sc.Root + "settings/transfer");
            await B.Press("#cancel");
            await B.Press("#import-start");
            await Check("the upload");
            await Upload(B, Saved);
            await B.Press("#upload");
            await Check("the passphrase");
            await B.Evaluate("document.getElementById('passphrase').value = " + JsonSerializer.Serialize(Passphrase));
            await B.Press("#unlock");
            await Check("the import's choices");
            if (Held != null)
            {
                await B.Send("Page.addScriptToEvaluateOnNewDocument", new { source = Held });
            }
            await B.Press("#show-preview");
            await Check("a long preview");
            Assert.That(await B.Number("document.documentElement.scrollHeight"), Is.GreaterThan(Height), "the long preview scrolls with the page");
            //a script can scroll a page that a person can't (overflow hidden or clip), so the scroll below would not show it
            Assert.That(await B.Is("[document.documentElement, document.body].some(function (e) { return /hidden|clip/.test(getComputedStyle(e).overflowY); })"), Is.False, "a person can scroll it too");
            //the page's own focus first: it brings its heading into view, so a scroll made before it would be taken back
            await Focused(B, "step-heading");
            await B.Evaluate("document.getElementById('apply').scrollIntoView()");
            Assert.That(await B.Is("(function () { var r = document.getElementById('apply').getBoundingClientRect(); return r.top >= 0 && r.bottom <= window.innerHeight && r.left >= 0 && r.right <= window.innerWidth; })()"),
                Is.True, "Apply is reached by scrolling, never cut off");
            Assert.That(await B.Text("window.__put"), Is.EqualTo(Held == null ? null : "when asked"), "a held focus came before the scroll, because the test asked for it");
            Assert.That(await B.Text("document.body.innerText"), Does.Not.Contain(SmtpCanary).And.Not.Contain(Passphrase), "no secret or passphrase on the page");
            await Sc.NoErrorsOrViolations();
        }
    }
}
