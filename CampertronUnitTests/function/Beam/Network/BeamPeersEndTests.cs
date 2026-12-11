using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using CampertronLibrary.function.Transfer.Beam;
using CampertronLibrary.function.Transfer.Beam.Network;
using CampertronUnitTests.function.Base;
using static CampertronUnitTests.function.Beam.BeamTesting;

namespace CampertronUnitTests.function.Beam.Network
{
    // TD-88 (record §GS): PR #242's post-merge CI #563 failed one Windows test, BeamListenerPolicyTests' broken message. Its
    // raw client's Shutdown met a reset (SocketException 10054, "An existing connection was forcibly closed by the remote host")
    // after the receiver had rightly refused the message by its header and closed with the rest unread; the same tree passed in
    // CI #562. The tests' helpers take the peer's end, a reset or an abort, as the end of a raw connection, and nothing else.
    // Here: every error the helper may meet, a real reset on loopback, the receiver's close made certain to come first, the
    // original order many times over, and the original test's own assertions as its source keeps them. Loopback only.
    public class BeamPeersEndTests
    {
        // the error Windows gave in CI #563 (WSAECONNRESET), and the abort the helpers also take (WSAECONNABORTED)
        private const int WindowsReset = 10054;
        private const int WindowsAbort = 10053;

        // ---- the rule ----

        [Test]
        public void TheErrorOfCi563_IsThePeersReset_AndTheHelperTakesItAsTheEnd()
        {
            var Error = new SocketException(WindowsReset);
            Assert.That(Error.SocketErrorCode, Is.EqualTo(SocketError.ConnectionReset));
            Assert.That(BeamNet.IsPeersEnd(Error), Is.True);
            Assert.That(BeamNet.IsPeersEnd(new SocketException(WindowsAbort)), Is.True);
            Assert.That(BeamNet.EndSending(() => throw new SocketException(WindowsReset)), Is.True, "the peer's end was met");
            Assert.That(BeamNet.EndSending(() => throw new SocketException(WindowsAbort)), Is.True, "the peer's end was met");
            Assert.That(BeamNet.EndSending(() => { }), Is.False, "this side's own end");
        }

        // every other error stays a failure: a time limit, a refusal, a connection never made or gone another way
        [TestCase(SocketError.TimedOut)]
        [TestCase(SocketError.ConnectionRefused)]
        [TestCase(SocketError.NotConnected)]
        [TestCase(SocketError.Shutdown)]
        [TestCase(SocketError.NetworkReset)]
        [TestCase(SocketError.HostUnreachable)]
        [TestCase(SocketError.NetworkUnreachable)]
        [TestCase(SocketError.NetworkDown)]
        [TestCase(SocketError.OperationAborted)]
        [TestCase(SocketError.Interrupted)]
        [TestCase(SocketError.AccessDenied)]
        [TestCase(SocketError.AddressAlreadyInUse)]
        [TestCase(SocketError.NoBufferSpaceAvailable)]
        [TestCase(SocketError.SocketError)]
        public void EveryOtherSocketError_IsNoEnd_AndGoesOnToTheTest(SocketError Code)
        {
            Assert.That(BeamNet.IsPeersEnd(new SocketException((int)Code)), Is.False);
            SocketException? Thrown = Assert.Throws<SocketException>(() => BeamNet.EndSending(() => throw new SocketException((int)Code)));
            Assert.That(Thrown!.SocketErrorCode, Is.EqualTo(Code));
        }

        // no time limit, cancellation, disposed socket or wrapped error is hidden
        [Test]
        public void NoOtherException_IsHidden()
        {
            Assert.Throws<TimeoutException>(() => BeamNet.EndSending(() => throw new TimeoutException()));
            Assert.Throws<OperationCanceledException>(() => BeamNet.EndSending(() => throw new OperationCanceledException()));
            Assert.Throws<ObjectDisposedException>(() => BeamNet.EndSending(() => throw new ObjectDisposedException(nameof(Socket))));
            Assert.Throws<IOException>(() => BeamNet.EndSending(() => throw new IOException("The Beam connection broke.", new SocketException(WindowsReset))));
        }

        // ---- a real reset on loopback ----

        // the far side closes with bytes it never read, at once (no lingering): only a reset is sent. The near side's half close
        // after it is no failure on any platform, and the read meets the end. Which answer the shutdown gets is the system's own:
        // .NET on Linux takes the system's ENOTCONN as done (no end met); Windows met the reset after a receiver's half close and
        // end in CI #563 (10054, which the helper takes) and nothing after this abortive close in CI #564. Every error but the
        // peer's reset or abort still goes on to the test, so a failure of any other kind fails it here
        [Test]
        public async Task AConnectionThePeerReset_EndsWithoutAFailure_AtTheShutdown_AndAtTheRead()
        {
            using var Listening = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            Listening.Bind(LoopbackOnly.Check(new IPEndPoint(IPAddress.Loopback, 0)));
            Listening.Listen(1);
            Task<Socket> Accepting = Listening.AcceptAsync();
            using Socket Near = await BeamNet.Connect((IPEndPoint)Listening.LocalEndPoint!);
            using (Socket Far = await Accepting.WaitAsync(Guard))
            {
                await Near.SendAsync(BeamListenerPolicyTests.Frame(BeamMessageType.Package, new byte[20]), SocketFlags.None).WaitAsync(Guard);
                Assert.That(Far.Poll(Guard, SelectMode.SelectRead), Is.True, "the bytes arrived, unread");
                Far.LingerState = new LingerOption(true, 0);
            }
            Assert.That(Near.Poll(Guard, SelectMode.SelectRead), Is.True, "the reset arrived");
            bool PeersEnd = BeamNet.EndSending(Near);
            if (OperatingSystem.IsLinux())
            {
                Assert.That(PeersEnd, Is.False, "on Linux the shutdown after a reset throws nothing");
            }
            Assert.That(await BeamNet.ReadToEnd(Near), Is.Empty);
        }

        // ---- the receiver's close first, made certain ----

        // CI #563's order: the receiver refused the message by its header, closed and listens again before the client ends its
        // side. The client's end is no failure, the connection is counted once, nothing is judged or delivered, and the next
        // connection is served
        [TestCase("a frame of another type")]
        [TestCase("a Hello's length over its greatest")]
        public async Task TheReceiverRefusesAndClosesFirst_TheClientsEndIsNoFailure_AndTheReceiverIsAsTheOriginalTestAsserts(string Message)
        {
            await using Rx R = new Rx().Started();
            using (Socket Client = await BeamNet.Connect(R.Endpoint))
            {
                await Client.SendAsync(Broken(Message), SocketFlags.None).WaitAsync(Guard);
                await R.Until(S => S.Connections == 1 && S.State == BeamListenerState.Listening, "the refusal");
                Assert.That(Client.Poll(Guard, SelectMode.SelectRead), Is.True, "the receiver's end arrived");
                Assert.That(() => BeamNet.EndSending(Client), Throws.Nothing);
                Assert.That(await BeamNet.ReadToEnd(Client), Is.Empty, "nothing answered");
            }
            BeamListenerStatus S = R.Status;
            Assert.That(S.LastAttempt, Is.EqualTo(BeamProblem.TransferFailed));
            Assert.That(S.Connections, Is.EqualTo(1), "counted once");
            Assert.That(S.FailedProofs, Is.EqualTo(0), "never a failed proof");
            Assert.That(S.Paused, Is.False);
            Assert.That(S.Listens && S.CodeLive, Is.True);
            Assert.That(R.Judgments, Is.EqualTo(0));
            Assert.That(R.Listener.TakeDelivered(), Is.Null);
            await BeamListenerPolicyTests.Cut(R, Array.Empty<byte>(), 2);
        }

        // ---- the original order, many times over ----

        // the original test's two broken messages through its own helper, on a new receiver each round: whichever end comes first,
        // each round ends as the original test asserts
        [Test]
        public async Task TheOriginalBrokenMessages_ManyTimesOver_EachRoundEndsAsTheOriginalTestAsserts()
        {
            for (int Round = 1; Round <= 40; Round++)
            {
                await using Rx R = new Rx().Started();
                await BeamListenerPolicyTests.Cut(R, Broken("a frame of another type"), 1);
                Assert.That(R.Status.LastAttempt, Is.EqualTo(BeamProblem.TransferFailed), "round " + Round);
                await BeamListenerPolicyTests.Cut(R, Broken("a Hello's length over its greatest"), 2);
                Assert.That(R.Status.LastAttempt, Is.EqualTo(BeamProblem.TransferFailed), "round " + Round);
                Assert.That(R.Status.FailedProofs, Is.EqualTo(0), "round " + Round);
            }
        }

        // ---- the original test, as its source keeps it ----

        // it runs on every platform with each of its assertions, and its helper takes only the peer's end (TD-88's correction
        // may not weaken it)
        [Test]
        public void TheOriginalTest_RunsOnEveryPlatform_KeepsItsAssertions_AndItsHelperTakesOnlyThePeersEnd()
        {
            string Source = File.ReadAllText(DocumentationTests.Repo("CampertronUnitTests", "function", "Beam", "Network", "BeamListenerPolicyTests.cs")).Replace("\r\n", "\n");
            Assert.That(Regex.Match(Source, @"\n((?:[ \t]*\[[^\n]*\]\n)*)[ \t]*public class BeamListenerPolicyTests\b").Groups[1].Value, Is.Empty, "no attribute on the class");
            Match Cut = Regex.Match(Source, @"\n        internal static async Task Cut\(Rx R, byte\[\] Bytes, int Connections\)\n        \{\n(.*?)\n        \}\n", RegexOptions.Singleline);
            Assert.That(Cut.Success, Is.True, "the helper");
            Assert.That(Cut.Groups[1].Value, Does.Contain("BeamNet.EndSending(Client);")
                .And.Contain("await BeamNet.ReadToEnd(Client);")
                .And.Contain("await R.Until(S => S.Connections == Connections && S.State == BeamListenerState.Listening")
                .And.Contain("Assert.That(S.Listens && S.CodeLive, Is.True")
                .And.Contain("Assert.That(R.Judgments, Is.EqualTo(0)")
                .And.Contain("Assert.That(R.Listener.TakeDelivered(), Is.Null"));
            Assert.That(Regex.Matches(Cut.Groups[1].Value, @"\bcatch\b|\btry\b|\.Shutdown\(|Assert\.(Ignore|Inconclusive|Pass)").Select(M => M.Value), Is.Empty, "the helper hides nothing");
            Match Test = Regex.Match(Source, @"\n((?:[ \t]*\[[^\n]*\]\n)+)[ \t]*public async Task ABrokenOrPartialMessage_CountsAsAConnection_NeverAsAFailedProof_AndHoldsOnlyItsOwnSlot\(\)\n        \{\n(.*?)\n        \}\n", RegexOptions.Singleline);
            Assert.That(Test.Success, Is.True, "the original test");
            Assert.That(Test.Groups[1].Value.Trim(), Is.EqualTo("[Test]"), "an ordinary test: not ignored, explicit, repeated or left to a platform");
            string Body = Test.Groups[2].Value;
            Assert.That(Regex.Matches(Body, @"Assert\.(Ignore|Inconclusive|Pass)|Assume\.|Warn\.|OperatingSystem\.|RuntimeInformation|\bcatch\b|\.Shutdown\(").Select(M => M.Value), Is.Empty, "nothing skips or hides a part of it");
            foreach (string Kept in new[]
            {
                "await Cut(R, Frame(BeamMessageType.Package, new byte[20]), 1);",
                "Assert.That(R.Status.LastAttempt, Is.EqualTo(BeamProblem.TransferFailed));",
                "await Cut(R, Long, 2);",
                "Assert.That(Busy.Problem, Is.EqualTo(BeamProblem.ReceiverBusy));",
                "Assert.That(R.Status.State, Is.EqualTo(BeamListenerState.Pairing), \"the busy answer started no session\");",
                "Assert.That(S.LastAttempt, Is.EqualTo(BeamProblem.TimedOut));",
                "Assert.That(S.FailedProofs, Is.EqualTo(0));",
                "Assert.That(S.Connections, Is.EqualTo(4));",
                "Assert.That(await BeamNet.ReadToEnd(Slow), Is.Empty, \"the slow connection was closed with nothing said\");",
                "Assert.That(await BeamNet.Refuses(At), Is.True, \"the port is released\");",
                "Assert.That(End.State, Is.EqualTo(BeamListenerState.Cancelled));",
                "Assert.That(End.Listens || End.Accepting || End.CodeLive, Is.False);",
                "Assert.That(R.Listener.TasksRunning, Is.EqualTo(0));",
                "Assert.That(R.Judgments, Is.EqualTo(0));",
                "Assert.That(R.Listener.TakeDelivered(), Is.Null);"
            })
            {
                Assert.That(Body, Does.Contain(Kept), Kept);
            }
        }

        // the original test's two broken messages: a frame of another type, and a Hello whose length is over its greatest
        private static byte[] Broken(string Message)
        {
            if (Message == "a frame of another type")
            {
                return BeamListenerPolicyTests.Frame(BeamMessageType.Package, new byte[20]);
            }
            byte[] Long = BeamListenerPolicyTests.HelloFrame();
            BinaryPrimitives.WriteUInt32BigEndian(Long.AsSpan(1), 200);
            return Long;
        }
    }
}
