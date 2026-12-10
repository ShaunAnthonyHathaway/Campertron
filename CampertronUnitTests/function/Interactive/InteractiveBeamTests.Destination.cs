using System.Net;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Interactive;
using CampertronLibrary.function.Interactive.Transfer;
using CampertronLibrary.function.Transfer.Beam.Flow;
using CampertronUnitTests.function.Base;
using W = CampertronLibrary.function.Interactive.Transfer.InteractiveTransferWording;
using BF = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording;

namespace CampertronUnitTests.function.Interactive
{
    // The interactive console's Send destination (v0.6.1's Send correction, D189; ER-45, ER-50; business-rules §43): after what
    // to send, the shared question "Where is the receiving Campertron?" by the shared selector, its two choices with their words,
    // then what the choice needs: for Another computer the address and the port the receiving Campertron shows, for This computer
    // its port. Back and Esc at the question go back to what to send; Esc in a field asks where again; in Campertron's container
    // This computer is listed with its reason, and taking it says why and asks again. This computer's own addresses are never
    // offered or read for a send. Nothing here connects: every send is declined at its y (the deliveries are the ConsoleToConsole
    // tests', over loopback).
    public partial class InteractiveBeamTests
    {
        private int SendAddressReads;

        // a console whose address list counts its reads: a send never reads it
        private void CountingAddresses()
        {
            SendAddressReads = 0;
            Addresses = () =>
            {
                Interlocked.Increment(ref SendAddressReads);
                return new List<BeamReceiveAddress> { new BeamReceiveAddress(IPAddress.Parse("192.0.2.10"), "canary0") };
            };
            InteractiveTransfer.Seams = Seams();
        }

        private static string ShownAddressPrompt => BF.ShownAddressField + ": ";
        private static string ShownPortPrompt => BF.ShownPortField + InteractiveWording.EnterKeeps("8791");

        [Test]
        public void D189_AnotherComputer_AsksForTheAddressAndPortTheReceiverShows_AndTheSummaryNamesTheDestinationAndTheRoles()
        {
            CountingAddresses();
            var Sending = new MenuTerminal(Script(IntoSend, new object[]
            {
                P(W.ContinueSend), P(BF.DestinationAnotherComputer), L(" 192.168.1.20 "), L(""), L("ABCD-EFGH-JKMN"), No, P(W.BackToExportAndImport)
            }, OutToExit));

            Assert.That(InteractiveConsole.Run(Session(Sending, Sender)), Is.Zero);
            Assert.That(Sending.MenusOf(BF.DestinationQuestion).Single(), Is.EqualTo(new[] { BF.DestinationThisComputer, BF.DestinationAnotherComputer, W.BackToWhatToSend }));
            Assert.That(Sending.Texts, Does.Contain(BF.DestinationThisComputer + ": " + BF.DestinationThisComputerHelp).And.Contain(BF.DestinationAnotherComputer + ": " + BF.DestinationAnotherComputerHelp));
            Assert.That(Sending.Texts, Does.Contain(BF.AnotherComputerInstruction));
            Assert.That(Sending.Prompts, Does.Contain(ShownAddressPrompt).And.Contain(ShownPortPrompt));
            Assert.That(Sending.Texts, Does.Contain("Destination: Another computer. The receiving Campertron's address 192.168.1.20, port 8791.")
                .And.Contain(BF.SendSummary("192.168.1.20", 8791, 4)).And.Contain(BF.SendRoles).And.Contain("Info: " + BF.NothingSent));
            // the order: the question, the instruction, the address, the port, the code, the summary
            int Question = Sending.Written.FindIndex(E => E == ("heading", BF.DestinationQuestion));
            int Instruction = Sending.Written.FindIndex(E => E.Text == BF.AnotherComputerInstruction);
            int Address = Sending.Written.FindIndex(E => E == ("prompt", ShownAddressPrompt));
            int Port = Sending.Written.FindIndex(E => E == ("prompt", ShownPortPrompt));
            int Review = Sending.Written.FindIndex(E => E.Text.StartsWith("Destination: ", StringComparison.Ordinal));
            Assert.That(new[] { Question, Instruction, Address, Port, Review }, Is.Ordered.And.All.GreaterThanOrEqualTo(0));
            // never the old ambiguous fields, never this computer's addresses, nothing started
            Assert.That(Sending.AllText, Does.Not.Contain("The receiver's address").And.Not.Contain("The receiver's port").And.Not.Contain("192.0.2.10").And.Not.Contain("canary0"));
            Assert.That(SendAddressReads, Is.Zero, "this computer's own addresses are never read for a send");
            Assert.That(Apps.All(A => !A.Busy), Is.True);
        }

        [Test]
        public void D189_BackAndEscAtTheQuestion_GoBackToWhatToSend_AndEscInAFieldAsksWhereAgain()
        {
            var Sending = new MenuTerminal(Script(IntoSend, new object[]
            {
                P(W.ContinueSend), P(W.BackToWhatToSend),
                P(W.ContinueSend), TerminalInput.Escape,
                P(W.ContinueSend), P(BF.DestinationAnotherComputer), TerminalInput.Escape,
                P(BF.DestinationThisComputer), TerminalInput.Escape,
                P(W.BackToWhatToSend), P(W.BackToExportAndImport)
            }, OutToExit));

            Assert.That(InteractiveConsole.Run(Session(Sending, Sender)), Is.Zero);
            Assert.That(Sending.MenusOf(W.ChooseWhatToSend), Has.Count.EqualTo(4), "back to what to send three times, then out");
            Assert.That(Sending.MenusOf(BF.DestinationQuestion), Has.Count.EqualTo(5), "Esc in a field asks where again");
            Assert.That(Sending.Prompts.Count(P_ => P_ == ShownAddressPrompt), Is.EqualTo(1));
            Assert.That(Sending.Prompts.Count(P_ => P_ == ShownPortPrompt), Is.EqualTo(1), "This computer asks only for the port");
            Assert.That(Sending.SecretReads, Is.Zero, "no code asked");
            Assert.That(Apps.All(A => !A.Busy), Is.True);
        }

        [Test]
        public void D189_TheInputsEnd_AtTheQuestionOrInAField_EndsTheConsoleQuietly()
        {
            foreach (object[] Ending in new[] { new object[] { P(W.ContinueSend) }, new object[] { P(W.ContinueSend), P(BF.DestinationAnotherComputer) }, new object[] { P(W.ContinueSend), P(BF.DestinationThisComputer) } })
            {
                var Sending = new MenuTerminal(Script(IntoSend, Ending));
                Assert.That(InteractiveConsole.Run(Session(Sending, Sender)), Is.Zero);
                Assert.That(Sending.SecretReads, Is.Zero);
                Assert.That(Apps.All(A => !A.Busy), Is.True);
            }
        }

        [Test]
        public void D189_TheSharedRules_JudgeTheFields_AtTheirFields()
        {
            var Sending = new MenuTerminal(Script(IntoSend, new object[]
            {
                P(W.ContinueSend), P(BF.DestinationAnotherComputer), L("tower.local"), L("::"), L("192.168.1.20"), L("80"), L("65536"), L("9000"), L("ABCD-EFGH-JKMN"), No, P(W.BackToExportAndImport)
            }, OutToExit));

            Assert.That(InteractiveConsole.Run(Session(Sending, Sender)), Is.Zero);
            Assert.That(Sending.Texts.Count(T => T == "That is not an address to send to. Type the IP address the receiver shows."), Is.EqualTo(2));
            Assert.That(Sending.Texts.Count(T => T == "That is not a port to send to. Type the port the receiver shows."), Is.EqualTo(2));
            Assert.That(Sending.Texts, Does.Contain("Destination: Another computer. The receiving Campertron's address 192.168.1.20, port 9000."));
            Assert.That(Sending.Texts.Any(T => T.Contains("tower.local", StringComparison.Ordinal) || T.Contains("65536", StringComparison.Ordinal)), Is.False, "what was typed is never said back");
        }

        [Test]
        public void D189_InCampertronsContainer_ThisComputerIsListedWithItsReason_TakingItSaysWhy_AndAnotherComputerIsAsNatively()
        {
            InItsContainer();
            var Sending = new MenuTerminal(Script(IntoSend, new object[]
            {
                P(W.ContinueSend), P(BF.DestinationThisComputerInContainer), P(BF.DestinationAnotherComputer), L("192.168.1.20"), L(""), L("ABCD-EFGH-JKMN"), No, P(W.BackToExportAndImport)
            }, OutToExit));

            Assert.That(InteractiveConsole.Run(Session(Sending, Sender)), Is.Zero);
            List<List<string>> Menus = Sending.MenusOf(BF.DestinationQuestion);
            Assert.That(Menus, Has.Count.EqualTo(2), "taking This computer asks again");
            Assert.That(Menus.All(M => M.SequenceEqual(new[] { BF.DestinationThisComputerInContainer, BF.DestinationAnotherComputer, W.BackToWhatToSend })), Is.True);
            Assert.That(BF.DestinationThisComputerInContainer, Is.EqualTo("This computer (not available in Campertron's container)"));
            Assert.That(Sending.Texts, Does.Contain(BF.DestinationThisComputer + ": " + BF.DestinationThisComputerUnavailable));
            Assert.That(Sending.Texts, Does.Contain("Warning: " + BF.DestinationThisComputerUnavailable), "taking it says why, as a warning in words");
            Assert.That(Sending.Texts, Does.Not.Contain(BF.ThisComputerInstruction), "This computer's instruction never shown in the container");
            Assert.That(Sending.Texts, Does.Contain("Destination: Another computer. The receiving Campertron's address 192.168.1.20, port 8791."));
            Assert.That(Sending.AllText, Does.Not.Contain("172.17.").And.Not.Contain("eth0").And.Not.Contain("Docker"), "no Docker internals on the generic Send");
            Assert.That(ContainerAddressReads, Is.Zero, "no interface read for a send");
            Assert.That(Apps.All(A => !A.Busy), Is.True);
        }

        // on a terminal of 40 columns, with no color, the question says everything in words: its lines wrapped at the width, its
        // choices taken by their numbers, the reason This computer is unavailable in a container in its own choice and as a
        // warning in words, never by a color
        [Test]
        public void D189_OnANarrowTerminalWithoutColor_TheQuestionSaysEverythingInWords()
        {
            InItsContainer();
            var Sending = new MenuTerminal(Script(IntoSend, new object[]
            {
                P(W.ContinueSend), L("1"), L("2"), L("192.168.1.20"), L(""), L("ABCD-EFGH-JKMN"), No, P(W.BackToExportAndImport)
            }, OutToExit)) { Columns = 40 };

            Assert.That(InteractiveConsole.Run(Session(Sending, Sender)), Is.Zero);
            List<string> Lines = Sending.Written.Where(E => E.Kind == "out").Select(E => E.Text).ToList();
            Assert.That(Lines, Does.Contain("  1. This computer (not available in").And.Contain("       Campertron's container)").And.Contain("  2. Another computer"), "the choice wrapped at 40 columns, its number kept");
            int Question = Sending.Written.FindIndex(E => E == ("heading", BF.DestinationQuestion));
            Assert.That(Question, Is.GreaterThan(0));
            Assert.That(Sending.Written.Skip(Question).Where(E => E.Kind == "out").Select(E => E.Text.Length), Has.All.LessThanOrEqualTo(40), "every line from the question on fits 40 columns");
            string Warned = string.Join(" ", Sending.Written.Skip(Question).SkipWhile(E => !E.Text.StartsWith("Warning: ", StringComparison.Ordinal)).TakeWhile(E => E.Kind != "heading").Select(E => E.Text.Trim()));
            Assert.That(Warned, Does.StartWith("Warning: " + BF.DestinationThisComputerUnavailable), "taking it says why, as a warning in words, wrapped at the width");
            Assert.That(Sending.AllText, Does.Not.Match("\u001b\\[[0-9;]*m"), "no color sequence (the mark's cursor moves are D141's): the words carry it");
            Assert.That(Sending.AllText, Does.Contain("Destination: Another computer.").And.Contain("192.168.1.20, port 8791."));
            Assert.That(Apps.All(A => !A.Busy), Is.True);
        }

        [Test]
        public void D189_TheDestination_IsTheSharedQuestion_ThisComputerMarkedFirstNatively_NothingMarkedInTheContainer()
        {
            string Source = File.ReadAllText(Path.Join(DocumentationTests.RepositoryRoot(), "CampertronLibrary", "function", "Interactive", "Transfer", "InteractiveBeam.cs"));
            Assert.That(Source, Does.Contain("Prompts.Choose(BF.DestinationQuestion,")
                .And.Contain("ThisOffered ? ChoiceStart.FirstMarked : ChoiceStart.NothingMarked"));
            Assert.That(Source, Does.Not.Contain("SendAddressQuestion").And.Not.Contain("SendPortQuestion"));
        }
    }
}
