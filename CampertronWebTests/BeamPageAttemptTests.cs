using System.Net;
using System.Text.Json;
using CampertronLibrary.function.Transfer.Beam.Flow;
using CampertronUnitTests.function.Beam.Network;
using static CampertronWebTests.TransferPageTests;
using SystemHost = CampertronWebTests.SystemPageTests.SystemHost;

namespace CampertronWebTests
{
    // PT3's F-03 and F-04 in the web UI (business-rules-settings §51): a sender of another version is refused (protocol 1's refusal
    // 1) and the owner's page says so in the shared sentence while the receiver goes on; a sender that leaves before it paired brings
    // the status back to waiting; the live view changes with each (the page's script takes it), and another session sees none of it.
    public partial class BeamPageTests
    {
        private static string LiveKey(WebPage Page) => (string)Page.Xml().Descendants().Single(E => (string?)E.Attribute("id") == "live").Attribute("data-key")!;

        private static async Task<JsonElement> Progress(Browser B, string Key) =>
            JsonDocument.Parse((await B.Get(Address + "?handler=progress&key=" + Uri.EscapeDataString(Key))).Body).RootElement.Clone();

        [Test]
        public async Task ASenderOfAnotherVersion_IsSaidOnTheOwnersPage_InTheSharedSentence_AndNowhereElse()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            using Browser Other = await S.Host.SignedIn();
            int Port = FreePort();
            WebPage Listening = await Listen(Owner, Port);
            string Code = CodeOf(Listening);
            string Key = LiveKey(Listening);
            string ViewBefore = (await Progress(Owner, Key)).GetProperty("view").GetString()!;
            Assert.That(Said(Listening, "status"), Does.Not.Contain(BeamFlowWording.OtherVersionTried));

            Assert.That(await BeamRawAttempts.Run(Port, BeamRawAttempts.Kind.OtherVersion), Is.EqualTo((byte)1), "protocol 1's refusal: no common version");
            WebPage Said_ = await PageUntil(Owner, P => Said(P, "status")?.Contains(BeamFlowWording.OtherVersionTried, StringComparison.Ordinal) == true);
            Assert.That(Said(Said_, "status"), Does.EndWith(BeamFlowWording.ReceiveState(BeamReceiveState.Listening) + " " + BeamFlowWording.OtherVersionTried));
            Assert.That(Said(Said_, "status"), Does.Not.Match("[0-9]"), "no version, address, port or detail");
            Assert.That(Said(Said_, "status"), Does.Not.Contain(BeamFlowWording.AttemptFailed(4)), "not a failed proof");
            Assert.That(CodeOf(Said_), Is.EqualTo(Code), "the same code goes on");
            Assert.That((await Progress(Owner, Key)).GetProperty("view").GetString(), Is.Not.EqualTo(ViewBefore), "a new view: the page's script takes it");
            Assert.That(Free(Port), Is.False, "the receiver goes on");

            WebPage Seen = await Other.Get(Address);
            Assert.That(Seen.Body, Does.Not.Contain(BeamFlowWording.OtherVersionTried).And.Not.Contain(Code), "another session sees nothing of it");
            Assert.That((await Other.Get(Address + "?handler=progress&key=" + Uri.EscapeDataString(Key))).Body, Does.Not.Contain(BeamFlowWording.OtherVersionTried));
            await Act(Owner, "beamstop");
            Assert.That(Free(Port), Is.True);
        }

        // PT3's F-04 at the web UI: a sender that leaves before its Hello, after it or before its proof; while it is there the status
        // says a sender is connecting and another connection is refused busy; once it left the status waits again, with the same code,
        // nothing counted
        [TestCase("BeforeHello")]
        [TestCase("AfterHello")]
        [TestCase("BeforeProof")]
        public async Task ASenderThatLeavesBeforeItPaired_BringsTheOwnersStatusBackToWaiting(string Where)
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            int Port = FreePort();
            string Code = CodeOf(await Listen(Owner, Port));
            using (System.Net.Sockets.Socket Held = await BeamRawAttempts.Hold(Port, Enum.Parse<BeamRawAttempts.Stage>(Where)))
            {
                WebPage Connecting = await PageUntil(Owner, P => Said(P, "status")?.EndsWith(BeamFlowWording.ReceiveState(BeamReceiveState.Pairing), StringComparison.Ordinal) == true);
                Assert.That(Said(Connecting, "status"), Does.EndWith(BeamFlowWording.ReceiveState(BeamReceiveState.Pairing)));
                Assert.That(await BeamRawAttempts.Busy(Port), Is.EqualTo((byte)2), "busy while one is there");
            }
            WebPage Waiting = await PageUntil(Owner, P => Said(P, "status")?.EndsWith(BeamFlowWording.ReceiveState(BeamReceiveState.Listening), StringComparison.Ordinal) == true);
            Assert.That(Said(Waiting, "status"), Does.EndWith(BeamFlowWording.ReceiveState(BeamReceiveState.Listening)));
            Assert.That(Said(Waiting, "status"), Does.Not.Contain(BeamFlowWording.AttemptFailed(4)), "nothing counted");
            Assert.That(CodeOf(Waiting), Is.EqualTo(Code));
            await Act(Owner, "beamstop");
            Assert.That(Free(Port), Is.True);
        }
    }
}
