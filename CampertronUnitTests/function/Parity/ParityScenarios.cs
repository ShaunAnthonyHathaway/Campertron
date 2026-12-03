using CampertronLibrary.function.Base;

namespace CampertronParity
{
    // v0.4.0's phase 24 (the cross-interface parity audit): the pairwise parity suite's scenarios, one file compiled into the
    // three test projects (linked into CampertronGUITests and CampertronWebTests, as BeamRawAttempts.cs is). A step is a file as
    // one interface left it (Before), the same entries made in the next interface, and the file, its backup and the form's
    // sentence afterwards, each written out here. The interactive console (ParityConsoleTests), the desktop GUI
    // (ParityDesktopTests) and the web UI (ParityWebTests) each run every step through their own adapter and controls, and the
    // shared form itself runs them in ParityScenarioTests: a step's After is the next step's Before, so a file created or edited
    // by one interface is the file the other two then edit, and every one of them must leave the same bytes. Synthetic values
    // only (example.invalid, a campground of the tests' own lists); nothing is sent, searched or started.
    internal enum ParityKind
    {
        Text,       // a text box: the value typed
        Check,      // a check box: "true" or "false"
        Choice,     // a choice: its label's first word, up to the colon (the value's name)
        AddRow,     // a list: one row added with this text
        Secret,     // the plain-text SMTP password: typed where the interface never shows it back
        Campground  // the campground by its exact ID
    }

    internal enum ParityAction
    {
        Create,     // the file is missing: the interface's Create, nothing else
        Save,       // the entries, then Save: the file and its backup change
        Refused,    // an entry the field itself refuses (Status is the field's error): no interface saves it, each in its own way
                    // (the console and the desktop GUI offer no Save, the web UI's Save is answered by ParityGolden.Refused)
        Revert      // the entries, then Revert: nothing is written
    }

    internal sealed record ParityEdit(string Key, ParityKind Kind, string Value);

    internal sealed record ParityStep(string Name, string File, ParityAction Action, string? Before, ParityEdit[] Edits, string After, string? Backup, string Status)
    {
        // another program's version of the file, written while the interface shows Before: the interface's Reload comes before
        // the entries, so what is saved is that version with the entries, never the one shown first
        public string? External { get; init; }
        public bool IsSearch => File == ParityScenarios.SearchFile;
        public override string ToString() => Name;
    }

    internal static class ParityScenarios
    {
        internal const string SearchFile = "Trip.yaml";
        // the other files of every step's folder: the console's own General.yaml (outputTo: Console, so no step's save is the
        // monitoring's concern)
        internal const string GeneralBefore = "# parity: general\noutputTo: Console   # where results go\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: '2020-01-02T03:04:05.0000000Z'\nautoRefresh: false\n";
        // a campground every interface's test data holds (the GUI tests' fixture database, the lists the others are given)
        internal const string CampgroundId = "990001";
        internal const string CampgroundName = "FIXTURE CAMPGROUND ALPHA";
        internal const string FirstPassword = "PwParity-first-0123456789";
        internal const string SecondPassword = "PwParity-second-9876543210";
        internal const string FirstTopic = "parityTopicFirst0123456789abcdef";
        internal const string SecondTopic = "parityTopicSecond0123456789abcde";
        // a search file of an earlier version: no stayAtOneCampsite, no filterMatching, no filter lists; its comments are the user's
        internal const string OldSearch = "# an older search\ndisplayName: Old trip   # kept\nautoRun: false\ncampgroundID: '232447'\ntotalHumans: 2\nsearchBy: DaysOut\nsearchValue: 7\n" +
            "showMonday: true\nshowTuesday: true\nshowWednesday: true\nshowThursday: true\nshowFriday: true\nshowSaturday: true\nshowSunday: true\nconsecutiveDays: 1\n# end\n";
        // a search file with a setting this version does not know: no interface edits it, and each says so in the form's words
        internal const string UnknownKeySearch = OldSearch + "futureSetting: kept   # a later version's\n";

        private static ParityEdit T(string Key, string Value) => new ParityEdit(Key, ParityKind.Text, Value);
        private static ParityEdit C(string Key, bool Value) => new ParityEdit(Key, ParityKind.Check, Value ? "true" : "false");
        private static ParityEdit Pick(string Key, string Value) => new ParityEdit(Key, ParityKind.Choice, Value);
        private static ParityEdit Row(string Key, string Value) => new ParityEdit(Key, ParityKind.AddRow, Value);

        internal static string Blank => Yaml.BlankSearchText();

        internal static IReadOnlyList<ParityStep> Steps => new[]
        {
            new ParityStep("GeneralEdit", "General.yaml", ParityAction.Save, GeneralBefore,
                new[] { Pick("outputTo", "HtmlFile"), C("autoRefresh", true), T("refreshRidbDataDayInterval", "7.5") }, ParityGolden.GeneralEdit, GeneralBefore, ParityGolden.SavedGeneral),
            new ParityStep("EmailCreate", "Email.yaml", ParityAction.Create, null, Array.Empty<ParityEdit>(), ParityGolden.EmailCreate, null, ParityGolden.CreatedEmail),
            new ParityStep("EmailFill", "Email.yaml", ParityAction.Save, ParityGolden.EmailCreate,
                new[] { T("smtpServer", "mail.example.invalid"), T("smtpPort", "587"), T("smtpUsername", "parity-user"), new ParityEdit("smtpPassword", ParityKind.Secret, FirstPassword),
                    T("sendFromAddress", "from@example.invalid"), Row("sendToAddressList", "one@example.invalid") }, ParityGolden.EmailFill, ParityGolden.EmailCreate, ParityGolden.SavedEmail),
            new ParityStep("EmailReplacePassword", "Email.yaml", ParityAction.Save, ParityGolden.EmailFill,
                new[] { new ParityEdit("smtpPassword", ParityKind.Secret, SecondPassword), T("smtpPort", "465") }, ParityGolden.EmailReplacePassword, ParityGolden.EmailReplacePasswordBackup, ParityGolden.SavedEmailWithoutPassword),
            new ParityStep("EmailInvalid", "Email.yaml", ParityAction.Refused, ParityGolden.EmailReplacePassword,
                new[] { T("smtpPort", "five") }, ParityGolden.EmailReplacePassword, null, ParityGolden.PortError),
            new ParityStep("NtfyFill", "Ntfy.yaml", ParityAction.Save, null,
                new[] { C("enabled", true), T("server", "https://ntfy.example.invalid"), T("topic", FirstTopic), Pick("priority", "High"), Row("tags", "tent"), T("timeoutSeconds", "45") },
                ParityGolden.NtfyFill, null, ParityGolden.CreatedNtfy),
            new ParityStep("NtfyReplaceTopic", "Ntfy.yaml", ParityAction.Save, ParityGolden.NtfyFill,
                new[] { T("topic", SecondTopic) }, ParityGolden.NtfyReplaceTopic, ParityGolden.NtfyReplaceTopicBackup, ParityGolden.SavedNtfyWithoutTopic),
            new ParityStep("NtfyRevert", "Ntfy.yaml", ParityAction.Revert, ParityGolden.NtfyReplaceTopic,
                new[] { T("timeoutSeconds", "99") }, ParityGolden.NtfyReplaceTopic, null, ParityGolden.RevertedNtfy),
            new ParityStep("SearchFill", SearchFile, ParityAction.Save, Blank,
                new[] { T("displayName", "Parity trip"), new ParityEdit("campgroundID", ParityKind.Campground, CampgroundId), T("totalHumans", "4"), Pick("searchBy", "SpecificDates"),
                    Row("searchValueDates", "2099-07-04"), T("consecutiveDays", "2") }, ParityGolden.SearchFill, Blank, ParityGolden.SavedSearch),
            new ParityStep("SearchFixedStay", SearchFile, ParityAction.Save, ParityGolden.SearchFill,
                new[] { C("stayAtOneCampsite", true), C("autoRun", true), C("showMonday", false) }, ParityGolden.SearchFixedStay, ParityGolden.SearchFill, ParityGolden.SavedSearch),
            new ParityStep("SearchMovingStay", SearchFile, ParityAction.Save, ParityGolden.SearchFixedStay,
                new[] { C("stayAtOneCampsite", false) }, ParityGolden.SearchMovingStay, ParityGolden.SearchFixedStay, ParityGolden.SavedSearch),
            new ParityStep("SearchInvalid", SearchFile, ParityAction.Refused, ParityGolden.SearchMovingStay,
                new[] { T("totalHumans", "two") }, ParityGolden.SearchMovingStay, null, ParityGolden.PeopleError),
            new ParityStep("SearchRevert", SearchFile, ParityAction.Revert, ParityGolden.SearchMovingStay,
                new[] { T("displayName", "Never saved") }, ParityGolden.SearchMovingStay, null, ParityGolden.RevertedSearch),
            new ParityStep("OldSearchEdit", SearchFile, ParityAction.Save, OldSearch,
                new[] { T("totalHumans", "3") }, ParityGolden.OldSearchEdit, OldSearch, ParityGolden.SavedSearch),
            new ParityStep("SearchReload", SearchFile, ParityAction.Save, ParityGolden.SearchMovingStay,
                new[] { T("totalHumans", "3") }, ParityGolden.OldSearchEdit, OldSearch, ParityGolden.SavedSearch) { External = OldSearch },
            new ParityStep("EmailReload", "Email.yaml", ParityAction.Save, ParityGolden.EmailCreate,
                new[] { T("smtpPort", "465"), new ParityEdit("smtpPassword", ParityKind.Secret, SecondPassword) }, ParityGolden.EmailReplacePassword, ParityGolden.EmailReplacePasswordBackup,
                ParityGolden.SavedEmailWithoutPassword) { External = ParityGolden.EmailFill },
        };
    }
}
