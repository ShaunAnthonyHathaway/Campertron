using System.Net.Mail;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Interactive;
using CampertronUnitTests.function.Base;
using W = CampertronLibrary.function.Interactive.Settings.InteractiveSettingsWording;

namespace CampertronUnitTests.function.Interactive
{
    // v0.6.0's PR 1 (Parity Sync; the audit's PS-08): which typed answers the interactive console takes without the spaces
    // around them, and whether that changes what is saved, compared with the shared form handed the same text as the
    // desktop GUI's boxes and the web UI's fields hand it (neither removes anything). A characterization: nothing is
    // changed here, and no trimming is added or removed.
    //
    // What is pinned:
    //  - The console removes the spaces around a settings form's text answer (General.yaml, Email.yaml, Ntfy.yaml, Web.yaml)
    //    and around a list's entry. Its plain-text password is taken exactly as typed, like the other interfaces'. A search
    //    form's text is taken as typed (InteractiveSearchForm, phase 8) and is no part of this.
    //  - The shared form itself reads a number without the spaces, keeps a list's entry without them, and refuses a padded
    //    ntfy server or topic with its own error. For these, all three interfaces save the same value.
    //  - The shared form keeps the spaces around Email.yaml's smtpServer, smtpUsername and sendFromAddress and around a
    //    secret file's path (smtpPasswordFile, tokenFile), writes them quoted, and says nothing about them. For the same
    //    typed text the console therefore saves another value than the desktop GUI and the web UI do.
    //  - Where the value is used, the server's and the address's spaces make no difference (.NET's SmtpClient and
    //    MailAddress remove them); the user name's are part of the login that is sent, and a path's are part of the file's
    //    name. So the same typed answer can leave another SMTP login or another password file in the console than in the
    //    other two interfaces. That difference is real and narrow; which side is right is not decided here.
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

        // ---- Email.yaml's text the shared form keeps as typed: the console saves another value ----

        [TestCase("smtpServer", "smtp-two.example.invalid")]
        [TestCase("smtpUsername", "user two")]
        [TestCase("sendFromAddress", "two@example.invalid")]
        public void SpacesAroundAnEmailText_AreRemovedByTheConsole_AndKeptWithoutAWordByTheSharedForm(string Key, string Value)
        {
            string Typed = "  " + Value + "  ";

            AtTheConsole(IntoEmail, ChangeAndSave(Key, Typed));
            string AtConsole = Line(Email, Key)!;
            Again(Email, EmailText);

            var Form = new SettingsViewModel(Folder);
            Field(Form.Email, Key).Text = Typed;
            Assert.That(Form.Email.FieldList.Where(F => F.HasMessage).Select(F => F.MessageText), Is.Empty, "the shared form says nothing about the spaces");
            Assert.That(Form.Email.CanSave, Is.True);
            Form.Email.SaveCommand.Execute(null);
            string AtSharedForm = Line(Email, Key)!;

            Assert.That(AtConsole, Is.EqualTo(Key + ": " + Value), "the console: without the spaces around it");
            Assert.That(AtSharedForm, Is.EqualTo(Key + ": '" + Typed + "'"), "the shared form, as the desktop GUI and the web UI hand it the text: the spaces kept, quoted");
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
            Assert.That(CampsiteConfig.SmtpCredential(Padded).UserName, Is.EqualTo("  user  "), "the login that is sent: with its spaces, another login than the console saved");
        }

        // a secret file's path: the spaces after it are part of the file's name for the shared form, and gone at the console
        [Test]
        public void SpacesAfterASecretFilesPath_AreRemovedByTheConsole_AndKeptByTheSharedForm_WhichThenNamesAnotherFile()
        {
            string Real = Path.Join(Folder, "smtp password");
            File.WriteAllText(Real, "secret-in-a-file");
            string Typed = Real + "  ";

            AtTheConsole(IntoEmail, ChangeAndSave("smtpPasswordFile", Typed));
            string AtConsole = Line(Email, "smtpPasswordFile")!;
            Again(Email, EmailText);

            var Form = new SettingsViewModel(Folder);
            Field(Form.Email, "smtpPasswordFile").Text = Typed;
            Assert.That(Field(Form.Email, "smtpPasswordFile").MessageText, Does.Contain("doesn't exist on this computer"), "the shared form looks for a file of that longer name");
            Assert.That(Form.Email.CanSave, Is.True, "a warning only: it can be saved");
            Form.Email.SaveCommand.Execute(null);
            string AtSharedForm = Line(Email, "smtpPasswordFile")!;

            Assert.That(Yaml.LoadSettingsText<EmailConfig>("smtpPort: 587\n" + AtConsole + "\n").SmtpPasswordFile, Is.EqualTo(Real), "the console: the file that exists");
            Assert.That(Yaml.LoadSettingsText<EmailConfig>("smtpPort: 587\n" + AtSharedForm + "\n").SmtpPasswordFile, Is.EqualTo(Typed), "the shared form: the path with its spaces");
        }

        // ---- what every interface saves alike, because the shared form itself decides ----

        [Test]
        public void ANumber_IsReadWithoutTheSpaces_ByTheSharedFormItself_SoEveryInterfaceSavesTheSame()
        {
            AtTheConsole(IntoGeneral, ChangeAndSave("refreshRidbDataDayInterval", "  45  "));
            string AtConsole = Line(General, "refreshRidbDataDayInterval")!;
            Again(General, GeneralText);

            var Form = new SettingsViewModel(Folder);
            Field(Form.General, "refreshRidbDataDayInterval").Text = "  45  ";
            Assert.That(Form.General.CanSave, Is.True);
            Form.General.SaveCommand.Execute(null);

            Assert.That((AtConsole, Line(General, "refreshRidbDataDayInterval")), Is.EqualTo(("refreshRidbDataDayInterval: 45", "refreshRidbDataDayInterval: 45")));
        }

        [TestCase("server", "https://ntfy-two.example.invalid")]
        [TestCase("topic", "topic-two-abcdefgh")]
        public void APaddedNtfyServerOrTopic_IsRefusedByTheSharedForm_WhileTheConsolesAnswerIsSavedWithoutTheSpaces(string Key, string Value)
        {
            string Typed = "  " + Value + "  ";

            AtTheConsole(IntoNtfy, ChangeAndSave(Key, Typed));
            Assert.That(Line(NtfyPath, Key), Is.EqualTo(Key + ": " + Value), "the console: saved, without the spaces");
            if (Key == "topic")
            {
                Assert.That(Terminal.AllText, Does.Not.Contain(Value), "the topic is shown only on request");
            }
            Again(NtfyPath, NtfyText);

            var Form = new SettingsViewModel(Folder);
            Field(Form.Ntfy, Key).Text = Typed;
            Assert.That(Field(Form.Ntfy, Key).MessageText, Does.StartWith("Error: " + Key + " "), "the shared form: an error of its own, so the spaces must go before a save");
            Assert.That(Form.Ntfy.CanSave, Is.False);
            Field(Form.Ntfy, Key).Text = Value;
            Assert.That(Form.Ntfy.CanSave, Is.True);
            Form.Ntfy.SaveCommand.Execute(null);
            Assert.That(Line(NtfyPath, Key), Is.EqualTo(Key + ": " + Value), "once they are gone: the value the console saved");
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
