using System.Text.RegularExpressions;

namespace CampertronWebTests
{
    // v0.6.0's PR 4 (PS-16): the console's own process on a real pseudo-terminal of 80 columns and 24 rows, the size of a
    // common terminal window. The keys are the bytes a terminal sends (an arrow's escape sequence, a carriage return), read by
    // the console's own key reader. A paged list, the search files of an export, is shown in a part the 24 rows can mark
    // (PS-14, corrected by PR 3): Down marks its first file, Enter takes it, a number still works, and the next part is marked
    // the same way. The scripted-terminal tests of the same list are ParitySyncConsoleKeyboardTests and
    // InteractiveChoiceMarkerTests' PS14 tests (the unit suite); this is the one run that is not scripted.
    // Linux only (util-linux script(1)); a temporary settings folder; nothing exported, written, sent or refreshed.
    [NonParallelizable]
    public class ParitySyncTerminalTests
    {
        private const string Down = "\u001b[B";
        private const string ChooseSearches = "Choose the search files (a number includes or leaves out)";
        private const int Files = 30;

        // the settings folder: General.yaml and thirty search files, none with a secret
        private static void Settings(ConsoleProcess Console)
        {
            Directory.CreateDirectory(Console.Settings);
            File.WriteAllText(Path.Join(Console.Settings, "General.yaml"), "outputTo: Console\nrefreshRidbDataDayInterval: 30\nautoRefresh: false\n");
            for (int At = 1; At <= Files; At++)
            {
                string Number = At.ToString("00", System.Globalization.CultureInfo.InvariantCulture);
                File.WriteAllText(Path.Join(Console.Settings, "Trip" + Number + ".yaml"), "displayName: Trip " + Number + "\nautoRun: false\ncampgroundID: '232447'\n");
            }
        }

        // the output without the keypad mode's switches and the colors, with Unix line ends
        private static string Plain(string Out) =>
            Regex.Replace(Out.Replace("\u001b[?1h\u001b=", "").Replace("\u001b[?1l\u001b>", "").Replace("\r\n", "\n"), "\u001b\\[[0-9;]*m", "");

        // the parts of the search files shown so far: the first and the last file of each, and how many there are
        private static List<(int First, int Last)> Parts(string Out) =>
            Regex.Matches(Plain(Out), @"Search files (\d+) to (\d+) of " + Files + @"\.").Select(M => (int.Parse(M.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture),
                int.Parse(M.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture))).ToList();

        // waits until the list's question has been asked Times times
        private static void Asked(ConsoleProcess Console, int Times) =>
            Assert.That(Console.WaitUntil(Out => ConsoleProcess.Occurrences(Out, ChooseSearches) >= Times), Is.True, "the search files were asked for (" + Times + "): " + Console.Out);

        [Test]
        public void OnARealTerminalOf24Rows_APagedListsPartsAreMarkedByTheArrowKeys_EnterTakesTheMark_AndANumberStillWorks()
        {
            using ConsoleProcess Console = ConsoleBeamProcessTests.OnTerminal();
            Settings(Console);
            List<string> Before = ConsoleProcess.Snapshot(Console.Settings);
            int Pages = 0;
            Console.StartOnTerminalThenSettings(new[] { "--interactive" }, 80, 24, ("TERM", "xterm-256color"), ("NO_COLOR", "1"));
            Assert.That(Console.WaitFor("rows 24; columns 80;"), Is.True, "the terminal has 24 rows and 80 columns: " + Console.Out);

            // by numbers to the list: Export and Import, Export settings, the search files
            ConsoleBeamProcessTests.Answer(Console, ref Pages, ConsoleBeamProcessTests.Choose, "9\r");
            ConsoleBeamProcessTests.AnswerChoice(Console, ref Pages, "Export settings");
            ConsoleBeamProcessTests.AnswerChoice(Console, ref Pages, "Search files: " + Files + " of " + Files + " included");
            Asked(Console, 1);
            (int First, int Last) Part = Parts(Console.Out).Last();
            Assert.That(Part.First, Is.EqualTo(1));
            Assert.That(Part.Last, Is.InRange(5, 24).And.LessThan(25), "the part is one the 24 rows can mark, not the 25 of a tall screen: " + Part.Last);
            Assert.That(Plain(Console.Out), Does.Not.Contain("> 1. Trip01.yaml"), "nothing is marked before a key (a list of chosen entries)");

            // the first part: the arrow's own bytes mark the first file, and Enter leaves it out
            Console.Type("x\u007f");
            Console.Type(Down);
            Assert.That(Console.WaitFor("> 1. Trip01.yaml: included"), Is.True, "Down marked the first file: " + Console.Out);
            Console.Type("\r");
            Assert.That(Console.WaitFor("  1. Trip01.yaml: left out"), Is.True, "Enter took the marked file: " + Console.Out);
            Asked(Console, 2);

            // a number still works on the same screen: the second file
            Console.Type("2\r");
            Assert.That(Console.WaitFor("  2. Trip02.yaml: left out"), Is.True, "a number took its file: " + Console.Out);
            Asked(Console, 3);

            // the next part is marked the same way
            Console.Type(ConsoleBeamProcessTests.Number(Console, "Show the next search files") + "\r");
            Asked(Console, 4);
            (int First, int Last) Next = Parts(Console.Out).Last();
            Assert.That(Next.First, Is.EqualTo(Part.Last + 1), "the next part begins after the first");
            string NextFile = "Trip" + Next.First.ToString("00", System.Globalization.CultureInfo.InvariantCulture) + ".yaml";
            Console.Type("x\u007f");
            Console.Type(Down);
            Assert.That(Console.WaitFor("> 1. " + NextFile + ": included"), Is.True, "Down marked the next part's first file: " + Console.Out);
            Console.Type("\r");
            Assert.That(Console.WaitFor("  1. " + NextFile + ": left out"), Is.True, "Enter took it: " + Console.Out);
            Asked(Console, 5);

            // Done: three files are left out, and nothing is exported
            Console.Type(ConsoleBeamProcessTests.Number(Console, "Done") + "\r");
            Assert.That(Console.WaitFor("Search files: " + (Files - 3) + " of " + Files + " included"), Is.True, "the three files the keys chose are left out: " + Console.Out);
            // Esc leaves the export for Export and Import's menu; from there by numbers to the main menu and out
            Console.Type("\u001b");
            ConsoleBeamProcessTests.Answer(Console, ref Pages, "Choose a number from 1 to 5: ", "5\r", 2);
            ConsoleBeamProcessTests.Answer(Console, ref Pages, ConsoleBeamProcessTests.Choose, "11\r", 2);
            Assert.That(Console.WaitFor("CONSOLE-EXIT="), Is.True, "the console ended: " + Console.Out);
            Console.Exit();

            string Out = Console.Out.Replace("\r\n", "\n");
            Assert.That(Regex.Match(Out, @"\nCONSOLE-EXIT=(\d+)").Groups[1].Value, Is.EqualTo("0"), "ended in order: " + Out);
            // every file was shown once, in order, over the parts
            List<(int First, int Last)> Shown = Parts(Out).Distinct().ToList();
            Assert.That(Shown.First().First, Is.EqualTo(1));
            Assert.That(Shown.Zip(Shown.Skip(1), (A, B) => B.First == A.Last + 1), Has.All.True, "each part begins after the one before it");
            Assert.That(ConsoleProcess.Snapshot(Console.Settings), Is.EqualTo(Before), "nothing written");
            Assert.That(Console.ConsolePid(), Is.Null, "no console left");
        }
    }
}
