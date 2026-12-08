using System.Net;
using System.Text.Json;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.RecDotOrg.data;
using CampertronParity;

namespace CampertronWebTests
{
    // v0.6.0's PR 4 (Parity Sync), the finding PS-16: the web UI in a window 320 CSS pixels wide and with the keyboard alone, in
    // the states that had no such evidence. Headless Chrome (Chrome.cs: a profile of its own, nothing beyond the loopback
    // address) at 320 by 640 opens pages with real content, never the empty page ThemeBrowserTests opens at that width: a saved
    // search's editor with its campground and filter selectors, the results page with a run's rows, the monitoring page while
    // a check searches (its warnings) and with a last check's openings, a campground's details, the guided setup's steps
    // after the first, the first start's setup page and the sign-in, and Email.yaml's and Ntfy.yaml's pages with the line
    // that says whether a secret's variable is set. Export and Import and Beam have this evidence already (TransferBrowserTests,
    // BeamBrowserTests) and are not opened here. Two tests open the pages that show a search's file name or display name with
    // names of one long word, which no browser breaks by itself.
    // What each state is held to (Fits, Reached): nothing scrolls sideways; no control, button or link of the page is cut
    // off; no text is wider than its box; every control has an accessible name; every enabled control is a stop of the Tab
    // key, in the page's order, each with the focus ring and in view; a message says its severity in words or is the named
    // summary of the problems, never by its color alone; a password's box is a password box, never filled in, and no secret
    // is in the page.
    // What is done with real key events only (Chrome's Input.dispatchKeyEvent: Tab to the control, the characters typed, Enter
    // or Space; never a script's click, focus or submit): Save, Revert changes and a refused Save of a settings file, with the
    // file on disk read afterwards and the focus on the problems' summary; the monitoring's Start and Stop; the test email
    // and the test notification, which go to the tests' seams and are never sent; a run's Start; a campground's choice; the
    // guided setup from its first step to its last; the setup's and the sign-in's forms.
    // Evidence only: no layout is compared with the desktop GUI's, and no screen reader runs here. recreation.gov is answered
    // in memory, the campground data is a list in memory or a cache folder of the test's own, and every folder is temporary.
    [NonParallelizable]
    public class ParitySyncNarrowBrowserTests
    {
        private const int Width = 320;
        private const int Height = 640;
        private static readonly TimeSpan Long = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan Held = TimeSpan.FromSeconds(120);
        private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(150);
        private const string SmtpCanary = "cnry-narrow-smtp-7731";
        private const string VariableCanary = "cnry-narrow-variable-7732";
        private const string Topic = "narrowTopic0123456789abcdef";
        private const string Save = "main button[name=action][value=save]";
        private const string Revert = "main button[name=action][value=revert]";
        private const string Test = "main button[formaction$='handler=test']";

        private MonitoringPageTests Seams = null!;
        private Func<HttpMessageHandler> OriginalHandler = null!;
        private Counting Ntfy = null!;

        // the monitoring's recreation.gov, email, ntfy and variables as the monitoring page's tests answer them (process-wide
        // seams, restored after each test), and ntfy's server as a handler that counts: nothing is sent
        [SetUp]
        public void SetUp()
        {
            Seams = new MonitoringPageTests();
            Seams.SetUp();
            OriginalHandler = NtfyPublisher.CreateHandler;
            Ntfy = new Counting();
            NtfyPublisher.CreateHandler = () => Ntfy;
        }

        [TearDown]
        public void TearDown()
        {
            NtfyPublisher.CreateHandler = OriginalHandler;
            Seams.TearDown();
            Ntfy.Dispose();
        }

        // ntfy's server as the tests have it: every request counted, none sent
        private sealed class Counting : HttpMessageHandler
        {
            internal int Seen;
            protected override HttpResponseMessage Send(HttpRequestMessage Request, CancellationToken Cancel)
            {
                Interlocked.Increment(ref Seen);
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"id\":\"narrow1\"}") };
            }
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage Request, CancellationToken Cancel) => Task.FromResult(Send(Request, Cancel));
        }

        // a web UI the test made and a Chrome 320 pixels wide on it; a failing step leaves nothing behind
        private sealed class Scene : LiveScene
        {
            internal WebTestHost Host = null!;
            private Func<ValueTask> Ending = () => ValueTask.CompletedTask;
            protected override WebTestHost? Web => Host;
            protected override ValueTask DisposeWeb() => Ending();
            internal string Root => Host.Root.ToString();
            internal string In(string Name) => Path.Join(Host.Folder, Name);

            // the scene's web UI and what ends it (the host's owner, with its cache folder)
            internal void Use(WebTestHost Made, Func<ValueTask> End)
            {
                Host = Made;
                Ending = End;
            }

            internal static Task<Scene> Start(Func<Scene, Task> Make, bool SignIn = true)
            {
                Chrome.Require();
                return Build(new Scene(), async Sc =>
                {
                    await Make(Sc);
                    await Sc.Browse(Width: Width, Height: Height);
                    if (SignIn)
                    {
                        await Sc.SignIn();
                    }
                });
            }
        }

        private const string EmailText = "# my email settings\nsmtpServer: smtp.example.invalid   # the server\nsmtpPort: 587\nsmtpUsername: narrow-user\nsmtpPassword: " + SmtpCanary +
            "\nsendToAddressList:\n- one@example.invalid\nsendFromAddress: from@example.invalid\n";
        private const string NtfyText = "enabled: false\nserver: https://ntfy.example.invalid\ntopic: " + Topic + "\n";
        private const string GeneralText = "outputTo: Console\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: 2026-11-20T00:00:00.0000000Z\nautoRefresh: false\n";

        // a web UI with the three settings files saved
        private static Task<Scene> WithSettings() => Scene.Start(async Sc =>
        {
            WebTestHost Host = await WebTestHost.Start(WithPassword: true);
            Sc.Use(Host, Host.DisposeAsync);
            File.WriteAllText(Sc.In("General.yaml"), GeneralText);
            File.WriteAllText(Sc.In("Email.yaml"), EmailText);
            File.WriteAllText(Sc.In("Ntfy.yaml"), NtfyText);
        });

        // ---- the keyboard, as Chrome's own input events ----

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

        // the characters as the keyboard sends them to the focused box, one key each
        private static async Task Type(Chrome B, string Text)
        {
            foreach (char Character in Text)
            {
                string One = Character.ToString();
                await B.Send("Input.dispatchKeyEvent", new { type = "keyDown", key = One, text = One });
                await B.Send("Input.dispatchKeyEvent", new { type = "keyUp", key = One });
            }
        }

        // what the page's script helpers are: an element that is shown, one kept apart from every reader by design (the form's
        // default button, a hidden word), its words, and how a failure names it
        private const string Helpers =
            "function shown(e) { var r = e.getBoundingClientRect(), s = getComputedStyle(e); return r.width > 0 && r.height > 0 && s.visibility !== 'hidden' && s.display !== 'none'; }" +
            "function apart(e) { return e.closest('.visually-hidden, [aria-hidden=true]') !== null; }" +
            "function said(e) { return (e.textContent || '').replace(/\\s+/g, ' ').trim(); }" +
            "function what(e) { return e.tagName.toLowerCase() + (e.id ? '#' + e.id : '') + (e.getAttribute('name') ? '[name=' + e.getAttribute('name') + ']' : '')" +
            " + (e.tagName === 'BUTTON' && e.value ? '[value=' + e.value + ']' : '') + (said(e) ? ' \"' + said(e).slice(0, 50) + '\"' : ''); }" +
            "function seen(e) { var r = e.getBoundingClientRect(); return r.left >= -0.5 && r.right <= document.documentElement.clientWidth + 0.5 && r.top >= -0.5 && r.bottom <= window.innerHeight + 0.5; }" +
            "function ringed(e) { var s = getComputedStyle(e); return e.matches(':focus-visible') && s.outlineStyle === 'solid' && parseFloat(s.outlineWidth) >= 3; }";

        private static string Script(string Body) => "(function () { " + Helpers + Body + " })()";

        private static List<string> Listed(JsonElement Found, string Name) => Found.GetProperty(Name).EnumerateArray().Select(E => E.GetString()!).ToList();

        // the element a page gives the focus when it opens: a browser applies autofocus on a task of its own after the load, so
        // the check waits for it (bounded) instead of reading the focus at once
        private static Task Focused(Chrome B, string Id, string What) =>
            B.Until("document.activeElement && document.activeElement.id === " + JsonSerializer.Serialize(Id), What + ": the focus on " + Id, 10);

        // Tab until the element the selector names has the focus: it shows its focus ring and is in view. A control that is
        // never reached fails, with the stops on the way
        private static async Task TabTo(Chrome B, string Selector)
        {
            int Most = (int)await B.Number("document.querySelectorAll('a[href], button, input, select, textarea').length") + 5;
            var Stops = new List<string>();
            for (int i = 0; i < Most; i++)
            {
                await Tab(B);
                JsonElement Now = await B.Evaluate(Script("var e = document.activeElement; if (!e || e === document.body) { return { at: '', is: false }; }"
                    + " return { at: what(e), is: e.matches(" + JsonSerializer.Serialize(Selector) + "), ring: ringed(e), seen: seen(e) };"));
                Stops.Add(Now.GetProperty("at").GetString()!);
                if (Now.GetProperty("is").GetBoolean())
                {
                    Assert.That(Now.GetProperty("ring").GetBoolean(), Is.True, Selector + " shows its focus ring");
                    Assert.That(Now.GetProperty("seen").GetBoolean(), Is.True, Selector + " is in view when the keyboard reaches it");
                    return;
                }
            }
            Assert.Fail(Selector + " was not reached with Tab: " + string.Join(", ", Stops));
        }

        // Enter or Space on the focused button or link: its form is sent, or its address asked for, and the next page loaded
        private static async Task Activate(Chrome B, bool Space = false)
        {
            await B.Evaluate("window.__left = true");
            if (Space)
            {
                await Key(B, " ", "Space", 32);
            }
            else
            {
                await Key(B, "Enter", "Enter", 13, "\r");
            }
            await B.Until("!window.__left && document.readyState === 'complete'", "the next page");
        }

        // Tab to the box (which selects what it holds), then the characters typed in its place
        private static async Task TypeInto(Chrome B, string Id, string Text)
        {
            await TabTo(B, "#" + Id);
            await Type(B, Text);
            Assert.That(await B.Text("document.getElementById(" + JsonSerializer.Serialize(Id) + ").value"), Is.EqualTo(Text), Id + " holds what the keyboard typed, in place of what it held");
        }

        // ---- what every state is held to ----

        // The page as it is shown at 320 pixels, and what is wrong with it (nothing, for a page that fits): nothing sideways
        // (the page, and no part of it but one the keyboard reaches), no control cut off, every control named, every message's
        // severity in words (or the named summary of the problems, or a notice in a status region), an invalid box tied to its
        // error, a password's box a password box that is never filled in, and none of the secrets in the page's source, its
        // text or a box. Of the parts wider than their box, the innermost are named (the parts around them are wider with them)
        private static async Task<List<string>> Looked(Chrome B, string What, params string[] Secrets)
        {
            JsonElement Found = await B.Evaluate(Script(
                "var W = document.documentElement.clientWidth, R = { client: W, inner: window.innerWidth, scroll: document.documentElement.scrollWidth, body: document.body.scrollWidth," +
                " unnamed: [], cut: [], wide: [], scrollers: [], unsaid: [], untied: [], open: [], filled: [], controls: 0, messages: 0 };" +
                "function named(e) {" +
                " var by = (e.getAttribute('aria-labelledby') || '').split(/\\s+/).filter(Boolean).map(function (i) { var t = document.getElementById(i); return t ? said(t) : ''; }).join(' ').trim();" +
                " if (by) { return by; }" +
                " var label = (e.getAttribute('aria-label') || '').trim(); if (label) { return label; }" +
                " var labels = e.labels ? Array.from(e.labels).map(said).join(' ').trim() : ''; if (labels) { return labels; }" +
                " return e.tagName === 'BUTTON' || e.tagName === 'A' ? said(e) : ''; }" +
                "Array.from(document.querySelectorAll('button, main a, input:not([type=hidden]), select, textarea, progress')).filter(function (e) { return shown(e) && !apart(e); }).forEach(function (e) {" +
                " R.controls++;" +
                " if (!named(e)) { R.unnamed.push(what(e)); }" +
                " var r = e.getBoundingClientRect(); if (r.left < -0.5 || r.right > W + 0.5) { R.cut.push(what(e) + ' from ' + r.left.toFixed(1) + ' to ' + r.right.toFixed(1)); } });" +
                "var over = Array.from(document.body.querySelectorAll('*')).filter(function (e) { return !/^(INPUT|TEXTAREA|SELECT|OPTION|PROGRESS)$/.test(e.tagName) && e.clientWidth > 0 && e.scrollWidth > e.clientWidth + 1 && shown(e) && !apart(e); });" +
                "over.filter(function (e) { return !over.some(function (o) { return o !== e && e.contains(o); }); }).forEach(function (e) {" +
                " var o = getComputedStyle(e).overflowX, reach = e.tabIndex >= 0 || e.querySelector('a[href], button:not(:disabled), input:not(:disabled):not([type=hidden]), select:not(:disabled), textarea:not(:disabled)') !== null;" +
                " var line = what(e) + ' is ' + e.clientWidth + ' wide and holds ' + e.scrollWidth + ' (overflow-x ' + o + ')';" +
                " if ((o === 'auto' || o === 'scroll') && reach) { R.scrollers.push(line); } else { R.wide.push(line); } });" +
                "var severity = /^(Error|Warning|Info): |^[A-Za-z]+\\.yaml: (Error|Warning|Info): /;" +
                "Array.from(document.querySelectorAll('.message, .field-message, .field-error')).filter(shown).forEach(function (m) {" +
                " R.messages++;" +
                " var title = document.getElementById(m.getAttribute('aria-labelledby') || '');" +
                " var summary = (m.getAttribute('role') === 'alert' || m.getAttribute('role') === 'region') && title !== null && said(title) === 'There is a problem';" +
                " var notice = m.classList.contains('notice') && m.getAttribute('role') === 'status';" +
                " var text = Array.from(m.childNodes).filter(function (n) { return !(n.nodeType === 1 && /^(H[1-6]|DIV|BUTTON)$/.test(n.tagName)); }).map(function (n) { return n.textContent; }).join(' ').replace(/\\s+/g, ' ').trim();" +
                " if (!summary && !notice && !severity.test(text)) { R.unsaid.push(what(m)); } });" +
                "Array.from(document.querySelectorAll('[aria-invalid=true]')).filter(shown).forEach(function (e) {" +
                " if (e.type === 'radio') { return; }" +
                " var tied = (e.getAttribute('aria-describedby') || '').split(/\\s+/).filter(Boolean).some(function (i) { var t = document.getElementById(i); return t !== null && /^Error: /.test(said(t)); });" +
                " if (!tied) { R.untied.push(what(e)); } });" +
                "Array.from(document.querySelectorAll('input:not([type=hidden])')).forEach(function (e) {" +
                " var n = e.getAttribute('name') || '';" +
                " if ((/password/i.test(n) && !/File$/.test(n) || n === 'Repeat') && e.type !== 'password') { R.open.push(what(e)); }" +
                " if (e.type === 'password' && (e.getAttribute('value') !== null || !/^(new|current)-password$/.test(e.getAttribute('autocomplete') || ''))) { R.filled.push(what(e)); } });" +
                "R.source = document.documentElement.outerHTML + '\\n' + document.body.innerText + '\\n' + Array.from(document.querySelectorAll('input, textarea')).map(function (e) { return e.value; }).join('\\n');" +
                "return R;"));
            double Scroll = Found.GetProperty("scroll").GetDouble(), Client = Found.GetProperty("client").GetDouble(), Body = Found.GetProperty("body").GetDouble();
            int Controls = Found.GetProperty("controls").GetInt32();
            string Source = Found.GetProperty("source").GetString()!;
            foreach (string Line in Listed(Found, "scrollers"))
            {
                TestContext.Out.WriteLine(What + ": scrolls sideways by design, reached by the keyboard: " + Line);
            }
            TestContext.Out.WriteLine(What + ": " + Scroll + " wide in a window that shows " + Client + ", " + Controls + " controls, buttons and links, " + Found.GetProperty("messages").GetInt32() + " messages");
            var Problems = new List<string>();
            void Hold(bool Holds, string Rule, string Details = "")
            {
                if (!Holds)
                {
                    Problems.Add(What + ": " + Rule + (Details.Length > 0 ? ": " + Details : ""));
                }
            }
            void None(string Name, string Rule) => Hold(Listed(Found, Name).Count == 0, Rule, string.Join("; ", Listed(Found, Name)));
            Hold(Found.GetProperty("inner").GetDouble() == Width, "the window is not 320 pixels wide");
            Hold(Scroll <= Width && Scroll <= Client && Body <= Client, "the page scrolls sideways at 320 pixels", "it is " + Scroll + " wide (its body " + Body + ") and the window shows " + Client);
            Hold(Controls > 0, "the page has no controls");
            None("cut", "a button, link or control is cut off or pushed out of the window");
            None("wide", "a part is wider than its box (a text that does not wrap, or a part that scrolls sideways and that the keyboard does not reach)");
            None("unnamed", "a control has no accessible name");
            None("unsaid", "a message does not say its severity in words, and is neither the problems' named summary nor a notice in a status region");
            None("untied", "an invalid box is not tied to an error that says that it is one");
            None("open", "a password's box is not a password box");
            None("filled", "a password's box is filled in, or lets the browser fill in a saved password of another kind");
            Hold(!Secrets.Any(Secret => Source.Contains(Secret, StringComparison.Ordinal)), "a secret is in the page (not repeated here)");
            return Problems;
        }

        private static async Task Fits(Chrome B, string What, params string[] Secrets) => Assert.That(await Looked(B, What, Secrets), Is.Empty);

        // The Tab key through the whole page, from wherever the focus is until a stop comes again: every enabled control,
        // button and link that is shown is a stop (of a group of radio buttons, one), the stops are in the page's order, and
        // each shows the focus ring and is in view when it has the focus
        private static async Task Reached(Chrome B, string What)
        {
            await B.Evaluate("window.__tour = { stops: [], bad: [] }");
            int Most = (int)await B.Number("document.querySelectorAll('a[href], button, input, select, textarea').length") + 8;
            int Outside = 0;
            for (int i = 0; i < Most; i++)
            {
                await Tab(B);
                string? Step = await B.Text(Script("var e = document.activeElement, T = window.__tour; if (!e || e === document.body || e === document.documentElement) { return 'outside'; }"
                    + " if (T.stops.indexOf(e) >= 0) { return 'again'; } T.stops.push(e);"
                    + " if (!ringed(e)) { T.bad.push('no focus ring: ' + what(e)); } if (!seen(e)) { T.bad.push('not in view: ' + what(e)); } return 'new';"));
                if (Step == "again")
                {
                    break;
                }
                Outside += Step == "outside" ? 1 : 0;
                Assert.That(Outside, Is.LessThan(4), What + ": the Tab key stays in the page");
            }
            JsonElement Found = await B.Evaluate(Script(
                "var T = window.__tour, R = { stops: T.stops.length, bad: T.bad, missing: [], breaks: 0, wanted: 0 };" +
                "Array.from(document.querySelectorAll('button, a[href], input:not([type=hidden]), select, textarea')).filter(function (e) { return shown(e) && !e.matches(':disabled') && !apart(e); }).forEach(function (e) {" +
                " R.wanted++;" +
                " var stop = e.type === 'radio' ? T.stops.some(function (s) { return s.type === 'radio' && s.name === e.name && s.form === e.form; }) : T.stops.indexOf(e) >= 0;" +
                " if (!stop) { R.missing.push(what(e)); } });" +
                "for (var i = 1; i < T.stops.length; i++) { if (!(T.stops[i - 1].compareDocumentPosition(T.stops[i]) & Node.DOCUMENT_POSITION_FOLLOWING)) { R.breaks++; } }" +
                "return R;"));
            TestContext.Out.WriteLine(What + ": " + Found.GetProperty("stops").GetInt32() + " stops of the Tab key for " + Found.GetProperty("wanted").GetInt32() + " enabled controls, buttons and links");
            Assert.Multiple(() =>
            {
                Assert.That(Found.GetProperty("wanted").GetInt32(), Is.GreaterThan(0), What + ": the page has controls to reach");
                Assert.That(Listed(Found, "missing"), Is.Empty, What + ": every enabled control, button and link is reached with the Tab key");
                Assert.That(Listed(Found, "bad"), Is.Empty, What + ": every stop shows its focus ring and is in view");
                Assert.That(Found.GetProperty("breaks").GetInt32(), Is.LessThanOrEqualTo(1), What + ": the stops are in the page's order (but for the one return to its top)");
            });
        }

        private static async Task Evidence(Chrome B, string What, params string[] Secrets)
        {
            await Fits(B, What, Secrets);
            await Reached(B, What);
        }

        private static Task<string?> TextOf(Chrome B, string Id) =>
            B.Text("(function () { var e = document.getElementById(" + JsonSerializer.Serialize(Id) + "); return e ? (e.textContent || '').replace(/\\s+/g, ' ').trim() : null; })()");

        // ---- a saved search's editor, with its campground and filter selectors ----

        [Test]
        public async Task ASavedSearchsEditor_WithItsCampgroundAndFilterSelectors_FitsIn320Pixels_AndIsChangedAndSavedByKeys()
        {
            await using Scene Sc = await Scene.Start(async S =>
            {
                WebTestHost Host = await SearchesPageTests.Start();
                S.Use(Host, Host.DisposeAsync);
                File.WriteAllText(S.In("Alpha.yaml"), SearchesPageTests.Search("First trip", Extra: "includeEquipment:\n- Tent\n- Hammock\nexcludeSites:\n- '001'\n"));
            });
            Chrome B = Sc.B;
            await B.Open(Sc.Root + "searches/Alpha.yaml");
            Assert.That(await TextOf(B, "campground-current"), Does.Contain(SearchesPageTests.UpperPines.Label), "the search's campground is chosen");
            Assert.That(await B.Number("document.querySelectorAll('fieldset.selector').length"), Is.EqualTo(8), "the eight filter selectors");
            Assert.That(await B.Number("document.querySelectorAll('#f-includeSites .option input[type=checkbox]').length"), Is.EqualTo(30), "a campground's campsites as choices");
            Assert.That(await B.Is("document.querySelector('#f-includeSites ul.options.long') && document.querySelector('#f-includeEquipment .others')"), Is.True, "a long list in its own scroll area, and a value the campground does not have");
            await Evidence(B, "the search editor");

            //a campsite excluded with the keyboard: Tab to its box, Space, Tab to Save, Enter
            await TabTo(B, "#f-excludeSites-o-1");
            await Key(B, " ", "Space", 32);
            await B.Until("document.getElementById('f-excludeSites-o-1').checked", "the box checked with the keyboard");
            await TabTo(B, Save);
            await Activate(B);
            await Focused(B, "status", "the save's result");
            Assert.That(await TextOf(B, "status"), Does.StartWith("Info: Saved Alpha.yaml."));
            Assert.That(await B.Text("document.getElementById('status').getAttribute('role')"), Is.EqualTo("status"));
            Assert.That(File.ReadAllText(Sc.In("Alpha.yaml")), Does.Contain("excludeSites:\n- '001'\n- '002'\n"), "the file on disk has the campsite the keyboard chose");
            await Fits(B, "the search editor, saved");
            await Sc.NoErrorsOrViolations();
        }

        // ---- the results page, with a run's rows ----

        [Test]
        public async Task TheResultsPage_WithARunsRows_FitsIn320Pixels_AndTheRunIsStartedByKeys()
        {
            ResultsPageTests.ResultsHost R = null!;
            await using Scene Sc = await Scene.Start(async S =>
            {
                R = await ResultsPageTests.ResultsHost.Start(LiveInterval: Interval);
                S.Use(R.Host, R.DisposeAsync);
                File.WriteAllText(R.In("Alpha.yaml"), ResultsPageTests.Search("First trip"));
            });
            Chrome B = Sc.B;
            await B.Open(Sc.Root + "results");
            await Evidence(B, "the results page before a run");

            await TabTo(B, "main button[formaction='/results?handler=start']");
            await Activate(B);
            await B.Until("document.getElementById('results-heading') && document.querySelector('.openings li') && !document.getElementById('progress')", "the run's results");
            Assert.That(R.Gov.Requests, Is.GreaterThan(0), "the run asked the test's recreation.gov");
            Assert.That(await B.Number("document.querySelectorAll('.openings li').length"), Is.GreaterThan(1), "the run's rows");
            Assert.That(await B.Number("document.querySelectorAll('.openings .booking a').length"), Is.GreaterThan(1), "each with its booking link");
            Assert.That(await TextOf(B, "status"), Is.Not.Null.And.Not.Empty, "the run's state in words");
            Assert.That(await TextOf(B, "ended"), Is.Not.Null.And.Not.Empty, "when the run ended, in words");
            Assert.That(await TextOf(B, "shown-heading"), Is.EqualTo("First trip"));
            await Evidence(B, "the results page with a run's rows", ResultsPageTests.Sentinel);

            Assert.That(Directory.Exists(R.In("Camp.History")), Is.False, "a run writes no Camp.History");
            Assert.That((MonitoringPageTests.Emails.Count, MonitoringPageTests.Published.Count, Ntfy.Seen), Is.EqualTo((0, 0, 0)), "and sends nothing");
            await Sc.NoErrorsOrViolations();
        }

        // ---- the monitoring page: its warnings while a check searches, a last check's openings, Start and Stop by keys ----

        private const string NoteSearchFile = "Date note.yaml";
        private const string NoteSearchName = "Date note";

        // a second search, on the fixture's own campground, with an entry of searchValueDates that is no date: the start warns
        // of it and ignores it (ParitySyncWebTests' own, copied)
        private static string NoteSearch() =>
            "displayName: " + NoteSearchName + "\nautoRun: true\ncampgroundID: '" + ResultsPageTests.CampgroundId + "'\ntotalHumans: 2\nsearchBy: SpecificDates\nsearchValue: 0\n" +
            "searchValueDates:\n  - " + ParityRun.NightA(12).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) + "\n  - not-a-date\n" +
            "showMonday: true\nshowTuesday: true\nshowWednesday: true\nshowThursday: true\nshowFriday: true\nshowSaturday: true\nshowSunday: true\nconsecutiveDays: 1\n";

        // the shared scenario's answers (ParitySyncWebTests' own, copied): the answered month as ParityRun answers it, the
        // month after it recreation.gov's heavy-traffic answer, and nothing open at the fixture's own campground
        private static string CheckAnswer(string Url) =>
            !Url.Contains("/campground/" + ParityRun.CampgroundId + "/", StringComparison.Ordinal) ? MonitoringPageTests.Nothing(Url)
            : ParityRun.MonthOf(Url) == ParityRun.MonthA ? ParityRun.MonthABody() : ParityRun.HeavyTraffic;

        [Test]
        public async Task TheMonitoringPage_WithItsWarningsAndALastChecksOpenings_FitsIn320Pixels_AndIsStartedAndStoppedByKeys()
        {
            const string StatusText = "document.getElementById('status').textContent";
            using var Third = new ManualResetEventSlim(false);
            using var Go = new ManualResetEventSlim(false);
            int Asked = 0;
            //the third request of the month that is tried again waits, so the page is looked at while the check searches
            MonitoringPageTests.Answer = Url =>
            {
                if (Url.Contains("/campground/" + ParityRun.CampgroundId + "/", StringComparison.Ordinal) && ParityRun.MonthOf(Url) == ParityRun.MonthB
                    && Interlocked.Increment(ref Asked) == 3)
                {
                    Third.Set();
                    Go.Wait(Held);
                }
                return CheckAnswer(Url);
            };
            MonitoringPageTests.MonitoringHost M = null!;
            try
            {
                await using Scene Sc = await Scene.Start(async S =>
                {
                    M = await MonitoringPageTests.MonitoringHost.Start(More: Settings =>
                    {
                        Settings.LiveInterval = Interval;
                    });
                    S.Use(M.Host, M.DisposeAsync);
                    ParityRun.WriteCampground(M.Cache);
                    File.WriteAllText(M.In(ParityRun.SearchFile), ParityRun.SearchText());
                    File.WriteAllText(M.In(NoteSearchFile), NoteSearch());
                    ParityRun.KeepAMarker(M.Folder);
                });
                Chrome B = Sc.B;
                await B.Open(Sc.Root + "monitoring");
                Assert.That(await B.Text(StatusText), Is.EqualTo("Not running."));
                Assert.That(await B.Text("document.getElementById('status').getAttribute('role')"), Is.EqualTo("status"), "the state is a status region while the page does not update by itself");
                Assert.That(await TextOf(B, "actions-unavailable"), Is.EqualTo(MonitoringWording.StopUnavailableIdle), "why Stop and Restart can't be used, in words");
                await Evidence(B, "the monitoring page, never started", MonitoringPageTests.Sentinel);

                //Start, with the keyboard
                await TabTo(B, "#start-button");
                await Activate(B);
                Assert.That(Third.Wait(Long), Is.True, "the month was asked for a third time");
                await B.Until("document.getElementById('start-notes') && document.getElementById('retrying') && document.getElementById('retrying').textContent.indexOf('2 further attempts') > 0",
                    "the warnings while the check searches");
                Assert.That(await TextOf(B, "start-notes"), Is.EqualTo("Warning: search \"" + NoteSearchName + "\": \"not-a-date\" in searchValueDates is not a date and is ignored."));
                Assert.That(await TextOf(B, "retrying"), Does.StartWith("Warning: " + MonitoringWording.RetryingLabel + ". "));
                Assert.That(await B.Text(StatusText), Does.Match("^(Running|Starting)"), "the state in words");
                Assert.That(await B.Is("document.getElementById('live-announce').getAttribute('role') === 'status' && document.getElementById('live-announce').getAttribute('aria-live') === 'polite'"), Is.True,
                    "while the page updates by itself, its announcements are the status region");
                await Evidence(B, "the monitoring page while a check searches, with its warnings", MonitoringPageTests.Sentinel);

                //the check's end: its openings, the months not checked, the campsite not matched and the marker not removed
                Go.Set();
                M.Waits.Await();
                await B.Until("document.getElementById('check-summary') && document.getElementById('check-summary').textContent.indexOf('Check 1 at ') === 0 && "
                    + StatusText + ".indexOf('Running: the next check starts at ') === 0 && document.querySelector('.openings li')", "the first check with its openings");
                string Summary = (await TextOf(B, "check-summary"))!;
                Assert.That(Summary, Does.Contain("4 new openings").And.Contain("1 month was not checked (recreation.gov reported heavy traffic).").And.EndWith(NotificationHistory.NotRemovedText(1)));
                Assert.That(await TextOf(B, "start-notes"), Does.StartWith("Warning: "), "the start's note lasts with the start");
                Assert.That(await B.Is("!document.getElementById('retrying')"), Is.True, "nothing is tried again once the check has ended");
                Assert.That(await B.Text("document.body.innerText"), Does.Contain(MonitoringWording.SomeMonthsNotChecked).And.Contain("Booking page of Site Alder").And.Contain("Booking page of Site Cedar"));
                Assert.That(MonitoringPageTests.Emails, Has.Count.EqualTo(2), "the check's emails went to the test's seam (recorded, never sent)");
                await Evidence(B, "the monitoring page with a last check's openings and its warnings", MonitoringPageTests.Sentinel);

                //Stop, with the keyboard (Space)
                await TabTo(B, "#stop-button");
                await Activate(B, Space: true);
                await B.Until(StatusText + ".indexOf('Not running: it was stopped at ') === 0 && !document.getElementById('live')", "the stopped monitoring");
                Assert.That(M.Monitoring.Controller.View().Status.IsRunning, Is.False);
                Assert.That(M.LockIsHeld(), Is.False, "the monitoring's lock is let go");
                await Evidence(B, "the monitoring page, stopped", MonitoringPageTests.Sentinel);
                await Sc.NoErrorsOrViolations();
            }
            finally
            {
                Go.Set();
            }
        }

        // ---- a campground's details ----

        [Test]
        public async Task ACampgroundsDetails_ChosenByKeys_FitIn320Pixels()
        {
            await using Scene Sc = await Scene.Start(async S =>
            {
                (WebTestHost Host, CampgroundsPageTests.Data _) = await CampgroundsPageTests.Start();
                S.Use(Host, Host.DisposeAsync);
            });
            Chrome B = Sc.B;
            await B.Open(Sc.Root + "campgrounds/park");
            //the park chosen in its list (the arrow key), Show, then the campground's link: the keyboard alone
            await TabTo(B, "#park");
            await Key(B, "ArrowDown", "ArrowDown", 40);
            await B.Until("document.getElementById('park').selectedIndex === 1", "the park chosen with the arrow key");
            await TabTo(B, "main form button[type=submit]");
            await Activate(B);
            Assert.That(await B.Number("document.querySelectorAll('.lookup-list a').length"), Is.EqualTo(3), "the park's campgrounds");
            await Evidence(B, "the campgrounds of a park");
            await TabTo(B, ".lookup-list a");
            await Activate(B);
            Assert.That(await TextOf(B, "campground-id"), Is.EqualTo(CampgroundsPageTests.Twin), "the campground the keyboard chose, by its ID");
            Assert.That(await TextOf(B, "details-heading"), Is.EqualTo("UPPER PINES " + CampgroundsPageTests.Twin));
            Assert.That(await B.Text("document.getElementById('details').innerText"), Does.Contain("209-372-8502").And.Contain("Line one").And.Contain("Turn left").And.Contain("$36"));
            await Evidence(B, "a campground's details");

            //a campground with markup in its name and park, and one of a state's 1,234 campgrounds, fifty at a time
            await B.Open(Sc.Root + "campgrounds/park?park=" + Uri.EscapeDataString("=<b>Zion</b> & Co") + "&id=10241505");
            Assert.That(await TextOf(B, "campground-id"), Is.EqualTo("10241505"));
            await Fits(B, "a campground's details, markup in its names");
            await B.Open(Sc.Root + "campgrounds/state?state=CA&id=9000001");
            Assert.That(await B.Number("document.querySelectorAll('.lookup-list a').length"), Is.EqualTo(50));
            Assert.That(await TextOf(B, "campground-id"), Is.EqualTo("9000001"));
            await Evidence(B, "a campground's details beside a state's list");
            await Sc.NoErrorsOrViolations();
        }

        // ---- the guided setup's steps after the first ----

        [Test]
        public async Task TheGuidedSetupsStepsAfterTheFirst_FitIn320Pixels_AndAreWalkedByKeys()
        {
            await using Scene Sc = await Scene.Start(async S =>
            {
                WebTestHost Host = await GuidedSetupPageTests.Start();
                S.Use(Host, Host.DisposeAsync);
                File.WriteAllText(S.In("General.yaml"), GeneralText);
                File.WriteAllText(S.In("Email.yaml"), EmailText);
                File.WriteAllText(S.In("Alpha.yaml"), SearchesPageTests.Search("First trip"));
            });
            Chrome B = Sc.B;

            //the ntfy way, with no Ntfy.yaml yet: what it needs, in words, above a new file's form (nothing is written before Save)
            await B.Open(Sc.Root + "guided-setup/ntfy/notifications");
            Assert.That(await TextOf(B, "needs"), Does.StartWith("Warning: to continue, Ntfy.yaml must be saved"));
            Assert.That(await B.Is("document.getElementById('f-topic') && document.getElementById('f-server')"), Is.True, "Ntfy.yaml's form");
            await Evidence(B, "the guided setup's ntfy step, no file yet", SmtpCanary);
            Assert.That(File.Exists(Sc.In("Ntfy.yaml")), Is.False, "nothing is written before Save");

            //the email way from the first step: the choice (Space), Continue (Enter), then each step by its own button or link
            await B.Open(Sc.Root + "guided-setup");
            await TabTo(B, "#method-email");
            await Key(B, " ", "Space", 32);
            await B.Until("document.getElementById('method-email').checked", "the email way chosen with the keyboard");
            await TabTo(B, "main button[name=continue]");
            await Activate(B);
            Assert.That(await B.Text("location.pathname"), Does.StartWith("/guided-setup/email/"), "the email way's first step that is not done");

            await B.Open(Sc.Root + "guided-setup/email/notifications");
            Assert.That(await B.Is("document.getElementById('f-smtpPassword').type === 'password' && document.getElementById('f-smtpPassword').value === ''"), Is.True, "the SMTP password's box, empty");
            await Evidence(B, "the guided setup's email step", SmtpCanary);
            await TabTo(B, "main button[name=action][value=continue]");
            await Activate(B);
            Assert.That(await B.Text("location.pathname"), Is.EqualTo("/guided-setup/email/search"), "Save and continue leads to the search step");
            Assert.That(await TextOf(B, "search-state"), Is.EqualTo(GuidedSetupWording.SearchReadyText));
            await Evidence(B, "the guided setup's search step", SmtpCanary);

            await TabTo(B, "main .search-files a");
            await Activate(B);
            Assert.That(await B.Text("location.pathname"), Is.EqualTo("/guided-setup/email/search/Alpha.yaml"));
            Assert.That(await TextOf(B, "campground-current"), Does.Contain(SearchesPageTests.UpperPines.Label));
            await Evidence(B, "the guided setup's search step, one search's settings", SmtpCanary);
            await TabTo(B, "main button[name=action][value=continue]");
            await Activate(B);
            Assert.That(await B.Text("location.pathname"), Is.EqualTo("/guided-setup/email/turn-on"), "Save and continue leads to the last step before the end");
            await Evidence(B, "the guided setup's turn-on step", SmtpCanary);

            await TabTo(B, "main form[action$='handler=turnon'] button");
            await Activate(B);
            Assert.That(await B.Text("location.pathname"), Is.EqualTo("/guided-setup/email/done"));
            Assert.That(File.ReadAllText(Sc.In("General.yaml")), Does.StartWith("outputTo: Email\n"), "turning on saved outputTo, by the keyboard");
            Assert.That(await TextOf(B, "monitoring-state"), Does.StartWith("Info: Not running"), "and started nothing");
            Assert.That(await B.Text("document.getElementById('monitoring-state').getAttribute('role')"), Is.EqualTo("status"));
            await Evidence(B, "the guided setup's last step", SmtpCanary);
            Assert.That(Sc.Host.Service<WebMonitoring>().Controller.View().Generation, Is.Zero, "no monitoring was started");
            Assert.That((MonitoringPageTests.Emails.Count, MonitoringPageTests.Requested.Count, Ntfy.Seen), Is.EqualTo((0, 0, 0)), "nothing was sent or asked");
            await Sc.NoErrorsOrViolations();
        }

        // ---- the first start's setup page and the sign-in ----

        [Test]
        public async Task TheFirstStartsSetupAndTheSignIn_FitIn320Pixels_AndAreUsedByKeys_ARefusalTakingTheFocus()
        {
            const string Wrong = "wrong narrow password 1";
            const string Alert = "document.activeElement && document.activeElement.getAttribute('role') === 'alert' && document.activeElement.querySelector('#error-title') !== null";
            await using Scene Sc = await Scene.Start(async S =>
            {
                WebTestHost Host = await WebTestHost.Start();
                S.Use(Host, Host.DisposeAsync);
            }, SignIn: false);
            Chrome B = Sc.B;
            string Code = Sc.Host.NewSetupCode();
            await B.Open(Sc.Root.TrimEnd('/'));
            Assert.That(await B.Text("location.pathname"), Is.EqualTo("/setup"), "without a password every page is the setup");
            await Focused(B, "code", "the setup opens at its first box");
            await Evidence(B, "the setup page", Code);

            //Set the password with nothing entered: refused, the problems' summary has the focus
            await TabTo(B, "main form[action='/setup'] button[type=submit]");
            await Activate(B);
            await B.Until(Alert, "the refused setup's problems have the focus", 10);
            Assert.That(await B.Text("document.title"), Does.StartWith("Error: "));
            Assert.That(await B.Number("document.querySelectorAll('[aria-invalid=true]').length"), Is.GreaterThan(0));
            Assert.That(await TextOf(B, "code-error"), Does.StartWith("Error: "), "a box's error says that it is one, also where it is not seen");
            await Evidence(B, "the setup page, refused", Code);
            Assert.That(File.Exists(Sc.In("Web.password")), Is.False);

            //the code and the password typed, Set the password
            await TypeInto(B, "code", Code);
            await TypeInto(B, "password", WebTestHost.Password);
            await TypeInto(B, "repeat", WebTestHost.Password);
            await TabTo(B, "main form[action='/setup'] button[type=submit]");
            await Activate(B);
            Assert.That(await B.Text("location.pathname + location.search"), Is.EqualTo("/signin?notice=password-set"));
            Assert.That(new WebPasswordFile(Sc.Host.Folder).Verify(WebTestHost.Password), Is.True, "the password the keyboard typed is set");
            Assert.That(await B.Text("(function () { var n = document.querySelector('.message.notice'); return n.getAttribute('role') + ': ' + n.textContent.trim(); })()"), Is.EqualTo("status: The password is set. Sign in with it."));
            await Focused(B, "password", "the sign-in opens at its box");
            await Evidence(B, "the sign-in page, after the setup", Code, WebTestHost.Password);

            //a wrong password, sent with Enter in its box: refused, the problem has the focus, nothing typed is on the page
            await TypeInto(B, "password", Wrong);
            await Activate(B);
            await B.Until(Alert, "the refused sign-in's problem has the focus", 10);
            Assert.That(await B.Text("location.pathname"), Is.EqualTo("/signin"));
            Assert.That(await B.Text("document.title"), Does.StartWith("Error: "));
            Assert.That(await B.Is("document.getElementById('password').getAttribute('aria-invalid') === 'true' && document.getElementById('password').value === ''"), Is.True);
            Assert.That(await TextOf(B, "password-error"), Does.StartWith("Error: "));
            await Evidence(B, "the sign-in page, refused", Code, WebTestHost.Password, Wrong);

            //the problem's link leads to the box (Tab, Enter), then the right password and Sign in
            await TabTo(B, "main .message.error a");
            await Key(B, "Enter", "Enter", 13, "\r");
            await Focused(B, "password", "the problem's link leads to the box");
            await Type(B, WebTestHost.Password);
            Assert.That(await B.Text("document.getElementById('password').value"), Is.EqualTo(WebTestHost.Password));
            await TabTo(B, "main form button[type=submit]");
            await Activate(B);
            Assert.That(await B.Text("location.pathname"), Is.Not.EqualTo("/signin").And.Not.EqualTo("/setup"));
            Assert.That(await B.Is("document.querySelector(\"nav form[action='/signout'] button\")"), Is.True, "signed in by the keyboard");
            await Sc.NoErrorsOrViolations();
        }

        // ---- a search whose names are one long word ----

        // a search file's name and a search's display name as a person writes them without a space: no browser breaks such a
        // word by itself
        private const string LongFile = "yosemite_upper_pines_july_2027_long_weekend.yaml";
        private const string LongName = "Yosemite_Upper_Pines_July_2027_Long_Weekend";

        // The pages that show a search's file name or display name, with names of one long word: the list of search files, the
        // search's editor and its result after Save (which names the file), the guided setup's search step and its one search,
        // and the results page before and after a run. Every page is looked at before the test judges, so one run names every
        // part that is too wide
        [Test]
        public async Task ASearchWhoseNamesAreOneLongWord_FitsIn320Pixels_OnTheSearchesGuidedAndResultsPages()
        {
            ResultsPageTests.ResultsHost R = null!;
            await using Scene Sc = await Scene.Start(async S =>
            {
                R = await ResultsPageTests.ResultsHost.Start(LiveInterval: Interval);
                S.Use(R.Host, R.DisposeAsync);
                File.WriteAllText(R.In(LongFile), ResultsPageTests.Search(LongName));
            });
            Chrome B = Sc.B;
            var Problems = new List<string>();
            await B.Open(Sc.Root + "searches");
            Assert.That(await B.Text("document.querySelector('.search-files a').textContent"), Is.EqualTo(LongFile));
            Problems.AddRange(await Looked(B, "the list of search files", ResultsPageTests.Sentinel));
            await B.Open(Sc.Root + "searches/" + LongFile);
            Assert.That(await B.Text("document.querySelector('main h2').textContent"), Is.EqualTo(LongName + " (" + LongFile + ")"));
            Problems.AddRange(await Looked(B, "the search editor", ResultsPageTests.Sentinel));
            await TabTo(B, Save);
            await Activate(B);
            await Focused(B, "status", "the save's result");
            Assert.That(await TextOf(B, "status"), Does.Contain(LongFile), "the result names the file");
            Problems.AddRange(await Looked(B, "the search editor, after Save", ResultsPageTests.Sentinel));
            await B.Open(Sc.Root + "guided-setup/email/search");
            Assert.That(await B.Text("document.querySelector('.search-files .file-name').textContent"), Is.EqualTo(LongFile));
            Problems.AddRange(await Looked(B, "the guided setup's search step", ResultsPageTests.Sentinel));
            await B.Open(Sc.Root + "guided-setup/email/search/" + LongFile);
            Assert.That(await B.Text("document.querySelector('main h3').textContent"), Is.EqualTo(LongName + " (" + LongFile + ")"));
            Problems.AddRange(await Looked(B, "the guided setup's search step, one search's settings", ResultsPageTests.Sentinel));
            await B.Open(Sc.Root + "results");
            Problems.AddRange(await Looked(B, "the results page before a run", ResultsPageTests.Sentinel));
            await TabTo(B, "main button[formaction='/results?handler=start']");
            await Activate(B);
            await B.Until("document.getElementById('results-heading') && document.querySelector('.openings li') && !document.getElementById('progress')", "the run's results");
            Assert.That(await TextOf(B, "shown-heading"), Is.EqualTo(LongName));
            Problems.AddRange(await Looked(B, "the results page with a run's rows", ResultsPageTests.Sentinel));
            Assert.That(Problems, Is.Empty);
            await Sc.NoErrorsOrViolations();
        }

        // The monitoring page with such a search: the start's note about its dates names it, and so do the last check's
        // searches and the heading of its openings
        [Test]
        public async Task TheMonitoringPage_WithASearchWhoseNameIsOneLongWord_FitsIn320Pixels()
        {
            MonitoringPageTests.MonitoringHost M = null!;
            await using Scene Sc = await Scene.Start(async S =>
            {
                M = await MonitoringPageTests.MonitoringHost.Start(More: Settings =>
                {
                    Settings.LiveInterval = Interval;
                });
                S.Use(M.Host, M.DisposeAsync);
                File.WriteAllText(M.In(LongFile), NoteSearch().Replace(NoteSearchName, LongName));
            });
            Chrome B = Sc.B;
            await B.Open(Sc.Root + "monitoring");
            await TabTo(B, "#start-button");
            await Activate(B);
            M.Waits.Await();
            await B.Until("document.getElementById('check-summary') && document.getElementById('status').textContent.indexOf('Running: the next check starts at ') === 0 && document.querySelector('.openings li')",
                "the first check with its openings");
            Assert.That(await TextOf(B, "start-notes"), Is.EqualTo("Warning: search \"" + LongName + "\": \"not-a-date\" in searchValueDates is not a date and is ignored."));
            Assert.That(await TextOf(B, "shown-heading"), Is.EqualTo(LongName));
            List<string> Problems = await Looked(B, "the monitoring page, its start's note and its last check naming the search", MonitoringPageTests.Sentinel);
            await TabTo(B, "#stop-button");
            await Activate(B);
            await B.Until("document.getElementById('status').textContent.indexOf('Not running: it was stopped at ') === 0", "the stopped monitoring");
            Assert.That(Problems, Is.Empty);
            await Sc.NoErrorsOrViolations();
        }

        // ---- Email.yaml's and Ntfy.yaml's pages: whether the variable is set ----

        [TestCase(false)]
        [TestCase(true)]
        public async Task EmailsAndNtfysPages_SayWhetherTheVariableIsSet_In320Pixels_NeverItsValue(bool IsSet)
        {
            SmtpPassword.GetEnvironment = Name => IsSet && Name == "CAMPERTRON_EMAIL_PASSWORD" ? VariableCanary + "-password" : null;
            NtfyToken.GetEnvironment = Name => IsSet && Name == "CAMPERTRON_NTFY_TOKEN" ? VariableCanary + "-token" : null;
            await using Scene Sc = await WithSettings();
            Chrome B = Sc.B;
            foreach ((string Address, string Id, string Label) in new[]
            {
                ("settings/email", "email-variable", SecretVariableWording.EmailLabel(SecretVariableWording.Web)),
                ("settings/ntfy", "ntfy-variable", SecretVariableWording.NtfyLabel(SecretVariableWording.Web))
            })
            {
                await B.Open(Sc.Root + Address);
                Assert.That(Label, Does.EndWith(" set where this web UI runs"));
                Assert.That(await B.Text("document.querySelector('#" + Id + " dt').textContent + ': ' + document.querySelector('#" + Id + " dd').textContent"),
                    Is.EqualTo(Label + ": " + (IsSet ? "Yes" : "No")), Address);
                Assert.That(await B.Is(Script("return Array.from(document.querySelectorAll('#" + Id + " dt, #" + Id + " dd')).every(function (e) { var r = e.getBoundingClientRect();"
                    + " return shown(e) && r.left >= 0 && r.right <= document.documentElement.clientWidth + 0.5 && e.scrollWidth <= e.clientWidth + 1; });")), Is.True, Address + ": the line and its answer are whole in the window");
                // the variable's name is one long word (underscores, no spaces): whether it fits 320 pixels depends on the font (it
                // did not in CI's Chrome, whose font is wider than this computer's), so its wrapping is judged apart from any font, in
                // a box far narrower than the word
                Assert.That(await B.Is("(function () { var l = document.getElementById('" + Id + "'), t = l.querySelector('dt'); l.style.width = '6rem';"
                    + " var fits = t.scrollWidth <= t.clientWidth + 1 && l.scrollWidth <= l.clientWidth + 1 && t.getBoundingClientRect().height > 40; l.style.width = ''; return fits; })()"),
                    Is.True, Address + ": the variable's name wraps where its box is narrower than it, in any font");
                await Evidence(B, "/" + Address + (IsSet ? ", the variable set" : ", the variable not set"), VariableCanary, SmtpCanary);
            }
            Assert.That(await B.Is("document.getElementById('f-topic').type === 'text'"), Is.True, "the topic is shown in Ntfy.yaml's own editor, as approved");
            await B.Open(Sc.Root + "settings/email");
            Assert.That(await B.Is("document.getElementById('f-smtpPassword').type === 'password' && document.getElementById('f-smtpPassword').value === ''"), Is.True, "the SMTP password's box, empty");
            await Sc.NoErrorsOrViolations();
        }

        // ---- Save, Revert changes and a refused Save, by keys ----

        [Test]
        public async Task ASettingsFile_IsSavedRevertedAndRefused_ByKeysAlone_TheRefusalsProblemsTakingTheFocus()
        {
            const string NewPassword = "cnry-narrow-typed-7733";
            await using Scene Sc = await WithSettings();
            Chrome B = Sc.B;
            string File_ = Sc.In("Email.yaml");
            await B.Open(Sc.Root + "settings/email");

            //Save: the port typed in place of the old one, Tab to Save, Enter
            await TypeInto(B, "f-smtpPort", "2525");
            await TabTo(B, Save);
            await Activate(B);
            await Focused(B, "status", "the save's result");
            Assert.That(await TextOf(B, "status"), Does.StartWith("Info: Saved Email.yaml."));
            Assert.That(await B.Text("document.getElementById('status').getAttribute('role')"), Is.EqualTo("status"));
            Assert.That(File.ReadAllText(File_), Is.EqualTo(EmailText.Replace("smtpPort: 587", "smtpPort: 2525")), "the file on disk has the port the keyboard typed, and nothing else changed");
            await Evidence(B, "/settings/email, saved", SmtpCanary);

            //Revert changes: another port typed, Tab to Revert changes, Space; the box has the saved port again
            await TypeInto(B, "f-smtpPort", "26");
            await TabTo(B, Revert);
            await Activate(B, Space: true);
            await Focused(B, "status", "the revert's result");
            Assert.That(await TextOf(B, "status"), Does.StartWith("Info: "));
            Assert.That(await B.Text("document.getElementById('f-smtpPort').value"), Is.EqualTo("2525"), "the saved value is back");
            Assert.That(File.ReadAllText(File_), Does.Contain("smtpPort: 2525\n"), "a revert writes nothing");

            //a Save the form refuses: the problems' summary is an alert and has the focus, the box is tied to its error, the
            //title says so, and nothing is written
            await TypeInto(B, "f-smtpPort", "x");
            await TabTo(B, Save);
            await Activate(B);
            await Focused(B, "error-summary", "the refused save's problems");
            Assert.That(await B.Text("document.getElementById('error-summary').getAttribute('role')"), Is.EqualTo("alert"));
            Assert.That(await TextOf(B, "error-title"), Is.EqualTo("There is a problem"));
            Assert.That(await B.Text("document.title"), Does.StartWith("Error: "));
            Assert.That(await B.Is("document.getElementById('f-smtpPort').getAttribute('aria-invalid') === 'true'"), Is.True);
            Assert.That(await TextOf(B, "f-smtpPort-msg"), Does.StartWith("Error: "));
            Assert.That(File.ReadAllText(File_), Does.Contain("smtpPort: 2525\n"), "a refused save writes nothing");
            await Fits(B, "/settings/email, a save refused", SmtpCanary);
            //the summary's link leads to the box: Tab from the summary, Enter
            await Tab(B);
            Assert.That(await B.Text("document.activeElement.getAttribute('href')"), Is.EqualTo("#f-smtpPort"), "the first stop after the summary is its link");
            await Key(B, "Enter", "Enter", 13, "\r");
            await Focused(B, "f-smtpPort", "the problem's link leads to its box");
            await Reached(B, "/settings/email, a save refused");

            //a new SMTP password typed and saved: in the file, never in a page
            await TypeInto(B, "f-smtpPort", "2526");
            await TypeInto(B, "f-smtpPassword", NewPassword);
            Assert.That(await B.Text("document.getElementById('f-smtpPassword').type"), Is.EqualTo("password"), "typed unseen");
            await TabTo(B, Save);
            await Activate(B);
            await Focused(B, "status", "the save's result");
            string Saved = File.ReadAllText(File_);
            Assert.That(Saved, Does.Contain("smtpPort: 2526\n").And.Contain("smtpPassword: " + NewPassword + "\n").And.Not.Contain(SmtpCanary), "the file on disk has the password the keyboard typed");
            Assert.That(await B.Text("document.getElementById('f-smtpPassword').value"), Is.Empty, "the box is empty again");
            await Fits(B, "/settings/email, a new password saved", SmtpCanary, NewPassword);
            await Sc.NoErrorsOrViolations();
        }

        // ---- the test email and the test notification, by keys, to the tests' seams only ----

        [Test]
        public async Task TheTestEmailAndTheTestNotification_AreAskedForByKeys_AndGoToTheTestsSeamsOnly()
        {
            await using Scene Sc = await WithSettings();
            Chrome B = Sc.B;
            string[] Before = Directory.GetFileSystemEntries(Sc.Host.Folder).Select(Path.GetFileName).Where(Name => !Name!.StartsWith("Web.", StringComparison.Ordinal)).OrderBy(Name => Name, StringComparer.Ordinal).ToArray()!;

            await B.Open(Sc.Root + "settings/email");
            await TabTo(B, Test);
            Assert.That(await B.Text("document.activeElement.textContent"), Is.EqualTo("Send a test email"));
            await Activate(B);
            await Focused(B, "test-result", "the test email's result");
            Assert.That(await TextOf(B, "test-result"), Does.StartWith("Info: the SMTP server accepted the test email for 1 recipient at "));
            Assert.That(await B.Text("document.getElementById('test-result').getAttribute('role')"), Is.EqualTo("status"));
            Assert.That((MonitoringPageTests.Emails.Count, Ntfy.Seen), Is.EqualTo((1, 0)), "one test email, to the test's seam (recorded, never sent)");
            await Evidence(B, "/settings/email, a test email's result", SmtpCanary);

            await B.Open(Sc.Root + "settings/ntfy");
            await TabTo(B, Test);
            Assert.That(await B.Text("document.activeElement.textContent"), Is.EqualTo("Send a test notification"));
            await Activate(B, Space: true);
            await Focused(B, "test-result", "the test notification's result");
            Assert.That(await TextOf(B, "test-result"), Does.StartWith("Info: the ntfy server accepted the test notification at "));
            Assert.That((MonitoringPageTests.Emails.Count, Ntfy.Seen, MonitoringPageTests.Published.Count), Is.EqualTo((1, 1, 0)), "one test notification, to the test's handler (counted, never sent)");
            await Evidence(B, "/settings/ntfy, a test notification's result", SmtpCanary);

            Assert.That(Directory.GetFileSystemEntries(Sc.Host.Folder).Select(Path.GetFileName).Where(Name => !Name!.StartsWith("Web.", StringComparison.Ordinal)).OrderBy(Name => Name, StringComparer.Ordinal).ToArray(),
                Is.EqualTo(Before), "a test writes nothing: no Camp.History, no monitoring lock");
            Assert.That(Sc.Host.Service<WebMonitoring>().Controller.View().Generation, Is.Zero, "and starts no monitoring");
            Assert.That(MonitoringPageTests.Requested, Is.Empty, "and asks recreation.gov nothing");
            await Sc.NoErrorsOrViolations();
        }
    }
}
