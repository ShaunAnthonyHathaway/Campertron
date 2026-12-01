using System.Text.Json;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using CampertronLibrary.function.Transfer.Beam.Flow;
using static CampertronWebTests.TransferPageTests;
using SystemHost = CampertronWebTests.SystemPageTests.SystemHost;

namespace CampertronWebTests
{
    // Beam (D154) in a real browser: headless Chrome (ChromeLaunch's hardened start, a profile of its own, nothing beyond the loopback
    // address). The receiver and the send with the keyboard alone in Light and Dark, each step's focus where the page puts it, every
    // action reached with Tab in the page's order with its focus ring; the receiver's page updates by itself (the web UI's one script)
    // until what arrived is the import's own preview and apply, and the send's until its receipt; the pairing code is on the screen
    // but in no node of the browser's accessibility tree until Spell the pairing code, and in no announcement; Copy copies it only when
    // pressed; a narrow and a wide window cut nothing off and scroll nothing sideways.
    [NonParallelizable]
    public class BeamBrowserTests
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
            internal string Peer = string.Empty;
            protected override WebTestHost? Web => S?.Host;
            protected override async ValueTask DisposeWeb()
            {
                await S.DisposeAsync();
                if (Directory.Exists(Peer))
                {
                    Directory.Delete(Peer, true);
                }
            }
            internal string Root => S.Host.Root.ToString();

            internal static Task<Scene> Start(int Width = 1024, int Height = 768, string? Theme = null)
            {
                Chrome.Require();
                return Build(new Scene(), async Sc =>
                {
                    (SystemHost Host, Browser Owner) = await BeamPageTests.Scene(More: Settings => Settings.LiveInterval = TimeSpan.FromMilliseconds(200));
                    Owner.Dispose();
                    Sc.S = Host;
                    Sc.Peer = BeamPageTests.PeerFolder(false);
                    await Sc.Browse(Width: Width, Height: Height, Theme: Theme, Prefers: Theme == "dark" ? "light" : "dark");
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

        private static Task Focused(Chrome B, string Id, string What = "the focus where the page puts it") =>
            B.Until("document.activeElement && document.activeElement.id === '" + Id + "'", What + ": " + Id, 10);

        private static async Task<List<string>> TabTo(Chrome B, string Id, int Most = 40)
        {
            var Stops = new List<string>();
            for (int i = 0; i < Most; i++)
            {
                await Key(B, "Tab", "Tab", 9);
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

        // text typed into the focused field, as a keyboard's characters arrive
        private static Task Type(Chrome B, string Text) => B.Send("Input.insertText", new { text = Text });

        // every name, description and value of the browser's accessibility tree of the page (what a screen reader is given)
        private static async Task<List<string>> AccessibilityTree(Chrome B)
        {
            await B.Send("Accessibility.enable");
            JsonElement Tree = await B.Send("Accessibility.getFullAXTree");
            var Out = new List<string>();
            foreach (JsonElement Node in Tree.GetProperty("nodes").EnumerateArray())
            {
                if (Node.TryGetProperty("ignored", out JsonElement Ignored) && Ignored.GetBoolean())
                {
                    continue;
                }
                foreach (string Part in new[] { "name", "description", "value" })
                {
                    if (Node.TryGetProperty(Part, out JsonElement Value) && Value.TryGetProperty("value", out JsonElement Text) && Text.ValueKind == JsonValueKind.String)
                    {
                        Out.Add(Text.GetString()!);
                    }
                }
            }
            return Out;
        }

        private static bool HoldsCode(IEnumerable<string> Texts, string Code) =>
            Texts.Any(T => T.Contains(Code, StringComparison.Ordinal) || T.Replace("-", "").Replace(" ", "").Replace(",", "").Contains(Code.Replace("-", ""), StringComparison.Ordinal));

        [TestCase("light")]
        [TestCase("dark")]
        public async Task Receive_WithTheKeyboardAlone_UpdatesByItself_AndKeepsTheCodeOutOfTheAccessibilityTree(string Theme)
        {
            await using Scene Sc = await Scene.Start(Theme: Theme);
            Chrome B = Sc.B;
            int Port = BeamPageTests.FreePort();
            await B.Open(Sc.Root + "settings/transfer");
            await Focused(B, "transfer-heading");
            await TabTo(B, "beam-receive-start");
            await Enter(B);
            Assert.That(await B.Text("location.pathname + location.search"), Is.EqualTo(Address), "no state in the address");
            await Focused(B, "step-heading");
            await TabTo(B, "beam-receive-port");
            await B.Evaluate("document.getElementById('beam-receive-port').select()");
            await Type(B, Port.ToString(System.Globalization.CultureInfo.InvariantCulture));
            await TabTo(B, "beam-start");
            await Enter(B);
            await Focused(B, "status");
            await Sc.Running();
            await ThemeLook.Check(B, Theme, Theme, "the receiver listening");
            string Code = (await B.Text("document.getElementById('beam-code').textContent"))!;
            Assert.That(Code, Does.Match("^" + BeamPageTests.CodeCanaryPattern + "$"));
            Assert.That(await B.Text("location.href"), Does.Not.Contain(Code));
            Assert.That(HoldsCode(await AccessibilityTree(B), Code), Is.False, "the code on screen, in no node of the accessibility tree");
            Assert.That(await B.Is("document.getElementById('beam-code').getBoundingClientRect().width > 0"), Is.True, "on screen");

            //Spell the pairing code: its one way to the accessibility tree, where the focus goes
            await TabTo(B, "beam-spell");
            await Enter(B);
            await Focused(B, "beam-code-spelled");
            List<string> Spelled = await AccessibilityTree(B);
            Assert.That(Spelled.Any(T => T.Contains(BeamFlowWording.Spelled(Code), StringComparison.Ordinal)), Is.True, "read character by character after Spell");
            Assert.That(Spelled.Any(T => T.Contains(Code, StringComparison.Ordinal)), Is.False, "never as one word");
            await Sc.Running();
            await Sc.Watch();

            //a peer's send: the page goes on by itself to the import's own choices, the focus in its status, the code gone
            BeamSendOutcome Sent = await BeamPageTests.PeerSend(Sc.Peer, Port, Code);
            Assert.That(Sent.Delivered, Is.True);
            await B.Until("document.getElementById('came-by-beam') !== null", "the page updated by itself to what arrived");
            await Focused(B, "status", "the focus in the new status");
            Assert.That(await B.Text("document.body.innerText"), Does.Not.Contain(Code));
            List<string> Said = await Sc.Said();
            Assert.That(Said, Is.Not.Empty, "the change was announced");
            Assert.That(HoldsCode(Said, Code), Is.False, "never the code in an announcement");
            Assert.That(await B.Is("window.__kept === 1"), Is.True, "updated in place, never reloaded");
            await TabTo(B, "show-preview", 60);
            await Enter(B);
            await Focused(B, "step-heading");
            await TabTo(B, "confirm-apply", 80);
            await Space(B, "confirm-apply");
            await TabTo(B, "apply", 2);
            await Enter(B);
            await Focused(B, "result");
            Assert.That(await B.Text("document.getElementById('result').textContent.trim()"), Is.EqualTo("Info: " + TransferImportWording.Applied));
            await ThemeLook.Check(B, Theme, Theme, "the import's result");
            await Sc.NoErrorsOrViolations();
            Assert.That(BeamPageTests.Free(Port), Is.True);
        }

        [TestCase("light")]
        [TestCase("dark")]
        public async Task Send_WithTheKeyboardAlone_UpdatesByItselfToItsReceipt(string Theme)
        {
            await using Scene Sc = await Scene.Start(Theme: Theme);
            Chrome B = Sc.B;
            int Port = BeamPageTests.FreePort();
            using BeamPageTests.PeerReceiver Peer = BeamPageTests.PeerReceiver.Start(Port);
            await B.Open(Sc.Root + "settings/transfer");
            await Focused(B, "transfer-heading");
            await TabTo(B, "beam-send-start");
            await Enter(B);
            await Focused(B, "step-heading");
            Assert.That(await B.Is("Array.from(document.querySelectorAll('input[name=secret]')).every(function (e) { return !e.checked; })"), Is.True, "no secret by default");
            await TabTo(B, "export-continue", 60);
            await Enter(B);
            await Focused(B, "step-heading");
            await TabTo(B, "beam-address");
            await Type(B, "camp.example");
            await TabTo(B, "beam-continue", 4);
            await Enter(B);
            await Focused(B, "beam-address", "a problem's field takes the focus");
            Assert.That(await B.Text("document.getElementById('beam-address-error').textContent"), Does.StartWith("Error: "));
            await B.Evaluate("document.getElementById('beam-address').select()");
            await Type(B, "127.0.0.1");
            await TabTo(B, "beam-port");
            await B.Evaluate("document.getElementById('beam-port').select()");
            await Type(B, Port.ToString(System.Globalization.CultureInfo.InvariantCulture));
            await TabTo(B, "beam-continue", 4);
            await Enter(B);
            await Focused(B, "step-heading");
            await ThemeLook.Check(B, Theme, Theme, "the review");
            await TabTo(B, "beam-code");
            await Type(B, Peer.Code);
            Assert.That(await B.Text("document.getElementById('beam-code').type"), Is.EqualTo("password"), "masked as typed");
            List<string> Stops = await TabTo(B, "confirm-send");
            await Space(B, "confirm-send");
            Stops.AddRange(await TabTo(B, "beam-send-now", 2));
            Assert.That(Stops.IndexOf("confirm-send"), Is.LessThan(Stops.IndexOf("beam-send-now")), "the confirmation before the button");
            await Enter(B);
            Assert.That(await B.Text("document.body.innerHTML"), Does.Not.Contain(Peer.Code), "the code typed is never written back");
            Assert.That(await Peer.Arrived(), Is.Not.Null);
            await B.Until("document.getElementById('after') !== null", "the page updated by itself to its receipt");
            Assert.That(await B.Text("document.getElementById('status').textContent.trim()"), Is.EqualTo("Info: The receiver has the settings. They are applied only if the person at the receiver confirms them there."));
            Assert.That(await B.Text("document.getElementById('after').textContent.trim()"), Is.EqualTo(BeamFlowWording.DeliveryOnly));
            Assert.That(HoldsCode(await AccessibilityTree(B), Peer.Code), Is.False);
            await ThemeLook.Check(B, Theme, Theme, "the send's receipt");
            await Sc.NoErrorsOrViolations();
        }

        [TestCase(320, 640)]
        [TestCase(1280, 800)]
        public async Task TheBeamSteps_FitNarrowAndWide_WithNothingCutOffOrSideways(int Width, int Height)
        {
            await using Scene Sc = await Scene.Start(Width, Height);
            Chrome B = Sc.B;
            const string Fits = "Array.from(document.querySelectorAll('main button:not([hidden]), main input:not([type=hidden]), main select, main label, main h1, main h2, main h3'))"
                + ".filter(function (e) { var r = e.getBoundingClientRect(); return r.width > 0 && (r.left < -1 || r.right > document.documentElement.clientWidth + 1); })"
                + ".map(function (e) { return e.id || e.tagName; })";
            const string Overflows = "Array.from(document.querySelectorAll('main li, main p, main label, main h1, main h2, main h3, main legend, main .message, main option'))"
                + ".filter(function (e) { return e.getBoundingClientRect().width > 0 && e.scrollWidth > e.clientWidth + 1; }).map(function (e) { return (e.id || e.tagName) + ': ' + (e.textContent || '').trim().slice(0, 60); })";
            async Task Check(string What)
            {
                Assert.That(await B.Number("document.documentElement.scrollWidth"), Is.LessThanOrEqualTo(Width), What + ": nothing sideways");
                Assert.That((await B.Evaluate(Fits)).EnumerateArray().Select(E => E.GetString()), Is.Empty, What + ": no control cut off");
                Assert.That((await B.Evaluate(Overflows)).EnumerateArray().Select(E => E.GetString()), Is.Empty, What + ": no text wider than its box");
            }
            int Port = BeamPageTests.FreePort();
            await B.Open(Sc.Root + "settings/transfer");
            await Check("the start");
            await B.Press("#beam-receive-start");
            await Check("the receiver's choices");
            await B.Evaluate("document.getElementById('beam-receive-port').value = 'eighty'");
            await B.Press("#beam-start");
            await Check("the receiver's choices with a problem");
            await B.Evaluate("document.getElementById('beam-receive-port').value = '" + Port + "'");
            await B.Press("#beam-start");
            await Check("the receiver listening");
            Assert.That(await B.Is("(function () { var r = document.getElementById('beam-code').getBoundingClientRect(); return r.right <= document.documentElement.clientWidth; })()"), Is.True, "the code whole on screen");
            await B.Press("#beam-spell");
            await Check("the code spelled");
            await B.Press("#beam-stop");
            await Check("the receiver's end");
            await B.Press("#cancel");
            await B.Press("#beam-send-start");
            await B.Evaluate("document.getElementById('secret-SmtpPassword').checked = true");
            await B.Press("#export-continue");
            await Check("the receiver's fields");
            await B.Evaluate("document.getElementById('beam-address').value = 'a-very-long-name-that-is-no-address.campground.example.invalid'");
            await B.Press("#beam-continue");
            await Check("the receiver's fields with a problem");
            await B.Evaluate("document.getElementById('beam-address').value = '::1'; document.getElementById('beam-port').value = '" + Port + "'");
            await B.Press("#beam-continue");
            await Check("the review with a secret");
            await B.Evaluate("document.getElementById('beam-code').value = 'AAAA-BBBB-CCCC'; document.getElementById('confirm-send').checked = true");
            await B.Press("#beam-send-now");
            await B.Until("document.getElementById('after') !== null || (document.getElementById('status') && document.getElementById('status').className.indexOf('message') >= 0)", "the send's end");
            await Check("the send's end");
            await Sc.NoErrorsOrViolations();
        }

        // Copy (where the browser gives the page a clipboard: this computer's own address is a secure context): shown by the script,
        // nothing copied before a press, the code copied by its press with its result said in words that never hold it
        [Test]
        public async Task Copy_IsShownWhereThereIsAClipboard_AndCopiesTheCodeOnlyWhenPressed()
        {
            await using Scene Sc = await Scene.Start();
            Chrome B = Sc.B;
            await B.Send("Browser.grantPermissions", new { permissions = new[] { "clipboardReadWrite", "clipboardSanitizedWrite" }, origin = Sc.S.Host.Root.GetLeftPart(UriPartial.Authority) }, OfBrowser: true);
            int Port = BeamPageTests.FreePort();
            await B.Open(Sc.Root + "settings/transfer");
            await B.Press("#beam-receive-start");
            await B.Evaluate("document.getElementById('beam-receive-port').value = '" + Port + "'");
            await B.Press("#beam-start");
            await Sc.Running();
            string Code = (await B.Text("document.getElementById('beam-code').textContent"))!;
            await B.Until("!document.getElementById('beam-copy-code').hidden", "Copy shown by the script");
            await B.Evaluate("navigator.clipboard.writeText('before')");
            Assert.That(await B.Text("document.getElementById('beam-copy-status').textContent"), Is.Empty);
            await B.Evaluate("document.getElementById('beam-copy-code').focus()");
            await Key(B, "Enter", "Enter", 13, "\r");
            await B.Until("document.getElementById('beam-copy-status').textContent.length > 0", "the copy's result");
            Assert.That(await B.Text("document.getElementById('beam-copy-status').textContent"), Is.EqualTo(BeamFlowWording.Copied(BeamFlowWording.CodeName)));
            await B.Evaluate("navigator.clipboard.readText().then(function (t) { window.__copied = t; })");
            await B.Until("typeof window.__copied === 'string'", "the clipboard read");
            Assert.That(await B.Text("window.__copied"), Is.EqualTo(Code), "the code, copied by the press");
            await B.Press("#beam-stop");
            await Sc.NoErrorsOrViolations();
        }
    }
}
