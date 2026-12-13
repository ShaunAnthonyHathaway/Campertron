using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;

namespace CampertronGUITests
{
    // SIGTERM ends the desktop GUI while its web interface runs (v0.7.0's PR C, D195 M5, D197; Linux only, no claim for Windows or
    // macOS): the hosted web UI takes none of the process's signals (PR B: no console lifetime), so the signal is not swallowed, the
    // process ends, and nothing listens on the web interface's port after it. The process is this test assembly run as the desktop GUI
    // (SigtermProbe: Program.Run on the headless platform), with folders of the test's own and every proxy pointed at a closed loopback
    // port; only loopback is reached (ER-51).
    public class WebInterfaceSigtermTests
    {
        private static readonly TimeSpan Bound = TimeSpan.FromSeconds(30);

        [Test]
        [Platform("Linux")]
        public void SIGTERM_EndsTheDesktopGUI_WhileItsWebInterfaceRuns_AndNothingListensAfter()
        {
            string Root = Path.Join(GuiTestEnvironment.Root, "sigterm-" + GuiTestEnvironment.LettersOnly(Guid.NewGuid()));
            string Config = Path.Join(Root, "CampertronConfig");
            string Data = Path.Join(Root, "data");
            foreach (string Folder in new[] { Config, Path.Join(Root, "CampertronCache"), Data, Path.Join(Root, "home") })
            {
                Directory.CreateDirectory(Folder);
            }
            File.Copy(GuiTestEnvironment.DbFile, Path.Join(Config, "RecreationDotOrg.db"));
            File.WriteAllText(Path.Join(Config, "General.yaml"), "outputTo: Console\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: 2026-01-01T00:00:00.0000000Z\nautoRefresh: false\n");
            int Port = BeamPorts.Free();

            var Start = new ProcessStartInfo("dotnet") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true, WorkingDirectory = Root };
            foreach (string Argument in new[] { Path.Join(AppContext.BaseDirectory, "CampertronGUITests.dll"), SigtermProbe.Argument, Root, Port.ToString(CultureInfo.InvariantCulture) })
            {
                Start.ArgumentList.Add(Argument);
            }
            Start.Environment["XDG_DATA_HOME"] = Data;
            Start.Environment["HOME"] = Path.Join(Root, "home");
            Start.Environment["AVALONIA_TELEMETRY_OPTOUT"] = "1";
            Start.Environment.Remove("DOTNET_RUNNING_IN_CONTAINER");
            Start.Environment.Remove("DOTNET_RUNNING_IN_CONTAINERS");
            foreach (string Name in new[] { "HTTP_PROXY", "HTTPS_PROXY", "ALL_PROXY", "http_proxy", "https_proxy", "all_proxy" })
            {
                Start.Environment[Name] = "http://127.0.0.1:9/";
            }
            Start.Environment["NO_PROXY"] = Start.Environment["no_proxy"] = "127.0.0.1,localhost,::1";

            var Output = new ConcurrentQueue<string>();
            using Process Gui = Process.Start(Start)!;
            Gui.OutputDataReceived += (_, E) => Output.Enqueue("out: " + (E.Data ?? string.Empty));
            Gui.ErrorDataReceived += (_, E) => Output.Enqueue("err: " + (E.Data ?? string.Empty));
            Gui.BeginOutputReadLine();
            Gui.BeginErrorReadLine();
            try
            {
                var Clock = Stopwatch.StartNew();
                while (!Output.Contains("out: RUNNING " + Port.ToString(CultureInfo.InvariantCulture)))
                {
                    Assert.That(Gui.HasExited || Output.Contains("out: FAILED"), Is.False, "the desktop GUI ended or its web interface failed: " + string.Join(" | ", Output));
                    Assert.That(Clock.Elapsed, Is.LessThan(TimeSpan.FromSeconds(90)), "the web interface runs: " + string.Join(" | ", Output));
                    Thread.Sleep(25);
                }
                Assert.That(WebInterfaceTests.Answers(new Uri("http://127.0.0.1:" + Port.ToString(CultureInfo.InvariantCulture) + "/")), Is.True, "it answers before the signal");

                using (Process Term = Process.Start(new ProcessStartInfo("kill") { UseShellExecute = false, ArgumentList = { "-TERM", Gui.Id.ToString(CultureInfo.InvariantCulture) } })!)
                {
                    Assert.That(Term.WaitForExit(10_000) && Term.ExitCode == 0, Is.True, "the signal was sent");
                }
                bool Ended = Gui.WaitForExit((int)Bound.TotalMilliseconds);
                Assert.That(Ended, Is.True, "SIGTERM ended the process within " + Bound.TotalSeconds + " s (not swallowed): " + string.Join(" | ", Output));
                Gui.WaitForExit();
                Assert.That(Gui.ExitCode, Is.EqualTo(143), "the signal's own end (128 + 15), not a shutdown the process ran to its end");
                Assert.That(WebInterfaceTests.Closed(Port), Is.True, "nothing listens on the web interface's port after the process ended");
                string Said = string.Join("\n", Output);
                Assert.That(Regex.IsMatch(Said, "[A-Z2-9]{4}-[A-Z2-9]{4}-[A-Z2-9]{4}"), Is.False, "no setup code on standard output or standard error");
                Assert.That(Output.Where(L => L != "out: " && L != "err: "), Is.EqualTo(new[] { "out: RUNNING " + Port.ToString(CultureInfo.InvariantCulture) }), "nothing on standard output or error but the probe's own line");
                TestContext.Out.WriteLine("SIGTERM: the process ended with exit code " + Gui.ExitCode.ToString(CultureInfo.InvariantCulture) + "; output: " + Said.Replace("\n", " | "));
            }
            finally
            {
                if (!Gui.HasExited)
                {
                    Gui.Kill(true);
                    Gui.WaitForExit(10_000);
                }
                Directory.Delete(Root, true);
            }
        }
    }
}
