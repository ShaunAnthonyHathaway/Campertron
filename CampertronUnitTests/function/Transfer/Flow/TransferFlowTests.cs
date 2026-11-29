using System.Reflection;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using CampertronLibrary.function.Transfer.Files;
using CampertronLibrary.function.Transfer.Flow;
using CampertronUnitTests.function.Transfer;

namespace CampertronUnitTests.function.Transfer.Flow
{
    // The transfer core's shared steps for the adapters (v0.4.0's phase 17, D136): the export's choices and the import's
    // selection (one model for every application), a package's file at a typed path (the only place a package's bytes reach a
    // disk: create-only or a confirmed replacement, never into the settings folder, a verified owner-only temporary file renamed
    // into place, a bounded read judged by its length first), the export to a file verified by the shared reader, and what they
    // may reach (their IL). Each test has its own temporary folders; nothing reaches the network or a real settings folder.
    // In a folder of its own, as the steps are a namespace of their own. Since D137 the Windows CI job runs them natively too (its
    // list names this class, and its summary finds every transfer test class of the sources recursively, so a class in a
    // sub-folder is required there): the paths, names that differ in case only, a replacement and a file held open are each
    // checked as the platform's file system behaves.
    public class TransferFlowTests : TransferTestBase
    {
        private string Root = string.Empty;
        private string Settings => Path.Join(Root, "settings");
        private string Outside => Path.Join(Root, "outside");
        private Action<string> OriginalStep = null!;
        private Func<string, string?> OriginalSmtpEnvironment = null!;
        private Func<string, string?> OriginalNtfyEnvironment = null!;

        [SetUp]
        public void Folders()
        {
            Root = Path.Join(Path.GetTempPath(), "CampertronTransferFlowTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Settings);
            Directory.CreateDirectory(Outside);
            OriginalStep = TransferPackageFile.Step;
            OriginalSmtpEnvironment = SmtpPassword.GetEnvironment;
            OriginalNtfyEnvironment = NtfyToken.GetEnvironment;
            SmtpPassword.GetEnvironment = Name => null;
            NtfyToken.GetEnvironment = Name => null;
        }

        [TearDown]
        public void Remove()
        {
            TransferPackageFile.Step = OriginalStep;
            SmtpPassword.GetEnvironment = OriginalSmtpEnvironment;
            NtfyToken.GetEnvironment = OriginalNtfyEnvironment;
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, true);
            }
        }

        private void Sender()
        {
            File.WriteAllText(Path.Join(Settings, "General.yaml"), "outputTo: Console\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: '2026-10-01T08:00:00.0000000Z'\nautoRefresh: false\n");
            File.WriteAllText(Path.Join(Settings, "Email.yaml"), "smtpServer: mail.example.com\nsmtpPort: 587\nsmtpPassword: " + SmtpCanary + "\n");
            File.WriteAllText(Path.Join(Settings, "Ntfy.yaml"), "enabled: true\nserver: https://ntfy.example.com\ntopic: " + TopicCanary + "\n");
            File.WriteAllText(Path.Join(Settings, "Trip.yaml"), "displayName: Trip\ncampgroundID: '232447'\n");
            File.WriteAllText(Path.Join(Settings, "Zion.yaml"), "displayName: Zion\ncampgroundID: '1'\n");
        }

        private Dictionary<string, string> Snapshot(string Folder) => Directory.GetFileSystemEntries(Folder, "*", SearchOption.AllDirectories)
            .ToDictionary(P => Path.GetRelativePath(Folder, P), P => File.Exists(P) ? System.Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(P))) : "folder");

        // ---- the export's choices ----

        [Test]
        public void TheExportsChoices_AreEveryFileAndSearchTheFolderOffers_AndNoSecret_AtFirst()
        {
            Sender();
            var Choices = new TransferExportChoices(TransferExport.Offer(Settings));

            Assert.That(Choices.Files, Is.EqualTo(new[] { TransferEntryKind.General, TransferEntryKind.Email, TransferEntryKind.Ntfy }));
            Assert.That(Choices.Searches, Is.EqualTo(new[] { "Trip.yaml", "Zion.yaml" }));
            Assert.That(Choices.Files.All(Choices.IsChosen) && Choices.Searches.All(Choices.IsChosen), Is.True, "every file and search at first");
            Assert.That(TransferExportChoices.Secrets.Any(Choices.IsChosen), Is.False, "every secret left out at first");
            TransferExportSelection Selection = Choices.Selection();
            Assert.That(Selection.General && Selection.Email && Selection.Ntfy && !Selection.Secrets.Any(), Is.True);
            Assert.That(Choices.Problem, Is.Null);
            Assert.That(Choices.Encrypted, Is.False);
        }

        [Test]
        public void ASecret_IsChosenOnlyByItsOwnChoice_OnlyWhileItHasNoNote_AndLeavesWithItsFile()
        {
            Sender();
            var Choices = new TransferExportChoices(TransferExport.Offer(Settings));

            Assert.That(Choices.SecretNote(TransferSecretKind.NtfyToken)?.Problem, Is.EqualTo(TransferProblem.ExportSecretNotConfigured), "no token file: disabled with its note");
            Assert.That(Choices.Choose(TransferSecretKind.NtfyToken, true)?.Problem, Is.EqualTo(TransferProblem.ExportSecretNotConfigured));
            Assert.That(Choices.IsChosen(TransferSecretKind.NtfyToken), Is.False);
            Assert.That(Choices.Choose(TransferSecretKind.SmtpPassword, true), Is.Null);
            Assert.That(Choices.IsChosen(TransferSecretKind.SmtpPassword) && !Choices.IsChosen(TransferSecretKind.NtfyTopic), Is.True, "one choice chooses one secret");
            Assert.That(Choices.Encrypted, Is.True);
            Choices.Choose(TransferEntryKind.Email, false);
            Assert.That(Choices.IsChosen(TransferSecretKind.SmtpPassword), Is.False, "leaving Email.yaml out leaves its password out");
            Assert.That(Choices.SecretNote(TransferSecretKind.SmtpPassword)?.Problem, Is.EqualTo(TransferProblem.ExportSecretWithoutFile));
            Assert.That(Choices.Choose(TransferSecretKind.SmtpPassword, true)?.Problem, Is.EqualTo(TransferProblem.ExportSecretWithoutFile));
            Assert.That(Choices.Choose(TransferSecretKind.NtfyTopic, true), Is.Null, "the topic is a secret of its own");
            Assert.That(Choices.Selection().Secrets, Is.EqualTo(new[] { TransferSecretKind.NtfyTopic }));
        }

        [Test]
        public void AnEnvironmentOnlySecret_IsNotAvailable_AndItsValueIsNeverRead()
        {
            Sender();
            File.WriteAllText(Path.Join(Settings, "Email.yaml"), "smtpServer: mail.example.com\nsmtpPort: 587\n");
            const string Value = "CANARY-environment-17b2";
            SmtpPassword.GetEnvironment = Name => Name == SmtpPassword.EnvironmentVariable ? Value : null;
            var Choices = new TransferExportChoices(TransferExport.Offer(Settings));

            TransferFailure? Note = Choices.SecretNote(TransferSecretKind.SmtpPassword);
            Assert.That(Note?.Problem, Is.EqualTo(TransferProblem.ExportSecretFromEnvironment));
            Assert.That(Note!.Message, Does.Not.Contain(Value));
            Assert.That(Choices.Choose(TransferSecretKind.SmtpPassword, true), Is.Not.Null);
            Assert.That(Choices.Selection().SmtpPassword, Is.False);
        }

        [Test]
        public void NothingChosen_IsTheCoresOwnRefusal()
        {
            Sender();
            var Choices = new TransferExportChoices(TransferExport.Offer(Settings));
            foreach (TransferEntryKind File_ in Choices.Files)
            {
                Choices.Choose(File_, false);
            }
            Choices.ChooseAllSearches(false);

            Assert.That(Choices.FilesChosenCount, Is.Zero);
            Assert.That(Choices.Problem!.Message, Is.EqualTo(TransferWording.Export(TransferProblem.ExportNothingChosen).Message));
        }

        [Test]
        public void ASearchWhoseNameIsRefused_IsNotOffered_AndAnUnknownNameCantBeChosen()
        {
            Sender();
            File.WriteAllText(Path.Join(Settings, "bad!name.yaml"), "displayName: x\n");
            var Choices = new TransferExportChoices(TransferExport.Offer(Settings));

            Assert.That(Choices.SearchesNotOffered, Is.EqualTo(new[] { "bad!name.yaml" }));
            Assert.That(Choices.Searches, Does.Not.Contain("bad!name.yaml"));
            Choices.Choose("bad!name.yaml", true);
            Choices.Choose("Web.yaml", true);
            Assert.That(Choices.Selection().Searches, Is.EqualTo(new[] { "Trip.yaml", "Zion.yaml" }));
        }

        // ---- the import's selection ----

        [Test]
        public void TheImportsSelection_IsEveryEntryAndSecret_AtFirst_AndASecretGoesOnlyWithItsFile()
        {
            TransferPackage Package_ = Package(General(), Email(), Ntfy(), Search("Trip.yaml"), SmtpSecret(), TokenSecret(), TopicSecret());
            var Selection = new TransferImportSelection(Package_);

            Assert.That(Selection.Files, Is.EqualTo(new[] { TransferEntryKind.General, TransferEntryKind.Email, TransferEntryKind.Ntfy }));
            Assert.That(Selection.Searches, Is.EqualTo(new[] { "Trip.yaml" }));
            Assert.That(Selection.Secrets, Is.EqualTo(new[] { TransferSecretKind.SmtpPassword, TransferSecretKind.NtfyToken, TransferSecretKind.NtfyTopic }));
            Assert.That(Selection.Secrets.All(Selection.IsChosen), Is.True, "D134: every carried secret at first");
            Assert.That(Selection.Choices().LeftOut, Is.Empty);
            Assert.That(Selection.Choices().SecretsLeftOut, Is.Empty);

            Selection.Choose(TransferEntryKind.Ntfy, false);
            Assert.That(Selection.IsChosen(TransferSecretKind.NtfyToken) || Selection.IsChosen(TransferSecretKind.NtfyTopic), Is.False, "Ntfy.yaml's secrets go with it");
            Assert.That(Selection.Choose(TransferSecretKind.NtfyTopic, true), Is.EqualTo(TransferFlowWording.ImportSecretNeedsItsFile(TransferSecretKind.NtfyTopic)));
            Assert.That(Selection.IsChosen(TransferSecretKind.NtfyTopic), Is.False);
            Assert.That(Selection.Choices().LeftOut, Is.EqualTo(new[] { "Ntfy.yaml" }));
            Assert.That(Selection.Choices().SecretsLeftOut, Is.EquivalentTo(new[] { TransferSecretKind.NtfyToken, TransferSecretKind.NtfyTopic }));
            Selection.Choose(TransferEntryKind.Ntfy, true);
            Assert.That(Selection.Choose(TransferSecretKind.NtfyTopic, true), Is.Null);
            Assert.That(Selection.IsChosen(TransferSecretKind.NtfyTopic) && !Selection.IsChosen(TransferSecretKind.NtfyToken), Is.True, "a secret comes back only by its own choice");

            Selection.Choose(TransferSecretKind.SmtpPassword, false);
            Selection.Choose("Trip.yaml", false);
            Selection.Choose("Absent.yaml", false);
            Assert.That(Selection.Choices().LeftOut, Is.EqualTo(new[] { "Trip.yaml" }), "only the package's names: nothing else is ever named, so nothing is deleted");
            Assert.That(Selection.Choices().SecretsLeftOut, Does.Contain(TransferSecretKind.SmtpPassword));
            Assert.That(Selection.ToString(), Does.Not.Contain("CANARY"));
        }

        // ---- a package's file: its path ----

        [TestCase("")]
        [TestCase("   ")]
        public void AnEmptyPath_IsAskedForAgain(string Typed)
        {
            Assert.That(TransferPackageFile.CheckDestination(Typed, Settings, out _, out _)?.Problem, Is.EqualTo(TransferFileProblem.PathEmpty));
            Assert.That(TransferPackageFile.CheckSource(Typed, out _)?.Problem, Is.EqualTo(TransferFileProblem.PathEmpty));
        }

        [Test]
        public void APathWithAControlCharacter_IsRefused_AndNeverShown()
        {
            string Typed = Path.Join(Outside, "pack\u001b[2Jage");
            TransferFileFailure? Failure = TransferPackageFile.CheckDestination(Typed, Settings, out _, out _);
            Assert.That(Failure?.Problem, Is.EqualTo(TransferFileProblem.PathInvalid));
            Assert.That(Failure!.Message, Does.Not.Contain(Outside));
            Assert.That(Failure.Message.Contains('\u001b'), Is.False, "an ordinal check");
            Assert.That(TransferPackageFile.CheckSource(Typed, out _)?.Problem, Is.EqualTo(TransferFileProblem.PathInvalid));
        }

        [Test]
        public void ADestination_InTheSettingsFolder_BelowIt_OrThroughALinkToIt_IsRefused()
        {
            Directory.CreateDirectory(Path.Join(Settings, "inside"));
            Assert.That(TransferPackageFile.CheckDestination(Path.Join(Settings, "package"), Settings, out _, out _)?.Problem, Is.EqualTo(TransferFileProblem.InSettingsFolder));
            Assert.That(TransferPackageFile.CheckDestination(Path.Join(Settings, "inside", "package"), Settings, out _, out _)?.Problem, Is.EqualTo(TransferFileProblem.InSettingsFolder));
            Assert.That(TransferPackageFile.CheckDestination(Path.Join(Settings, "..", "settings", "package"), Settings, out _, out _)?.Problem, Is.EqualTo(TransferFileProblem.InSettingsFolder));
            string Link = Path.Join(Outside, "link");
            try
            {
                Directory.CreateSymbolicLink(Link, Settings);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Assert.Ignore("this computer can't make a symbolic link here");
            }
            Assert.That(TransferPackageFile.CheckDestination(Path.Join(Link, "package"), Settings, out _, out _)?.Problem, Is.EqualTo(TransferFileProblem.InSettingsFolder), "a link to it is the same folder");
            Assert.That(TransferPackageFile.CheckDestination(Path.Join(Link, "inside", "package"), Settings, out _, out _)?.Problem, Is.EqualTo(TransferFileProblem.InSettingsFolder));
            Assert.That(TransferPackageFile.CheckDestination(Path.Join(Outside, "package"), Settings, out string Full, out bool Exists), Is.Null);
            Assert.That(Full, Is.EqualTo(Path.Join(Outside, "package")));
            Assert.That(Exists, Is.False);
        }

        [Test]
        public void ADestination_ThatNamesAFolder_IsInAMissingFolder_OrIsALink_IsRefused()
        {
            Assert.That(TransferPackageFile.CheckDestination(Outside, Settings, out _, out _)?.Problem, Is.EqualTo(TransferFileProblem.NamesAFolder));
            Assert.That(TransferPackageFile.CheckDestination(Outside + Path.DirectorySeparatorChar, Settings, out _, out _)?.Problem, Is.EqualTo(TransferFileProblem.NamesAFolder));
            Assert.That(TransferPackageFile.CheckDestination(Path.Join(Outside, "missing", "package"), Settings, out _, out _)?.Problem, Is.EqualTo(TransferFileProblem.FolderMissing));
            Assert.That(Directory.Exists(Path.Join(Outside, "missing")), Is.False, "no folder is created");
            string Target = Path.Join(Outside, "target");
            File.WriteAllText(Target, "the user's");
            string Link = Path.Join(Outside, "link");
            try
            {
                File.CreateSymbolicLink(Link, Target);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Assert.Ignore("this computer can't make a symbolic link here");
            }
            Assert.That(TransferPackageFile.CheckDestination(Link, Settings, out _, out _)?.Problem, Is.EqualTo(TransferFileProblem.NotARegularFile));
            Assert.That(TransferPackageFile.CheckDestination(Target, Settings, out _, out bool Exists), Is.Null);
            Assert.That(Exists, Is.True, "an existing file is said, so the caller asks before it is replaced");
        }

        [Test]
        public void ARelativePath_IsTheCurrentFolders_AndNoTildeIsExpanded()
        {
            string Before = Environment.CurrentDirectory;
            try
            {
                Environment.CurrentDirectory = Outside;
                Assert.That(TransferPackageFile.CheckDestination("package", Settings, out string Full, out _), Is.Null);
                Assert.That(Full, Is.EqualTo(Path.Join(Outside, "package")));
                Assert.That(TransferPackageFile.CheckDestination("~/package", Settings, out _, out _)?.Problem, Is.EqualTo(TransferFileProblem.FolderMissing), "~ is a folder's name here, never the home folder");
            }
            finally
            {
                Environment.CurrentDirectory = Before;
            }
        }

        // ---- a package's file: writing ----

        private static byte[] Utf8(string Text) => Encoding.UTF8.GetBytes(Text);

        [Test]
        public void AWrite_CreatesTheFile_OwnerOnly_ThroughATemporaryFileThatIsVerifiedFirst_AndLeavesNothingElse()
        {
            string Target = Path.Join(Outside, "package");
            var Seen = new List<string>();
            TransferPackageFile.Step = Name => Seen.Add(Name);
            byte[]? Verified = null;

            Assert.That(TransferPackageFile.Write(Target, Utf8("the package"), false, Settings, B => { Verified = B; Assert.That(File.Exists(Target), Is.False, "verified before it takes the name"); return true; }), Is.Null);
            Assert.That(File.ReadAllText(Target), Is.EqualTo("the package"));
            Assert.That(Verified, Is.EqualTo(Utf8("the package")), "Verify saw the bytes read back");
            Assert.That(Seen, Is.EqualTo(new[] { "create", "write", "verify", "move", "read-back" }));
            Assert.That(Directory.GetFileSystemEntries(Outside).Select(Path.GetFileName), Is.EqualTo(new[] { "package" }), "no temporary file is left");
            if (!OperatingSystem.IsWindows())
            {
                Assert.That(File.GetUnixFileMode(Target), Is.EqualTo(UnixFileMode.UserRead | UnixFileMode.UserWrite));
            }
            Assert.That(Snapshot(Settings), Is.Empty, "nothing in the settings folder");
        }

        [Test]
        public void AnExistingFile_IsReplacedOnlyWhenConfirmed()
        {
            string Target = Path.Join(Outside, "package");
            File.WriteAllText(Target, "the user's own file");

            Assert.That(TransferPackageFile.Write(Target, Utf8("new"), false, Settings, B => true)?.Problem, Is.EqualTo(TransferFileProblem.Exists));
            Assert.That(File.ReadAllText(Target), Is.EqualTo("the user's own file"));
            Assert.That(TransferPackageFile.Write(Target, Utf8("new"), true, Settings, B => true), Is.Null);
            Assert.That(File.ReadAllText(Target), Is.EqualTo("new"));
            Assert.That(Directory.GetFileSystemEntries(Outside).Select(Path.GetFileName), Is.EqualTo(new[] { "package" }));
        }

        [Test]
        public void ANameTakenAfterTheCheck_IsNeverWrittenOver()
        {
            string Target = Path.Join(Outside, "package");
            TransferPackageFile.Step = Name =>
            {
                if (Name == "move")
                {
                    File.WriteAllText(Target, "appeared");
                }
            };

            Assert.That(TransferPackageFile.Write(Target, Utf8("new"), false, Settings, B => true)?.Problem, Is.EqualTo(TransferFileProblem.Exists));
            Assert.That(File.ReadAllText(Target), Is.EqualTo("appeared"));
            Assert.That(Directory.GetFileSystemEntries(Outside).Select(Path.GetFileName), Is.EqualTo(new[] { "package" }), "the temporary file was removed");
        }

        [TestCase("create")]
        [TestCase("write")]
        [TestCase("verify")]
        [TestCase("move")]
        public void AFailure_BeforeTheFileTakesItsName_LeavesTheNameAsItWas_AndNoTemporaryFile(string At)
        {
            string Target = Path.Join(Outside, "package");
            File.WriteAllText(Target, "the user's own file");
            TransferPackageFile.Step = Name =>
            {
                if (Name == At)
                {
                    throw new IOException("injected " + Path.Join(Outside, "secret-path"));
                }
            };

            TransferFileFailure? Failure = TransferPackageFile.Write(Target, Utf8("new"), true, Settings, B => true);
            Assert.That(Failure?.Problem, Is.EqualTo(TransferFileProblem.NotWritten));
            Assert.That(Failure!.Message, Does.Not.Contain("injected").And.Not.Contain(Outside), "the fixed sentence, never the system's message");
            Assert.That(File.ReadAllText(Target), Is.EqualTo("the user's own file"));
            Assert.That(Directory.GetFileSystemEntries(Outside).Select(Path.GetFileName), Is.EqualTo(new[] { "package" }));
        }

        // ---- a package's file: each platform's file system (D137; run natively by the Windows CI job) ----

        // names that differ in case only: one folder where the file system ignores case (Windows, and macOS by default), so it
        // is the settings folder and refused; another folder on Linux, which does not exist here
        [Test]
        public void ADestination_InTheSettingsFolderSpelledInAnotherCase_IsTheSettingsFolder_WhereNamesIgnoreCase()
        {
            string Other = Path.Join(Root, "SETTINGS", "package");
            TransferFileFailure? Failure = TransferPackageFile.CheckDestination(Other, Settings, out _, out _);
            if (OperatingSystem.IsWindows() || OperatingSystem.IsMacOS())
            {
                Assert.That(Failure?.Problem, Is.EqualTo(TransferFileProblem.InSettingsFolder));
                Assert.That(TransferPackageFile.Write(Other, Utf8("new"), true, Settings, B => true)?.Problem, Is.EqualTo(TransferFileProblem.InSettingsFolder));
                Assert.That(Directory.GetFileSystemEntries(Settings), Is.Empty);
            }
            else
            {
                Assert.That(Failure?.Problem, Is.EqualTo(TransferFileProblem.FolderMissing), "another folder, which does not exist here");
            }
        }

        // an existing file named in another case: the same file where names ignore case, so it is replaced only when confirmed
        // and one file remains; another file on Linux, created beside it
        [Test]
        public void AnExistingFile_NamedInAnotherCase_IsTheSameFile_WhereNamesIgnoreCase()
        {
            string Target = Path.Join(Outside, "package");
            File.WriteAllText(Target, "the user's own file");
            string Upper = Path.Join(Outside, "PACKAGE");

            Assert.That(TransferPackageFile.CheckDestination(Upper, Settings, out _, out bool Exists), Is.Null);
            if (OperatingSystem.IsWindows() || OperatingSystem.IsMacOS())
            {
                Assert.That(Exists, Is.True, "an existing file is said, so the caller asks before it is replaced");
                Assert.That(TransferPackageFile.Write(Upper, Utf8("new"), false, Settings, B => true)?.Problem, Is.EqualTo(TransferFileProblem.Exists));
                Assert.That(File.ReadAllText(Target), Is.EqualTo("the user's own file"));
                Assert.That(TransferPackageFile.Write(Upper, Utf8("new"), true, Settings, B => true), Is.Null);
                Assert.That(Directory.GetFileSystemEntries(Outside), Has.Length.EqualTo(1), "one file, replaced; no temporary file left");
                Assert.That(File.ReadAllText(Target), Is.EqualTo("new"));
            }
            else
            {
                Assert.That(Exists, Is.False, "another file");
                Assert.That(TransferPackageFile.Write(Upper, Utf8("new"), false, Settings, B => true), Is.Null);
                Assert.That(Directory.GetFileSystemEntries(Outside).Select(Path.GetFileName), Is.EquivalentTo(new[] { "package", "PACKAGE" }));
                Assert.That(File.ReadAllText(Target), Is.EqualTo("the user's own file"));
            }
        }

        // a confirmed replacement of a file another program holds open: Windows refuses the rename, so the name keeps the user's
        // file, the fixed sentence says nothing was written and no temporary file is left; Linux and macOS rename over it (the
        // other program keeps reading the old file)
        [Test]
        public void AReplacement_OfAFileAnotherProgramHoldsOpen_LeavesItAsItWas_WhereTheSystemRefusesIt()
        {
            string Target = Path.Join(Outside, "package");
            File.WriteAllText(Target, "the user's own file");
            TransferFileFailure? Failure;
            using (var Held = new FileStream(Target, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                Failure = TransferPackageFile.Write(Target, Utf8("new"), true, Settings, B => true);
            }
            Assert.That(Directory.GetFileSystemEntries(Outside).Select(Path.GetFileName), Is.EqualTo(new[] { "package" }), "no temporary file is left");
            if (OperatingSystem.IsWindows())
            {
                Assert.That(Failure?.Problem, Is.EqualTo(TransferFileProblem.NotWritten));
                Assert.That(Failure!.Message, Is.EqualTo(TransferFileWording.Failure(TransferFileProblem.NotWritten).Message), "the fixed sentence, never the system's");
                Assert.That(File.ReadAllText(Target), Is.EqualTo("the user's own file"));
            }
            else
            {
                Assert.That(Failure, Is.Null);
                Assert.That(File.ReadAllText(Target), Is.EqualTo("new"));
            }
        }

        // the package's own protection, as the design gives it on each platform: no Unix mode is assumed on Windows, where the
        // file has its folder's own rules (none of its own, inheritance kept), also when it replaced a file; 0600 on Linux and
        // macOS, also over a file that others could read
        [Test]
        public void APackagesFile_HasThePlatformsProtection_TheFoldersRulesOnWindows_OwnerOnlyElsewhere()
        {
            string Target = Path.Join(Outside, "package");
            File.WriteAllText(Target, "the user's own file");
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(Target, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
            }

            Assert.That(TransferPackageFile.Write(Target, Utf8("new"), true, Settings, B => true), Is.Null);
            Assert.That(TransferPackageFile.Write(Path.Join(Outside, "another"), Utf8("new"), false, Settings, B => true), Is.Null);
            foreach (string Written in new[] { Target, Path.Join(Outside, "another") })
            {
                if (OperatingSystem.IsWindows())
                {
                    FileSecurity Security = new FileInfo(Written).GetAccessControl(AccessControlSections.Access);
                    Assert.That(Security.AreAccessRulesProtected, Is.False, Written + ": never protected");
                    Assert.That(Security.GetAccessRules(true, false, typeof(SecurityIdentifier)).Count, Is.EqualTo(0), Written + ": no rule of its own");
                    Assert.That(Security.GetAccessRules(false, true, typeof(SecurityIdentifier)).Count, Is.GreaterThan(0), Written + ": the folder's rules");
                }
                else
                {
                    Assert.That(File.GetUnixFileMode(Written), Is.EqualTo(UnixFileMode.UserRead | UnixFileMode.UserWrite), Written);
                }
            }
        }

        [Test]
        public void BytesTheVerificationRefuses_NeverTakeTheName()
        {
            string Target = Path.Join(Outside, "package");

            Assert.That(TransferPackageFile.Write(Target, Utf8("new"), false, Settings, B => false)?.Problem, Is.EqualTo(TransferFileProblem.NotVerified));
            Assert.That(Directory.GetFileSystemEntries(Outside), Is.Empty);
        }

        [Test]
        public void AWrite_IntoTheSettingsFolder_IsRefusedEvenWhenTheCallerSkippedTheCheck()
        {
            Assert.That(TransferPackageFile.Write(Path.Join(Settings, "package"), Utf8("new"), true, Settings, B => true)?.Problem, Is.EqualTo(TransferFileProblem.InSettingsFolder));
            Assert.That(Directory.GetFileSystemEntries(Settings), Is.Empty);
        }

        // ---- a package's file: reading ----

        [Test]
        public void ARead_IsJudgedByItsLengthBeforeItIsOpened()
        {
            string Empty = Path.Join(Outside, "empty");
            File.WriteAllBytes(Empty, Array.Empty<byte>());
            string Large = Path.Join(Outside, "large");
            using (var Stream = File.Create(Large))
            {
                Stream.SetLength(TransferFormat.MaxPackageBytes + 1);
            }
            Assert.That(TransferPackageFile.Read(Empty, out TransferFileFailure? NotPackage), Is.Null);
            Assert.That(NotPackage!.Message, Is.EqualTo(TransferWording.Package(TransferProblem.NotAPackage).Message));
            Assert.That(TransferPackageFile.Read(Large, out TransferFileFailure? TooLarge), Is.Null);
            Assert.That(TooLarge!.Message, Is.EqualTo(TransferWording.Package(TransferProblem.TooLarge).Message));
            Assert.That(TransferPackageFile.Read(Outside, out TransferFileFailure? Folder)?.Length, Is.Null);
            Assert.That(Folder!.Problem, Is.EqualTo(TransferFileProblem.NamesAFolder));
            Assert.That(TransferPackageFile.Read(Path.Join(Outside, "none"), out TransferFileFailure? Missing), Is.Null);
            Assert.That(Missing!.Problem, Is.EqualTo(TransferFileProblem.Missing));
            File.WriteAllText(Path.Join(Outside, "package"), "{}");
            Assert.That(TransferPackageFile.Read(Path.Join(Outside, "package"), out _), Is.EqualTo(Utf8("{}")));
        }

        // ---- the export to a file ----

        [Test]
        public void AnExportToAFile_IsTheCoresPackage_VerifiedByTheSharedReader_AndWritesNothingInTheSettingsFolder()
        {
            Sender();
            Dictionary<string, string> Before = Snapshot(Settings);
            var Choices = new TransferExportChoices(TransferExport.Offer(Settings));
            string Target = Path.Join(Outside, "plain");

            TransferExportOutcome Plain_ = TransferExportFlow.Export(Settings, Choices.Selection(), null, Target, false, ExportedBy);
            Assert.That(Plain_.Written, Is.True, Plain_.Message);
            Assert.That(Plain_.Message, Is.EqualTo("The settings package was written and read back: it holds 5 settings and search files, not encrypted."));
            TransferPackage Read_ = Read(File.ReadAllBytes(Target)).Package!;
            Assert.That(Read_.Entries.Select(E => E.Name), Is.EqualTo(new[] { "General.yaml", "Email.yaml", "Ntfy.yaml", "Trip.yaml", "Zion.yaml" }));
            AssertNoCanary("a default export", File.ReadAllBytes(Target), SmtpCanary, TopicCanary);

            Choices.Choose(TransferSecretKind.SmtpPassword, true);
            Choices.Choose(TransferSecretKind.NtfyTopic, true);
            string Locked = Path.Join(Outside, "encrypted");
            TransferExportOutcome Encrypted_ = TransferExportFlow.Export(Settings, Choices.Selection(), PassphraseCanary, Locked, false, ExportedBy);
            Assert.That(Encrypted_.Written, Is.True, Encrypted_.Message);
            Assert.That(Encrypted_.Message, Is.EqualTo("The settings package was written and read back: it holds 5 settings and search files and 2 secrets, encrypted with your passphrase."));
            AssertNoCanary("an encrypted package", File.ReadAllBytes(Locked));
            TransferPackage Unlocked = Read(File.ReadAllBytes(Locked), PassphraseCanary).Package!;
            Assert.That(Unlocked.Entries.Single(E => E.Kind == TransferEntryKind.SecretSmtpPassword).Text, Is.EqualTo(SmtpCanary));
            Assert.That(Derivations, Is.EqualTo(3), "one derivation to make it, one to verify it before it took its name, one here");
            Assert.That(Snapshot(Settings), Is.EqualTo(Before), "nothing in the settings folder was written");
        }

        [Test]
        public void APackage_IsReadByItsContent_WhateverItsFilesNameOrExtension_AndTheSuggestedNameIsOnlyASuggestion()
        {
            // D139: the suggested name is the shared file step's, a suggestion only; a package of any name or extension is read by
            // the same rules, and the name never makes a file a package
            Assert.That(TransferPackageFile.SuggestedFileName, Is.EqualTo("Campertron settings.json"));
            FieldInfo Field = typeof(TransferPackageFile).GetField(nameof(TransferPackageFile.SuggestedFileName), BindingFlags.Static | BindingFlags.NonPublic)!;
            Assert.That((Field.IsInitOnly, Field.IsLiteral), Is.EqualTo((true, false)), "a field, never a constant an adapter's code would hold a copy of");
            Sender();
            var Choices = new TransferExportChoices(TransferExport.Offer(Settings));
            string Suggested = Path.Join(Outside, TransferPackageFile.SuggestedFileName);
            Assert.That(TransferExportFlow.Export(Settings, Choices.Selection(), null, Suggested, false, ExportedBy).Written, Is.True);
            byte[] Bytes = File.ReadAllBytes(Suggested);
            foreach (string Name in new[] { "another name.bin", "no-extension", "settings.yaml", "Campertron settings.JSON.txt" })
            {
                string Other = Path.Join(Outside, Name);
                File.WriteAllBytes(Other, Bytes);
                byte[]? Again = TransferPackageFile.Read(Other, out TransferFileFailure? Failure);
                Assert.That(Failure, Is.Null, Name);
                Assert.That(Read(Again!).Package!.Entries.Select(E => E.Name), Is.EqualTo(new[] { "General.yaml", "Email.yaml", "Ntfy.yaml", "Trip.yaml", "Zion.yaml" }), Name);
            }
            string NotAPackage = Path.Join(Outside, "not one", TransferPackageFile.SuggestedFileName);
            Directory.CreateDirectory(Path.GetDirectoryName(NotAPackage)!);
            File.WriteAllText(NotAPackage, "outputTo: Console\n");
            Assert.That(Read(TransferPackageFile.Read(NotAPackage, out _)!).Failure!.Message, Is.EqualTo(TransferWording.Package(TransferProblem.NotAPackage).Message),
                "the suggested name makes nothing a package");
        }

        // D139: the package for a download is the same package of the choices, verified by the same check, but kept in memory only
        [Test]
        public void APackageForADownload_IsTheExportsPackage_VerifiedInMemory_AndWritesNothingAnywhere()
        {
            Sender();
            Dictionary<string, string> Before = Snapshot(Root);
            var Choices = new TransferExportChoices(TransferExport.Offer(Settings));
            TransferExportPackage Plain_ = TransferExportFlow.Package(Settings, Choices.Selection(), null, ExportedBy);
            Assert.That(Plain_.Outcome.Written, Is.True, Plain_.Outcome.Message);
            Assert.That(Plain_.Outcome.Message, Is.EqualTo("The settings package was made and read back: it holds 5 settings and search files, not encrypted."));
            Assert.That(Read(Plain_.Bytes!).Package!.Entries.Select(E => E.Name), Is.EqualTo(new[] { "General.yaml", "Email.yaml", "Ntfy.yaml", "Trip.yaml", "Zion.yaml" }));
            AssertNoCanary("a default package", Plain_.Bytes!, SmtpCanary, TopicCanary);
            Choices.Choose(TransferSecretKind.SmtpPassword, true);
            int Was = Derivations;
            TransferExportPackage Locked = TransferExportFlow.Package(Settings, Choices.Selection(), PassphraseCanary, ExportedBy);
            Assert.That(Locked.Outcome.Message, Is.EqualTo("The settings package was made and read back: it holds 5 settings and search files and 1 secret, encrypted with your passphrase."));
            Assert.That(Derivations - Was, Is.EqualTo(2), "one derivation to make it, one to verify it");
            Assert.That(Read(Locked.Bytes!, PassphraseCanary).Package!.Entries.Single(E => E.Kind == TransferEntryKind.SecretSmtpPassword).Text, Is.EqualTo(SmtpCanary));
            AssertNoCanary("an encrypted package", Locked.Bytes!);
            TransferExportPackage Short = TransferExportFlow.Package(Settings, Choices.Selection(), "short", ExportedBy);
            Assert.That((Short.Bytes, Short.Outcome.Written, Short.Outcome.Message), Is.EqualTo(((byte[]?)null, false, TransferWording.Passphrase(TransferProblem.PassphraseTooShort).Message)));
            Assert.That(Snapshot(Root), Is.EqualTo(Before), "nothing written, in the settings folder or anywhere else");
        }

        // D139: the preview by its parts is the core's preview, sentence for sentence and in its order, each under its part
        [Test]
        public void ThePreviewsParts_AreItsLines_InItsOrder_EachUnderItsPart()
        {
            File.WriteAllText(Path.Join(Settings, "General.yaml"), "outputTo: Console\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: '2026-10-01T08:00:00.0000000Z'\nautoRefresh: false\n");
            File.WriteAllText(Path.Join(Settings, "Trip.yaml"), "displayName: Trip\ncampgroundID: '232447'\n");
            TransferPackage Package_ = Package(General("outputTo: Email\nrefreshRidbDataDayInterval: 12\nautoRefresh: false\n"), Ntfy(), Search("Imported.yaml"));
            foreach (TransferImportChoices Choices in new[] { TransferImportChoices.Everything, new TransferImportChoices { LeftOut = new[] { "General.yaml", "Ntfy.yaml", "Imported.yaml" } } })
            {
                TransferPreview Preview = TransferImport.Preview(Settings, Package_, Choices, SearchPlace.Tab);
                IReadOnlyList<TransferPreviewSection> Parts = TransferPreviewParts.Of(Preview);
                Assert.That(Parts.SelectMany(P => P.Lines), Is.EqualTo(Preview.Lines()), "the core's sentences, in its order");
                Assert.That(Parts.All(P => P.Lines.Count > 0), Is.True, "a part without a sentence is left out");
                Assert.That(Parts.Select(P => P.Kind), Is.Ordered, "the parts in the preview's order");
                Assert.That(Parts.Single(P => P.Kind == TransferPreviewPartKind.Package).Lines, Is.EqualTo(new[] { Preview.PackageWords }));
                Assert.That(Parts.Where(P => P.Severity != null).Select(P => (P.Kind, P.Severity)),
                    Is.SubsetOf(new[] { (TransferPreviewPartKind.Warnings, (string?)CampertronLibrary.function.Forms.MessageSeverity.Warning), (TransferPreviewPartKind.Refusals, (string?)CampertronLibrary.function.Forms.MessageSeverity.Error) }));
                Assert.That(Parts.Any(P => P.Kind == TransferPreviewPartKind.Refusals), Is.EqualTo(!Preview.CanApply));
            }
        }

        [Test]
        public void AnExportThatFails_SaysTheCoresSentence_AndWritesNothing()
        {
            Sender();
            var Choices = new TransferExportChoices(TransferExport.Offer(Settings));
            Choices.Choose(TransferSecretKind.SmtpPassword, true);

            TransferExportOutcome Short = TransferExportFlow.Export(Settings, Choices.Selection(), "short", Path.Join(Outside, "p"), false, ExportedBy);
            Assert.That(Short.Written, Is.False);
            Assert.That(Short.Message, Is.EqualTo(TransferWording.Passphrase(TransferProblem.PassphraseTooShort).Message));
            File.Delete(Path.Join(Settings, "Trip.yaml"));
            TransferExportOutcome Gone = TransferExportFlow.Export(Settings, Choices.Selection(), PassphraseCanary, Path.Join(Outside, "p"), false, ExportedBy);
            Assert.That(Gone.Message, Is.EqualTo(TransferWording.ExportFile(TransferProblem.ExportFileMissing, "Trip.yaml").Message), "the saved folder is read again when the package is made");
            Assert.That(Directory.GetFileSystemEntries(Outside), Is.Empty);
        }

        [Test]
        public void TheVerification_RefusesOtherBytes_AnotherPassphrase_AndOtherEntries()
        {
            TransferPackage Package_ = Package(General(), Search("Trip.yaml"), Email(), SmtpSecret());
            byte[] Made = Encrypted(Package_);
            var Expected = new List<(TransferEntryKind, string)> { (TransferEntryKind.General, "General.yaml"), (TransferEntryKind.Email, "Email.yaml"), (TransferEntryKind.Search, "Trip.yaml"), (TransferEntryKind.SecretSmtpPassword, "smtpPassword") };

            Assert.That(TransferExportFlow.Verified(Made, Made, true, PassphraseCanary, Expected), Is.True);
            Assert.That(TransferExportFlow.Verified(Made, Made, true, "another passphrase", Expected), Is.False);
            Assert.That(TransferExportFlow.Verified(Made, Made.Take(Made.Length - 1).ToArray(), true, PassphraseCanary, Expected), Is.False);
            Assert.That(TransferExportFlow.Verified(Made, Made, true, PassphraseCanary, Expected.Take(3).ToList()), Is.False);
            Assert.That(TransferExportFlow.Verified(Made, Made, false, PassphraseCanary, Expected), Is.False);
        }

        // ---- what they reach ----

        private static readonly Assembly Library = typeof(TransferPackage).Assembly;

        private static List<string> Reached(string Namespace) =>
            TransferIl.Members(Library.GetTypes().Where(T => T.Namespace == Namespace)).Select(TransferIl.Name).Distinct().ToList();

        [Test]
        public void ThePackageFile_WritesOnlyAPackagesFile_NeverASettingsSecretBackupOrLockFile()
        {
            List<string> Members = Reached("CampertronLibrary.function.Transfer.Files");
            foreach (string Never in new[]
            {
                "CampertronLibrary.function.Base.ConfigFileReplace", "CampertronLibrary.function.Base.ConfigEditSession", "CampertronLibrary.function.Base.YamlDocument",
                "CampertronLibrary.function.Base.SecretFile", "CampertronLibrary.function.Transfer.Apply.", "CampertronLibrary.function.Transfer.TransferCrypto",
                "CampertronLibrary.function.Transfer.TransferPackageWriter", "System.Environment::", "System.Console::", "System.IO.Compression.", "System.IO.Directory::Create",
                "System.IO.Directory::Delete", "System.IO.File::Copy", "System.IO.File::Replace", "System.IO.File::Write", "System.IO.File::Append"
            })
            {
                Assert.That(Members.Where(M => M.StartsWith(Never, StringComparison.Ordinal)), Is.Empty, Never);
            }
            Assert.That(Members, Does.Contain("System.IO.File::Move").And.Contain("System.IO.File::Delete").And.Contain("CampertronLibrary.function.Transfer.TransferPackageReader::ReadBounded"),
                "the scan sees what it does: the rename into place, the temporary file's removal, the reader's bounded read");
        }

        [Test]
        public void TheFlow_WritesThroughThePackageFileOnly_AndHoldsNoRuleOfThePackageOrTheApply()
        {
            List<string> Members = Reached("CampertronLibrary.function.Transfer.Flow");
            Assert.That(Members.Where(M => M.StartsWith("System.IO.", StringComparison.Ordinal)), Is.Empty, "no file of its own");
            foreach (string Never in new[]
            {
                "CampertronLibrary.function.Transfer.TransferCrypto", "CampertronLibrary.function.Transfer.TransferPackageWriter", "CampertronLibrary.function.Transfer.TransferPackage::Create",
                "CampertronLibrary.function.Transfer.Apply.TransferApply", "CampertronLibrary.function.Transfer.Apply.TransferApplyLock", "CampertronLibrary.function.Transfer.Apply.TransferBackupSet",
                "CampertronLibrary.function.Transfer.Apply.TransferProtection", "CampertronLibrary.function.Base.", "System.Environment::", "System.Security.Cryptography."
            })
            {
                Assert.That(Members.Where(M => M.StartsWith(Never, StringComparison.Ordinal)), Is.Empty, Never);
            }
            Assert.That(Members, Does.Contain("CampertronLibrary.function.Transfer.TransferExport::Build").And.Contain("CampertronLibrary.function.Transfer.Files.TransferPackageFile::Write")
                .And.Contain("CampertronLibrary.function.Transfer.TransferPackageReader::Unlock"));
        }

        [Test]
        public void TheSharedWords_HoldNoPathNoValueAndNoBrace()
        {
            var Words = new List<string>
            {
                TransferFlowWording.ExportExplanation, TransferFlowWording.NeverExported, TransferFlowWording.SecretsExplanation, TransferFlowWording.ExportUnsaved,
                TransferFlowWording.NothingToExport, TransferFlowWording.PlainPackage, TransferFlowWording.EncryptedPackage, TransferFlowWording.PassphrasesDiffer,
                TransferFlowWording.Writing, TransferFlowWording.WritingEncrypted, TransferFlowWording.StillWriting, TransferFlowWording.NothingWritten,
                TransferFlowWording.Exported(1, false, 0), TransferFlowWording.Exported(2, true, 1), TransferFlowWording.ImportExplanation, TransferFlowWording.Encrypted,
                TransferFlowWording.Unlocking, TransferFlowWording.StillUnlocking, TransferFlowWording.Holds(1, 2, 3), TransferFlowWording.Applying,
                TransferFlowWording.StillApplying, TransferFlowWording.NothingImported, TransferFlowWording.ManualRecovery, TransferFlowWording.SearchNotOffered("Trip.yaml")
            };
            Words.AddRange(Enum.GetValues<TransferSecretKind>().Select(TransferFlowWording.ImportSecretNeedsItsFile));
            Words.AddRange(Enum.GetValues<TransferFileProblem>().Where(P => P != TransferFileProblem.Package).Select(P => TransferFileWording.Failure(P).Message));
            foreach (string Text in Words)
            {
                Assert.That(Text, Does.Not.Contain("/").And.Not.Contain("\\").And.Not.Contain("{").And.Not.Contain(Root), Text);
            }
            Assert.That(TransferFlowWording.Exported(1, true, 1), Is.EqualTo("The settings package was written and read back: it holds 1 settings or search file and 1 secret, encrypted with your passphrase."));
        }
    }
}
