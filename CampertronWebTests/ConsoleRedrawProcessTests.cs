using System.Text.RegularExpressions;

namespace CampertronWebTests
{
    // PT3's human review, HR-01 (decision D158, amending D130), on the real console: CampertronConsole --interactive on a
    // pseudo-terminal, the review's own sequence (main menu > Export and Import > Send settings by Beam; the three secrets by
    // number, ntfy's access token refused as not available; one more choice by Down and Enter; Back; Exit). On an xterm of 120 by
    // 40 each choice clears the screen once and draws it whole, one copy of the choices; with TERM=dumb every round goes on
    // below and not one control sequence is written. Nothing is sent and nothing listens: the choices are left by Back.
    [Platform("Linux")]
    [NonParallelizable]
    public class ConsoleRedrawProcessTests
    {
        private const string Clear = "\u001b[H\u001b[2J";
        private const string SendMenu = "Choose what to send (a number includes or leaves out)";
        private const string Down = "\u001b[B";

        // the sender of the review: every settings file, a password and a topic (canaries, never shown), no token
        private static void SenderSettings(ConsoleProcess Console)
        {
            ConsoleBeamProcessTests.Settings(Console, true);
            File.WriteAllText(Path.Join(Console.Settings, "Email.yaml"), "smtpServer: mail.example.com\nsmtpPort: 587\nsmtpUsername: there@example.com\n" +
                "smtpPassword: CANARY-pty-password\nsendToAddressList:\n- there@example.com\nsendFromAddress: there@example.com\n");
            File.WriteAllText(Path.Join(Console.Settings, "Ntfy.yaml"), "enabled: true\nserver: https://ntfy.example.com\ntopic: CANARY-pty-topic\n");
        }

        // the output as drawn: each arrow's mark (up, the row, down, back to the answer's column), the keypad mode's switches and
        // the colors taken out; the clears kept
        private static string Drawn(string Out) => Regex.Replace(Regex.Replace(Out.Replace("\u001b[?1h\u001b=", "").Replace("\u001b[?1l\u001b>", "").Replace("\r\n", "\n"),
            "\u001b\\[\\d+A\r(?:\u001b\\[[0-9;]*m)*[^\u001b]*(?:\u001b\\[[0-9;]*m)*\u001b\\[\\d+B\u001b\\[\\d+G", ""), "\u001b\\[[0-9;]*m", "");

        [TestCase("xterm-256color", TestName = "D158_TheReviewsSequence_OnAnXterm_DrawsTheSendAgainOncePerChoice_OneCopyOfItsChoices")]
        [TestCase("dumb", TestName = "D158_TheReviewsSequence_WithTERM_dumb_GoesOnBelow_WithNoControlSequence")]
        public void D158_TheReviewsSequence(string Term)
        {
            bool Capable = Term != "dumb";
            using ConsoleProcess Sender = ConsoleBeamProcessTests.OnTerminal();
            SenderSettings(Sender);
            List<string> Before = ConsoleProcess.Snapshot(Sender.Settings);
            int Pages = 0;
            Sender.StartOnTerminal(new[] { "--interactive" }, 120, ("TERM", Term));

            ConsoleBeamProcessTests.Answer(Sender, ref Pages, ConsoleBeamProcessTests.Choose, "9\r");
            ConsoleBeamProcessTests.Answer(Sender, ref Pages, "  3. Send settings by Beam", "3\r");
            int Round = 1;
            foreach (string Number in new[] { "5", "6", "7" })
            {
                ConsoleBeamProcessTests.Answer(Sender, ref Pages, "Choose a number from 1 to 9: ", Number + "\r", Round++);
            }
            // one more by the arrows where the terminal marks choices (an xterm), else by its number
            Assert.That(Sender.WaitFor("Choose a number from 1 to 9: ", Round), Is.True, Sender.Out);
            if (Capable)
            {
                //a key typed and erased first: the key reader has the terminal before the arrow's sequence comes (as ConsoleBeamProcessTests
                //does); the mark in the marked choice's color, so its text without the line's start
                Sender.Type("x\u007f");
                Sender.Type(Down);
                Assert.That(Sender.WaitFor("> 1. General.yaml"), Is.True, Sender.Out);
                Sender.Type("\r");
            }
            else
            {
                Sender.Type("1\r");
            }
            Round++;
            ConsoleBeamProcessTests.Answer(Sender, ref Pages, "Choose a number from 1 to 9: ", "9\r", Round);
            ConsoleBeamProcessTests.Answer(Sender, ref Pages, "  5. Back to the main menu", "5\r", 2);
            ConsoleBeamProcessTests.Answer(Sender, ref Pages, ConsoleBeamProcessTests.Choose, "11\r", 2);
            Assert.That(Sender.Exit(60), Is.Zero, Sender.Out);

            string Out = Drawn(Sender.Out);
            List<string> Drawings = Out.Split(Clear).ToList();
            List<int> Send = Drawings.Select((D, At) => (D, At)).Where(X => X.D.Contains(SendMenu, StringComparison.Ordinal)).Select(X => X.At).ToList();
            if (Capable)
            {
                Assert.That(Send, Has.Count.EqualTo(5), "arriving, then once for each of the four choices");
                for (int i = 0; i < Send.Count; i++)
                {
                    string Drawing = Drawings[Send[i]];
                    Assert.That(ConsoleProcess.Occurrences(Drawing, SendMenu), Is.EqualTo(1), i + ": one copy of the choices since the last clear");
                    Assert.That(Drawing.TrimStart().StartsWith("Send settings by Beam", StringComparison.Ordinal), Is.True, i + ": the title at the top");
                    Assert.That(ConsoleProcess.Occurrences(Drawing, "Web.yaml (the web UI's settings)"), Is.EqualTo(1), i + ": what is never sent");
                    if (i > 0)
                    {
                        Assert.That(Send[i], Is.EqualTo(Send[i - 1] + 1), i + ": one clear before it");
                    }
                }
                Assert.That(Drawings[Send[2]], Does.Contain("Info: "), "the token that can't be chosen: said on the drawing after it");
                Assert.That(ConsoleProcess.Occurrences(Out, "Info: "), Is.EqualTo(1), "said once");
                Assert.That(Drawings[Send[4]], Does.Contain("General.yaml: left out").And.Contain("SECRET the SMTP password: included").And.Contain("SECRET ntfy's topic: included"));
            }
            else
            {
                Assert.That(Sender.Out.Contains('\u001b'), Is.False, "not one control sequence");
                Assert.That(Send, Has.Count.EqualTo(1));
                Assert.That(ConsoleProcess.Occurrences(Out, SendMenu), Is.EqualTo(5), "five rounds below each other");
            }
            Assert.That(Sender.Out, Does.Not.Contain("CANARY-pty"), "no secret shown");
            Assert.That(ConsoleProcess.Snapshot(Sender.Settings), Is.EqualTo(Before), "nothing written");
            Assert.That(Sender.ConsolePid(), Is.Null, "no console left");
        }

        // The maintainer's finding on candidate #242 (decision D191), on the real console: Results, then Start search with the
        // cache folder missing, three times, then Back and Exit. On an xterm each try clears the screen once and draws Results whole,
        // its error on it once, one copy of its choices; with TERM=dumb every round goes on below, the error said once for each try,
        // and not one control sequence is written. Nothing is searched, sent or created: the search stops at the missing folder.
        [TestCase("xterm-256color", TestName = "D191_ResultsStartSearchWithTheCacheFolderMissing_OnAnXterm_DrawsResultsOncePerTry_WithItsError")]
        [TestCase("dumb", TestName = "D191_ResultsStartSearchWithTheCacheFolderMissing_WithTERM_dumb_GoesOnBelow_WithNoControlSequence")]
        public void D191_ResultsStartSearchWithTheCacheFolderMissing(string Term)
        {
            const string Missing = "The cache folder does not exist yet, so nothing can be searched here.";
            const string Question = "Searches to run";
            const string Title = "Results (nothing is searched until you choose Start search)";
            bool Capable = Term != "dumb";
            using ConsoleProcess Console = ConsoleBeamProcessTests.OnTerminal();
            Directory.CreateDirectory(Console.Settings);
            File.WriteAllText(Path.Join(Console.Settings, "General.yaml"), "outputTo: Console\nrefreshRidbDataDayInterval: 30\nautoRefresh: false\n");
            File.WriteAllText(Path.Join(Console.Settings, "Trip.yaml"), "displayName: Trip\nautoRun: true\ncampgroundID: '232447'\nsearchBy: DaysOut\nsearchValue: 7\n");
            List<string> Before = ConsoleProcess.Snapshot(Console.Settings);
            int Pages = 0;
            Console.StartOnTerminal(new[] { "--interactive" }, 120, ("TERM", Term));

            ConsoleBeamProcessTests.Answer(Console, ref Pages, ConsoleBeamProcessTests.Choose, "6\r");
            for (int Try = 1; Try <= 3; Try++)
            {
                ConsoleBeamProcessTests.Answer(Console, ref Pages, "Choose a number from 1 to 6: ", "2\r", Try);
            }
            ConsoleBeamProcessTests.Answer(Console, ref Pages, "Choose a number from 1 to 6: ", "6\r", 4);
            ConsoleBeamProcessTests.Answer(Console, ref Pages, ConsoleBeamProcessTests.Choose, "11\r", 2);
            Assert.That(Console.Exit(60), Is.Zero, Console.Out);

            string Out = Drawn(Console.Out);
            string Words = Regex.Replace(Out, @"\s+", " ");
            List<string> Drawings = Out.Split(Clear).ToList();
            List<int> Results = Drawings.Select((D, At) => (D, At)).Where(X => X.D.Contains(Question, StringComparison.Ordinal)).Select(X => X.At).ToList();
            if (Capable)
            {
                Assert.That(Results, Has.Count.EqualTo(4), "arriving, then once for each try");
                for (int i = 0; i < Results.Count; i++)
                {
                    //the screen as it asked: up to its question (after it, the answer typed and what the try said, below until the
                    //next clear draws the screen again with it)
                    string Drawing = Drawings[Results[i]];
                    Drawing = Drawing.Substring(0, Drawing.IndexOf("Choose a number from 1 to 6: ", StringComparison.Ordinal));
                    string Flat = Regex.Replace(Drawing, @"\s+", " ");
                    Assert.That(ConsoleProcess.Occurrences(Drawing, Question), Is.EqualTo(1), i + ": one copy of the choices since the last clear");
                    Assert.That(ConsoleProcess.Occurrences(Flat, Title), Is.EqualTo(1), i + ": the title once");
                    Assert.That(ConsoleProcess.Occurrences(Flat, Missing), Is.EqualTo(i == 0 ? 0 : 1), i + ": the error on it once after each try");
                    Assert.That(ConsoleProcess.Occurrences(Flat, "1 of 1 search file chosen."), Is.EqualTo(1), i + ": the search file still chosen");
                    if (i > 0)
                    {
                        Assert.That(Results[i], Is.EqualTo(Results[i - 1] + 1), i + ": one clear before it");
                    }
                }
                Assert.That(Drawings.Last(), Does.Contain("Main menu").And.Not.Contain(Question), "Back: the main menu on a screen of its own");
            }
            else
            {
                Assert.That(Console.Out.Contains('\u001b'), Is.False, "not one control sequence");
                Assert.That(Results, Has.Count.EqualTo(1));
                Assert.That(ConsoleProcess.Occurrences(Out, Question), Is.EqualTo(4), "four rounds below each other, as before");
                Assert.That(ConsoleProcess.Occurrences(Words, Missing), Is.EqualTo(3), "said once for each try");
            }
            Assert.That(Directory.Exists(Console.Cache), Is.False, "no cache folder created");
            Assert.That(ConsoleProcess.Snapshot(Console.Settings), Is.EqualTo(Before), "nothing written");
            Assert.That(Console.ConsolePid(), Is.Null, "no console left");
        }
    }
}
