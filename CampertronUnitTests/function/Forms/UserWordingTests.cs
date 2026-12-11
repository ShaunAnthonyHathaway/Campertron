using System.Text;
using System.Text.RegularExpressions;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronUnitTests.function.Base;

namespace CampertronUnitTests.function.Forms
{
    // D192: the desktop GUI's and the web UI's words say what a setting does, not how Campertron implements it or how it
    // worked in older versions. No label names a settings file's key (D63's "Enabled (autoRun)" stays), no word names a
    // version, and none calls the monitoring "email mode", "ntfy mode" or "the unattended monitoring", the web UI "web mode"
    // or its record of notified openings "Camp.History". Only words changed: what a search matches, what a save writes,
    // every default and every rule are as before, and these tests say so for the matching the labels describe.
    public class UserWordingTests : ConfigEditTestBase
    {
        private const string Campground = "232447";
        private static readonly CampgroundChoice UpperPines = new CampgroundChoice(Campground, "UPPER PINES", "YOSEMITE VALLEY", "CA");

        private static string Search(string More = "") =>
            "displayName: First trip\nautoRun: true\ncampgroundID: '" + Campground + "'\n" +
            "totalHumans: 2\nsearchBy: DaysOut\nsearchValue: 7\nshowMonday: true\nshowTuesday: true\nshowWednesday: true\nshowThursday: true\n" +
            "showFriday: true\nshowSaturday: true\nshowSunday: true\nconsecutiveDays: 1\n" + More;

        private string In(string Name) => Path.Join(Folder, Name);

        private readonly Queue<Action> Posted = new Queue<Action>();

        [SetUp]
        public void Reset() => Posted.Clear();

        private FormHost Host() => new FormHost(() => Posted.Enqueue, (Due, Job) => throw new NotSupportedException(), (Interval, Job) => throw new NotSupportedException());

        private static CampgroundFilterChoices Choices(string Id) => new CampgroundFilterChoices(Id, 3,
            new[] { new FilterChoice("Tent", 3), new FilterChoice("RV", 1) }, new[] { new FilterChoice("STANDARD NONELECTRIC", 3) },
            new[] { new FilterChoice("001", 1), new FilterChoice("002", 1) },
            new[] { new FilterChoice("Shade:Yes", 2, "Shade", "Yes"), new FilterChoice("Shade:No", 1, "Shade", "No") });

        private SearchFileViewModel Open(string Text)
        {
            Write(In("Alpha.yaml"), Text);
            FormHost FormsHost = Host();
            var Form = new SearchesViewModel(Folder, () => Now, () => new List<CampgroundPickerEntry> { new CampgroundPickerEntry(UpperPines, "Yosemite National Park") },
                () => new FilterChoiceSource(Id => Choices(Id), () => "db", FormsHost.CapturePost(), Job => { Job(); return Task.CompletedTask; }));
            Form.Show();
            while (Posted.Count > 0)
            {
                Posted.Dequeue()();
            }
            return Form.Files.Single();
        }

        internal const string MatchingHelp = "How the values checked in the include and exclude lists below are matched with a campsite's values. "
            + "Exact match: the whole value must be the same. Contains: part of a value is enough (a campsite type that includes the checked type, "
            + "or a checked equipment or attribute value that includes the campsite's). Campsite names always match exactly. "
            + "Capital letters, spaces and punctuation count either way.";

        [Test]
        public void TheMatchingField_IsMatching_ItsChoicesExactMatchAndContains_AndItsHelpSaysWhatEachMatches()
        {
            SearchFileViewModel File_ = Open(Search());
            Assert.That(File_.Matching.Label, Is.EqualTo("_Matching"));
            Assert.That(File_.Matching.Hint, Is.EqualTo(MatchingHelp));
            Assert.That(File_.Matching.Hint, Does.Not.Contain("preview").And.Not.Contain("0.1.0").And.Not.Contain("filterMatching"));
            Assert.That(File_.Matching.Choices.Select(C => C.Label), Is.EqualTo(new[] { "Contains (not set for this search)", "Exact match", "Contains" }));
            Assert.That(SearchesWording.FiltersHeading, Is.EqualTo("Campsite filters"));
            foreach (SettingField Field in new SettingField[] { File_.IncludeEquipment, File_.ExcludeEquipment, File_.IncludeSites, File_.ExcludeSites,
                File_.IncludeAttributes, File_.ExcludeAttributes, File_.IncludeCampsiteType, File_.ExcludeCampsiteType, File_.Matching,
                File_.DisplayName, File_.Campground, File_.TotalHumans, File_.SearchBy, File_.SearchValue, File_.SearchValueDates, File_.ConsecutiveDays })
            {
                Assert.That(Field.Label, Does.Not.Contain("("), "a label names the setting, never its key: " + Field.Label);
            }
            Assert.That(File_.AutoRun.Label, Is.EqualTo("En_abled (autoRun)"), "D63's term stays");
        }

        // the behavior the words describe is unchanged: a search file without filterMatching still matches with Contains,
        // and its "not set" choice writes nothing; Exact and Contains write themselves; a new search is written with Exact
        [Test]
        public void AKeylessSearch_StillMatchesWithContains_ItsNotSetChoiceWritesNothing_AndEachChoiceWritesItsValue()
        {
            SearchFileViewModel File_ = Open(Search());
            string? Before = File_.Session.Candidate;
            Assert.That(File_.Session.Value("filterMatching"), Is.Null);
            Assert.That(new CampertronConfig().EffectiveFilterMatching, Is.EqualTo(FilterMatchMode.Contains), "without filterMatching a search matches with Contains");
            Assert.That(File_.Matching.Selected, Is.SameAs(File_.Matching.Choices[0]));

            File_.Matching.Selected = File_.Matching.Choices.Single(C => C.Label == "Exact match");
            Assert.That(File_.Session.Candidate, Does.EndWith("consecutiveDays: 1\nfilterMatching: Exact\n"));
            File_.Matching.Selected = File_.Matching.Choices[0];
            Assert.That(File_.IsDirty, Is.False, "\"not set\" takes the edit back");
            Assert.That(File_.Session.Candidate, Is.EqualTo(Before));
            File_.Matching.Selected = File_.Matching.Choices.Single(C => C.Label == "Contains");
            Assert.That(File_.Session.Candidate, Does.EndWith("consecutiveDays: 1\nfilterMatching: Contains\n"));
            File_.Save();
            Assert.That(File_.StatusIsError, Is.False, File_.StatusText);
            Assert.That(Text(In("Alpha.yaml")), Does.EndWith("consecutiveDays: 1\nfilterMatching: Contains\n"));

            Assert.That(SearchFiles.Create(Folder, "Trip", out _).Succeeded, Is.True);
            Assert.That(Text(In("Trip.yaml")), Does.Contain("\nfilterMatching: Exact\n"), "a new search is written with Exact, as before");
        }

        [Test]
        public void AFileThatSaysExactOrContains_OffersOnlyThoseTwo_UnderTheirNewNames()
        {
            SearchFileViewModel Exact = Open(Search("filterMatching: Exact\n"));
            Assert.That(Exact.Matching.Choices.Select(C => C.Label), Is.EqualTo(new[] { "Exact match", "Contains" }));
            Assert.That(Exact.Matching.Selected!.Value, Is.EqualTo(FilterMatchMode.Exact));
            Assert.That(Exact.Matching.Selected!.Label, Is.EqualTo("Exact match"));
        }

        // ---- the source: every word the desktop GUI and the web UI show ----

        // the files whose strings the desktop GUI or the web UI show: the shared form layer, the transfer's and Beam's shared
        // words, and both applications. Kept out, with the reason: WebMode.cs writes the console lines of the --web start
        // (ER-13, ER-38: fixed console lines, not the web UI's words)
        private static readonly string[] Kept = { "CampertronWeb/WebMode.cs" };

        internal static IEnumerable<string> ShownSources()
        {
            string Root = DocumentationTests.RepositoryRoot();
            var Files = new List<string>();
            Files.AddRange(Directory.GetFiles(Path.Join(Root, "CampertronLibrary", "function", "Forms"), "*.cs"));
            // the library's other words both applications show (the interactive console's own words are not in this scan)
            Files.AddRange(Directory.GetFiles(Path.Join(Root, "CampertronLibrary"), "*Wording.cs", SearchOption.AllDirectories)
                .Where(P => !P.Contains(Path.DirectorySeparatorChar + "Interactive" + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                    && !P.Contains(Path.DirectorySeparatorChar + "Forms" + Path.DirectorySeparatorChar, StringComparison.Ordinal)));
            foreach (string App in new[] { "CampertronGUI", "CampertronWeb" })
            {
                Files.AddRange(Directory.GetFiles(Path.Join(Root, App), "*.*", SearchOption.AllDirectories)
                    .Where(P => P.EndsWith(".cs", StringComparison.Ordinal) || P.EndsWith(".axaml", StringComparison.Ordinal) || P.EndsWith(".cshtml", StringComparison.Ordinal))
                    .Where(P => !P.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                        && !P.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal)));
            }
            return Files.Distinct(StringComparer.Ordinal).Select(P => Path.GetRelativePath(Root, P).Replace('\\', '/'))
                .Where(P => !Kept.Contains(P, StringComparer.Ordinal)).OrderBy(P => P, StringComparer.Ordinal);
        }

        // a C# file's string literals (regular, verbatim, interpolated and raw), without its comments and characters
        internal static List<string> CSharpStrings(string Text)
        {
            var Out = new List<string>();
            int I = 0;
            while (I < Text.Length)
            {
                if (string.CompareOrdinal(Text, I, "//", 0, 2) == 0)
                {
                    int End = Text.IndexOf('\n', I);
                    I = End < 0 ? Text.Length : End;
                }
                else if (string.CompareOrdinal(Text, I, "/*", 0, 2) == 0)
                {
                    int End = Text.IndexOf("*/", I + 2, StringComparison.Ordinal);
                    I = End < 0 ? Text.Length : End + 2;
                }
                else if (Text[I] == '\'')
                {
                    int J = I + 1;
                    while (J < Text.Length && Text[J] != '\'')
                    {
                        J += Text[J] == '\\' ? 2 : 1;
                    }
                    I = J + 1;
                }
                else if (Text[I] == '"' || ((Text[I] == '$' || Text[I] == '@') && I + 1 < Text.Length && (Text[I + 1] == '"' || ((Text[I + 1] == '$' || Text[I + 1] == '@') && I + 2 < Text.Length && Text[I + 2] == '"'))))
                {
                    int Quote = Text.IndexOf('"', I);
                    bool Verbatim = Text.Substring(I, Quote - I).Contains('@');
                    if (string.CompareOrdinal(Text, Quote, "\"\"\"", 0, 3) == 0)
                    {
                        int End = Text.IndexOf("\"\"\"", Quote + 3, StringComparison.Ordinal);
                        Out.Add(Text.Substring(Quote + 3, End - Quote - 3));
                        I = End + 3;
                        continue;
                    }
                    var Literal = new StringBuilder();
                    int K = Quote + 1;
                    while (K < Text.Length)
                    {
                        if (Verbatim && string.CompareOrdinal(Text, K, "\"\"", 0, 2) == 0)
                        {
                            Literal.Append('"');
                            K += 2;
                        }
                        else if (!Verbatim && Text[K] == '\\')
                        {
                            Literal.Append(Text, K, Math.Min(2, Text.Length - K));
                            K += 2;
                        }
                        else if (Text[K] == '"')
                        {
                            break;
                        }
                        else
                        {
                            Literal.Append(Text[K]);
                            K++;
                        }
                    }
                    Out.Add(Literal.ToString());
                    I = K + 1;
                }
                else
                {
                    I++;
                }
            }
            return Out;
        }

        // what a file shows: a C# file's strings, an Avalonia view's attribute values (not its bindings), a Razor page's text
        // without its Razor comments and its comment lines
        internal static List<string> ShownStrings(string RelativePath, string Text)
        {
            if (RelativePath.EndsWith(".cs", StringComparison.Ordinal))
            {
                return CSharpStrings(Text);
            }
            if (RelativePath.EndsWith(".axaml", StringComparison.Ordinal))
            {
                string Uncommented = Regex.Replace(Text, "<!--.*?-->", string.Empty, RegexOptions.Singleline);
                return Regex.Matches(Uncommented, "=\"([^\"]*)\"").Select(M => M.Groups[1].Value).Where(V => !V.StartsWith('{')).ToList();
            }
            string Page = Regex.Replace(Text, @"@\*.*?\*@", string.Empty, RegexOptions.Singleline);
            return new List<string> { Regex.Replace(Page, @"(?m)^\s*//.*$", string.Empty) };
        }

        internal static readonly (string Kind, Regex Pattern)[] Defects =
        {
            ("a version", new Regex(@"0\.1\.0|preview\.\d|before v?0\.\d|older versions?|earlier versions?", RegexOptions.CultureInvariant)),
            ("an internal name", new Regex(@"\b[Ee]mail mode\b|\b[Nn]tfy mode\b|\b[Ww]eb mode\b|unattended monitoring|Camp\.History", RegexOptions.CultureInvariant)),
            // a camelCase key in parentheses, but D63's "(autoRun)"; a key with its value, such as "(autoRun: false)"
            ("a key in a label", new Regex(@"\((?!autoRun\))[a-z]+[A-Z][A-Za-z]*(: \w+)?\)|\((autoRun|enabled): (true|false)\)", RegexOptions.CultureInvariant)),
            ("outputTo in a sentence", new Regex(@"\boutputTo[: ]+\w|\w[ ']+outputTo\b|outputTo's", RegexOptions.CultureInvariant)),
        };

        internal static List<string> DefectsIn(string RelativePath, string Text)
        {
            var Found = new List<string>();
            foreach (string Shown in ShownStrings(RelativePath, Text))
            {
                foreach ((string Kind, Regex Pattern) in Defects)
                {
                    foreach (Match M in Pattern.Matches(Shown))
                    {
                        Found.Add(RelativePath + ": " + Kind + " (“" + M.Value + "”)");
                    }
                }
            }
            return Found;
        }

        [Test]
        public void TheDesktopGuisAndTheWebUIsWords_NameNoKeyInALabel_NoVersion_AndNoInternalName()
        {
            string Root = DocumentationTests.RepositoryRoot();
            List<string> Sources = ShownSources().ToList();
            Assert.That(Sources, Has.Some.EqualTo("CampertronLibrary/function/Forms/SearchFileViewModel.cs").And.Some.EqualTo("CampertronGUI/Views/EmailSettingsView.axaml")
                .And.Some.EqualTo("CampertronWeb/Pages/Results.cshtml").And.Some.EqualTo("CampertronWeb/WebMonitoringWording.cs")
                .And.Some.EqualTo("CampertronLibrary/function/Base/StayWording.cs").And.Some.EqualTo("CampertronLibrary/function/Transfer/Apply/TransferImportWording.cs"),
                "the scan reads the shared forms, the library's other shown words and both applications");
            List<string> Found = Sources.SelectMany(P => DefectsIn(P, File.ReadAllText(Path.Join(Root, P)))).ToList();
            Assert.That(Found, Is.Empty, string.Join("\n", Found));
        }

        // the scan finds each kind of defect it guards against, in each kind of file, and leaves the code's own keys alone
        [Test]
        public void TheScan_FindsEachDefect_InEachKindOfFile_AndNotAKeyTheCodeUses()
        {
            Assert.That(DefectsIn("A.cs", "string L = \"_Matching (filterMatching)\"; // email mode in a comment"), Is.EqualTo(new[] { "A.cs: a key in a label (“(filterMatching)”)" }));
            Assert.That(DefectsIn("A.cs", "var H = $\"the matching of searches written before 0.1.0-preview.2 {X}\";"),
                Is.EqualTo(new[] { "A.cs: a version (“before 0.1”)", "A.cs: a version (“preview.2”)" }));
            Assert.That(DefectsIn("A.cs", "const string W = \"as in 0.1.0\";"), Is.EqualTo(new[] { "A.cs: a version (“0.1.0”)" }));
            Assert.That(DefectsIn("A.cs", "const string S = @\"Email mode reads \"\"it\"\".\"; char C = '\"';"), Is.EqualTo(new[] { "A.cs: an internal name (“Email mode”)" }));
            Assert.That(DefectsIn("A.axaml", "<Button Content=\"Remove\" ToolTip.Tip=\"recorded in Camp.History\" Text=\"{Binding Hint}\"/><!-- web mode -->"),
                Is.EqualTo(new[] { "A.axaml: an internal name (“Camp.History”)" }));
            Assert.That(DefectsIn("A.cshtml", "@* web mode *@\n    // web mode\n<a>Choose outputTo in General.yaml</a>"), Is.EqualTo(new[] { "A.cshtml: outputTo in a sentence (“e outputTo”)" }));
            Assert.That(DefectsIn("A.cs", "string L = \"Stay at one campsite (stayAtOneCampsite)\", V = \"Not enabled (autoRun: false)\";"),
                Is.EqualTo(new[] { "A.cs: a key in a label (“(stayAtOneCampsite)”)", "A.cs: a key in a label (“(autoRun: false)”)" }));
            Assert.That(DefectsIn("A.cs", "Session.Value(\"outputTo\"); Session.Set(\"filterMatching\", Mode); string Ok = \"Enabled (autoRun)\", Plain = \"(see below)\";"), Is.Empty);
        }
    }
}
