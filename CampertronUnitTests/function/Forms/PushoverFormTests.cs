using System.Collections;
using System.Net;
using System.Reflection;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronUnitTests.function.Base;

namespace CampertronUnitTests.function.Forms
{
    // Pushover.yaml's form, which the interactive console, the desktop GUI and the web UI share (v0.7.1's PR 4, D204;
    // business-rules-settings §54): whether Pushover is on, its two credentials, write-only, each with its file, the removal
    // of each, the words for the chosen Output, a search under its name, and the test. Temporary folders and made-up
    // credentials only; the test notification meets a handler of the tests, never a server.
    [NonParallelizable]
    public class PushoverFormTests : ConfigEditTestBase
    {
        private const string Notifications = "outputTo: Notifications\nrefreshRidbDataDayInterval: 30\nautoRefresh: false\n";
        private const string ConsoleOutput = "outputTo: Console\nrefreshRidbDataDayInterval: 30\nautoRefresh: false\n";
        private const string SearchText = "displayName: Mine\nautoRun: true\ncampgroundID: '232447'\ntotalHumans: 2\nsearchBy: DaysOut\nsearchValue: 7\n" +
            "showMonday: true\nshowTuesday: true\nshowWednesday: true\nshowThursday: true\nshowFriday: true\nshowSaturday: true\nshowSunday: true\nconsecutiveDays: 1\n";
        private string Token = string.Empty, User = string.Empty;
        private Func<HttpMessageHandler> OriginalHandler = null!;
        private Func<string, string?> OriginalEnvironment = null!;
        private readonly Dictionary<string, string> Environment_ = new(StringComparer.Ordinal);

        private string Pushover => Path.Join(Folder, "Pushover.yaml");
        private string Ntfy => Path.Join(Folder, "Ntfy.yaml");
        private SettingsViewModel Settings() => new SettingsViewModel(Folder, () => Now);
        private PushoverSettingsViewModel Form() => Settings().Pushover;
        private string Stored(string Enabled = "true") => "# mine\nenabled: " + Enabled + " # push\nappToken: " + Token + " # the application\nuserKey: '" + User + "'\n";

        [SetUp]
        public void Seams()
        {
            (Token, User) = (PushoverPublishTests.Made(), PushoverPublishTests.Made());
            Environment_.Clear();
            OriginalHandler = PushoverPublisher.CreateHandler;
            OriginalEnvironment = PushoverCredentials.GetEnvironment;
            PushoverPublisher.CreateHandler = () => throw new AssertionException("nothing is to be sent");
            PushoverCredentials.GetEnvironment = Name => Environment_.TryGetValue(Name, out string? Value) ? Value : null;
        }

        [TearDown]
        public void RestoreSeams()
        {
            PushoverPublisher.CreateHandler = OriginalHandler;
            PushoverCredentials.GetEnvironment = OriginalEnvironment;
        }

        // every text an interface can bind or write: each string of the form, its fields, its credentials, its test and its lists
        internal static List<string> Texts(object Root)
        {
            var Out = new List<string>();
            var Seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
            void Walk(object? Value, int Depth)
            {
                if (Value is string Text)
                {
                    Out.Add(Text);
                    return;
                }
                if (Value == null || Depth > 5 || Value.GetType().IsPrimitive || Value is Delegate || Value is Type || !Seen.Add(Value))
                {
                    return;
                }
                if (Value is IEnumerable Many)
                {
                    foreach (object? One in Many)
                    {
                        Walk(One, Depth + 1);
                    }
                    return;
                }
                if (Value.GetType().Namespace != "CampertronLibrary.function.Forms")
                {
                    return;
                }
                foreach (PropertyInfo Property in Value.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(P => P.GetIndexParameters().Length == 0 && P.CanRead))
                {
                    Walk(Property.GetValue(Value), Depth + 1);
                }
            }
            Walk(Root, 0);
            return Out;
        }

        private static void NowhereIn(object Root, params string[] Secrets)
        {
            List<string> Shown = Texts(Root);
            Assert.That(Shown, Has.Count.GreaterThan(20), "the walk reaches the form");
            foreach (string Secret in Secrets)
            {
                Assert.That(Shown.Any(T => T.Contains(Secret, StringComparison.Ordinal)), Is.False, "a credential is in a text an interface can show");
            }
        }

        // ---- a new file, its save, its reload ----

        [Test]
        public void AMissingPushoverYaml_IsANewFile_ThatOnlySaveCreates()
        {
            Write(General, Notifications);
            PushoverSettingsViewModel F = Form();
            Assert.That((F.IsMissing, F.IsNew, F.IsEditable, F.NameIsTaken, F.Enabled.IsChecked, F.IsDirty, F.CanSave), Is.EqualTo((false, true, true, false, false, false, false)));
            Assert.That(F.AppToken.State, Is.EqualTo("No application token is stored in Pushover.yaml."));
            Assert.That(F.UserKey.State, Is.EqualTo("No user key is stored in Pushover.yaml."));
            Assert.That((F.AppToken.CanRemove, F.AppToken.CanRemoveFile, F.UserKey.CanRemove, F.UserKey.CanRemoveFile), Is.EqualTo((false, false, false, false)));
            Assert.That(F.Test.UnavailableReason, Is.EqualTo("Pushover.yaml does not exist yet: set up the application token and the user key, and save it first."));
            Assert.That(File.Exists(Pushover), Is.False, "looking creates nothing");

            F.Enabled.IsChecked = true;
            F.AppToken.Plain.Text = Token;
            F.UserKey.Plain.Text = User;
            Assert.That(File.Exists(Pushover), Is.False, "editing creates nothing");
            Assert.That(F.CanSave, Is.True);
            F.Save();
            Assert.That(F.StatusIsError, Is.False, F.StatusText);
            PushoverConfig Saved = Yaml.LoadSettingsFile<PushoverConfig>(Pushover)!;
            Assert.That((Saved.Enabled, Saved.AppToken == Token, Saved.UserKey == User), Is.EqualTo((true, true, true)));
            Assert.That((F.IsNew, F.IsDirty, F.Test.CanSend), Is.EqualTo((false, false, true)));
            if (!OperatingSystem.IsWindows())
            {
                Assert.That(File.GetUnixFileMode(Pushover), Is.EqualTo(UnixFileMode.UserRead | UnixFileMode.UserWrite), "it can hold credentials: the owner's only");
            }
            NowhereIn(F, Token, User);
        }

        // D82's write-only, in every interface: the form that the three share never holds a stored credential where one could show it
        [Test]
        public void AStoredCredential_IsInNoTextOfTheForm_AndSaidOnlyAsStored()
        {
            Write(General, Notifications);
            Write(Pushover, Stored());
            SettingsViewModel All = Settings();
            PushoverSettingsViewModel F = All.Pushover;
            Assert.That(F.IsEditable, Is.True, F.StateText);
            Assert.That((F.AppToken.Plain.Text, F.UserKey.Plain.Text), Is.EqualTo(("", "")));
            Assert.That(F.AppToken.State, Is.EqualTo("The application token is stored in Pushover.yaml. It is never shown here."));
            Assert.That(F.UserKey.State, Is.EqualTo("The user key is stored in Pushover.yaml. It is never shown here."));
            NowhereIn(All, Token, User);
            NowhereIn(F, Token, User);
            // nor the length of one
            Assert.That(Texts(F).Any(T => T.Contains(new string('•', 30)) || T.Contains(new string('*', 30))), Is.False);
        }

        // ---- replacing and removing ----

        [Test]
        public void AnEnteredCredential_ReplacesTheStoredOne_InPlace_AndTheOldOneIsInNoFile()
        {
            Write(Pushover, Stored());
            string New = PushoverPublishTests.Made();
            PushoverSettingsViewModel F = Form();
            F.AppToken.Plain.Text = "  " + New + " ";
            Assert.That(F.AppToken.State, Is.EqualTo("A new application token was entered: Save writes it into Pushover.yaml. It is never shown here."));
            Assert.That(F.UserKey.State, Does.Contain("is stored"));
            Assert.That(F.PreviewSummary, Is.EqualTo("Changes: appToken (hidden)"));
            Assert.That(F.PreviewText, Does.Contain("appToken: ").And.Not.Contain(New).And.Not.Contain(Token));
            F.Save();
            Assert.That(Text(Pushover), Is.EqualTo(Stored().Replace(Token, New)), "in place, without the spaces around it, the comments and the other lines kept");
            Assert.That(F.StatusText, Is.EqualTo("Saved Pushover.yaml. The previous version is in Pushover.yaml.bak, without its application token."));
            Assert.That(Directory.GetFiles(Folder).Any(P => File.ReadAllText(P).Contains(Token)), Is.False, "the replaced token is in no file, the backup included");
            Assert.That(F.AppToken.Plain.Text, Is.Empty);
            NowhereIn(F, Token, New, User);
        }

        // an emptied box, and a box of spaces, keep what is stored: only Remove takes it out
        [TestCase("")]
        [TestCase("   ")]
        public void AnEmptiedBox_KeepsTheStoredCredential(string Left)
        {
            Write(Pushover, Stored());
            PushoverSettingsViewModel F = Form();
            F.UserKey.Plain.Text = PushoverPublishTests.Made();
            Assert.That(F.IsDirty, Is.True);
            F.UserKey.Plain.Text = Left;
            Assert.That((F.IsDirty, F.UserKey.State), Is.EqualTo((false, "The user key is stored in Pushover.yaml. It is never shown here.")));
            F.Save();
            Assert.That(Text(Pushover), Is.EqualTo(Stored()));
        }

        [Test]
        public void Remove_TakesTheCredentialOut_WithSave_AndNothingElse()
        {
            Write(Pushover, Stored());
            PushoverSettingsViewModel F = Form();
            Assert.That(F.AppToken.CanRemove && F.AppToken.RemoveCommand.CanExecute(null), Is.True);
            F.AppToken.RemoveCommand.Execute(null);
            Assert.That(F.AppToken.State, Is.EqualTo("The application token will be removed from Pushover.yaml when you save."));
            Assert.That(F.AppToken.CanRemove, Is.False);
            Assert.That(Text(Pushover), Is.EqualTo(Stored()), "an edit, not a write");
            F.Revert();
            Assert.That(F.AppToken.State, Does.Contain("is stored"), "Revert brings it back");
            F.AppToken.Remove();
            F.Save();
            Assert.That(F.StatusIsError, Is.False, F.StatusText);
            Assert.That(Text(Pushover), Is.EqualTo("# mine\nenabled: true # push\nuserKey: '" + User + "'\n"), "the switch and the other credential as they were");
            Assert.That(Directory.GetFiles(Folder).Any(P => File.ReadAllText(P).Contains(Token)), Is.False);
            Assert.That(F.AppToken.State, Is.EqualTo("No application token is stored in Pushover.yaml."));
            // and it does not come back with a later save
            F.Enabled.IsChecked = false;
            F.Save();
            Assert.That(Text(Pushover), Is.EqualTo("# mine\nenabled: false # push\nuserKey: '" + User + "'\n"));
        }

        // ---- the credentials' files ----

        [Test]
        public void ACredentialsFile_IsSetByItsPathOnly_TakenOutWithItsButton_AndNeverOpened()
        {
            Write(General, Notifications);
            Write(Pushover, Stored());
            string Secret = Path.Join(Folder, "token-file"), InFile = PushoverPublishTests.Made();
            Write(Secret, InFile + "\n");
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(Secret, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            }
            PushoverSettingsViewModel F = Form();
            F.AppToken.File.Text = Secret;
            Assert.That(F.AppToken.File.Severity, Is.EqualTo("Info"), F.AppToken.File.MessageText);
            Assert.That(F.AppToken.Plain.MessageText, Does.StartWith("Warning: appToken is not used, because appTokenFile is set"), "the file comes first: never both in use");
            F.Save();
            Assert.That(Yaml.LoadSettingsFile<PushoverConfig>(Pushover)!.AppTokenFile, Is.EqualTo(Secret));
            Assert.That(F.AppToken.CanRemoveFile, Is.True);
            NowhereIn(F, Token, User, InFile);

            F.AppToken.RemoveFileCommand.Execute(null);
            Assert.That((F.AppToken.File.Text, F.AppToken.CanRemoveFile, F.IsDirty), Is.EqualTo(("", false, true)));
            F.Save();
            Assert.That(Text(Pushover), Is.EqualTo(Stored()), "only its own line came and went");
            Assert.That(File.ReadAllText(Secret), Is.EqualTo(InFile + "\n"), "the file itself is never touched");
            // clearing the box is the same removal
            F.AppToken.File.Text = Secret;
            F.Save();
            F.AppToken.File.Text = "";
            F.Save();
            Assert.That(Text(Pushover), Is.EqualTo(Stored()));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ACredentialsFileThatIsNotThere_IsSaid_AnErrorOnlyWhileItIsUsed_AndNeverBlocksSave(bool On)
        {
            Write(General, Notifications);
            Write(Pushover, Stored(On ? "true" : "false"));
            PushoverSettingsViewModel F = Form();
            F.UserKey.File.Text = Path.Join(Folder, "absent");
            Assert.That(F.UserKey.File.MessageText, Does.Contain("userKeyFile: absent doesn't exist on this computer, so the monitoring with Pushover on " + (On ? "refuses" : "would refuse") + " to start on this computer."));
            Assert.That(F.UserKey.File.Severity, Is.EqualTo(On ? "Error" : "Warning"));
            Assert.That(F.CanSave, Is.True, "it may exist only where Campertron runs, such as a container");
        }

        // ---- what is refused ----

        [Test]
        public void AValueTheStartWouldRefuse_IsSaidAtItsField_WithoutIt_AndNeverSaved()
        {
            Write(Pushover, Stored("false"));
            PushoverSettingsViewModel F = Form();
            string Short = Token[1..];
            F.AppToken.Plain.Text = Short;
            Assert.That(F.AppToken.Plain.MessageText, Is.EqualTo("Error: appToken must be 30 letters and digits, as Pushover shows it."));
            Assert.That(F.CanSave, Is.False, "also while Pushover is off");
            F.Save();
            Assert.That(F.StatusText, Does.Contain("fix"));
            NowhereIn(new[] { F.StatusText, F.PreviewText, F.AppToken.State }.Concat(Texts(F.FieldList.Where(S => !ReferenceEquals(S, F.AppToken.Plain)).ToList())).ToList(), Short);
            F.Revert();
            F.UserKey.File.Text = "relative/user";
            Assert.That(F.UserKey.File.MessageText, Is.EqualTo("Error: userKeyFile is not an absolute path: Campertron reads the file only by its full path, never relative to another folder."));
            F.Save();
            Assert.That(Text(Pushover), Is.EqualTo(Stored("false")));
            Assert.That(File.Exists(Pushover + ".bak"), Is.False);
        }

        // editing one setting never turns Pushover on or off, and turning it keeps every other line
        [Test]
        public void TheSwitch_IsTheUsersOnly()
        {
            Write(Pushover, Stored("false"));
            PushoverSettingsViewModel F = Form();
            F.AppToken.Plain.Text = PushoverPublishTests.Made();
            F.Save();
            Assert.That(Yaml.LoadSettingsFile<PushoverConfig>(Pushover)!.Enabled, Is.False, "credentials turn nothing on");
            string Before = Text(Pushover);
            F.Enabled.IsChecked = true;
            F.Save();
            Assert.That(Text(Pushover), Is.EqualTo(Before.Replace("enabled: false", "enabled: true")));
        }

        // ---- another program, and a look again ----

        [Test]
        public void AChangeOnDisk_IsShownByACleanForm_AndAConflictForAnEditedOne()
        {
            Write(Pushover, Stored());
            PushoverSettingsViewModel F = Form();
            Write(Pushover, Stored("false"));
            F.CheckForExternalChanges();
            Assert.That((F.Enabled.IsChecked, F.HasConflict), Is.EqualTo((false, false)));

            string New = PushoverPublishTests.Made(), Theirs = PushoverPublishTests.Made();
            F.AppToken.Plain.Text = New;
            Write(Pushover, Stored("true").Replace(User, Theirs));
            F.CheckForExternalChanges();
            Assert.That((F.HasConflict, F.CanApplyMine), Is.EqualTo((true, true)));
            Assert.That(Text(Pushover), Does.Contain(Theirs), "nothing written");
            NowhereIn(F, Token, User, Theirs);
            F.ApplyMine();
            Assert.That(F.AppToken.State, Does.StartWith("A new application token was entered"));
            F.Save();
            Assert.That(Text(Pushover), Is.EqualTo(Stored("true").Replace(User, Theirs).Replace(Token, New)), "both changes kept");
            F.Reload();
            Assert.That(F.StatusText, Is.EqualTo("Reloaded Pushover.yaml."));
        }

        // ---- the Output ----

        [TestCase("Notifications", true, "Output is Notifications: the monitoring sends Pushover notifications while Enabled is on, with every other provider that is on.")]
        [TestCase("Notifications", false, "Output is Notifications: the monitoring sends no Pushover notification, because Enabled is off.")]
        [TestCase("Email", true, "Pushover is on, but Output Email does not use it: only Output Notifications sends with Pushover. Choose it in General.yaml.")]
        [TestCase("Ntfy", true, "Pushover is on, but Output Ntfy does not use it: only Output Notifications sends with Pushover. Choose it in General.yaml.")]
        [TestCase("Console", true, "Pushover is on, but Output Console does not use it: only Output Notifications sends with Pushover. Choose it in General.yaml.")]
        [TestCase("Email", false, "Output is Email: Pushover is used only by the monitoring, with Output Notifications while Enabled is on.")]
        public void TheForm_SaysWhatTheChosenOutputDoesWithPushover(string Output, bool On, string Words)
        {
            Write(General, Notifications.Replace("Notifications", Output));
            Write(Pushover, Stored(On ? "true" : "false"));
            Assert.That(Form().ModeText, Is.EqualTo(Words));
        }

        [Test]
        public void TheForm_FollowsTheOutputTheGeneralFormShows_AndTheSavedOne()
        {
            Write(General, Notifications);
            Write(Pushover, Stored());
            SettingsViewModel All = Settings();
            All.General.OutputTo.Selected = All.General.OutputTo.Choices.Single(C => C.Value.Equals(OutputType.Console));
            Assert.That(All.Pushover.ModeText, Is.EqualTo("Output is Notifications in the saved General.yaml: until you save another Output there, the monitoring sends Pushover notifications."));
            All.General.Save();
            Assert.That(All.Pushover.ModeText, Does.StartWith("Pushover is on, but Output Console does not use it"));
            All.IsPushoverSelected = true;
            All.Pushover.ShowGeneralCommand.Execute(null);
            Assert.That((All.IsGeneralSelected, All.IsPushoverSelected), Is.EqualTo((true, false)));
        }

        // ---- a search file under the name ----

        [Test]
        public void ASearchNamedPushoverYaml_IsNeverShownOrWrittenAsSettings_AndStopsNothingElse()
        {
            Write(General, ConsoleOutput);
            Write(Pushover, SearchText);
            Write(Ntfy, "enabled: true\nserver: https://ntfy.example.invalid\ntopic: pushoverNameTopic0123456789\n");
            SettingsViewModel All = Settings();
            PushoverSettingsViewModel F = All.Pushover;
            Assert.That((F.NameIsTaken, F.IsEditable, F.CanSave, F.StateText), Is.EqualTo((true, false, false, ConfigFiles.NameTakenMessage(ConfigFiles.PushoverFileName))));
            Assert.That(F.FieldList.Any(S => S.IsEditable), Is.False);
            F.Enabled.IsChecked = true;
            F.AppToken.Plain.Text = Token;
            F.Save();
            F.Create();
            F.Recreate();
            Assert.That(Text(Pushover), Is.EqualTo(SearchText), "never written, renamed or deleted");
            Assert.That(Directory.GetFiles(Folder).Select(Path.GetFileName), Is.EquivalentTo(new[] { "General.yaml", "Ntfy.yaml", "Pushover.yaml" }));
            Assert.That(F.Test.UnavailableReason, Is.EqualTo("Pushover's settings can't be used while a search file has the name Pushover.yaml."));
            Assert.That(All.General.ProviderLines.Single().Text, Is.EqualTo("Warning: " + ConfigFiles.NameTakenMessage(ConfigFiles.PushoverFileName)));

            // ntfy alone carries Output Notifications, with the search that has the name as one to check
            All.General.OutputTo.Selected = All.General.OutputTo.Choices.Single(C => C.Value.Equals(OutputType.Notifications));
            Assert.That(All.General.CanSave, Is.True, All.General.OutputTo.MessageText);
            All.General.Save();
            Assert.That(Text(General), Does.StartWith("outputTo: Notifications\n"));
            Assert.That(All.Ntfy.IsEditable && All.Email.IsMissing, Is.True);

            // once the search is renamed, the form is a new file's
            File.Move(Pushover, Path.Join(Folder, "Mine.yaml"));
            F.CheckForExternalChanges();
            Assert.That((F.NameIsTaken, F.IsNew, F.IsEditable), Is.EqualTo((false, true, true)));
        }

        // ---- the test notification ----

        private sealed class Answering : HttpMessageHandler
        {
            internal Func<CancellationToken, HttpResponseMessage> Answer = C => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"status\":1,\"request\":\"cnry\"}") };
            internal readonly List<string> Bodies = new();
            internal readonly List<Uri?> Addresses = new();
            protected override HttpResponseMessage Send(HttpRequestMessage Request, CancellationToken Cancel)
            {
                using var Reader = new StreamReader(Request.Content!.ReadAsStream(Cancel));
                (string Body, Uri? Address) = (Reader.ReadToEnd(), Request.RequestUri);
                Bodies.Add(Body);
                Addresses.Add(Address);
                return Answer(Cancel);
            }
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage Request, CancellationToken Cancel) => Task.FromResult(Send(Request, Cancel));
        }

        private TestNotificationResult SendFrom(PushoverSettingsViewModel F, CancellationToken Cancel = default)
        {
            Assert.That(F.Test.TryBegin(), Is.True, F.Test.UnavailableReason);
            Assert.That((F.Test.IsSending, F.Test.CanSend, F.Test.TryBegin()), Is.EqualTo((true, false, false)), "one at a time");
            TestNotificationResult Result = F.Test.Send(() => new DateTime(2026, 12, 17, 9, 5, 0), Cancel);
            F.Test.End(Result);
            NowhereIn(F, Token, User);
            return Result;
        }

        [Test]
        public void TheTest_SendsTheSavedFile_OnlyWhenNothingIsUnsaved_AndSaysTheResult()
        {
            Write(Pushover, Stored("false"));
            var Handler = new Answering();
            PushoverPublisher.CreateHandler = () => Handler;
            PushoverSettingsViewModel F = Form();
            Assert.That((F.Test.Heading, F.Test.ButtonLabel, F.Test.BusyText), Is.EqualTo(("Test notification", "Send a test notification", "Sending a test notification…")));
            F.AppToken.Plain.Text = PushoverPublishTests.Made();
            Assert.That((F.Test.CanSend, F.Test.UnavailableReason), Is.EqualTo((false, "The test uses Pushover.yaml as it is saved: save or revert your changes first.")));
            F.Revert();
            TestNotificationResult Result = SendFrom(F);
            Assert.That(Result.Text, Does.StartWith("Info: Pushover accepted the test notification at 09:05."));
            Assert.That((F.Test.ResultIsError, F.Test.CanSend), Is.EqualTo((false, true)));
            Assert.That(Handler.Bodies.Single(), Does.StartWith("token=" + Token + "&user=" + User + "&"));
            Assert.That(Handler.Addresses.Single()!.AbsoluteUri, Is.EqualTo("https://api.pushover.net/1/messages.json"), "no credential in the address");
            Assert.That(Directory.GetFiles(Folder).Select(Path.GetFileName), Is.EqualTo(new[] { "Pushover.yaml" }), "nothing written");
        }

        // each way a send can fail, in the shared test's own fixed words, never with a credential or an answer's text
        [Test]
        public void AFailedTest_IsSaidByItsKind()
        {
            Write(Pushover, Stored());
            var Handler = new Answering();
            PushoverPublisher.CreateHandler = () => Handler;
            PushoverSettingsViewModel F = Form();
            string Said(Func<CancellationToken, HttpResponseMessage> Answer, CancellationToken Cancel = default)
            {
                Handler.Answer = Answer;
                TestNotificationResult Result = SendFrom(F, Cancel);
                Assert.That((Result.Sent, Result.Severity, F.Test.ResultIsError), Is.EqualTo((false, "Error", true)));
                Assert.That(Result.Text, Does.Not.Contain("cnry"));
                return Result.Text;
            }
            HttpResponseMessage Status(int Code) => new HttpResponseMessage((HttpStatusCode)Code) { Content = new StringContent("{\"status\":0,\"errors\":[\"cnry\"]}") };
            string Rejected = Said(C => Status(400)), Limited = Said(C => Status(429)), Down = Said(C => Status(500));
            string NoConnection = Said(C => throw new HttpRequestException(HttpRequestError.ConnectionError, "cnry"));
            string TimedOut = Said(C => throw new OperationCanceledException("cnry"));
            using var Stopped = new CancellationTokenSource();
            Stopped.Cancel();
            string Cancelled = Said(C => throw new OperationCanceledException("cnry", Stopped.Token), Stopped.Token);
            Assert.That(Rejected, Does.Contain("Pushover refused the application token, the user key or the message (HTTP 400)."));
            Assert.That(new[] { Rejected, Limited, Down, NoConnection, TimedOut, Cancelled }.Distinct().Count(), Is.EqualTo(6), "six kinds, six sentences");
            TestContext.Out.WriteLine(string.Join("\n", Rejected, Limited, Down, NoConnection, TimedOut, Cancelled));

            // what can't be sent at all: a source that fails is never replaced by the next one
            Environment_["CAMPERTRON_PUSHOVER_TOKEN"] = "";
            Handler.Bodies.Clear();
            Assert.That(SendFrom(F).Text, Does.StartWith("Error: the test notification can't be sent: the Pushover application token can't be used"));
            Assert.That(Handler.Bodies, Is.Empty, "no request, and the plain-text token is no fallback");
        }

        // ---- the words every interface shares ----

        [Test]
        public void TheSourcesAndTheVariables_AreSaidInOrder_NeverAValue()
        {
            Environment_["CAMPERTRON_PUSHOVER_USER"] = User;
            PushoverSettingsViewModel F = Form();
            string[] Lines = F.Sources.Split('\n');
            Assert.That(Lines[1], Does.StartWith("1. Its file, recommended"));
            Assert.That(Lines[2], Does.StartWith("2. Its environment variable, CAMPERTRON_PUSHOVER_TOKEN or CAMPERTRON_PUSHOVER_USER"));
            Assert.That(Lines[3], Is.EqualTo("3. The plain text stored in Pushover.yaml."));
            Assert.That(Lines[0], Does.Contain("never falls back to the next one"));
            Assert.That(PushoverCredentials.All.Select(C => SecretVariableWording.Line(SecretVariableWording.PushoverLabel(C, SecretVariableWording.Console), PushoverCredentials.VariableIsSet(C))),
                Is.EqualTo(new[] { "CAMPERTRON_PUSHOVER_TOKEN set where this console runs: No", "CAMPERTRON_PUSHOVER_USER set where this console runs: Yes" }));
            Assert.That(SecretVariableWording.PushoverNote(PushoverCredential.UserKey),
                Is.EqualTo("Only whether it is set is shown, never its value. The monitoring uses it when no user key file is set, before the plain-text user key."));
            Assert.That(Texts(F).Any(T => T.Contains("Campertron brings none of its own", StringComparison.Ordinal)), Is.True, "each user registers their own application (D202)");
            NowhereIn(F, User);
        }

        [Test]
        public void EverythingOfTheForm_HasALabelAHintAndAKeyOfTheFile()
        {
            PushoverSettingsViewModel F = Form();
            Assert.That(F.FieldList.Select(S => S.Key), Is.EqualTo(new[] { "enabled", "appTokenFile", "appToken", "userKeyFile", "userKey" }));
            Assert.That(F.FieldList.Select(S => S.Key), Is.EquivalentTo(F.Session.Keys));
            Assert.That(F.FieldList.OfType<TextSettingField>().Where(S => S.IsSecret).Select(S => S.Key), Is.EqualTo(new[] { "appToken", "userKey" }));
            Assert.That(F.FieldList.Where(S => S.Hint.Length < 20 || S.Label.Count(C => C == '_') != 1).Select(S => S.Key), Is.Empty);
            string[] AccessKeys = F.FieldList.Select(S => S.Label.Substring(S.Label.IndexOf('_') + 1, 1).ToUpperInvariant()).ToArray();
            Assert.That(AccessKeys, Is.Unique);
        }
    }
}
