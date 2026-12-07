using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Interactive;
using CampertronUnitTests.function.Base;
using W = CampertronLibrary.function.Interactive.Settings.InteractiveSettingsWording;

namespace CampertronUnitTests.function.Interactive
{
    // v0.6.0's PR 1 (Parity Sync; the audit's PS-09): when a settings form's edits can be taken back. A characterization of
    // the shared form's own Revert command (what the desktop GUI's button is bound to) beside the interactive console's
    // choice; nothing is changed here. The desktop window's and the web page's own controls are held in their suites.
    //
    //  - A valid edit that is not saved: the shared command is available, and the console offers "Revert changes".
    //  - An entry that can't be read (letters where a number belongs) as the only edit: the form is not "dirty" (nothing
    //    would be written), so the shared command is NOT available, while the console still offers "Revert changes" and
    //    takes the entry back. The shared form's Reload is available instead and also takes the entry back.
    [NonParallelizable]
    public class SettingsRevertCharacterizationTests : ConfigEditTestBase
    {
        private const string GeneralText = "outputTo: Console\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: 2026-11-20T00:00:00Z\nautoRefresh: false\n";
        private const string Key = "refreshRidbDataDayInterval";
        private MenuTerminal Terminal = null!;

        [SetUp]
        public void WriteTheFile() => Write(General, GeneralText);

        private static TextSettingField Interval(SettingsViewModel Form) => (TextSettingField)Form.General.FieldList.Single(F => F.Key == Key);

        // the console's General settings: the interval answered, the form's choices after it noted, then Revert and a y,
        // the choices noted again, and the input ends
        private (List<string> AfterTheEntry, List<string> AfterRevert) AtTheConsole(string Typed)
        {
            var AfterTheEntry = new List<string>();
            var AfterRevert = new List<string>();
            string Change = W.Change(Interval(new SettingsViewModel(Folder)).AccessibleName);
            Terminal = new MenuTerminal(new Pick("Settings"), new Pick("General settings"), new Pick(Change), TerminalInput.Line(Typed),
                (Func<TerminalInput>)(() =>
                {
                    AfterTheEntry.AddRange(Terminal.LastChoices);
                    int At = Terminal.LastChoices.IndexOf(W.Revert);
                    return At < 0 ? TerminalInput.EndOfInput : TerminalInput.Line((At + 1).ToString(System.Globalization.CultureInfo.InvariantCulture));
                }),
                TerminalInput.Line("y"),
                (Func<TerminalInput>)(() =>
                {
                    AfterRevert.AddRange(Terminal.LastChoices);
                    return TerminalInput.EndOfInput;
                }));
            int Code = InteractiveConsole.Run(new InteractiveSession(Terminal, typeof(InteractiveConsole).Assembly, () => DateTime.UtcNow,
                () => new CampertronInternalConfig { ConfigPath = Folder, CachePath = Path.Join(Folder, "cache") }));
            Assert.That(Code, Is.EqualTo(0), Terminal.AllText);
            return (AfterTheEntry, AfterRevert);
        }

        [Test]
        public void AValidEditNotSaved_CanBeRevertedInTheSharedForm_AndAtTheConsole()
        {
            var Form = new SettingsViewModel(Folder);
            Interval(Form).Text = "45";
            Assert.That((Form.General.IsDirty, Form.General.RevertCommand.CanExecute(null), Form.General.ReloadCommand.CanExecute(null)), Is.EqualTo((true, true, false)));
            Form.General.RevertCommand.Execute(null);
            Assert.That((Interval(Form).Text, Form.General.IsDirty), Is.EqualTo(("30", false)));

            (List<string> AfterTheEntry, List<string> AfterRevert) = AtTheConsole("45");
            Assert.That(AfterTheEntry, Does.Contain(W.Save).And.Contain(W.Revert).And.Not.Contain(W.Reload));
            Assert.That(AfterRevert, Does.Contain(W.Reload).And.Not.Contain(W.Save).And.Not.Contain(W.Revert), "taken back");
            Assert.That(File.ReadAllText(General), Is.EqualTo(GeneralText), "nothing was written");
        }

        [Test]
        public void AnEntryThatCantBeReadAsTheOnlyEdit_LeavesTheSharedFormsRevertUnavailable_WhileTheConsoleOffersIt()
        {
            var Form = new SettingsViewModel(Folder);
            Interval(Form).Text = "soon";
            Assert.That(Interval(Form).InputError, Is.Not.Null, "the entry is refused where it was typed");
            Assert.That(Interval(Form).HasMessage, Is.True);
            Assert.That((Form.General.IsDirty, Form.General.CanSave), Is.EqualTo((false, false)), "nothing would be written, so the form is not changed");
            Assert.That(Form.General.RevertCommand.CanExecute(null), Is.False, "the shared Revert command: not available");
            Assert.That(Form.General.ReloadCommand.CanExecute(null), Is.True, "the shared Reload command: available");
            Form.General.ReloadCommand.Execute(null);
            Assert.That((Interval(Form).Text, Interval(Form).InputError), Is.EqualTo(("30", (string?)null)), "Reload takes the entry back");

            (List<string> AfterTheEntry, List<string> AfterRevert) = AtTheConsole("soon");
            Assert.That(AfterTheEntry, Does.Contain(W.Revert).And.Contain(W.Reload).And.Not.Contain(W.Save), "the console offers both ways back");
            Assert.That(AfterRevert, Does.Contain(W.Reload).And.Not.Contain(W.Revert), "Revert took the entry back");
            Assert.That(File.ReadAllText(General), Is.EqualTo(GeneralText), "nothing was written");
        }
    }
}
