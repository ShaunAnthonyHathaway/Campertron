using System.Text.Json;
using System.Text.RegularExpressions;

namespace CampertronWebTests
{
    // The README's table of interfaces, "Choose an interface", drawn as GitHub draws it (record §GR): headless Chrome
    // (Chrome.cs: a profile of its own, nothing beyond the loopback address; here not even that: the page is written into
    // about:blank) lays out the table README.md holds with GitHub's own rules for a README's text, tables and inline code,
    // as the repository's page computed them on 2026-12-10 (Rules, below; GitHub's web font left out, its fallbacks kept),
    // in GitHub's light and dark colors, at the widths GitHub gives a README: 838 CSS pixels on the repository's page from a
    // 1280-pixel window up, 861 and 1012 on README.md's own page at 1280 and 1920; and narrower, 582 at 1024, 406 at 768 and
    // 324 on a phone 390 wide. GitHub's inline code breaks after a space or a hyphen (`white-space: break-spaces`), so only
    // the column's width keeps a command whole: at a desktop's width each command is on one line, at its own size, Start it
    // has its share and Best for keeps at least two fifths of the table; narrower, Best for keeps two fifths, a phone sees the
    // table as GitHub's own sizing lays it out (the same table without Start it's width, as the Markdown table was), and the
    // page never scrolls sideways.
    // Evidence only, not GitHub itself: the record keeps what the repository's page showed (§GR). What the table holds:
    // CampertronUnitTests' ReadmeInterfacesTableTests.
    [NonParallelizable]
    public class ReadmeTableBrowserTests
    {
        // GitHub's rules that decide this table's layout and colors (its markdown body, tables, cells, rows and inline code)
        private const string Rules =
            ":root { color-scheme: light; --fg: #1f2328; --page: #ffffff; --border: #d1d9e0; --row: rgba(209, 217, 224, 0.7); --even: #f6f8fa; --code: rgba(129, 139, 152, 0.12); --link: #0969da; }" +
            "@media (prefers-color-scheme: dark) { :root { color-scheme: dark; --fg: #f0f6fc; --page: #0d1117; --border: #3d444d; --row: rgba(61, 68, 77, 0.7); --even: #151b23; --code: rgba(101, 108, 118, 0.2); --link: #4493f8; } }" +
            "html, body { margin: 0; padding: 0; background: var(--page); color: var(--fg); }" +
            ".markdown-body { box-sizing: border-box; margin: 0 auto; font-family: -apple-system, BlinkMacSystemFont, \"Segoe UI\", \"Noto Sans\", Helvetica, Arial, sans-serif; font-size: 16px; line-height: 1.5; word-wrap: break-word; }" +
            ".markdown-body table { border-spacing: 0; border-collapse: collapse; display: block; width: max-content; max-width: 100%; overflow: auto; margin: 0 0 16px; }" +
            ".markdown-body table th { font-weight: 600; }" +
            ".markdown-body table th, .markdown-body table td { padding: 6px 13px; border: 1px solid var(--border); }" +
            ".markdown-body table tr { background-color: var(--page); border-top: 1px solid var(--row); }" +
            ".markdown-body table tr:nth-child(2n) { background-color: var(--even); }" +
            ".markdown-body code { padding: .2em .4em; margin: 0; font-size: 85%; white-space: break-spaces; background-color: var(--code); border-radius: 6px; " +
            "font-family: ui-monospace, SFMono-Regular, \"SF Mono\", Menlo, Consolas, \"Liberation Mono\", monospace; }" +
            ".markdown-body a { color: var(--link); }";

        // GitHub's window and the README's width in it
        private static readonly (int Window, int Width)[] Desktops = { (1280, 838), (1280, 861), (1920, 1012) };
        private static readonly (int Window, int Width)[] Narrower = { (1024, 582), (768, 406), (390, 324) };
        private static readonly string[] Schemes = { "light", "dark" };

        private static string RepositoryRoot()
        {
            var Here = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (!File.Exists(Path.Join(Here.FullName, "Campertron.sln")))
            {
                Here = Here.Parent ?? throw new AssertionException("the repository above the test folder");
            }
            return Here.FullName;
        }

        // the README's one table under "Choose an interface"
        internal static string Table()
        {
            string Readme = File.ReadAllText(Path.Join(RepositoryRoot(), "README.md")).Replace("\r\n", "\n");
            int Section = Readme.IndexOf("\n## Choose an interface\n", StringComparison.Ordinal);
            Assert.That(Section, Is.GreaterThanOrEqualTo(0), "README.md has its section Choose an interface");
            int End = Readme.IndexOf("\n## ", Section + 1, StringComparison.Ordinal);
            string Text = Readme.Substring(Section, (End < 0 ? Readme.Length : End) - Section);
            int Start = Text.IndexOf("<table>", StringComparison.Ordinal);
            int Close = Text.IndexOf("</table>", StringComparison.Ordinal);
            Assert.That(Start >= 0 && Close > Start, Is.True, "the section holds its table");
            return Text.Substring(Start, Close + "</table>".Length - Start);
        }

        private static string Page(string Table, int Width) =>
            "<!DOCTYPE html><html lang=\"en\"><head><meta charset=\"utf-8\"><title>README</title><style>" + Rules + "</style></head>" +
            "<body><article class=\"markdown-body\" style=\"width: " + Width + "px\">" + Table + "</article></body></html>";

        private sealed record Layout(double Table, double TableScroll, double TableClient, double PageScroll, double PageClient, double[] Columns,
            string[] Commands, int[] Lines, string[] Sizes, string OtherCode, bool CellsFit, string CodeColor, string Background);

        // the table drawn at a window's and a README's width, in a scheme, and measured
        private static async Task<Layout> Draw(Chrome B, string Table, int Window, int Width, string Scheme)
        {
            await B.Send("Emulation.setDeviceMetricsOverride", new { width = Window, height = 900, deviceScaleFactor = 1, mobile = false });
            await B.Send("Emulation.setEmulatedMedia", new { features = new[] { new { name = "prefers-color-scheme", value = Scheme } } });
            await B.Evaluate("(function () { document.open(); document.write(" + JsonSerializer.Serialize(Page(Table, Width)) + "); document.close(); " +
                "return document.fonts.ready.then(function () { return 1; }); })()");
            JsonElement M = await B.Evaluate("(function () { var t = document.querySelector('table'); var w = function (e) { return e.getBoundingClientRect().width; };" +
                "var rows = Array.prototype.slice.call(t.tBodies[0].rows); var code = rows.map(function (r) { return r.cells[1].querySelector('code'); });" +
                "var cells = Array.prototype.slice.call(t.querySelectorAll('th, td'));" +
                "return { table: w(t), tableScroll: t.scrollWidth, tableClient: t.clientWidth, pageScroll: document.documentElement.scrollWidth, pageClient: document.documentElement.clientWidth," +
                "columns: Array.prototype.map.call(t.tHead.rows[0].cells, w), commands: code.map(function (c) { return c.textContent; })," +
                "lines: code.map(function (c) { return c.getClientRects().length; }), sizes: code.map(function (c) { return getComputedStyle(c).fontSize; })," +
                "other: getComputedStyle(rows[3].cells[2].querySelector('code')).fontSize, fit: cells.every(function (c) { return c.scrollWidth <= c.clientWidth + 1; })," +
                "color: getComputedStyle(code[1]).color, background: getComputedStyle(document.body).backgroundColor }; })()");
            return new Layout(M.GetProperty("table").GetDouble(), M.GetProperty("tableScroll").GetDouble(), M.GetProperty("tableClient").GetDouble(),
                M.GetProperty("pageScroll").GetDouble(), M.GetProperty("pageClient").GetDouble(),
                M.GetProperty("columns").EnumerateArray().Select(E => E.GetDouble()).ToArray(),
                M.GetProperty("commands").EnumerateArray().Select(E => E.GetString()!).ToArray(),
                M.GetProperty("lines").EnumerateArray().Select(E => E.GetInt32()).ToArray(),
                M.GetProperty("sizes").EnumerateArray().Select(E => E.GetString()!).ToArray(),
                M.GetProperty("other").GetString()!, M.GetProperty("fit").GetBoolean(), M.GetProperty("color").GetString()!, M.GetProperty("background").GetString()!);
        }

        // each command the table starts, at a desktop's widths, in both schemes: on one line, at the size of the table's other code
        [TestCase("CampertronGUI")]
        [TestCase("CampertronConsole --web")]
        [TestCase("CampertronConsole")]
        [TestCase("CampertronConsole --monitor")]
        [TestCase("CampertronConsole --classic")]
        public async Task AtADesktopsWidth_TheCommandIsOnOneLine_AtItsOwnSize(string Command)
        {
            string Table_ = Table();
            await using Chrome B = await Chrome.Start(1280, 900);
            foreach ((int Window, int Width) in Desktops)
            {
                foreach (string Scheme in Schemes)
                {
                    Layout L = await Draw(B, Table_, Window, Width, Scheme);
                    string At = Command + " at " + Width + " CSS pixels (a " + Window + "-pixel window), " + Scheme + ": ";
                    int Row = Array.IndexOf(L.Commands, Command);
                    Assert.That(Row, Is.GreaterThanOrEqualTo(0), At + "the command is one code element of the Start it column: " + string.Join(", ", L.Commands));
                    Assert.That(L.Lines[Row], Is.EqualTo(1), At + "the command is on one line");
                    Assert.That(L.Sizes[Row], Is.EqualTo("13.6px").And.EqualTo(L.OtherCode), At + "the command is at GitHub's size for code (85% of 16 pixels), the table's other code's");
                }
            }
        }

        // the columns at a desktop's widths: Start it its share, Best for at least two fifths, every cell's text inside its cell,
        // the table without a scroll bar of its own and the page without one sideways, the same in both schemes
        [Test]
        public async Task AtADesktopsWidth_StartItHasItsShare_BestForKeepsItsRoom_AndNothingScrolls()
        {
            string Table_ = Table();
            await using Chrome B = await Chrome.Start(1280, 900);
            foreach ((int Window, int Width) in Desktops)
            {
                var Drawn = new List<Layout>();
                foreach (string Scheme in Schemes)
                {
                    Layout L = await Draw(B, Table_, Window, Width, Scheme);
                    string At = Width + " CSS pixels (a " + Window + "-pixel window), " + Scheme + ": ";
                    Assert.That(L.Table, Is.EqualTo(Width).Within(1), At + "the table is as wide as the README");
                    Assert.That(L.Columns[1], Is.GreaterThanOrEqualTo(0.33 * Width), At + "Start it's share (" + L.Columns[1] + ")");
                    Assert.That(L.Columns[2], Is.GreaterThanOrEqualTo(0.40 * Width), At + "Best for keeps at least two fifths (" + L.Columns[2] + ")");
                    Assert.That(L.CellsFit, Is.True, At + "every cell's text is inside its cell");
                    Assert.That(L.TableScroll, Is.LessThanOrEqualTo(L.TableClient), At + "the table has no scroll bar of its own");
                    Assert.That(L.PageScroll, Is.LessThanOrEqualTo(L.PageClient), At + "the page does not scroll sideways");
                    Drawn.Add(L);
                }
                Assert.That(Drawn[1].Columns, Is.EqualTo(Drawn[0].Columns), Width + ": the dark theme lays the table out as the light one");
                Assert.That(Drawn.Select(L => L.Background).Distinct().Count(), Is.EqualTo(2), Width + ": each scheme is drawn in its own colors");
                Assert.That(Drawn.Select(L => L.CodeColor).Distinct().Count(), Is.EqualTo(2), Width + ": a command's text follows the scheme");
            }
        }

        // narrower than a desktop the commands may wrap, as any text does: between a phone's width and a desktop's Best for keeps
        // two fifths of the table (a share of the table gives Start it a little of Best for's room there, a fixed width would
        // give it more), on a phone the table is laid out as GitHub's own sizing lays it out (the same table without Start it's
        // width, as the Markdown table was), and the page never scrolls sideways (a table wider than a phone scrolls inside
        // itself, as every table GitHub draws does)
        [Test]
        public async Task NarrowerThanADesktop_BestForKeepsItsRoom_APhoneSeesGitHubsOwnLayout_AndThePageNeverScrollsSideways()
        {
            string Table_ = Table();
            string Sized = Regex.Replace(Table_, " width=\"\\d+%\"", string.Empty);
            Assert.That(Sized, Is.Not.EqualTo(Table_), "the table without Start it's width, for comparison");
            await using Chrome B = await Chrome.Start(1024, 900);
            foreach ((int Window, int Width) in Narrower)
            {
                foreach (string Scheme in Schemes)
                {
                    Layout L = await Draw(B, Table_, Window, Width, Scheme);
                    Layout Own = await Draw(B, Sized, Window, Width, Scheme);
                    string At = Width + " CSS pixels (a " + Window + "-pixel window), " + Scheme + ": ";
                    if (Window < 1000)
                    {
                        Assert.That(L.Columns, Is.EqualTo(Own.Columns).Within(1), At + "a phone sees the table as GitHub's own sizing lays it out");
                    }
                    else
                    {
                        Assert.That(L.Columns[2], Is.GreaterThanOrEqualTo(0.40 * Width), At + "Best for keeps two fifths (" + L.Columns[2] + "; GitHub's own sizing " + Own.Columns[2] + ")");
                    }
                    Assert.That(L.PageScroll, Is.LessThanOrEqualTo(L.PageClient), At + "the page does not scroll sideways");
                    Assert.That(L.Sizes.Distinct(), Is.EqualTo(new[] { "13.6px" }), At + "every command at GitHub's size for code");
                }
            }
        }
    }
}
