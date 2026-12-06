namespace CampertronParity
{
    // v0.4.0's phase 24: what every step of ParityScenarios leaves, written out (found once with the shared form and
    // read; a change of one of these is a change of what every interface writes). The synthetic secrets are
    // ParityScenarios' own constants, so that no test's output repeats one from here.
    internal static class ParityGolden
    {
        internal const string GeneralEdit =
            "# parity: general\noutputTo: HtmlFile   # where results go\nrefreshRidbDataDayInterval: 7.5\nlastRidbDataRefresh: '2020-01-02T03:04:05.0000000Z'\n" +
            "autoRefresh: true\n";
        internal const string EmailCreate =
            "smtpServer: ''\nsmtpPort: 0\nsmtpUsername: ''\nsmtpPassword: ''\nsendToAddressList: []\nsendFromAddress: ''\n";
        internal const string EmailFill =
            "smtpServer: 'mail.example.invalid'\nsmtpPort: 587\nsmtpUsername: 'parity-user'\nsmtpPassword: '" + ParityScenarios.FirstPassword + "'\n" +
            "sendToAddressList: [one@example.invalid]\nsendFromAddress: 'from@example.invalid'\n";
        internal const string EmailReplacePassword =
            "smtpServer: 'mail.example.invalid'\nsmtpPort: 465\nsmtpUsername: 'parity-user'\nsmtpPassword: '" + ParityScenarios.SecondPassword + "'\n" +
            "sendToAddressList: [one@example.invalid]\nsendFromAddress: 'from@example.invalid'\n";
        internal const string EmailReplacePasswordBackup =
            "smtpServer: 'mail.example.invalid'\nsmtpPort: 587\nsmtpUsername: 'parity-user'\nsmtpPassword: ''\nsendToAddressList: [one@example.invalid]\n" +
            "sendFromAddress: 'from@example.invalid'\n";
        internal const string NtfyFill =
            "# Ntfy.yaml: ntfy notifications of Campertron's unattended monitoring (see \"Notifications with ntfy\" in the README).\nenabled: true\n" +
            "server: https://ntfy.example.invalid\ntopic: " + ParityScenarios.FirstTopic + "\npriority: High\ntimeoutSeconds: 45\ntags: [tent]\n";
        internal const string NtfyReplaceTopic =
            "# Ntfy.yaml: ntfy notifications of Campertron's unattended monitoring (see \"Notifications with ntfy\" in the README).\nenabled: true\n" +
            "server: https://ntfy.example.invalid\ntopic: " + ParityScenarios.SecondTopic + "\npriority: High\ntimeoutSeconds: 45\ntags: [tent]\n";
        internal const string NtfyReplaceTopicBackup =
            "# Ntfy.yaml: ntfy notifications of Campertron's unattended monitoring (see \"Notifications with ntfy\" in the README).\nenabled: true\n" +
            "server: https://ntfy.example.invalid\ntopic: ''\npriority: High\ntimeoutSeconds: 45\ntags: [tent]\n";
        //the three search steps start from New search's blank search (ParityScenarios.Blank), so they keep its searchValue,
        //1 since D178 (TD-85; before, 0), which their SpecificDates do not use
        internal const string SearchFill =
            "displayName: Parity trip\nautoRun: false\ncampgroundID: " + ParityScenarios.CampgroundId + "\ntotalHumans: 4\nsearchBy: SpecificDates\nsearchValue: 1\nsearchValueDates: ['2099-07-04']\n" +
            "showMonday: true\nshowTuesday: true\nshowWednesday: true\nshowThursday: true\nshowFriday: true\nshowSaturday: true\nshowSunday: true\nfilterMatching: Exact\n" +
            "includeEquipment: []\nexcludeEquipment: []\nincludeSites: []\nexcludeSites: []\nincludeAttributes: []\nexcludeAttributes: []\nincludeCampsiteType: []\n" +
            "excludeCampsiteType: []\nconsecutiveDays: 2\nstayAtOneCampsite: false\n";
        internal const string SearchFixedStay =
            "displayName: Parity trip\nautoRun: true\ncampgroundID: " + ParityScenarios.CampgroundId + "\ntotalHumans: 4\nsearchBy: SpecificDates\nsearchValue: 1\nsearchValueDates: ['2099-07-04']\n" +
            "showMonday: false\nshowTuesday: true\nshowWednesday: true\nshowThursday: true\nshowFriday: true\nshowSaturday: true\nshowSunday: true\nfilterMatching: Exact\n" +
            "includeEquipment: []\nexcludeEquipment: []\nincludeSites: []\nexcludeSites: []\nincludeAttributes: []\nexcludeAttributes: []\nincludeCampsiteType: []\n" +
            "excludeCampsiteType: []\nconsecutiveDays: 2\nstayAtOneCampsite: true\n";
        internal const string SearchMovingStay =
            "displayName: Parity trip\nautoRun: true\ncampgroundID: " + ParityScenarios.CampgroundId + "\ntotalHumans: 4\nsearchBy: SpecificDates\nsearchValue: 1\nsearchValueDates: ['2099-07-04']\n" +
            "showMonday: false\nshowTuesday: true\nshowWednesday: true\nshowThursday: true\nshowFriday: true\nshowSaturday: true\nshowSunday: true\nfilterMatching: Exact\n" +
            "includeEquipment: []\nexcludeEquipment: []\nincludeSites: []\nexcludeSites: []\nincludeAttributes: []\nexcludeAttributes: []\nincludeCampsiteType: []\n" +
            "excludeCampsiteType: []\nconsecutiveDays: 2\nstayAtOneCampsite: false\n";
        internal const string OldSearchEdit =
            "# an older search\ndisplayName: Old trip   # kept\nautoRun: false\ncampgroundID: '232447'\ntotalHumans: 3\nsearchBy: DaysOut\nsearchValue: 7\n" +
            "showMonday: true\nshowTuesday: true\nshowWednesday: true\nshowThursday: true\nshowFriday: true\nshowSaturday: true\nshowSunday: true\nconsecutiveDays: 1\n" +
            "# end\n";
        internal const string SavedGeneral = "Saved General.yaml. The previous version is in General.yaml.bak.";
        internal const string CreatedEmail = "Created Email.yaml with the default settings.";
        internal const string SavedEmail = "Saved Email.yaml. The previous version is in Email.yaml.bak.";
        internal const string SavedEmailWithoutPassword = "Saved Email.yaml. The previous version is in Email.yaml.bak, without its plain-text password.";
        internal const string CreatedNtfy = "Created Ntfy.yaml with your settings.";
        internal const string SavedNtfyWithoutTopic = "Saved Ntfy.yaml. The previous version is in Ntfy.yaml.bak, without its topic.";
        internal const string RevertedNtfy = "Your changes to Ntfy.yaml were reverted.";
        internal const string SavedSearch = "Saved Trip.yaml. The previous version is in Trip.yaml.bak.";
        internal const string RevertedSearch = "Your changes to Trip.yaml were reverted.";
        internal const string Refused = "Nothing was saved: fix the errors shown first.";
        internal const string PortError = "Enter a port number, such as 587.";
        internal const string PeopleError = "Enter a number of people, such as 2.";
        internal const string UnknownKeyState = "Trip.yaml can't be edited here because Campertron can't read its settings (see the problems below). Correct it in a text editor, then reload it.";
        internal const string UnknownKeyNotice = "Error: futureSetting is not a setting Campertron knows; Campertron can't use the file until the key is removed or corrected.";
    }
}
