using System.Text.RegularExpressions;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Interactive;
using CampertronLibrary.function.Interactive.Searches;
using CampertronUnitTests.function.Base;

namespace CampertronUnitTests.function.Parity
{
    // v0.6.0's PR 3 (Parity Sync; D182): the words that were written for the console alone and now stand in every interface
    // (the audit's PS-06, decided by D-C: minimal corrections), and what the settings form says of the automatic refresh
    // (PS-01's words; its behavior is PR 2's, ER-52). The sentences are the shared form layer's, so the interactive console,
    // the desktop GUI and the web UI show the same ones; each is pinned here whole.
    //
    //  - What every interface does is said of "the monitoring", never of "email mode"; "email mode" stays where a sentence
    //    is about the Email output alone (its password's sources, its own start), "ntfy mode" likewise.
    //  - The menu's Search of CampertronConsole --classic is "the classic console's Search", never "the console's Search".
    //  - "Enabled (autoRun)" and "Not enabled" are unchanged (V011-3, D63).
    //  - The automatic refresh: which starts refresh the data (the desktop app, the classic console, CampertronConsole
    //    --monitor), which never do (the interactive console, the web UI), that every interface refreshes on request, that
    //    the desktop app goes on with the installed data when its automatic refresh fails or is canceled, and that no
    //    refresh can be canceled once the new data is being installed. No sentence says "At each start" any more.
    [NonParallelizable]
    public class ParitySyncWordingTests : ConfigEditTestBase
    {
        private const string GeneralText = "outputTo: Console\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: 2026-11-20T00:00:00Z\nautoRefresh: false\n";

        // ---- PS-01's words: the automatic refresh ----

        [Test]
        public void PS01_TheSettingsForm_SaysWhichStartsRefreshTheData_WhichNeverDo_AndWhatEveryInterfaceOffers()
        {
            Write(General, GeneralText);
            GeneralSettingsViewModel Form = new SettingsViewModel(Folder).General;

            Assert.That(Form.AutoRefresh.Hint, Is.EqualTo("Downloads recreation.gov's campground data again when the interval has passed, at a start of the desktop app, the classic console or "
                + "CampertronConsole --monitor; never at a start of the interactive console or the web UI."));
            Assert.That(Form.RefreshExplanation, Is.EqualTo("The campground data is not refreshed automatically; the interval is not used. You can refresh it yourself in every interface."));
            Form.AutoRefresh.IsChecked = true;
            Assert.That(Form.RefreshExplanation, Is.EqualTo("When the interval has passed since the last refresh, the campground data is refreshed at a start of the desktop app, the classic console or "
                + "CampertronConsole --monitor; the interactive console and the web UI never refresh it at their start. You can also refresh it yourself in every interface. "
                + "If the desktop app's automatic refresh fails or is canceled, it opens with the installed data and a warning; no refresh can be canceled once the new data is being installed."));

            //what the sentences must and must not say, whatever their exact words
            foreach (string Sentence in new[] { Form.AutoRefresh.Hint, Form.RefreshExplanation })
            {
                Assert.That(Sentence, Does.Not.Contain("At each start").And.Not.Contain("every start").And.Not.Contain("each start"), "not every start refreshes");
                Assert.That(Sentence, Does.Contain("the desktop app").And.Contain("the classic console").And.Contain("CampertronConsole --monitor"), "the three starts that do");
                Assert.That(Sentence, Does.Contain("interactive console").And.Contain("web UI").And.Contain("never"), "the two that never do");
                Assert.That(Sentence, Does.Not.Contain("console's menu"), "not only the console refreshes on request");
            }
            Assert.That(Form.RefreshExplanation, Does.Contain("in every interface").And.Contain("installed data and a warning").And.Contain("once the new data is being installed"));
        }

        [Test]
        public void PS06_OutputTo_IsHowTheMonitoringNotifies_AndWhereTheClassicConsolesSearchShowsItsResults()
        {
            Write(General, GeneralText);

            Assert.That(new SettingsViewModel(Folder).General.OutputTo.Hint,
                Is.EqualTo("How the monitoring notifies you (Email, Ntfy or Notifications), and where the classic console's Search shows its results (Console or HtmlFile)."));
        }

        // ---- PS-06: the search files' words ----

        [Test]
        public void PS06_ASearchFilesWords_NameTheMonitoringAndTheClassicConsolesSearch_AndKeepV0113sTerms()
        {
            Assert.That((AutoRunWording.Enabled, AutoRunWording.NotEnabled, AutoRunWording.Label), Is.EqualTo(("Enabled (autoRun)", "Not enabled", "En_abled (autoRun)")), "V011-3 (D63): unchanged");
            Assert.That(AutoRunWording.Hint, Does.StartWith("Enabled searches run at every check of the monitoring, which reads the search files when it starts (restart it after a change), "
                + "and each time you choose Search in the classic console. "));
            Assert.That(AutoRunWording.EnabledNote, Is.EqualTo("The monitoring and the classic console's Search run it, and Results selects it by default."));
            Assert.That(AutoRunWording.NotEnabledNote, Is.EqualTo("The monitoring and the classic console's Search skip it; Results runs it only when you select it."));
            Assert.That(SearchesViewModel.NoSearchFilesNotice, Is.EqualTo("There is no search file. Create one with New search. While there is none, the classic console's Search creates "
                + "and runs its example search the next time you choose it, and the monitoring stops with an error."));
            Assert.That(ConfigValidation.SearchFolderDiagnostic(0, false, OutputType.Console)!.Message, Is.EqualTo("There is no search file; the classic console's Search creates and runs its example search "
                + "the next time it is chosen, and the monitoring stops with an error until there is an enabled search."));
            Assert.That(ConfigValidation.SearchFolderDiagnostic(1, false, OutputType.Console)!.Message, Does.StartWith("No usable search file is Enabled (autoRun), so the classic console's Search runs nothing."));
            Assert.That(InteractiveSearchesWording.SearchesNote, Does.EndWith("Where the search files' words name the classic console's Search, they mean the menu of CampertronConsole --classic."));

            //where a sentence is about one output alone it still names that output's mode
            Assert.That(ConfigValidation.SearchFolderDiagnostic(1, false, OutputType.Email)!.Message, Does.Contain("so the monitoring stops with an error instead of checking"));
            Assert.That(ConfigValidation.SearchFolderDiagnostic(1, false, OutputType.Ntfy)!.Message, Does.Contain("so the monitoring stops with an error instead of checking"));
        }

        // ---- PS-06: Email.yaml's sources, a new Ntfy.yaml's comment, the console's Help ----

        [Test]
        public void PS06_ThePasswordsVariable_IsSetWhereTheMonitoringRuns_ANewNtfyYamlNamesNoReadme_AndHelpSaysWhatCampgroundsInstalls()
        {
            Write(General, GeneralText);
            Write(Email, "smtpServer: smtp.example.invalid\nsmtpPort: 587\n");
            string Sources = new SettingsViewModel(Folder).Email.PasswordSources;
            Assert.That(Sources, Does.Contain("2. The environment variable CAMPERTRON_EMAIL_PASSWORD, set where the monitoring runs; it can't be set here. Whoever can inspect that process"));
            Assert.That(Sources, Does.Not.Contain("in this window"), "the same sentence is shown by the console and the web UI");

            Assert.That(ConfigEditSession<NtfyConfig>.NewNtfyText, Is.EqualTo("# Ntfy.yaml: ntfy notifications of Campertron's unattended monitoring.\nenabled: false\n"));

            string Help = string.Join("\n", InteractiveWording.HelpLines);
            Assert.That(Help, Does.Contain("Choosing a campground needs the campground data, which Campgrounds can install; CampertronConsole --classic, or the desktop app, prepares the copy that comes with Campertron."));
            Assert.That(InteractiveWording.GeneralMissing, Is.EqualTo("not found: Settings, in the main menu, offers to create it (outputTo: Console); CampertronConsole --classic, or the desktop app, creates it too"));
            Assert.That(InteractiveWording.DataMissing, Is.EqualTo("not prepared yet: Campgrounds, in the main menu, can install it; CampertronConsole --classic, or the desktop app, prepares the copy that comes with Campertron"));
        }

        // ---- no stale sentence in what any interface shows ----

        private static string Repository()
        {
            for (DirectoryInfo? At = new DirectoryInfo(TestContext.CurrentContext.TestDirectory); At != null; At = At.Parent)
            {
                if (File.Exists(Path.Join(At.FullName, "Campertron.sln")) && Directory.Exists(Path.Join(At.FullName, "CampertronLibrary")))
                {
                    return At.FullName;
                }
            }
            Assert.Fail("the repository (Campertron.sln and CampertronLibrary/) was not found above the test folder");
            return string.Empty;
        }

        // every text a program holds: the string literals of the four applications' code and the texts of their pages and
        // views (comments left out), each with its file's name
        private static List<(string File, string Text)> ProgramTexts()
        {
            var Texts = new List<(string File, string Text)>();
            string Root = Repository();
            foreach (string Project in new[] { "CampertronLibrary", "CampertronConsole", "CampertronGUI", "CampertronWeb" })
            {
                foreach (string Path_ in Directory.EnumerateFiles(Path.Join(Root, Project), "*", SearchOption.AllDirectories))
                {
                    string Relative = Path.GetRelativePath(Root, Path_).Replace('\\', '/');
                    if (Relative.Contains("/bin/", StringComparison.Ordinal) || Relative.Contains("/obj/", StringComparison.Ordinal))
                    {
                        continue;
                    }
                    string Extension = Path.GetExtension(Path_);
                    if (Extension == ".cs")
                    {
                        foreach (string Line in File.ReadAllLines(Path_))
                        {
                            string Code = Line.TrimStart();
                            if (Code.StartsWith("//", StringComparison.Ordinal))
                            {
                                continue;
                            }
                            Texts.AddRange(Regex.Matches(Code, "\"((?:[^\"\\\\]|\\\\.)*)\"").Select(M => (Relative, M.Groups[1].Value)));
                        }
                    }
                    else if (Extension == ".cshtml" || Extension == ".axaml")
                    {
                        string Whole = Regex.Replace(File.ReadAllText(Path_), "<!--.*?-->|@\\*.*?\\*@", string.Empty, RegexOptions.Singleline);
                        Texts.AddRange(Whole.Split('\n').Select(Line => (Relative, Line)));
                    }
                }
            }
            return Texts;
        }

        [Test]
        public void PS06_NoProgramText_KeepsASentenceWrittenForTheConsoleAlone()
        {
            List<(string File, string Text)> Texts = ProgramTexts();
            Assert.That(Texts.Count, Is.GreaterThan(5000), "the scan saw the programs");
            Assert.That(Texts.Any(T => T.Text.Contains("the classic console's Search", StringComparison.Ordinal)), Is.True, "and their words");

            foreach ((string Stale, string Why) in new[]
            {
                (@"At each start", "not every start refreshes the campground data"),
                (@"at a start when the interval has passed", "not every start refreshes the campground data"),
                (@"from the console's menu", "every interface refreshes on request"),
                (@"(?<!classic )console's Search", "the menu's Search is the classic console's"),
                (@"choose Search in the console", "the menu's Search is the classic console's"),
                (@"Where the console's search results go", "outputTo is the monitoring's notification too"),
                (@"Search and email mode", "every interface's monitoring, not email mode"),
                (@"email mode (skip|run) (it|this)", "every interface's monitoring, not email mode"),
                (@"and email mode stops with an error(?! instead)", "every interface's monitoring, not email mode"),
                (@"where email mode runs, never in this window", "the sentence is shown in every interface"),
                (@"in the README\)", "a settings file's comment names no document"),
            })
            {
                Assert.That(Texts.Where(T => Regex.IsMatch(T.Text, Stale)).Select(T => T.File + ": " + T.Text).ToList(), Is.Empty, Stale + ": " + Why);
            }
        }
    }
}
