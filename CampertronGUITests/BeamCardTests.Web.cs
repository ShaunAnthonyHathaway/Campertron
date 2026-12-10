using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Campertron.ViewModels;
using Campertron.Views;
using CampertronLibrary.function.Transfer.Apply;
using static CampertronGUITests.GuiTestHelpers;

namespace CampertronGUITests
{
    // The desktop GUI's Beam with the web UI (v0.4.0's phase 23, D154; v0.4.0-beam.md §Validation plan, BM-X, the part phase 23 owes;
    // PT3 runs the rest): a real web UI, CampertronConsole --web as a process of its own (its own data, home and working folders; without
    // a password, on 127.0.0.1 only; every proxy variable at a loopback port that refuses), driven by its pages as a browser's forms are
    // (the form's token, the step's token, the page's own Origin), beams with the window in this process. Loopback only. The receiver's
    // code is read from its own screen; the receiver alone previews and applies; what it saves is the transfer core's own import of the
    // same choices into a copy of its folder, byte for byte.
    public partial class BeamCardTests
    {
        // the web UI as a process, and a browser's part of it
        private sealed class WebPeer : IDisposable
        {
            private static readonly Regex Token = new Regex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"", RegexOptions.CultureInvariant);
            private readonly Process Web;
            private readonly HttpClientHandler Handler = new HttpClientHandler { AllowAutoRedirect = false, UseCookies = true, CookieContainer = new CookieContainer(), UseProxy = false };
            private readonly HttpClient Client;
            private readonly List<string> Output = new List<string>();
            private string? FormToken;
            internal string Settings { get; }
            internal int Port { get; }
            internal const string Address = "/settings/transfer";

            private WebPeer(string Root, int Port)
            {
                this.Port = Port;
                string Data = Path.Join(Root, "data");
                Settings = Path.Join(Data, "CampertronConfig");
                foreach (string Folder in new[] { Settings, Path.Join(Root, "home"), Path.Join(Root, "work") })
                {
                    Directory.CreateDirectory(Folder);
                }
                File.WriteAllText(Path.Join(Settings, "Web.yaml"), "passwordProtection: false\nnetworkListening: false\n");
                var Start = new ProcessStartInfo("dotnet") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true, WorkingDirectory = Path.Join(Root, "work") };
                foreach (string Argument in new[] { ConsoleDll(), "--web", "--listen", "127.0.0.1", "--port", Port.ToString(System.Globalization.CultureInfo.InvariantCulture) })
                {
                    Start.ArgumentList.Add(Argument);
                }
                Start.Environment["XDG_DATA_HOME"] = Data;
                Start.Environment["HOME"] = Path.Join(Root, "home");
                Start.Environment.Remove("DOTNET_RUNNING_IN_CONTAINER");
                Start.Environment.Remove("DOTNET_RUNNING_IN_CONTAINERS");
                foreach (string Name in new[] { "HTTP_PROXY", "HTTPS_PROXY", "ALL_PROXY", "http_proxy", "https_proxy", "all_proxy" })
                {
                    Start.Environment[Name] = "http://127.0.0.1:9/";
                }
                Start.Environment["NO_PROXY"] = Start.Environment["no_proxy"] = "127.0.0.1,localhost,::1";
                Web = Process.Start(Start)!;
                Web.OutputDataReceived += (_, E) => { lock (Output) { Output.Add(E.Data ?? string.Empty); } };
                Web.ErrorDataReceived += (_, E) => { lock (Output) { Output.Add(E.Data ?? string.Empty); } };
                Web.BeginOutputReadLine();
                Web.BeginErrorReadLine();
                Client = new HttpClient(Handler) { BaseAddress = new Uri("http://127.0.0.1:" + Port + "/"), Timeout = TimeSpan.FromSeconds(30) };
            }

            // the console's build beside this suite's (the same configuration), which the project builds before these tests
            private static string ConsoleDll()
            {
                var Here = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
                string Configuration = Here.Parent!.Name;
                DirectoryInfo Root = Here;
                while (!File.Exists(Path.Join(Root.FullName, "Campertron.sln")))
                {
                    Root = Root.Parent ?? throw new AssertionException("the repository above the test folder");
                }
                string Dll = Path.Join(Root.FullName, "CampertronConsole", "bin", Configuration, Here.Name, "CampertronConsole.dll");
                Assert.That(File.Exists(Dll), Is.True, "the console's build: " + Dll);
                return Dll;
            }

            // a web UI on a free loopback port, answering (its health check), with the files given in its settings folder
            internal static WebPeer Start(string Root, IEnumerable<(string Name, string Text)> Files)
            {
                using var Probe = new TcpListener(IPAddress.Loopback, 0);
                Probe.Start();
                int Port = ((IPEndPoint)Probe.LocalEndpoint).Port;
                Probe.Stop();
                var Peer = new WebPeer(Root, Port);
                foreach ((string Name, string Text) in Files)
                {
                    File.WriteAllText(Path.Join(Peer.Settings, Name), Text);
                }
                var Clock = Stopwatch.StartNew();
                while (true)
                {
                    try
                    {
                        using HttpResponseMessage Health = Peer.Client.Send(new HttpRequestMessage(HttpMethod.Get, "/healthz"));
                        if (Health.StatusCode == HttpStatusCode.OK && Peer.MonitoringsOwnStartEnded())
                        {
                            return Peer;
                        }
                    }
                    catch (HttpRequestException)
                    {
                    }
                    Assert.That(Clock.Elapsed, Is.LessThan(TimeSpan.FromSeconds(60)), "the web UI answers: " + Peer.Said);
                    Thread.Sleep(50);
                }
            }

            // TD-67 (the readiness audit's sweep): web mode's own start of the monitoring with the web UI is an action of the
            // controller, and the web UI refuses an import while it is under way. The peer is ready once that start has ended:
            // its monitoring page no longer says Starting; looked at with the health check, on that condition only, bounded as it is
            private bool MonitoringsOwnStartEnded()
            {
                using HttpResponseMessage Answer = Client.Send(new HttpRequestMessage(HttpMethod.Get, "/monitoring"));
                Assert.That(Answer.StatusCode, Is.EqualTo(HttpStatusCode.OK), "the web UI's monitoring page");
                string Body = Answer.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                Assert.That(Body, Does.Contain("id=\"status\""), "the page says the monitoring's state");
                return !Regex.IsMatch(Body, "id=\"status\"[^>]*>\\s*Starting", RegexOptions.CultureInvariant);
            }

            internal string Said
            {
                get
                {
                    lock (Output)
                    {
                        return string.Join("\n", Output);
                    }
                }
            }

            internal XDocument Page()
            {
                using HttpResponseMessage Answer = Client.Send(new HttpRequestMessage(HttpMethod.Get, Address));
                Assert.That(Answer.StatusCode, Is.EqualTo(HttpStatusCode.OK));
                string Body = Answer.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                Match Found = Token.Match(Body);
                if (Found.Success)
                {
                    FormToken = Found.Groups[1].Value;
                }
                using var Reader = XmlReader.Create(new StringReader(Body), new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null });
                return XDocument.Load(Reader);
            }

            internal static XElement? Form(XDocument Page, string Handler) =>
                Page.Descendants("form").SingleOrDefault(F => (string?)F.Attribute("action") == Address + "?handler=" + Handler);

            internal static string? Said_(XDocument Page, string Id) => Page.Descendants().SingleOrDefault(E => (string?)E.Attribute("id") == Id)?.Value.Trim();

            // the checked boxes of a form, as a browser sends them
            internal static IEnumerable<(string, string)> Checked(XDocument Page, string Handler) => Form(Page, Handler)!.Descendants("input")
                .Where(I => (string?)I.Attribute("type") == "checkbox" && I.Attribute("checked") != null && I.Attribute("disabled") == null)
                .Select(I => ((string)I.Attribute("name")!, (string)I.Attribute("value")!));

            // an action of the page shown now, with its step's token, then the page the redirect leads to
            internal XDocument Act(string Handler, params (string Name, string Value)[] Fields)
            {
                XDocument Shown = Page();
                XElement Found = Form(Shown, Handler) ?? throw new AssertionException("no form " + Handler + ": " + Shown);
                string State = (string)Found.Descendants("input").Single(I => (string?)I.Attribute("name") == "state").Attribute("value")!;
                var Body = new List<KeyValuePair<string, string>> { new("__RequestVerificationToken", FormToken!), new("state", State) };
                Body.AddRange(Fields.Select(F => new KeyValuePair<string, string>(F.Name, F.Value)));
                var Request = new HttpRequestMessage(HttpMethod.Post, Address + "?handler=" + Handler) { Content = new FormUrlEncodedContent(Body) };
                Request.Headers.TryAddWithoutValidation("Origin", "http://127.0.0.1:" + Port);
                using HttpResponseMessage Answer = Client.Send(Request);
                Assert.That((Answer.StatusCode, Answer.Headers.Location?.OriginalString), Is.EqualTo((HttpStatusCode.Redirect, Address)), Handler);
                return Page();
            }

            // the page once its receiver or send ended (its end taken into its steps)
            internal XDocument Settled()
            {
                var Clock = Stopwatch.StartNew();
                while (true)
                {
                    XDocument Shown = Page();
                    if (Form(Shown, "beamstop") == null && Form(Shown, "beamcancel") == null)
                    {
                        return Shown;
                    }
                    Assert.That(Clock.Elapsed, Is.LessThan(Long), "the web UI's Beam ended");
                    Thread.Sleep(25);
                }
            }

            // web mode stops as a signal stops it (its receiver first), else it is killed
            public void Dispose()
            {
                Client.Dispose();
                Handler.Dispose();
                if (!Web.HasExited)
                {
                    using (Process? Term = Process.Start(new ProcessStartInfo("kill", "-TERM " + Web.Id) { UseShellExecute = false }))
                    {
                        Term?.WaitForExit(10_000);
                    }
                    if (!Web.WaitForExit(30_000))
                    {
                        Web.Kill(true);
                        Web.WaitForExit(10_000);
                    }
                }
                Web.Dispose();
            }
        }

        // the window sends its own saved settings to a web UI's receiver, which applies them after its own confirmation, as the core's
        // own import of the same choices would
        [AvaloniaTest]
        [Platform("Linux")]
        public void DesktopToWeb_TheWindowSends_TheWebUIImportsAfterItsOwnConfirmation()
        {
            const string General = "# the receiver\noutputTo: Console\nrefreshRidbDataDayInterval: 14\nautoRefresh: true\n";
            using WebPeer Web = WebPeer.Start(Path.Join(Folders.Root, "web"), new[] { ("General.yaml", General) });
            Directory.CreateDirectory(Copy);
            File.WriteAllText(Path.Join(Copy, "General.yaml"), General);
            File.Copy(Path.Join(Web.Settings, "Web.yaml"), Path.Join(Copy, "Web.yaml"));
            int Port = BeamPorts.Free();
            Web.Act("beamreceive");
            XDocument Listening = Web.Act("beamstart", ("scope", "this"), ("port", Port.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            string Code = WebPeer.Said_(Listening, "beam-code") ?? throw new AssertionException("the web UI's code: " + Listening);
            Assert.That(BeamPorts.Code.IsMatch(Code), Is.True);

            var (Window, _, Card) = Open();
            Press(Window, Card.SendBeamCommand);
            Press(Window, Card.ContinueToReceiverCommand);
            Card.SendToAnotherComputer = true;
            Card.BeamAddress = "::1";
            Card.BeamPort = Port.ToString(System.Globalization.CultureInfo.InvariantCulture);
            Card.PairingCode = Code.ToLowerInvariant();
            Press(Window, Card.AskToSendCommand);
            Press(Window, Card.SendNowCommand);
            WaitUntil(() => Card.IsBeamSendResult, () => "the send's end: " + Card);
            Assert.That(Card.ResultText, Does.StartWith("The receiver has the settings."), "delivery only");

            XDocument Arrived = Web.Settled();
            Assert.That(WebPeer.Said_(Arrived, "came-by-beam"), Is.Not.Null, "what arrived, in the web UI's import");
            XDocument Preview = Web.Act("select", WebPeer.Checked(Arrived, "select").Append(("action", "show")).ToArray());
            XDocument Result = Web.Act("apply", ("confirm", "yes"));
            Assert.That(WebPeer.Said_(Result, "result"), Is.EqualTo("Info: " + TransferImportWording.Applied), Web.Said);
            ImportIntoCopy(Folders.Config, Default(Folders.Config));
            Assert.That(Saved(Web.Settings), Is.EqualTo(Saved(Copy)), "the web UI's import is the core's own");
            Assert.That(Card.ResultText, Does.Not.Contain(TransferImportWording.Applied), "the window learns nothing of the web UI's apply");
            Assert.That(Web.Said, Does.Not.Contain(Code).And.Not.Contain(Code.Replace("-", "")), "no code in web mode's console lines");
            Assert.That(BeamPorts.CanBind(IPAddress.Loopback, Port), Is.True, "no listener left");
        }

        // a web UI sends its own saved settings to the window's receiver, which imports them after its own yes, as the core's own
        // import of the same choices would
        [AvaloniaTest]
        [Platform("Linux")]
        public void WebToDesktop_TheWebUISends_TheWindowImportsAfterItsOwnYes()
        {
            CopyReceiver();
            using WebPeer Web = WebPeer.Start(Path.Join(Folders.Root, "web"),
                Directory.GetFiles(Sender).Select(F => (Path.GetFileName(F), File.ReadAllText(F))));
            var (Window, _, Card) = Open();
            (int Port, string Code) = Listen(Window, Card);

            XDocument Choices = Web.Act("beamsend");
            Web.Act("choose", WebPeer.Checked(Choices, "choose").Append(("action", "continue")).ToArray());
            Web.Act("beamdestination", ("destination", "this"));
            Web.Act("beamtarget", ("port", Port.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            Web.Act("beamsendnow", ("code", Code), ("confirm", "yes"));
            ImportWhatArrived(Window, Card);
            XDocument Delivered = Web.Settled();
            Assert.That(WebPeer.Said_(Delivered, "status"), Is.EqualTo("Info: The receiver has the settings. They are applied only if the person at the receiver confirms them there."));
            ImportIntoCopy(Web.Settings, Default(Web.Settings));
            Assert.That(Saved(Folders.Config), Is.EqualTo(Saved(Copy)), "the window's import is the core's own");
            Assert.That(Web.Said, Does.Not.Contain(Code).And.Not.Contain(Topic), "no code or secret in web mode's console lines");
        }
    }
}
