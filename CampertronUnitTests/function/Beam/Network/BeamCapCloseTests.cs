using System.Net.Sockets;
using System.Text.RegularExpressions;
using CampertronLibrary.function.Transfer.Beam;
using CampertronLibrary.function.Transfer.Beam.Network;
using CampertronUnitTests.function.Base;
using static CampertronUnitTests.function.Beam.BeamTesting;

namespace CampertronUnitTests.function.Beam.Network
{
    // TD-90 (record §GY): PR #248's post-merge CI #576 failed one Linux test, BeamListenerPolicyTests' twenty connections. Its
    // twenty-first connection met a reset (SocketException ConnectionReset at the connect) where a refusal was asserted; the
    // same tree passed in CI #575. The receiver's status says the port closed as soon as the twentieth connection is counted,
    // under its gate, and the port itself closes just after the gate: a connection made between the two reaches the closing
    // port, the system completes it into the port's queue, the receiver never accepts it, and the close resets it. The test now
    // asserts the refusal once the accept loop ended, which comes only after the close. Here: that point on a real receiver,
    // the listener's order it rests on, the corrected test as its source keeps it, and the original order refused. Loopback only.
    public class BeamCapCloseTests
    {
        private static string Flat(string Text) => Regex.Replace(Text, @"\s+", " ");

        // ---- the point the corrected test waits for, on a real receiver ----

        // the twentieth connection: the status says the port closed; once the twentieth's session alone runs, the receiver's own
        // listening socket is closed, a twenty-first connection is refused by the system, and nothing more was counted
        [Test]
        public async Task OnceTheTwentiethsSessionAloneRuns_TheListeningSocketIsClosed_AndATwentyFirstConnectionIsRefused()
        {
            await using Rx R = new Rx().Started();
            var Listening = (List<Socket>)typeof(BeamListener).GetField("Listeners", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(R.Listener)!;
            Socket Mine = Listening.Single();
            for (int i = 1; i <= 19; i++)
            {
                await BeamListenerPolicyTests.Cut(R, Array.Empty<byte>(), i);
            }
            Assert.That(() => Mine.LocalEndPoint, Throws.Nothing, "the port is open before the twentieth");
            using Socket Twentieth = await BeamNet.Connect(R.Endpoint);
            await R.Until(S => S.Connections == 20 && !S.Listens, "the twentieth connection");
            BeamListenerStatus After = await R.UntilTasksRunning(1, "the twentieth's session alone");
            Assert.That(After.State, Is.EqualTo(BeamListenerState.Pairing), "the one that runs is the twentieth's session");
            Assert.That(() => Mine.LocalEndPoint, Throws.TypeOf<ObjectDisposedException>(), "the listening socket was closed");
            Assert.That(await BeamNet.Refuses(R.Endpoint), Is.True, "no twenty-first connection");
            Assert.That(R.Status.Connections, Is.EqualTo(20), "nor counted");
            Assert.That(R.Status.State, Is.EqualTo(BeamListenerState.Pairing));
            Assert.That(R.Judgments, Is.EqualTo(0));
        }

        // ---- the listener's order the point rests on ----

        // the accept loop hands each accepted connection on itself and goes back to its top, which returns once listening
        // ended; the hand-on is synchronous and closes the sockets it took before it returns; the loops are the start's own
        // tasks, which TasksRunning counts. So the loop's end comes after the port's close
        [Test]
        public void TheAcceptLoopEndsOnlyAfterThePortsClose_InTheListenersOwnOrder()
        {
            string Listener = File.ReadAllText(NetworkSources().Single(F => Path.GetFileName(F) == "BeamListener.cs")).Replace("\r\n", "\n");
            Match Loop = Regex.Match(Listener, @"\n        private async Task AcceptLoopAsync\(Socket Listener\)\n        \{\n(.*?)\n        \}\n", RegexOptions.Singleline);
            Assert.That(Loop.Success, Is.True, "the accept loop");
            string L = Flat(Loop.Groups[1].Value);
            Assert.That(L, Does.Contain("if (Decided != null || Closed) { return; }"), "its top returns once listening ended");
            Assert.That(L, Does.Contain("if (Accepted != null) { Arrived(Accepted); continue; }"), "it hands an accepted connection on itself, then goes to its top");
            Match Arrived = Regex.Match(Listener, @"\n        private void Arrived\(Socket\? Accepted\)\n        \{\n(.*?)\n        \}\n", RegexOptions.Singleline);
            Assert.That(Arrived.Success, Is.True, "the hand-on, synchronous");
            string A = Flat(Arrived.Groups[1].Value);
            Assert.That(A, Does.Contain("Closing = CloseListenersLocked(); Round = AcceptRound;"), "the twentieth, a session running: listening ends under the gate");
            Assert.That(A, Does.Contain("Refuse?.Dispose(); Work?.Start(TaskScheduler.Default); if (Closing != null) { CloseListening(Closing, Round!); } Carry(End); Notify();"), "the port closes after the gate, before it returns");
            Assert.That(A, Does.Not.Contain("await").And.Not.Contain("Task.Run"), "nothing of it is left to another task");
            Assert.That(Flat(Listener), Does.Contain("private void CloseListening(List<Socket> Sockets, CancellationTokenSource Round) { foreach (Socket Listener in Sockets) { Listener.Dispose(); } Round.Cancel(); }"));
            Assert.That(Flat(Listener), Does.Contain("Loops.Add(TrackLocked(() => AcceptLoopAsync(Mine)));"), "the loops are the start's own tasks");
            Assert.That(Flat(Listener), Does.Contain("return Running.Count(T => !T.IsCompleted);"), "TasksRunning counts every one that has not ended");
            Assert.That(Flat(Listener), Does.Contain("Listens = !Closed && Listeners.Count > 0,"), "the status says the port closed once listening ended, under the gate");
        }

        // ---- the corrected test, as its source keeps it ----

        // the refusal comes after the wait for the twentieth's session alone, each of the original assertions is kept, the
        // refusal helper takes a refusal only, and nothing skips or hides a part of it
        [Test]
        public void TheCorrectedTest_WaitsForTheClose_BeforeItsRefusal_AndKeepsEveryAssertion()
        {
            string Source = DocumentationTests.Read("CampertronUnitTests", "function", "Beam", "Network", "BeamListenerPolicyTests.cs");
            Match Test = Regex.Match(Source, @"\n((?:[ \t]*\[[^\n]*\]\n)+)[ \t]*public async Task TwentyConnections_OfAnyKind_EndTheStart_TheTwentiethMayStillPair_AndNoTwentyFirstIsServed\(\)\n        \{\n(.*?)\n        \}\n", RegexOptions.Singleline);
            Assert.That(Test.Success, Is.True, "the test");
            Assert.That(Test.Groups[1].Value.Trim(), Is.EqualTo("[Test]"), "an ordinary test: not ignored, explicit, repeated or left to a platform");
            string Body = Test.Groups[2].Value;
            Assert.That(Regex.Matches(Body, @"Assert\.(Ignore|Inconclusive|Pass)|Assume\.|Warn\.|OperatingSystem\.|RuntimeInformation|\bcatch\b|\btry\b|Task\.Delay|Thread\.Sleep").Select(M => M.Value), Is.Empty, "nothing skips, hides or waits blindly");
            Assert.That(RefusesOnlyOnceTheTwentiethsSessionAloneRuns(Body), Is.True);
            foreach (string Kept in new[]
            {
                "await Cut(R, i % 3 == 0 ? new byte[] { 0x47, 0x45, 0x54, 0x20 } : i % 3 == 1 ? Array.Empty<byte>() : HelloFrame().Take(i).ToArray(), i);",
                "Assert.That(R.Status.FailedProofs, Is.EqualTo(0));",
                "Assert.That(R.Status.Listens, Is.True);",
                "Assert.That(S.State, Is.EqualTo(BeamListenerState.Pairing));",
                "Assert.That(R.Status.Connections, Is.EqualTo(20), \"nor counted\");",
                "await Peer.HandshakeAsSender(Connection, Code.Replace(\"-\", \"\"));",
                "Assert.That((await R.Ended()).State, Is.EqualTo(BeamListenerState.Completed));",
                "Assert.That(R.Status.Connections, Is.EqualTo(20));"
            })
            {
                Assert.That(Body, Does.Contain(Kept), Kept);
            }
            string Support = DocumentationTests.Read("CampertronUnitTests", "function", "Beam", "Network", "BeamNetTestSupport.cs");
            Match Refuses = Regex.Match(Support, @"\n        internal static async Task<bool> Refuses\(IPEndPoint To\)\n        \{\n(.*?)\n        \}\n", RegexOptions.Singleline);
            Assert.That(Refuses.Success, Is.True, "the refusal helper");
            Assert.That(Regex.Matches(Refuses.Groups[1].Value, @"\bcatch\b").Count, Is.EqualTo(1));
            Assert.That(Refuses.Groups[1].Value, Does.Contain("catch (SocketException ex) when (ex.SocketErrorCode == SocketError.ConnectionRefused)"), "a refusal only: a reset or any other error goes on to the test");
        }

        // the original order (record §GY, CI #576): the refusal right after the status's word, before the port's close was
        // certain. The check above refuses it
        [Test]
        public void TheOriginalOrder_IsRefused_ByTheCheck()
        {
            const string Original =
                "            BeamListenerStatus S = await R.Until(S => S.Connections == 20 && !S.Listens, \"the twentieth connection\");\n" +
                "            Assert.That(S.State, Is.EqualTo(BeamListenerState.Pairing));\n" +
                "            Assert.That(await BeamNet.Refuses(R.Endpoint), Is.True, \"no twenty-first connection\");\n";
            Assert.That(RefusesOnlyOnceTheTwentiethsSessionAloneRuns(Original), Is.False);
            // and a wait placed after the refusal, or one that does not ask for the session alone, is no better
            Assert.That(RefusesOnlyOnceTheTwentiethsSessionAloneRuns(Original + "            S = await R.UntilTasksRunning(1, \"the twentieth's session alone\");\n            Assert.That(S.State, Is.EqualTo(BeamListenerState.Pairing), \"the one that runs is the twentieth's session\");\n"), Is.False);
            Assert.That(RefusesOnlyOnceTheTwentiethsSessionAloneRuns(Original.Replace("            Assert.That(await", "            S = await R.UntilTasksRunning(2, \"two\");\n            Assert.That(S.State, Is.EqualTo(BeamListenerState.Pairing), \"the one that runs is the twentieth's session\");\n            Assert.That(await")), Is.False);
        }

        // the refusal after the status's word that the port closed, then after the wait for one task, the twentieth's session
        // (its state read after the wait), and nowhere before
        private static bool RefusesOnlyOnceTheTwentiethsSessionAloneRuns(string Body)
        {
            int Word = Body.IndexOf("await R.Until(S => S.Connections == 20 && !S.Listens, \"the twentieth connection\");", StringComparison.Ordinal);
            int Wait = Body.IndexOf("S = await R.UntilTasksRunning(1, \"the twentieth's session alone\");", StringComparison.Ordinal);
            int Session = Body.IndexOf("Assert.That(S.State, Is.EqualTo(BeamListenerState.Pairing), \"the one that runs is the twentieth's session\");", StringComparison.Ordinal);
            int Refusal = Body.IndexOf("Assert.That(await BeamNet.Refuses(R.Endpoint), Is.True, \"no twenty-first connection\");", StringComparison.Ordinal);
            int Refusals = Regex.Matches(Body, @"BeamNet\.Refuses\(").Count;
            return Word >= 0 && Wait > Word && Session > Wait && Refusal > Session && Refusals == 1;
        }
    }
}
