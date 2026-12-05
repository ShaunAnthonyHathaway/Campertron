using System.Globalization;
using CampertronLibrary.function.Base;

namespace CampertronUnitTests.function.Base
{
    // v0.5.0's PR 3 (V050-D6, D173; SA-06): the one rule for the nights a search asks for. A search file without
    // consecutiveDays reads as 0, and 0 or a negative number loads; until PR 3 such a search found its openings and
    // showed none of them. Now the search uses CampertronConfig.EffectiveConsecutiveDays, which is 1 for a value that is
    // missing or below 1 and the file's value otherwise, while the loaded search keeps the file's own value: the
    // validation says it, an editor shows it, and no file is rewritten for it. These tests are of the rule itself, of
    // what the loader hands it and of the words that say it; the search, the monitoring, the forms and the transfer have
    // their own tests of it (CampsiteSearchTests, SearchIsolationTests, MonitoringSearchInputCharacterizationTests,
    // NotificationReopeningTests, SearchFormsTests, TransferApplyTests).
    public class ConsecutiveDaysNormalizationTests
    {
        private static readonly DateTime Now = new DateTime(2026, 11, 15, 12, 0, 0, DateTimeKind.Local);

        private const string Search =
            "displayName: Trip\nautoRun: true\ncampgroundID: 232445\ntotalHumans: 2\nsearchBy: DaysOut\nsearchValue: 30\n" +
            "showMonday: true\nshowTuesday: true\nshowWednesday: true\nshowThursday: true\nshowFriday: true\nshowSaturday: true\nshowSunday: true\n";

        private static CampertronConfig Load(string? Line) => Yaml.LoadSettingsText<CampertronConfig>(Search + (Line == null ? string.Empty : Line + "\n"))!;

        [TestCase(int.MinValue, 1)]
        [TestCase(-30, 1)]
        [TestCase(-1, 1)]
        [TestCase(0, 1)]
        [TestCase(1, 1)]
        [TestCase(2, 2)]
        [TestCase(3, 3)]
        [TestCase(14, 14)]
        [TestCase(int.MaxValue, int.MaxValue)]
        public void TheEffectiveNights_AreOneForAValueBelowOne_AndTheValueItselfOtherwise(int Written, int Effective)
        {
            var Config = new CampertronConfig { ConsecutiveDays = Written };

            Assert.That(Config.EffectiveConsecutiveDays, Is.EqualTo(Effective));
            Assert.That(Config.ConsecutiveDays, Is.EqualTo(Written), "the value itself is never changed");
        }

        [Test]
        public void ASearchThatWasNeverGivenAValue_HasZero_AndUsesOne()
        {
            var Config = new CampertronConfig();

            Assert.That((Config.ConsecutiveDays, Config.EffectiveConsecutiveDays), Is.EqualTo((0, 1)));
        }

        // what the loader makes of a search file: a file without the key reads as 0 (the value's default), and 0 and a
        // negative number are read as written; none is refused, and each is a search of one night
        [TestCase(null, 0, 1)]
        [TestCase("consecutiveDays: 0", 0, 1)]
        [TestCase("consecutiveDays: -1", -1, 1)]
        [TestCase("consecutiveDays: -2147483648", int.MinValue, 1)]
        [TestCase("consecutiveDays: 1", 1, 1)]
        [TestCase("consecutiveDays: 2", 2, 2)]
        [TestCase("consecutiveDays: 30", 30, 30)]
        public void ASearchFile_KeepsTheValueItHas_AndTheSearchUsesTheEffectiveOne(string? Line, int Read, int Effective)
        {
            CampertronConfig Config = Load(Line);

            Assert.That((Config.ConsecutiveDays, Config.EffectiveConsecutiveDays), Is.EqualTo((Read, Effective)));
        }

        // the validation: one warning, the same words for a file without the key and for a value below 1, whatever the
        // output; nothing for 1 or more. The words say what the search does, and no longer that nothing is shown
        [TestCase(null, true)]
        [TestCase("consecutiveDays: 0", true)]
        [TestCase("consecutiveDays: -1", true)]
        [TestCase("consecutiveDays: 1", false)]
        [TestCase("consecutiveDays: 2", false)]
        public void TheValidation_SaysWhatTheSearchDoes_ForAValueThatIsMissingOrBelowOne(string? Line, bool Warned)
        {
            string Text = Search + (Line == null ? string.Empty : Line + "\n");
            foreach (OutputType? Output in new OutputType?[] { null, OutputType.Console, OutputType.HtmlFile, OutputType.Email, OutputType.Ntfy })
            {
                List<ConfigDiagnostic> Found = ConfigValidation.ValidateSearch(Text, "Trip.yaml", Now, Output);
                List<ConfigDiagnostic> OfNights = Found.Where(D => D.Key == "consecutiveDays").ToList();
                if (Warned)
                {
                    ConfigDiagnostic Warning = OfNights.Single();
                    Assert.That((Warning.Code, Warning.Severity, Warning.Message), Is.EqualTo((ConfigCode.ConsecutiveDaysBelowOne, ConfigSeverity.Warning,
                        "consecutiveDays is missing or below 1: the search uses 1 and shows single nights.")), Output.ToString());
                    Assert.That(Warning.Message, Is.EqualTo(ConfigValidation.ConsecutiveDaysBelowOneMessage));
                }
                else
                {
                    Assert.That(OfNights, Is.Empty, Output.ToString());
                }
                Assert.That(Found.Where(D => D.Severity == ConfigSeverity.Error), Is.Empty, "never an error: the search is usable");
            }
        }

        [Test]
        public void TheWordsOfTheWarning_ClaimNothingTheSearchNoLongerDoes()
        {
            foreach (string Words in new[] { ConfigValidation.ConsecutiveDaysBelowOneMessage })
            {
                Assert.That(Words, Does.Not.Contain("no result").And.Not.Contain("nothing").And.Not.Contain("recorded as reported").And.Not.Contain("outputTo"), Words);
            }
        }

        // the classic console's description of the searches it runs: the file's value and what the search does with it;
        // nothing of nights among the facts (a search of single nights has none), as for a search with 1
        [TestCase(0, "search \"Trip\": consecutiveDays is 0, so the search uses 1 and shows single nights.")]
        [TestCase(-3, "search \"Trip\": consecutiveDays is -3, so the search uses 1 and shows single nights.")]
        [TestCase(1, null)]
        public void TheConsolesDescription_SaysTheFilesValue_AndWhatTheSearchUses(int Written, string? Warning)
        {
            CampertronConfig Described(int Nights)
            {
                CampertronConfig Config = Load("consecutiveDays: " + Nights.ToString(CultureInfo.InvariantCulture));
                Config.SearchBy = SearchTypes.StartEndDate;
                Config.SearchValueDates = new List<string> { "2027-03-01", "2027-03-02" };
                Config.GenerateSearchData(Now, (Action<string>?)null);
                return Config;
            }
            ConsoleResults.Scope Scope = ConsoleResults.DescribeSearches(new[] { Described(Written) }, ConsoleResultsTests.CampInfo, new CultureInfo("en-US"), int.MaxValue);
            ConsoleResults.Scope One = ConsoleResults.DescribeSearches(new[] { Described(1) }, ConsoleResultsTests.CampInfo, new CultureInfo("en-US"), int.MaxValue);

            Assert.That(Scope.Warnings, Is.EqualTo(Warning == null ? Array.Empty<string>() : new[] { Warning }));
            Assert.That(Scope.Lines.Select(L => L.Text), Is.EqualTo(One.Lines.Select(L => L.Text)), "described as the search of single nights it is");
            Assert.That(string.Join("\n", Scope.Lines.Select(L => L.Text)), Does.Not.Contain("consecutive nights"));
        }

        // New search and the example search are as they were: both write consecutiveDays 1, so neither is warned
        [Test]
        public void TheBlankSearch_AndTheExample_StillWriteOne()
        {
            Assert.That(Yaml.BlankSearchConfig().ConsecutiveDays, Is.EqualTo(1));
            Assert.That(Yaml.BlankSearchText(), Does.Contain("consecutiveDays: 1\n"));
            Assert.That(Yaml.LoadSettingsText<CampertronConfig>(Yaml.BlankSearchText())!.EffectiveConsecutiveDays, Is.EqualTo(1));
            Assert.That(ConfigValidation.ValidateSearch(Yaml.BlankSearchText(), "Trip.yaml", Now).Select(D => D.Code), Does.Not.Contain(ConfigCode.ConsecutiveDaysBelowOne));
        }
    }
}
