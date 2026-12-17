using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // The README's table of interfaces, "Choose an interface" (record §GR): GitHub draws README.md, and its own styles give
    // inline code `white-space: break-spaces`, so a break may come after a command's space or its hyphens. As a Markdown table,
    // whose columns GitHub sizes by their content alone, its Start it column was 213 of 838 CSS pixels on the repository's page
    // at 1280 and wider, and `CampertronConsole --web`, `--monitor` and `--classic` broke between the program and its argument.
    // Since §GR the table is HTML, with only what GitHub's renderer keeps (checked through its Markdown API): each header cell
    // with its scope, and Start it with a width of 35% of the table, a share (never a fixed width, which takes Best for's room
    // between a phone's width and a desktop's); Interface and Best for size by their content, as before. Each command is one
    // code element, whole, with one plain space between the program and its argument: no break, no break-preventing
    // character, no second element, no smaller text. What the table says and links is what it said as Markdown.
    // The layout itself, at GitHub's widths in a browser: CampertronWebTests' ReadmeTableBrowserTests.
    public class ReadmeInterfacesTableTests
    {
        // each row: the interface, its Start it cell exactly, and the commands the cell holds
        internal static readonly (string Interface, string Start, string[] Commands)[] Starts =
        {
            ("Desktop app", "<code>CampertronGUI</code>", new[] { "CampertronGUI" }),
            ("Web UI", "<code>CampertronConsole --web</code>", new[] { "CampertronConsole --web" }),
            ("Interactive console", "<code>CampertronConsole</code> in a terminal", new[] { "CampertronConsole" }),
            ("Unattended Monitoring", "<code>CampertronConsole --monitor</code>", new[] { "CampertronConsole --monitor" }),
            ("Classic console", "<code>CampertronConsole --classic</code>", new[] { "CampertronConsole --classic" }),
            ("Docker", "the <code>campertronconsole</code> image", new[] { "campertronconsole" }),
        };

        // the README's section, from its heading to the next one
        internal static string Section()
        {
            string Readme = DocumentationTests.Read("README.md");
            int Start = Readme.IndexOf("\n## Choose an interface\n", StringComparison.Ordinal);
            Assert.That(Start, Is.GreaterThanOrEqualTo(0), "README.md has its section Choose an interface");
            int End = Readme.IndexOf("\n## ", Start + 1, StringComparison.Ordinal);
            return Readme.Substring(Start, (End < 0 ? Readme.Length : End) - Start);
        }

        // the section's one table, as README.md has it
        internal static string Table()
        {
            string Text = Section();
            Assert.That(Regex.Matches(Text, "<table>").Count, Is.EqualTo(1), "the section holds one table");
            Assert.That(Regex.Matches(Text, "</table>").Count, Is.EqualTo(1), "the section's table is closed once");
            int Start = Text.IndexOf("<table>", StringComparison.Ordinal);
            int End = Text.IndexOf("</table>", StringComparison.Ordinal) + "</table>".Length;
            return Text.Substring(Start, End - Start);
        }

        private static List<string> Rows(string Part) => Regex.Matches(Part, "<tr>(.*?)</tr>", RegexOptions.Singleline).Select(M => M.Groups[1].Value).ToList();

        private static List<(string Open, string Inner)> Cells(string Row) =>
            Regex.Matches(Row, "(<t[hd][^>]*>)(.*?)</t[hd]>", RegexOptions.Singleline).Select(M => (M.Groups[1].Value, M.Groups[2].Value)).ToList();

        private static string Body(string Table) => Table.Substring(Table.IndexOf("<tbody>", StringComparison.Ordinal));

        [Test]
        public void TheTable_IsOneHtmlTableOfThreeColumns_WithItsHeaderCellsAndSixRows()
        {
            string Text = Section();
            Assert.That(Text.Split('\n').Where(L => L.TrimStart().StartsWith('|')), Is.Empty, "no Markdown table: GitHub would size its columns by their content alone");
            string Table_ = Table();
            Assert.That(Regex.Matches(Table_, "<thead>").Count, Is.EqualTo(1), "one header");
            Assert.That(Regex.Matches(Table_, "<tbody>").Count, Is.EqualTo(1), "one body");
            string Head = Table_.Substring(0, Table_.IndexOf("<tbody>", StringComparison.Ordinal));
            List<string> HeadRows = Rows(Head);
            Assert.That(HeadRows, Has.Count.EqualTo(1), "one header row");
            List<(string Open, string Inner)> Header = Cells(HeadRows[0]);
            Assert.That(Header.Select(C => C.Inner), Is.EqualTo(new[] { "Interface", "Start it", "Best for" }), "the three columns, in their order");
            Assert.That(Header.Select(C => C.Open.StartsWith("<th ", StringComparison.Ordinal) && C.Open.Contains("scope=\"col\"", StringComparison.Ordinal)), Has.All.True,
                "each header cell is a column's header");
            Assert.That(Header[0].Open, Is.EqualTo("<th scope=\"col\">"), "Interface sizes by its content");
            Assert.That(Header[2].Open, Is.EqualTo("<th scope=\"col\">"), "Best for sizes by its content and takes the rest");
            List<string> Body_ = Rows(Body(Table_));
            Assert.That(Body_, Has.Count.EqualTo(Starts.Length), "a row for each interface");
            for (int Index = 0; Index < Starts.Length; Index++)
            {
                List<(string Open, string Inner)> Row = Cells(Body_[Index]);
                Assert.That(Row.Select(C => C.Open), Is.EqualTo(new[] { "<td>", "<td>", "<td>" }), "row " + (Index + 1) + " has three cells");
                Assert.That(Row[0].Inner, Is.EqualTo("<strong>" + Starts[Index].Interface + "</strong>"), "row " + (Index + 1) + "'s interface");
            }
        }

        // Start it's width: a share of the table, wide enough for the longest command at a desktop's width (it needs about 260 of
        // the 838 CSS pixels GitHub gives a README from 1280 up, 31%), and leaving Best for at least half of what is left
        [Test]
        public void StartIt_HasAShareOfTheTable_NeverAFixedWidth()
        {
            string Head = Table().Substring(0, Table().IndexOf("<tbody>", StringComparison.Ordinal));
            Match Width = Regex.Match(Head, "<th scope=\"col\" width=\"(\\d+)%\">Start it</th>");
            Assert.That(Width.Success, Is.True, "Start it's header cell has a percentage width: " + Head);
            int Share = int.Parse(Width.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
            Assert.That(Share, Is.InRange(33, 40), "Start it's share of the table");
            Assert.That(Regex.Matches(Table(), "width=").Count, Is.EqualTo(1), "Start it's is the table's one width");
        }

        [TestCaseSource(nameof(StartCases))]
        public void EachStart_IsOneWholeCommand_InOneCodeElement(int Index)
        {
            (string Interface, string Start, string[] Commands) = Starts[Index];
            List<(string Open, string Inner)> Row = Cells(Rows(Body(Table()))[Index]);
            string Cell = Row[1].Inner;
            Assert.That(Cell, Is.EqualTo(Start), Interface + "'s Start it cell");
            List<string> Codes = Regex.Matches(Cell, "<code>(.*?)</code>", RegexOptions.Singleline).Select(M => M.Groups[1].Value).ToList();
            Assert.That(Codes, Is.EqualTo(Commands), Interface + ": each command is one code element, whole");
            foreach (string Command in Codes)
            {
                Assert.That(Command, Does.Match("^[A-Za-z]+( --[a-z]+)?$"), Interface + ": the program, then one plain space and its argument, nothing else: " + Command);
            }
        }

        private static IEnumerable<TestCaseData> StartCases() =>
            Starts.Select((S, Index) => new TestCaseData(Index).SetArgDisplayNames(S.Interface));

        // what would keep a command on one line by a trick, or break it, or make it smaller: none is in the table
        [Test]
        public void TheTable_HoldsNoBreakNoBreakPreventingCharacterAndNothingSmaller()
        {
            string Table_ = Table();
            foreach (string Trick in new[] { "<br", "<wbr", "&nbsp;", "&#160;", "&#xa0;", "&#xA0;", "\u00A0", "\u2011", "\u200B", "\u200C", "\u200D", "\u2060", "\uFEFF",
                "style=", "class=", "nowrap", "<small", "<sub", "<sup", "<font", "<big", "<kbd", "<nobr", "<col", "<pre", "  " })
            {
                //ordinal: a comparison by culture ignores the zero-width characters
                Assert.That(Table_.Contains(Trick, StringComparison.Ordinal), Is.False, "the table holds no U+" + string.Join(" U+", Trick.Select(C => ((int)C).ToString("X4"))) + " (" + Trick.Trim() + ")");
            }
        }

        // what the table says and links is what its Markdown said (the Best for cells exactly, with their guides)
        [Test]
        public void TheTable_SaysAndLinksWhatItsMarkdownDid()
        {
            List<string> Body_ = Rows(Body(Table()));
            string[] BestFor =
            {
                "Setting everything up and monitoring on a computer with a desktop, while its window is open. <a href=\"docs/desktop.md\">Guide</a>",
                "A computer or server that stays on, managed from a browser on your home network. <a href=\"docs/web-ui.md\">Guide</a>",
                "Everything in a terminal, with numbered menus: for a computer without a desktop, or over SSH. <a href=\"docs/console.md\">Guide</a>",
                "The Monitoring alone, without a menu: for a service, a scheduled task or a container. It needs <code>outputTo: Email</code>, <code>Ntfy</code> or <code>Notifications</code>. "
                    + "<a href=\"docs/console.md#unattended-monitoring\">Guide</a>",
                "A small menu to search now, or with the same <code>outputTo</code> the Monitoring (also <code>CampertronConsole</code> without a terminal). "
                    + "<a href=\"docs/console.md#the-classic-console\">Guide</a>",
                "Unattended monitoring or the web UI on a server. <a href=\"docs/docker.md\">Guide</a>",
            };
            Assert.That(Body_.Select(R => Cells(R)[2].Inner), Is.EqualTo(BestFor), "each interface's Best for, as the Markdown table had it (since §IB with the third output that monitors)");
            foreach (string Href in Regex.Matches(Table(), "href=\"([^\"#]+)").Select(M => M.Groups[1].Value))
            {
                Assert.That(File.Exists(DocumentationTests.Repo(Href.Split('/'))), Is.True, Href + " is a guide of the repository");
            }
        }
    }
}
