using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Interactive;
using CampertronLibrary.function.Interactive.Settings;
using CampertronUnitTests.function.Base;
using CampertronUnitTests.function.Forms;

namespace CampertronUnitTests.function.Interactive
{
    // The interactive console's Notifications > OpenClaw (v0.7.2, D211, D213; business-rules §43, business-rules-settings §57):
    // OpenClaw.yaml in the shared form, set up from nothing, its hook token typed without being shown, its test after a yes, a
    // search under its name, and the summaries. Driven from the main menu; a handler of the tests receives the test.
    [NonParallelizable]
    public class InteractiveOpenClawTests : ConfigEditTestBase
    {
        private const string SearchText = "displayName: Mine\nautoRun: true\ncampgroundID: '232447'\ntotalHumans: 2\nsearchBy: DaysOut\nsearchValue: 7\nshowMonday: true\nconsecutiveDays: 1\n";
        private string Token = string.Empty;
        private string? Variable;
        private Func<HttpMessageHandler> OriginalHandler = null!;
        private Func<string, string?> OriginalEnvironment = null!;
        private OpenClawFormTests.Answering Handler = null!;

        private string OpenClaw => Path.Join(Folder, "OpenClaw.yaml");
        private string Stored(string Enabled = "true") => "enabled: " + Enabled + "\nserver: https://claw.example.invalid\ntoken: " + Token + "\n";

        [SetUp]
        public void Seams()
        {
            Token = OpenClawPublishTests.Made();
            Variable = null;
            (OriginalHandler, OriginalEnvironment) = (OpenClawPublisher.CreateHandler, BearerTokens.GetEnvironment);
            Handler = new OpenClawFormTests.Answering();
            OpenClawPublisher.CreateHandler = () => Handler;
            BearerTokens.GetEnvironment = Name => Variable;
            Write(General, "outputTo: Notifications\n");
        }

        [TearDown]
        public void RestoreSeams()
        {
            (OpenClawPublisher.CreateHandler, BearerTokens.GetEnvironment) = (OriginalHandler, OriginalEnvironment);
            Handler.Dispose();
        }

        private static Pick P(string Label) => new Pick(Label);
        private static TerminalInput L(string Text) => TerminalInput.Line(Text);
        private static readonly TerminalInput Yes = TerminalInput.Line("y");

        private MenuTerminal Run(params object[] InTheForm)
        {
            var Terminal = new MenuTerminal(new object[] { P("Notifications"), P("OpenClaw") }.Concat(InTheForm)
                .Concat(new object[] { P("Back to Notifications"), P("Back to the main menu"), P("Status"), P("Exit") }).ToArray());
            int Code = InteractiveConsole.Run(new InteractiveSession(Terminal, typeof(InteractiveConsole).Assembly, () => new DateTime(2027, 1, 2, 9, 5, 0, DateTimeKind.Utc),
                () => new CampertronInternalConfig { ConfigPath = Folder, CachePath = Path.Join(Folder, "cache") }));
            Assert.That(Code, Is.EqualTo(0), string.Join("\n", Terminal.Texts.TakeLast(4)));
            Assert.That((Terminal.AllText + Out + Err).Contains(Token, StringComparison.Ordinal), Is.False, "the token was written (it is not repeated here)");
            return Terminal;
        }

        [Test]
        public void OpenClaw_IsSetUpFromNothing_WithoutAnEditor_AndTested()
        {
            string Wake = new SettingsViewModel(Folder, () => Now).OpenClaw.Mode.Choices[1].Label;
            MenuTerminal Terminal = Run(
                P("Change Enabled: send new openings to OpenClaw"), Yes,
                P("Change Server"), L("http://192.0.2.7:18789"),
                P("Change What OpenClaw does"), P(Wake),
                P("Change Hook token (plain text)"), L(Token),
                P("Change Agent (optional)"), L("camper"),
                P("Save"), Yes,
                P("Send a test notification"), Yes);
            Assert.That(Terminal.SecretReads, Is.EqualTo(1), "the token alone is typed without being shown");
            Assert.That(Terminal.Prompts, Does.Contain("New hook token (not shown as you type): "));
            OpenClawConfig Saved = Yaml.LoadSettingsFile<OpenClawConfig>(OpenClaw)!;
            Assert.That((Saved.Enabled, Saved.Server, Saved.Mode, Saved.Token == Token, Saved.AgentId), Is.EqualTo((true, "http://192.0.2.7:18789", OpenClawMode.Wake, true, "camper")));
            Assert.That(ConfigValidation.MonitoringStartErrors(Folder, OutputType.Notifications, Now), Is.Empty);
            Assert.That((Handler.Seen.Single().Address, Handler.Seen.Single().Token == Token), Is.EqualTo(("http://192.0.2.7:18789/hooks/wake", true)), "one test, with the saved file");
            Assert.That(Terminal.Texts.Any(T => T.Trim() == "OpenClaw.yaml: found"), Is.True, "Status lists it");
        }

        [Test]
        public void LookingAtOpenClaw_CreatesAndSendsNothing_AndSaysHowItWorks()
        {
            MenuTerminal Terminal = Run();
            OpenClawSettingsViewModel Shared = new SettingsViewModel(Folder, () => Now).OpenClaw;
            Assert.That(Terminal.Texts, Does.Contain(Shared.ModeHelp).And.Contain(Shared.ModeText).And.Contain("  Server: (empty)"));
            Assert.That(Terminal.Texts.Any(T => T.StartsWith("CAMPERTRON_OPENCLAW_TOKEN set where this console runs: No. Only whether it is set is shown", StringComparison.Ordinal)), Is.True);
            Assert.That(Directory.GetFiles(Folder).Select(Path.GetFileName), Is.EqualTo(new[] { "General.yaml" }));
            Assert.That(Handler.Seen, Is.Empty);
        }

        // the sources are explained where the token is asked for, not at the other settings
        [Test]
        public void TheSources_AreSaidAtTheTokenOnly()
        {
            Write(OpenClaw, Stored());
            string First = new SettingsViewModel(Folder, () => Now).OpenClaw.Sources.Split('\n')[0];
            Assert.That(Run(P("Change Server"), TerminalInput.Escape).Texts, Does.Not.Contain(First));
            Assert.That(Run(P("Change Hook token (plain text)"), TerminalInput.Escape).Texts, Does.Contain(First));
            Assert.That(Run(P("Remove the hook token"), P("Save"), Yes).Texts.Any(T => T.Contains("The hook token will be removed from OpenClaw.yaml when you save.", StringComparison.Ordinal)), Is.True);
            Assert.That(Text(OpenClaw), Is.EqualTo(Stored().Replace("token: " + Token + "\n", "")));
        }

        [Test]
        public void ASearchNamedOpenClawYaml_IsSaid_AndHasNothingToChange()
        {
            Write(OpenClaw, SearchText);
            MenuTerminal Terminal = Run();
            Assert.That(Terminal.Texts.Any(T => T.Contains(ConfigFiles.NameTakenMessage("OpenClaw.yaml"), StringComparison.Ordinal)), Is.True);
            Assert.That(Terminal.Texts.Any(T => T.StartsWith("  Server:", StringComparison.Ordinal) || T.Contains("232447", StringComparison.Ordinal)), Is.False);
            Assert.That(Terminal.Texts.Any(T => T.Trim() == "OpenClaw.yaml: " + InteractiveWording.FoundSearchFile), Is.True, "Status");
            Assert.That(Text(OpenClaw), Is.EqualTo(SearchText));
        }

        [Test]
        public void TheSummary_SaysWhetherOpenClawIsOn_AndWhetherTheStartWouldAcceptIt()
        {
            string Of(string File_) => InteractiveNotifications.Summary(Folder, Now).Single(F => F.Label == File_).Value;
            Assert.That(Of("OpenClaw.yaml"), Is.EqualTo("not found"));
            Write(OpenClaw, Stored("false"));
            Assert.That(Of("OpenClaw.yaml"), Is.EqualTo("found; OpenClaw is off"));
            Write(OpenClaw, Stored());
            Assert.That(Of("OpenClaw.yaml"), Is.EqualTo("found; OpenClaw is on, and a start with outputTo: Notifications would accept it as it is saved"));
            Write(Path.Join(Folder, "Pushover.yaml"), "enabled: true\n");
            Assert.That(Of("OpenClaw.yaml"), Does.Contain("would accept it"), "another provider's problem is that one's");
            Assert.That(Of("Pushover.yaml"), Does.Contain("would refuse it"), "each provider by its own file");
            const string Refused = "found; OpenClaw is on, but a start with outputTo: Notifications would refuse it as it is saved: choose OpenClaw to see why";
            Write(OpenClaw, Stored() + "tokenFile: '" + Path.Join(Folder, "absent") + "'\n");
            Assert.That(Of("OpenClaw.yaml"), Is.EqualTo(Refused));
            Write(OpenClaw, "enabled: true\nserver: https://claw.example.invalid\n");
            Assert.That(Of("OpenClaw.yaml"), Is.EqualTo(Refused), "no token anywhere");
            Variable = Token;
            Assert.That(Of("OpenClaw.yaml"), Does.Contain("would accept it"), "its variable is set where this console runs");
            Write(OpenClaw, SearchText);
            Assert.That(Of("OpenClaw.yaml"), Is.EqualTo("a search file has this name, so OpenClaw can't be set up: choose OpenClaw to see why"));
        }
    }
}
