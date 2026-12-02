using System.Text.RegularExpressions;
using static CampertronWebTests.ConsoleBeamProcessTests;

namespace CampertronWebTests
{
    // CI #468 (docs/ai-context/history/validation/ey_v0.4.0.md §EZ): the console writes a long sentence as wrapped lines, each a
    // write of its own, so a test's reader can hold the first line a moment before the last. TwoConsoles_OneReceives_… waited for
    // the delivery sentence's first words alone and then asserted the whole sentence at once, which failed when the last line came
    // after that look. These tests drive the whole-sentence wait (ConsoleBeamProcessTests.WaitForWhole) with a scripted output, a
    // look at a time, so no clock or scheduling decides them; and a guard finds the old two steps anywhere in this suite.
    public class ConsoleWrappedSentenceTests
    {
        private const string Sentence = "Info: The receiver has the settings. They are applied only if the person at the receiver confirms them there.";
        private const string FirstWords = "Info: The receiver has the settings.";
        // as CI #468's sender wrote it on its terminal: the first line, then the wrapped part (two spaces), each ended by CRLF
        private const string FirstLine = "Info: The receiver has the settings. They are applied only if the person at the\r\n";
        private const string LastLine = "  receiver confirms them there.\r\n";
        private const string Before = "Sending the settings.\r\n";

        // the output as the reader holds it at each look; a pause moves to the next look, and says no once there is none (the time
        // is over), or at EndsAt after moving (the process ended, its last output read)
        private sealed class Script
        {
            private readonly string[] Looks;
            private readonly int EndsAt;
            internal int At { get; private set; }
            internal int Pauses { get; private set; }

            internal Script(int EndsAt, params string[] Looks)
            {
                this.Looks = Looks;
                this.EndsAt = EndsAt;
            }

            internal Script(params string[] Looks) : this(-1, Looks)
            {
            }

            internal string Read() => Looks[At];

            internal bool Pause()
            {
                Pauses++;
                if (At + 1 >= Looks.Length)
                {
                    return false;
                }
                At++;
                return At != EndsAt;
            }
        }

        // the first line at one look, Gap looks with nothing new, then the last line
        private static Script Split(int Gap)
        {
            var Looks = new List<string> { Before, Before + FirstLine };
            Looks.AddRange(Enumerable.Repeat(Before + FirstLine, Gap));
            Looks.Add(Before + FirstLine + LastLine);
            return new Script(Looks.ToArray());
        }

        // CI #468's two steps as they were: ConsoleProcess.WaitFor's look for the first words in the raw output, then the whole
        // sentence asserted at once
        private static bool OldWait(Script S, string Text)
        {
            while (ConsoleProcess.Occurrences(S.Read(), Text) < 1)
            {
                if (!S.Pause())
                {
                    return ConsoleProcess.Occurrences(S.Read(), Text) >= 1;
                }
            }
            return true;
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(5)]
        public void TheOldWait_ForTheFirstWordsAlone_ThenTheWholeSentenceAtOnce_FailsWhenTheLastLineComesLater(int Gap)
        {
            Script S = Split(Gap);
            Assert.That(OldWait(S, FirstWords), Is.True, "the first words are seen");
            Assert.That(S.At, Is.EqualTo(1), "at the look that holds the first line alone");
            Assert.That(HoldsWhole(S.Read(), Sentence), Is.False, "the old step's immediate assertion of the whole sentence fails there");
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(5)]
        public void TheWait_ForTheWholeSentence_ReturnsOnlyAtTheLookThatHoldsItsLastLine_InItsWordsAndOrder(int Gap)
        {
            Script S = Split(Gap);
            Assert.That(WaitForWhole(S.Read, Sentence, S.Pause), Is.True);
            Assert.That(S.At, Is.EqualTo(Gap + 2), "not before the last line was read");
            string Out = S.Read();
            Assert.That(Out.IndexOf(FirstLine, StringComparison.Ordinal), Is.LessThan(Out.IndexOf(LastLine, StringComparison.Ordinal)), "the first line before the last");
            Assert.That(HoldsWhole(Out, Sentence), Is.True);
        }

        [Test]
        public void AWholeSentenceInOneRead_IsFoundAtTheFirstLook()
        {
            Script S = new(Before + FirstLine + LastLine);
            Assert.That(WaitForWhole(S.Read, Sentence, S.Pause), Is.True);
            Assert.That(S.Pauses, Is.Zero);
        }

        [TestCase(0)]
        [TestCase(3)]
        public void TheWait_IsFalse_WhenTheLastLineNeverComes(int Looks)
        {
            Script S = new(new[] { Before, Before + FirstLine }.Concat(Enumerable.Repeat(Before + FirstLine, Looks)).ToArray());
            Assert.That(WaitForWhole(S.Read, Sentence, S.Pause), Is.False);
            Assert.That(S.Pauses, Is.EqualTo(Looks + 2), "every look taken, then the bound");
        }

        // a changed word in either line, the lines in the other order, the wrapped part without its indent (not a wrapped line), the
        // level's prefix missing: none of them is the sentence
        [TestCase(FirstLine, "  receiver confirms it there.\r\n")]
        [TestCase("Info: The receiver has the settings. They are applied if the person at the\r\n", LastLine)]
        [TestCase(LastLine, FirstLine)]
        [TestCase(FirstLine, "receiver confirms them there.\r\n")]
        [TestCase("The receiver has the settings. They are applied only if the person at the\r\n", LastLine)]
        public void TheWait_IsFalse_WhenTheWordsOrTheirOrderChange(string One, string Two)
        {
            Script S = new(Before, Before + One, Before + One + Two);
            Assert.That(WaitForWhole(S.Read, Sentence, S.Pause), Is.False);
        }

        // the process ended (the pause says no) after its last line was written: one last look decides, either way
        [TestCase(true)]
        [TestCase(false)]
        public void WhenTheProcessEnds_OneLastLookDecides(bool LastLineWritten)
        {
            Script S = new(1, Before + FirstLine, Before + FirstLine + (LastLineWritten ? LastLine : string.Empty));
            Assert.That(WaitForWhole(S.Read, Sentence, S.Pause), Is.EqualTo(LastLineWritten));
            Assert.That(S.Pauses, Is.EqualTo(1));
        }

        // ---- the guard: no test of this suite waits for a sentence's first words and then asserts the whole sentence at once

        private static readonly Regex Wait = new("(\\w+)\\.WaitFor\\(\"((?:[^\"\\\\]|\\\\.)*)\"", RegexOptions.CultureInvariant);
        private static readonly Regex Contains = new("Does\\.Contain\\(\"((?:[^\"\\\\]|\\\\.)*)\"", RegexOptions.CultureInvariant);
        private static readonly Regex NextStep = new("\\.WaitFor\\(|\\bAnswer\\(|\\bAnswerChoice\\(|\\.Type\\(|\\.Exit\\(|AssertShownWhole\\(", RegexOptions.CultureInvariant);

        // the places in Lines where a wait for some words is followed, before any other step, by an assertion that the same
        // console's output holds a longer text that starts with those words
        internal static List<int> FirstWordsThenWhole(string[] Lines)
        {
            var Found = new List<int>();
            for (int i = 0; i < Lines.Length; i++)
            {
                Match W = Wait.Match(Lines[i]);
                if (!W.Success)
                {
                    continue;
                }
                for (int j = i + 1; j < Math.Min(i + 4, Lines.Length) && !NextStep.IsMatch(Lines[j]); j++)
                {
                    Match C = Contains.Match(Lines[j]);
                    string Words = W.Groups[2].Value;
                    if (C.Success && Lines[j].Contains(W.Groups[1].Value + ".Out", StringComparison.Ordinal)
                        && C.Groups[1].Value.Length > Words.Length && C.Groups[1].Value.StartsWith(Words, StringComparison.Ordinal))
                    {
                        Found.Add(i + 1);
                    }
                }
            }
            return Found;
        }

        [Test]
        public void TheGuard_FindsCI468sTwoSteps_AndNotTheWholeSentencesWait()
        {
            string[] Old =
            {
                "            Assert.That(Sender.WaitFor(\"Info: The receiver has the settings.\"), Is.True, Sender.Out);",
                "            Assert.That(Joined(Sender.Out), Does.Contain(\"" + Sentence + "\"));",
            };
            Assert.That(FirstWordsThenWhole(Old), Is.EqualTo(new[] { 1 }));
            string[] New =
            {
                "            AssertShownWhole(Sender, \"" + Sentence + "\");",
                "            Answer(Sender, ref SenderPages, \"  5. Back to the main menu\", \"5\\r\", 2);",
            };
            Assert.That(FirstWordsThenWhole(New), Is.Empty);
            // a wait for one text, then an assertion of another that does not start with it, is not the pattern
            string[] Other = { "            Assert.That(Receiver.WaitFor(\"CONSOLE-EXIT=\"), Is.True);", "            Assert.That(Receiver.Out, Does.Contain(\"Info: Stopped.\"));" };
            Assert.That(FirstWordsThenWhole(Other), Is.Empty);
        }

        [Test]
        public void NoTestOfThisSuite_WaitsForASentencesFirstWords_ThenAssertsTheWholeSentenceAtOnce()
        {
            var Here = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (!File.Exists(Path.Join(Here.FullName, "Campertron.sln")))
            {
                Here = Here.Parent ?? throw new AssertionException("the repository above the test folder");
            }
            string Suite = Path.Join(Here.FullName, "CampertronWebTests");
            var Files = Directory.GetFiles(Suite, "*.cs", SearchOption.AllDirectories)
                .Where(F => !Path.GetRelativePath(Suite, F).Split(Path.DirectorySeparatorChar).Any(Part => Part is "bin" or "obj")).ToList();
            Assert.That(Files.Select(Path.GetFileName), Does.Contain("ConsoleBeamProcessTests.cs"), "the suite's sources were found");
            var Found = Files.SelectMany(F => FirstWordsThenWhole(File.ReadAllLines(F)).Select(Line => Path.GetFileName(F) + ":" + Line)).ToList();
            Assert.That(Found, Is.Empty, "a wait for a sentence's first words, then its whole at once (CI #468): " + string.Join(", ", Found));
        }
    }
}
