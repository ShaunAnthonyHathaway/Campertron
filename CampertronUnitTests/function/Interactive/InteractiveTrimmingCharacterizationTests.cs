using System.Net.Mail;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Interactive;
using CampertronUnitTests.function.Base;
using W = CampertronLibrary.function.Interactive.Settings.InteractiveSettingsWording;

namespace CampertronUnitTests.function.Interactive
{
    // PS-08 (v0.6.0; the audit's finding, characterized by PR 1, decided by D181, corrected by PR 3, D182): a settings form's
    // text answer at the interactive console reaches the shared form exactly as it was typed, the spaces around it included,
    // as the desktop GUI's boxes and the web UI's fields hand it (neither removes anything). Until PR 3 the console removed
    // the spaces first (a blanket trim), so for the same typed text it could save another SMTP login or name another
    // password file than the other two interfaces. The shared form alone now decides what the spaces mean.
    //
    // What is pinned:
    //  - For the same typed text the console saves the same line as the shared form: Email.yaml's smtpServer, smtpUsername
    //    and sendFromAddress and a secret file's path keep their spaces (written quoted), as in the other interfaces.
    //  - The shared form itself still reads a number without the spaces, keeps a list's entry without them, and refuses a
    //    padded ntfy server or topic with its own error, which the console now shows like every interface; once the spaces
    //    are gone the value is saved alike. None of these rules changed.
    //  - Where a kept value is used, the server's and the address's spaces make no difference (.NET's SmtpClient and
    //    MailAddress remove them); the user name's are part of the login that is sent, and a path's part of the file's name.
    //  - Esc keeps a value, Enter alone empties it, an answer of only spaces is handed on like any other, and a list's
    //    entry of only spaces adds no row. The plain-text password is taken as typed, as before, and never shown.
    //  - A search form's answers are no part of this: its text was as typed already and its lists are asked as before.
    [NonParallelizable]
    public class InteractiveTrimmingCharacterizationTests : ConfigEditTestBase
    {
        private const string EmailText = "smtpServer: smtp.example.invalid\nsmtpPort: 587\nsmtpUsername: user\nsmtpPassword: pw-one\nsendToAddressList:\n- to@example.invalid\nsendFromAddress: from@example.invalid\n";
        private const string NtfyText = "enabled: true\nserver: https://ntfy.example.invalid\ntopic: topic-abcdefghij\n";
        private const string GeneralText = "outputTo: Console\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: 2026-11-20T00:00:00Z\nautoRefresh: false\n";
        private static readonly string[] IntoEmail = { "Notifications", "Email" };
        private static readonly string[] IntoNtfy = { "Notifications", "ntfy" };
        private static readonly string[] IntoGeneral = { "Settings", "General settings" };
        private string NtfyPath => Path.Join(Folder, "Ntfy.yaml");
        private Func<string, string?> OriginalSmtpEnvironment = null!;
        private Func<string, string?> OriginalNtfyEnvironment = null!;
        private Action<EmailConfig, MailMessage> OriginalSend = null!;
        private Func<HttpMessageHandler> OriginalHandler = null!;
        private MenuTerminal Terminal = null!;

        [SetUp]
        public void WriteTheFiles()
        {
            OriginalSmtpEnvironment = SmtpPassword.GetEnvironment;
            OriginalNtfyEnvironment = NtfyToken.GetEnvironment;
            OriginalSend = CampsiteConfig.SendResultsEmail;
            OriginalHandler = NtfyPublisher.CreateHandler;
            SmtpPassword.GetEnvironment = Name => null;
            NtfyToken.GetEnvironment = Name => null;
            CampsiteConfig.SendResultsEmail = (Settings, Message) => throw new AssertionException("nothing is sent");
            NtfyPublisher.CreateHandler = () => throw new AssertionException("nothing is sent");
            Write(General, GeneralText);
            Write(Email, EmailText);
            Write(NtfyPath, NtfyText);
        }

        [TearDown]
        public void Restore()
        {
            SmtpPassword.GetEnvironment = OriginalSmtpEnvironment;
            NtfyToken.GetEnvironment = OriginalNtfyEnvironment;
            CampsiteConfig.SendResultsEmail = OriginalSend;
            NtfyPublisher.CreateHandler = OriginalHandler;
        }

        // ---- the console: a form's field answered, saved after a y, then the input ends ----

        // the console's choice that changes the field of this key: the shared form's own name of the field, so a field is
        // found by its key, whatever it is called
        private string ChangeOf(string Key)
        {
            var Form = new SettingsViewModel(Folder);
            SettingField Found = new SettingsFileViewModel[] { Form.General, Form.Email, Form.Ntfy, Form.Web }.SelectMany(File_ => File_.FieldList).Single(F => F.Key == Key);
            return W.Change(Found.AccessibleName);
        }

        private void AtTheConsole(string[] Into, params object[] Steps)
        {
            var Script = new List<object>(Into.Select(Label => (object)new Pick(Label)));
            Script.AddRange(Steps);
            Script.Add(TerminalInput.EndOfInput);
            Terminal = new MenuTerminal(Script.ToArray());
            int Code = InteractiveConsole.Run(new InteractiveSession(Terminal, typeof(InteractiveConsole).Assembly, () => DateTime.UtcNow,
                () => new CampertronInternalConfig { ConfigPath = Folder, CachePath = Path.Join(Folder, "cache") }));
            Assert.That(Code, Is.EqualTo(0), Terminal.AllText);
        }

        private object[] ChangeAndSave(string Key, string Typed) => new object[] { new Pick(ChangeOf(Key)), TerminalInput.Line(Typed), new Pick(W.Save), TerminalInput.Line("y") };

        private void AtTheConsole(string[] Into, object First, params object[] More) => AtTheConsole(Into, new[] { First }.Concat(More).ToArray());

        // ---- the shared form, handed the text as the desktop GUI's box and the web UI's field hand it ----

        private static TextSettingField Field(SettingsFileViewModel Form, string Key) => (TextSettingField)Form.FieldList.Single(F => F.Key == Key);

        private static string? Line(string Path_, string Key) =>
            File.ReadAllText(Path_).Split('\n').FirstOrDefault(L => L.StartsWith(Key + ":", StringComparison.Ordinal));

        // the file's text again, so each interface starts from the same file
        private void Again(string Path_, string Text)
        {
            Write(Path_, Text);
            File.Delete(Path_ + ".bak");
        }

        // The same typed text in the shared form (as the desktop GUI and the web UI hand it) and then at the console, each
        // from the same file: what the form says about it, whether it can be saved, and the line a save writes
        private (string? Message, bool CanSave, string? SharedLine, string? ConsoleLine) TypedInBoth(string[] Into, string Path_, string FileText, Func<SettingsViewModel, SettingsFileViewModel> Of, string Key, string Typed)
        {
            var Form = new SettingsViewModel(Folder);
            Field(Of(Form), Key).Text = Typed;
            string? Message = Field(Of(Form), Key).HasMessage ? Field(Of(Form), Key).MessageText : null;
            bool CanSave = Of(Form).CanSave;
            if (CanSave)
            {
                Of(Form).SaveCommand.Execute(null);
            }
            string? SharedLine = Line(Path_, Key);
            Again(Path_, FileText);

            AtTheConsole(Into, CanSave ? ChangeAndSave(Key, Typed) : new object[] { new Pick(ChangeOf(Key)), TerminalInput.Line(Typed) });
            string? ConsoleLine = Line(Path_, Key);
            Again(Path_, FileText);
            return (Message, CanSave, SharedLine, ConsoleLine);
        }

        // ---- Email.yaml's text the shared form keeps as typed: the console now saves it as typed too ----

        [TestCase("smtpServer", "smtp-two.example.invalid", "  ", "  ")]
        [TestCase("smtpUsername", "user two", "  ", "  ")]
        [TestCase("smtpUsername", "user two", " ", "")]
        [TestCase("smtpUsername", "user two", "", " ")]
        [TestCase("sendFromAddress", "two@example.invalid", "  ", "  ")]
        public void SpacesAroundAnEmailText_ReachTheSharedFormAsTyped_SoTheConsoleSavesWhatTheOtherInterfacesSave(string Key, string Value, string Before, string After)
        {
            string Typed = Before + Value + After;

            (string? Message, bool CanSave, string? SharedLine, string? ConsoleLine) = TypedInBoth(IntoEmail, Email, EmailText, Form => Form.Email, Key, Typed);

            Assert.That((Message, CanSave), Is.EqualTo(((string?)null, true)), "the shared form says nothing about the spaces and saves them");
            Assert.That(SharedLine, Is.EqualTo(Key + ": '" + Typed + "'"), "the shared form: the spaces kept, quoted");
            Assert.That(ConsoleLine, Is.EqualTo(SharedLine), "the console: the same line, since it removes nothing (until PR 3: " + Key + ": " + Value + ")");
        }

        // where the kept spaces matter: not for the server or the address (.NET removes them), but for the user name, which
        // is the login as it is sent
        [Test]
        public void TheKeptSpaces_ChangeTheLoginThatIsSent_ButNotTheServerOrTheAddressThatAreUsed()
        {
            EmailConfig Padded = Yaml.LoadSettingsText<EmailConfig>(EmailText.Replace("smtpServer: smtp.example.invalid", "smtpServer: '  smtp.example.invalid  '")
                .Replace("smtpUsername: user", "smtpUsername: '  user  '").Replace("sendFromAddress: from@example.invalid", "sendFromAddress: '  from@example.invalid  '"));
            Assert.That((Padded.SmtpServer, Padded.SmtpUsername, Padded.SendFromAddress), Is.EqualTo(("  smtp.example.invalid  ", "  user  ", "  from@example.invalid  ")),
                "a start loads them as the file holds them");

            using (var Client = new SmtpClient())
            {
                Client.Host = Padded.SmtpServer!;
                Assert.That(Client.Host, Is.EqualTo("smtp.example.invalid"), "the server that is connected to: the same");
            }
            Assert.That(new MailAddress(Padded.SendFromAddress!).Address, Is.EqualTo("from@example.invalid"), "the address a message is from: the same");
            Assert.That(CampsiteConfig.SmtpCredential(Padded).UserName, Is.EqualTo("  user  "), "the login that is sent: with its spaces, as every interface now saves them");
        }

        // a secret file's path: the spaces around it are part of the file's name for the shared form, and the console hands
        // them on. The file that exists has no such spaces, so every interface says that the named file doesn't exist
        [TestCase("smtpPasswordFile", "", "  ")]
        [TestCase("smtpPasswordFile", "", " ")]
        [TestCase("tokenFile", "", "  ")]
        public void SpacesAfterASecretFilesPath_ReachTheSharedFormAsTyped_WhichNamesTheFileOfThatLongerName_InEveryInterface(string Key, string Before, string After)
        {
            bool OfEmail = Key == "smtpPasswordFile";
            string Real = Path.Join(Folder, "a secret file");
            File.WriteAllText(Real, "secret-in-a-file");
            string Typed = Before + Real + After;

            (string? Message, bool CanSave, string? SharedLine, string? ConsoleLine) = TypedInBoth(OfEmail ? IntoEmail : IntoNtfy, OfEmail ? Email : NtfyPath, OfEmail ? EmailText : NtfyText,
                Form => OfEmail ? Form.Email : Form.Ntfy, Key, Typed);

            Assert.That(Message, Does.Contain("doesn't exist on this computer"), "the shared form looks for a file of that longer name");
            Assert.That(CanSave, Is.True, "a warning only: it can be saved");
            Assert.That(ConsoleLine, Is.EqualTo(SharedLine), "the console saves the same path as the other interfaces");
            string Saved = OfEmail ? Yaml.LoadSettingsText<EmailConfig>("smtpPort: 587\n" + ConsoleLine + "\n").SmtpPasswordFile! : Yaml.LoadSettingsText<NtfyConfig>(ConsoleLine + "\n").TokenFile!;
            Assert.That(Saved, Is.EqualTo(Typed), "the path with its spaces (until PR 3 the console saved the path without them)");
            Assert.That(Terminal.AllText, Does.Not.Contain("secret-in-a-file"), "the file is never read here");
        }

        // a path with spaces inside it and none around it is one value everywhere, as before
        [Test]
        public void ASecretFilesPathWithSpacesInside_IsSavedAsItIs_AtTheConsoleAsInTheSharedForm()
        {
            string Real = Path.Join(Folder, "smtp password");
            File.WriteAllText(Real, "secret-in-a-file");
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(Real, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            }

            (_, bool CanSave, string? SharedLine, string? ConsoleLine) = TypedInBoth(IntoEmail, Email, EmailText, Form => Form.Email, "smtpPasswordFile", Real);

            Assert.That(CanSave, Is.True);
            Assert.That(ConsoleLine, Is.EqualTo(SharedLine));
            Assert.That(Yaml.LoadSettingsText<EmailConfig>("smtpPort: 587\n" + ConsoleLine + "\n").SmtpPasswordFile, Is.EqualTo(Real));
        }

        // ---- what every interface saves alike, because the shared form itself decides: unchanged by PR 3 ----

        [TestCase("  45  ")]
        [TestCase("45")]
        [TestCase(" 7.5")]
        public void ANumber_IsReadWithoutTheSpaces_ByTheSharedFormItself_SoEveryInterfaceSavesTheSame(string Typed)
        {
            (string? Message, bool CanSave, string? SharedLine, string? ConsoleLine) = TypedInBoth(IntoGeneral, General, GeneralText, Form => Form.General, "refreshRidbDataDayInterval", Typed);

            Assert.That((Message, CanSave), Is.EqualTo(((string?)null, true)));
            Assert.That((ConsoleLine, SharedLine), Is.EqualTo(("refreshRidbDataDayInterval: " + Typed.Trim(), "refreshRidbDataDayInterval: " + Typed.Trim())));
        }

        // a number that can't be read is refused by the shared form in every interface, with or without spaces: nothing is saved
        [TestCase("  about a week  ")]
        [TestCase("4 5")]
        public void AnEntryThatIsNoNumber_IsRefusedByTheSharedForm_AtTheConsoleToo(string Typed)
        {
            (string? Message, bool CanSave, string? SharedLine, string? ConsoleLine) = TypedInBoth(IntoGeneral, General, GeneralText, Form => Form.General, "refreshRidbDataDayInterval", Typed);

            Assert.That((Message, CanSave), Is.EqualTo(("Error: Enter a number of days, such as 30 or 7.5.", false)));
            Assert.That((ConsoleLine, SharedLine), Is.EqualTo(("refreshRidbDataDayInterval: 30", "refreshRidbDataDayInterval: 30")), "nothing was written");
            Assert.That(Terminal.Texts.Any(T => T.Contains("Enter a number of days, such as 30 or 7.5.", StringComparison.Ordinal)), Is.True, "the console says the form's own error");
        }

        // a padded ntfy server or topic: the shared form's own error, now at the console as in the other interfaces (until
        // PR 3 the console had removed the spaces before the form saw them); without the spaces the value is saved alike
        [TestCase("server", "https://ntfy-two.example.invalid")]
        [TestCase("topic", "topic-two-abcdefgh")]
        public void APaddedNtfyServerOrTopic_IsRefusedByTheSharedForm_AtTheConsoleAsEverywhere_AndSavedAlikeWithoutTheSpaces(string Key, string Value)
        {
            string Typed = "  " + Value + "  ";

            (string? Message, bool CanSave, string? SharedLine, string? ConsoleLine) = TypedInBoth(IntoNtfy, NtfyPath, NtfyText, Form => Form.Ntfy, Key, Typed);

            Assert.That(Message, Does.StartWith("Error: " + Key + " "), "the shared form: an error of its own, so the spaces must go before a save");
            Assert.That(CanSave, Is.False);
            Assert.That((ConsoleLine, SharedLine), Is.EqualTo((Line(NtfyPath, Key), Line(NtfyPath, Key))), "nothing was written by either");
            Assert.That(Terminal.Texts.Any(T => T.Contains(Message!.Substring("Error: ".Length), StringComparison.Ordinal)), Is.True, "the console says the form's own error");
            if (Key == "topic")
            {
                Assert.That(Terminal.AllText, Does.Not.Contain(Value), "the topic is shown only on request, also in an error");
            }

            (Message, CanSave, SharedLine, ConsoleLine) = TypedInBoth(IntoNtfy, NtfyPath, NtfyText, Form => Form.Ntfy, Key, Value);
            Assert.That(CanSave, Is.True);
            Assert.That((ConsoleLine, SharedLine), Is.EqualTo((Key + ": " + Value, Key + ": " + Value)), "without the spaces: the same value saved everywhere");
        }

        // ---- a list's entry: the shared list keeps it without the spaces around it, whoever hands it over ----

        private static ListSettingField Recipients(SettingsViewModel Form) => (ListSettingField)Form.Email.FieldList.Single(F => F.Key == "sendToAddressList");

        [Test]
        public void AListsEntry_IsKeptWithoutTheSpacesAroundIt_ByTheSharedListItself_SoEveryInterfaceSavesTheSame()
        {
            const string Typed = "  two@example.invalid  ";
            var Form = new SettingsViewModel(Folder);
            string Add = Recipients(Form).AddLabel;
            Recipients(Form).AddCommand.Execute(null);
            Recipients(Form).Rows.Last().Text = Typed;
            Form.Email.SaveCommand.Execute(null);
            string Shared = File.ReadAllText(Email);
            Again(Email, EmailText);

            AtTheConsole(IntoEmail, new Pick(ChangeOf("sendToAddressList")), new Pick(Add), TerminalInput.Line(Typed), new Pick(W.Done), new Pick(W.Save), TerminalInput.Line("y"));

            Assert.That(File.ReadAllText(Email), Is.EqualTo(Shared));
            Assert.That(Shared, Does.Contain("- to@example.invalid\n- two@example.invalid\n"), "without the spaces");
        }

        // ---- the question itself: Esc, Enter alone, only spaces ----

        [Test]
        public void EscAtATextQuestion_KeepsTheValue_AndNothingIsOfferedToSave()
        {
            AtTheConsole(IntoEmail, new Pick(ChangeOf("smtpUsername")), TerminalInput.Escape);

            Assert.That(Terminal.Texts, Does.Contain(InteractiveWording.Cancelled));
            Assert.That(Terminal.Texts.Any(T => T.EndsWith(". " + W.Save, StringComparison.Ordinal)), Is.False, "nothing changed, so Save is not offered");
            Assert.That(File.ReadAllText(Email), Is.EqualTo(EmailText));
        }

        [TestCase("")]
        [TestCase("   ")]
        public void EnterAlone_EmptiesTheValue_AndAnAnswerOfOnlySpaces_IsHandedOnLikeAnyOther_AsInTheSharedForm(string Typed)
        {
            (string? Message, bool CanSave, string? SharedLine, string? ConsoleLine) = TypedInBoth(IntoEmail, Email, EmailText, Form => Form.Email, "smtpUsername", Typed);

            Assert.That(CanSave, Is.True);
            Assert.That(ConsoleLine, Is.EqualTo(SharedLine), "the same line as the shared form handed the same text");
            Assert.That(SharedLine, Is.EqualTo(Typed.Length == 0 ? "smtpUsername: ''" : "smtpUsername: '" + Typed + "'"));
        }

        [TestCase("")]
        [TestCase("   ")]
        public void AListsEntryOfNothingOrOnlySpaces_AddsNoRow(string Typed)
        {
            string Add = Recipients(new SettingsViewModel(Folder)).AddLabel;

            AtTheConsole(IntoEmail, new Pick(ChangeOf("sendToAddressList")), new Pick(Add), TerminalInput.Line(Typed), new Pick(W.Done));

            Assert.That(Terminal.Texts, Does.Contain(W.NothingDone));
            Assert.That(Terminal.Texts.Any(T => T.EndsWith(". " + W.Save, StringComparison.Ordinal)), Is.False, "no row, no change, so Save is not offered");
            Assert.That(File.ReadAllText(Email), Is.EqualTo(EmailText));
        }

        [Test]
        public void TheConsolesPlainTextPassword_IsTakenExactlyAsTyped_LikeTheSharedFormsOwn()
        {
            const string Typed = "  pw two  ";

            AtTheConsole(IntoEmail, ChangeAndSave("smtpPassword", Typed));
            string AtConsole = Line(Email, "smtpPassword")!;
            Assert.That(Terminal.AllText, Does.Not.Contain("pw two"), "never shown");
            Again(Email, EmailText);

            var Form = new SettingsViewModel(Folder);
            Field(Form.Email, "smtpPassword").Text = Typed;
            Form.Email.SaveCommand.Execute(null);

            Assert.That(AtConsole, Is.EqualTo("smtpPassword: '" + Typed + "'"), "a password's spaces are part of it");
            Assert.That(Line(Email, "smtpPassword"), Is.EqualTo(AtConsole));
        }
    }
}
