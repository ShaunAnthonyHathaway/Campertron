using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Interactive;
using CampertronUnitTests.function.Base;
using W = CampertronLibrary.function.Interactive.Settings.InteractiveSettingsWording;

namespace CampertronUnitTests.function.Interactive
{
    // PS-09 (v0.6.0; characterized by PR 1, corrected by PR 3, D182): when a settings form's edits can be taken back. The
    // shared form's own Revert command (what the desktop GUI's button is bound to) beside the interactive console's choice.
    // The desktop window's and the web page's own controls are held in their suites.
    //
    //  - A valid edit that is not saved: the shared command is available, and the console offers "Revert changes".
    //  - An entry that can't be read (letters where a number belongs) as the only edit: the form is not "dirty" (nothing
    //    would be written), and since PR 3 the shared command is available all the same, as the console's choice always
    //    was: it takes the entry back. (Until PR 3 the command was not available, so the desktop GUI's button was off and
    //    only Reload took such an entry back.) Reload stays available too, as before, and Save stays unavailable.
    //  - A form with nothing typed: neither Save nor Revert, as before.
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
        public void AnEntryThatCantBeReadAsTheOnlyEdit_CanBeRevertedInTheSharedForm_AsAtTheConsole()
        {
            var Form = new SettingsViewModel(Folder);
            Assert.That((Form.General.IsDirty, Form.General.RevertCommand.CanExecute(null), Form.General.ReloadCommand.CanExecute(null)), Is.EqualTo((false, false, true)), "nothing typed: nothing to take back");
            Interval(Form).Text = "soon";
            Assert.That(Interval(Form).InputError, Is.Not.Null, "the entry is refused where it was typed");
            Assert.That(Interval(Form).HasMessage, Is.True);
            Assert.That((Form.General.IsDirty, Form.General.CanSave), Is.EqualTo((false, false)), "nothing would be written, so the form is not changed and can't be saved");
            Assert.That(Form.General.RevertCommand.CanExecute(null), Is.True, "the shared Revert command: available, since the entry is there to take back");
            Assert.That(Form.General.ReloadCommand.CanExecute(null), Is.True, "the shared Reload command: available, as before");
            Form.General.RevertCommand.Execute(null);
            Assert.That((Interval(Form).Text, Interval(Form).InputError), Is.EqualTo(("30", (string?)null)), "Revert takes the entry back");
            Assert.That((Form.General.IsDirty, Form.General.RevertCommand.CanExecute(null), Form.General.ReloadCommand.CanExecute(null)), Is.EqualTo((false, false, true)), "and nothing is left to take back");
            Assert.That(Form.General.StatusText, Is.EqualTo("Your changes to General.yaml were reverted."));

            Interval(Form).Text = "soon";
            Form.General.ReloadCommand.Execute(null);
            Assert.That((Interval(Form).Text, Interval(Form).InputError), Is.EqualTo(("30", (string?)null)), "Reload takes the entry back too, as before");

            (List<string> AfterTheEntry, List<string> AfterRevert) = AtTheConsole("soon");
            Assert.That(AfterTheEntry, Does.Contain(W.Revert).And.Contain(W.Reload).And.Not.Contain(W.Save), "the console offers both ways back");
            Assert.That(AfterRevert, Does.Contain(W.Reload).And.Not.Contain(W.Revert), "Revert took the entry back");
            Assert.That(File.ReadAllText(General), Is.EqualTo(GeneralText), "nothing was written");
        }

        // an entry that can't be read beside a valid edit: the form is changed, Revert takes both back, in one step
        [Test]
        public void AnEntryThatCantBeReadBesideAValidEdit_IsTakenBackWithIt()
        {
            var Form = new SettingsViewModel(Folder);
            Form.General.AutoRefresh.IsChecked = true;
            Interval(Form).Text = "soon";
            Assert.That((Form.General.IsDirty, Form.General.CanSave, Form.General.RevertCommand.CanExecute(null), Form.General.ReloadCommand.CanExecute(null)), Is.EqualTo((true, false, true, false)));
            Form.General.RevertCommand.Execute(null);
            Assert.That((Form.General.AutoRefresh.IsChecked, Interval(Form).Text, Interval(Form).InputError, Form.General.IsDirty), Is.EqualTo((false, "30", (string?)null, false)));
            Assert.That(File.ReadAllText(General), Is.EqualTo(GeneralText), "nothing was written");
        }
    }
}
