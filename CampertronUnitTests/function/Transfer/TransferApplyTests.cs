using CampertronLibrary.function.Base;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;

namespace CampertronUnitTests.function.Transfer
{
    // The apply's order, writes and read-back (D134; v0.4.0-settings-transfer.md §Write order, §Atomic replacement, §Read-back
    // verification, §Restart requirements, §Monitoring, refresh, search and editor coordination): every file kind created or
    // replaced through the safe writers in the fixed order with General.yaml last, a file whose text is the same not written,
    // the receiver's other files never touched, and nothing searched, refreshed, monitored or recorded in Camp.History
    public class TransferApplyTests : TransferApplyTestBase
    {
        private TransferPackage Everything(bool Secrets = false) => Secrets
            ? ImportPackage(General(PackageGeneral), Email(PackageEmail), Ntfy(PackageNtfy), Search("Trip.yaml", PackageSearch), Search("Here.yaml", PackageSearch), SmtpSecret(), TokenSecret(), TopicSecret())
            : ImportPackage(General(PackageGeneral), Email(PackageEmail), Ntfy(PackageNtfy), Search("Trip.yaml", PackageSearch), Search("Here.yaml", PackageSearch));

        [Test]
        public void AnEmptyReceiver_GetsEveryFile_Created_InTheOrder_GeneralLast()
        {
            TransferApplyResult Result = Import(Everything());
            Assert.That(Result.Message, Is.EqualTo(TransferImportWording.Applied));
            Assert.That(Read_("General.yaml"), Is.EqualTo(PackageGeneral), "nothing of this computer's to put back: the package's text");
            Assert.That(Read_("Email.yaml"), Is.EqualTo(PackageEmail));
            Assert.That(Read_("Ntfy.yaml"), Is.EqualTo(PackageNtfy));
            Assert.That(Read_("Trip.yaml"), Is.EqualTo(PackageSearch));
            Assert.That(Read_("Here.yaml"), Is.EqualTo(PackageSearch));
            List<string> Writes = Steps.Where(S => S.StartsWith("write:", StringComparison.Ordinal)).ToList();
            Assert.That(Writes, Is.EqualTo(new[] { "write:Here.yaml", "write:Trip.yaml", "write:Ntfy.yaml", "write:Email.yaml", "write:General.yaml" }));
            if (!OperatingSystem.IsWindows())
            {
                Assert.That(ModeOf(In("Email.yaml")), Is.EqualTo(UnixFileMode.UserRead | UnixFileMode.UserWrite), "a new Email.yaml is owner-only, as the editors create it");
                Assert.That(ModeOf(In("Ntfy.yaml")), Is.EqualTo(UnixFileMode.UserRead | UnixFileMode.UserWrite), "a new Ntfy.yaml is owner-only");
            }
        }

        [Test]
        public void EveryWrite_GoesThroughTheSafeWriters_AndIsReadBack()
        {
            Receiver(Searches: new[] { "Here.yaml" });
            Import(Everything(Secrets: true));
            foreach (string Name in new[] { "Here.yaml", "Ntfy.yaml", "Email.yaml", "General.yaml" })
            {
                List<string> Of = Steps.SkipWhile(S => S != "write:" + Name).Skip(1).TakeWhile(S => S != "readback:" + Name).ToList();
                Assert.That(Of, Does.Contain("replace:before-precondition").And.Contain("replace:before-replace").And.Contain("replace:backup-installed"), Name + ": ConfigFileReplace.Replace, its re-read and its rolling backup");
            }
            List<string> Trip = Steps.SkipWhile(S => S != "write:Trip.yaml").Skip(1).TakeWhile(S => S != "readback:Trip.yaml").ToList();
            Assert.That(Trip, Does.Contain("replace:before-create").And.Contain("replace:after-create"), "a new file through ConfigFileReplace.Create: create-only");
            Assert.That(Steps, Does.Contain("verify").And.Contain("compare").And.Contain("secret-reference").And.Contain("commit"));
            Assert.That(File.Exists(In("Trip.yaml.bak")), Is.False, "a created file has no rolling backup");
        }

        [Test]
        public void AnExistingReceiver_KeepsItsOwnValues_AndItsOtherSearches()
        {
            Receiver(Searches: new[] { "Mine.yaml", "Here.yaml" });
            string Mine = Read_("Mine.yaml");
            TransferApplyResult Result = Import(Everything());
            string General_ = Read_("General.yaml");
            Assert.That(General_, Does.Contain("lastRidbDataRefresh: 2026-10-01T08:00:00"), "this computer's refresh time");
            Assert.That(General_, Does.Contain("refreshRidbDataDayInterval: 30").And.Contain("# the other computer's general settings"), "the package's settings and comments");
            string Email_ = Read_("Email.yaml");
            Assert.That(Email_, Does.Contain("smtpPassword: " + ReceiverPasswordCanary), "this computer's own plain-text password stays");
            Assert.That(Email_, Does.Contain("smtpServer: mail.example.com # the relay"));
            string Ntfy_ = Read_("Ntfy.yaml");
            Assert.That(Ntfy_, Does.Contain("topic: " + ReceiverTopicCanary), "this computer's topic stays when none is imported");
            Assert.That(Read_("Mine.yaml"), Is.EqualTo(Mine), "a search the package does not hold is not touched");
            Assert.That(Read_("Here.yaml"), Is.EqualTo(PackageSearch), "a search of the same name is replaced");
            Assert.That(Result.RestartWords, Is.Not.Empty);
        }

        // TD-65 (D160): a search's stayAtOneCampsite travels in a settings package as the rest of its file: Export reads the
        // file's text, Import writes it, byte for byte, whether the key says true, false or is not there (Beam sends the Export's
        // own package: BeamFlowTests)
        private const string OneCampsite = "displayName: One\nautoRun: true\ncampgroundID: '232447'\nconsecutiveDays: 3\nstayAtOneCampsite: true\n";
        private const string Moving = "displayName: Moving\nautoRun: true\ncampgroundID: '232447'\nconsecutiveDays: 3\nstayAtOneCampsite: false\n";
        private const string Former = "displayName: Former\nautoRun: true\ncampgroundID: '232447'\nconsecutiveDays: 3\n";

        [Test]
        public void ExportAndImport_KeepStayAtOneCampsite_ByteForByte()
        {
            string Sender = Path.Join(Path.GetTempPath(), "CampertronTransferStay-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Sender);
            try
            {
                File.WriteAllText(Path.Join(Sender, "One.yaml"), OneCampsite);
                File.WriteAllText(Path.Join(Sender, "Moving.yaml"), Moving);
                File.WriteAllText(Path.Join(Sender, "Former.yaml"), Former);
                TransferExportResult Exported = TransferExport.Build(Sender, new TransferExportSelection { Searches = new[] { "Former.yaml", "Moving.yaml", "One.yaml" } }, null, ExportedBy);
                Assert.That(Exported.Failure, Is.Null);
                TransferPackage Package_ = Read(Exported.Package!).Package!;
                Assert.That(Package_.Entries.Single(E => E.Name == "One.yaml").Text, Is.EqualTo(OneCampsite));

                Receiver();
                TransferPreview Preview = PreviewOf(Package_);
                TransferApplyResult Result = Applied(Preview);
                Assert.That(Result.Applied, Is.True, Result.Message);
                Assert.That(Read_("One.yaml"), Is.EqualTo(OneCampsite));
                Assert.That(Read_("Moving.yaml"), Is.EqualTo(Moving));
                Assert.That(Read_("Former.yaml"), Is.EqualTo(Former), "a file without the key gets none");
                Assert.That(Yaml.LoadSettingsText<CampertronConfig>(Read_("One.yaml"))!.StayAtOneCampsite, Is.True);
                Assert.That(Yaml.LoadSettingsText<CampertronConfig>(Read_("Moving.yaml"))!.StayAtOneCampsite, Is.False);
                Assert.That(Yaml.LoadSettingsText<CampertronConfig>(Read_("Former.yaml"))!.StayAtOneCampsite, Is.False);
            }
            finally
            {
                Directory.Delete(Sender, true);
            }
        }

        // TD-66 (D161): a new search, the blank search, travels as its file: Import writes it byte for byte, its campground
        // still null (never '', TD-59) and nothing of the example's added
        [Test]
        public void ExportAndImport_KeepANewBlankSearch_ByteForByte()
        {
            string Sender = Path.Join(Path.GetTempPath(), "CampertronTransferBlank-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Sender);
            try
            {
                Assert.That(SearchFiles.Create(Sender, "Blank", out _).Succeeded, Is.True);
                string Blank = File.ReadAllText(Path.Join(Sender, "Blank.yaml"));
                Assert.That(Blank, Is.EqualTo(Yaml.BlankSearchText()));
                TransferExportResult Exported = TransferExport.Build(Sender, new TransferExportSelection { Searches = new[] { "Blank.yaml" } }, null, ExportedBy);
                Assert.That(Exported.Failure, Is.Null);
                TransferPackage Package_ = Read(Exported.Package!).Package!;
                Assert.That(Package_.Entries.Single(E => E.Name == "Blank.yaml").Text, Is.EqualTo(Blank));

                Receiver();
                TransferApplyResult Result = Applied(PreviewOf(Package_));
                Assert.That(Result.Applied, Is.True, Result.Message);
                Assert.That(Read_("Blank.yaml"), Is.EqualTo(Blank));
                CampertronConfig Loaded = Yaml.LoadSettingsText<CampertronConfig>(Read_("Blank.yaml"))!;
                Assert.That((Loaded.CampgroundID, Loaded.AutoRun, Loaded.ConsecutiveDays, Loaded.StayAtOneCampsite), Is.EqualTo(((string?)null, false, 1, false)));
                Assert.That((Loaded.TotalHumans, Read_("Blank.yaml").Replace("\r\n", "\n").Contains("\ntotalHumans: 1\n", StringComparison.Ordinal)), Is.EqualTo(((int?)1, true)), "its one person (D177)");
                Assert.That((Loaded.SearchBy, Loaded.SearchValue, Read_("Blank.yaml").Replace("\r\n", "\n").Contains("\nsearchBy: DaysOut\nsearchValue: 1\n", StringComparison.Ordinal)),
                    Is.EqualTo((SearchTypes.DaysOut, 1, true)), "its one day ahead (D178)");
            }
            finally
            {
                Directory.Delete(Sender, true);
            }
        }

        // ---- v0.5.0's PR 3 (V050-D6, V050-D7, D173): an Export and an Import carry a search file as its text ----
        // A file without consecutiveDays, with one below 1, or with dates in an older spelling leaves and arrives byte for
        // byte: nothing normalizes it on the way, and at the receiver it is the same search, read by the same rules (1 night;
        // the written dates by SearchDateText). Beam sends the Export's package and the receiver imports it the same way
        // (ER-50; its own end-to-end test: InteractiveBeamTests). Temporary folders only.

        private static readonly DateTime SearchTextNow = new DateTime(2026, 11, 15, 12, 0, 0, DateTimeKind.Local);

        private const string SearchTextHead = "# a trip\r\ndisplayName: Trip   # kept\nautoRun: true\ncampgroundID: '232447'\ntotalHumans: 2\n" +
            "showMonday: true\nshowTuesday: true\nshowWednesday: true\nshowThursday: true\nshowFriday: true\nshowSaturday: true\nshowSunday: true\n";

        private static readonly (string Name, string Text, int Read)[] SearchTextFiles =
        {
            ("Missing.yaml", SearchTextHead + "searchBy: DaysOut\nsearchValue: 7\n", 0),
            ("Zero.yaml", SearchTextHead + "searchBy: DaysOut\nsearchValue: 7\nconsecutiveDays: 0   # none\n", 0),
            ("Negative.yaml", SearchTextHead + "searchBy: DaysOut\nsearchValue: 7\nconsecutiveDays: -2\n", -2),
            ("Dates.yaml", SearchTextHead + "searchBy: SpecificDates\nsearchValue: 0\nsearchValueDates:\n- 2027-06-05\n- '2027-6-7'\n- 2027-06-09 14:30\n- 6/11/2027\n- 2027-02-30\nconsecutiveDays: 1\n", 1),
        };

        [Test]
        public void AnExportAndAnImport_CarryASearchFileAsItsText_AndItIsTheSameSearchAtTheReceiver()
        {
            string Sender = Path.Join(Folder, "..", Path.GetFileName(Folder) + "-sender");
            Directory.CreateDirectory(Sender);
            try
            {
                foreach (var (Name, Text, _) in SearchTextFiles)
                {
                    File.WriteAllText(Path.Join(Sender, Name), Text);
                }
                TransferExportResult Exported = TransferExport.Build(Sender, new TransferExportSelection { Searches = SearchTextFiles.Select(F => F.Name).OrderBy(N => N, StringComparer.Ordinal).ToArray() }, null, ExportedBy);
                Assert.That(Exported.Failure, Is.Null);
                TransferReadResult Package_ = Read(Exported.Package!);
                Assert.That(Package_.Failure, Is.Null);
                foreach (var (Name, Text, _) in SearchTextFiles)
                {
                    Assert.That(Package_.Package!.Entries.Single(E => E.Name == Name).Text, Is.EqualTo(Text), Name + " in the package");
                    Assert.That(File.ReadAllText(Path.Join(Sender, Name)), Is.EqualTo(Text), "an export rewrites no file of the sender");
                }

                Import(Package_.Package!);

                foreach (var (Name, Text, Read) in SearchTextFiles)
                {
                    Assert.That(Read_(Name), Is.EqualTo(Text), Name + " at the receiver, byte for byte");
                    CampertronConfig Arrived = Yaml.LoadSettingsText<CampertronConfig>(Read_(Name))!;
                    Assert.That((Arrived.ConsecutiveDays, Arrived.EffectiveConsecutiveDays), Is.EqualTo((Read, 1)), Name);
                    Assert.That(ConfigValidation.ValidateFile(In(Name), SearchTextNow).Any(D => D.Code == ConfigCode.ConsecutiveDaysBelowOne), Is.EqualTo(Read < 1), Name);
                }
                CampertronConfig Dates = Yaml.LoadSettingsText<CampertronConfig>(Read_("Dates.yaml"))!;
                var Culture = System.Globalization.CultureInfo.CurrentCulture;
                try
                {
                    System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("en-US");
                    Dates.GenerateSearchData(SearchTextNow, (Action<string>?)null);
                    Assert.That(Dates.GetSearchDates(), Is.EqualTo(new[] { new DateTime(2027, 6, 5), new DateTime(2027, 6, 7), new DateTime(2027, 6, 9), new DateTime(2027, 6, 11) }),
                        "the written dates are read at the receiver as they are anywhere: each a day, the one that does not exist ignored");
                }
                finally
                {
                    System.Globalization.CultureInfo.CurrentCulture = Culture;
                }
            }
            finally
            {
                Directory.Delete(Sender, true);
            }
        }
    }
}
