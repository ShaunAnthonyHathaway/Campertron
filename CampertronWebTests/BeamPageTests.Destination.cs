using System.Net;
using System.Xml.Linq;
using CampertronLibrary.function.Transfer.Beam.Flow;
using CampertronWeb;
using CampertronWeb.Pages;
using static CampertronWebTests.TransferPageTests;
using SystemHost = CampertronWebTests.SystemPageTests.SystemHost;

namespace CampertronWebTests
{
    // The web UI's Send destination (v0.6.1's Send correction, D189; ER-50; business-rules-settings §51): after what to send, the
    // page asks "Where is the receiving Campertron?" (two radio buttons in a fieldset, its legend the question, neither checked until
    // the person chooses, each with its words); then the choice's instruction and fields (for Another computer the address and the
    // port the receiving Campertron shows, for This computer only the port); the review names the destination and the roles. Its
    // heading is always Send settings by Beam. In Campertron's container This computer is shown disabled with its reason, and a
    // forged choice of it is refused. This computer's own addresses are never shown for a send. Every answer goes through the
    // page's protected POSTs (BeamPageSecurityTests' list holds the new handler).
    public partial class BeamPageTests
    {
        private static readonly IReadOnlyList<(IPAddress, string)> Canary = new List<(IPAddress, string)> { (IPAddress.Parse("192.0.2.10"), "canary0") };

        private static XElement Radio(WebPage Page, string Id) => Page.Xml().Descendants("input").Single(I => (string?)I.Attribute("id") == Id);
        private static string? LabelOf(WebPage Page, string Id) => Page.Xml().Descendants("label").SingleOrDefault(L => (string?)L.Attribute("for") == Id)?.Value.Trim();
        private static string? ValueOf(WebPage Page, string Id) => (string?)Page.Xml().Descendants("input").SingleOrDefault(I => (string?)I.Attribute("id") == Id)?.Attribute("value");
        private static bool HasId(WebPage Page, string Id) => Page.Xml().Descendants().Any(E => (string?)E.Attribute("id") == Id);

        private static async Task<WebPage> ToDestination(Browser Owner)
        {
            WebPage Choices = await Act(Owner, "beamsend");
            return await Act(Owner, "choose", Checked(Choices, "choose").Append(("action", "continue")).ToArray());
        }

        private static void AssertNoSenderAddress(WebPage Page, string What)
        {
            Assert.That(Page.Body, Does.Not.Contain("192.0.2.10").And.Not.Contain("canary0"), What + ": this computer's own addresses are never offered for a send");
            Assert.That(Page.Body, Does.Not.Contain(WebTransferWording.ProxyNote), What + ": the reverse proxy's note is the receiver's");
            Assert.That(Page.Body, Does.Not.Contain("The receiver's address").And.Not.Contain("The receiver's port").And.Not.Contain(">The receiver<"), What);
        }

        [Test]
        public async Task D189_TheDestinationStep_AsksWhereFirst_NothingChosen_AndNoAddressField()
        {
            var (S, Owner) = await Scene(Addresses: Canary);
            await using SystemHost _ = S;
            using Browser __ = Owner;
            WebPage Where = await ToDestination(Owner);
            Assert.That(Said(Where, "step-heading"), Is.EqualTo(BeamFlowWording.SendTitle));
            Assert.That(Said(Where, "beam-destination-legend"), Is.EqualTo(BeamFlowWording.DestinationQuestion));
            XElement Fieldset = Where.Xml().Descendants("fieldset").Single(F => (string?)F.Attribute("aria-labelledby") == "beam-destination-legend");
            Assert.That(((string?)Fieldset.Attribute("role"), (string?)Fieldset.Attribute("id"), Fieldset.Attribute("aria-invalid"), Fieldset.Attribute("aria-describedby")), Is.EqualTo(("radiogroup", "beam-destination", (XAttribute?)null, (XAttribute?)null)), "a radio group, nothing refused yet");
            Assert.That(Fieldset.Descendants("input").Select(I => ((string?)I.Attribute("type"), (string?)I.Attribute("name"), (string?)I.Attribute("value"))),
                Is.EqualTo(new[] { ((string?)"radio", (string?)TransferModel.DestinationField, (string?)TransferModel.DestinationThisComputer), ("radio", TransferModel.DestinationField, TransferModel.DestinationAnotherComputer) }));
            foreach (string Id in new[] { "beam-destination-this", "beam-destination-another" })
            {
                XElement Input = Radio(Where, Id);
                Assert.That((Input.Attribute("checked"), Input.Attribute("disabled"), Input.Attribute("aria-invalid")), Is.EqualTo(((XAttribute?)null, (XAttribute?)null, (XAttribute?)null)), Id + ": nothing chosen by itself, none refused");
                Assert.That((string?)Input.Attribute("aria-describedby"), Is.EqualTo(Id + "-help"), Id);
            }
            Assert.That((LabelOf(Where, "beam-destination-this"), LabelOf(Where, "beam-destination-another")), Is.EqualTo((BeamFlowWording.DestinationThisComputer, BeamFlowWording.DestinationAnotherComputer)));
            Assert.That((Said(Where, "beam-destination-this-help"), Said(Where, "beam-destination-another-help")), Is.EqualTo((BeamFlowWording.DestinationThisComputerHelp, BeamFlowWording.DestinationAnotherComputerHelp)));
            Assert.That(HasId(Where, "beam-address") || HasId(Where, "beam-port") || HasId(Where, "beam-code"), Is.False, "no field before a choice");
            Assert.That(Said(Where, "back"), Is.EqualTo(WebTransferWording.BackToChoicesLabel));
            Assert.That(Focused(Where), Is.EqualTo("step-heading"));
            AssertNoSenderAddress(Where, "the question");
            Assert.That(S.Host.Service<WebBeam>().Made, Is.False, "asking makes nothing of Beam's");
        }

        [Test]
        public async Task D189_AnotherComputer_TheInstructionAndItsTwoFields_TheReview_AndBackKeepsEveryValue()
        {
            var (S, Owner) = await Scene(Addresses: Canary);
            await using SystemHost _ = S;
            using Browser __ = Owner;
            WebPage Target = await Destination(Owner, await ToDestination(Owner), TransferModel.DestinationAnotherComputer);
            Assert.That(Said(Target, "step-heading"), Is.EqualTo(BeamFlowWording.SendTitle));
            Assert.That(Said(Target, "beam-destination-chosen"), Is.EqualTo(BeamFlowWording.DestinationQuestion + " " + BeamFlowWording.DestinationAnotherComputer));
            Assert.That(Said(Target, "beam-destination-instruction"), Is.EqualTo(BeamFlowWording.AnotherComputerInstruction));
            Assert.That((LabelOf(Target, "beam-address"), LabelOf(Target, "beam-port")), Is.EqualTo((BeamFlowWording.ShownAddressField, BeamFlowWording.ShownPortField)));
            Assert.That((Said(Target, "beam-address-help"), Said(Target, "beam-port-help")), Is.EqualTo((BeamFlowWording.ShownAddressHelp, BeamFlowWording.ShownPortHelp)));
            Assert.That((ValueOf(Target, "beam-address"), ValueOf(Target, "beam-port")), Is.EqualTo(("", "8791")), "the port starts at 8791; the address is the person's to type");
            Assert.That(Said(Target, "back"), Is.EqualTo(WebTransferWording.ChangeDestinationLabel));
            AssertNoSenderAddress(Target, "Another computer's fields");

            WebPage Review = await Act(Owner, "beamtarget", ("address", " 192.168.1.20 "), ("port", "9000"));
            Assert.That(Said(Review, "beam-destination-review"), Is.EqualTo("Destination: Another computer. The receiving Campertron's address 192.168.1.20, port 9000."));
            Assert.That(Said(Review, "beam-roles"), Is.EqualTo(BeamFlowWording.SendRoles));
            Assert.That(Said(Review, "back"), Is.EqualTo(WebTransferWording.ChangeAddressOrPortLabel));
            Assert.That(Review.Body, Does.Contain(WebTransferWording.ConfirmSendLabel));
            AssertNoSenderAddress(Review, "the review");

            WebPage Again = await Act(Owner, "back");
            Assert.That((ValueOf(Again, "beam-address"), ValueOf(Again, "beam-port")), Is.EqualTo((" 192.168.1.20 ", "9000")), "Back keeps what was typed");
            WebPage Where = await Act(Owner, "back");
            Assert.That(Radio(Where, "beam-destination-another").Attribute("checked"), Is.Not.Null, "Back keeps the choice");
            Assert.That(Radio(Where, "beam-destination-this").Attribute("checked"), Is.Null);
            WebPage Choices = await Act(Owner, "back");
            Assert.That(FormOf(Choices, "choose"), Is.Not.Null, "and Back again is what to send");
            Assert.That(S.Host.Service<WebBeam>().Made, Is.False, "nothing connects before Send now");
        }

        [Test]
        public async Task D189_ThisComputer_AsksOnlyForThePort_AndSendsToASeparateReceiver_Over127001()
        {
            var (S, Owner) = await Scene(Addresses: Canary);
            await using SystemHost _ = S;
            using Browser __ = Owner;
            int Port = FreePort();
            using PeerReceiver Receiver = PeerReceiver.Start(Port);
            WebPage Target = await Destination(Owner, await ToDestination(Owner), TransferModel.DestinationThisComputer);
            Assert.That(HasId(Target, "beam-address"), Is.False, "This computer asks for no address");
            Assert.That(Said(Target, "beam-destination-instruction"), Is.EqualTo(BeamFlowWording.ThisComputerInstruction));
            Assert.That(LabelOf(Target, "beam-port"), Is.EqualTo(BeamFlowWording.ShownPortField));
            WebPage Review = await Act(Owner, "beamtarget", ("port", Port.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            Assert.That(Said(Review, "beam-destination-review"), Is.EqualTo("Destination: This computer. The receiving Campertron's address 127.0.0.1, port " + Port + "."));
            Assert.That(Said(Review, "back"), Is.EqualTo(WebTransferWording.ChangePortLabel));
            AssertNoSenderAddress(Review, "This computer's review");
            await SendNow(Owner, Receiver.Code);
            Assert.That(await Receiver.Arrived(), Is.Not.Null, "the separate receiver of this computer has the settings");
            WebPage Done = await Settled(Owner, S);
            Assert.That(Said(Done, "status"), Does.Contain("The receiver has the settings."));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("This")]
        [TestCase("both")]
        public async Task D189_NoChoice_OrAnUnknownOne_IsSaidAtTheQuestion_WithTheFocusOnItsFirstChoice(string? Sent)
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            await ToDestination(Owner);
            WebPage Refused = Sent == null ? await Act(Owner, "beamdestination") : await Act(Owner, "beamdestination", (TransferModel.DestinationField, Sent));
            Assert.That(Said(Refused, "beam-destination-error"), Is.EqualTo("Error: " + BeamFlowWording.DestinationNotChosen));
            Assert.That(Focused(Refused), Is.EqualTo("beam-destination-this"));
            foreach (string Id in new[] { "beam-destination-this", "beam-destination-another" })
            {
                XElement Input = Radio(Refused, Id);
                Assert.That(((string?)Input.Attribute("aria-invalid"), (string?)Input.Attribute("aria-describedby")), Is.EqualTo(((string?)null, Id + "-help beam-destination-error")), Id);
            }
            // the problem is the group's: the radio group says it is invalid and points to it
            XElement Group = Refused.Xml().Descendants("fieldset").Single(F => (string?)F.Attribute("id") == "beam-destination");
            Assert.That(((string?)Group.Attribute("role"), (string?)Group.Attribute("aria-invalid"), (string?)Group.Attribute("aria-describedby")), Is.EqualTo(("radiogroup", "true", "beam-destination-error")));
            Assert.That(Notice(Refused), Is.Null, "said at the question");
            Assert.That(FormOf(Refused, "beamtarget"), Is.Null, "nothing goes on without a choice");
        }

        [Test]
        public async Task D189_AStepSkipped_IsRefused_TheTargetNeedsAChoiceFirst()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            WebPage Where = await ToDestination(Owner);
            // a target posted from the question's own page (its state) is no step of this stage: nothing goes on
            WebPage Posted = await Owner.Post(Address + "?handler=beamtarget", ("state", StateOf(Where, "beamdestination")), ("address", "127.0.0.1"), ("port", "8791"));
            Assert.That(Posted.Status, Is.EqualTo(HttpStatusCode.Redirect));
            WebPage After = await Owner.Get(Address);
            Assert.That(FormOf(After, "beamsendnow"), Is.Null, "no review without a destination");
            Assert.That(S.Host.Service<WebBeam>().Made, Is.False);
        }

        // the receive is not a send: neither its native form nor the container's asks where anyone is (D189 changes the Send step
        // only); the native form keeps This computer only first and 8791, the container's its two fields only
        [Test]
        public async Task D189_TheReceiveForms_NativeAndInTheContainer_AskNoDestination_AndAreAsTheyWere()
        {
            var (S, Owner) = await Scene(Addresses: Canary);
            await using (S)
            using (Owner)
            {
                WebPage Native = await Act(Owner, "beamreceive");
                Assert.That(FormOf(Native, "beamstart"), Is.Not.Null);
                Assert.That(HasId(Native, "beam-destination") || Native.Body.Contains(BeamFlowWording.DestinationQuestion, StringComparison.Ordinal), Is.False, "no destination question on the native receive");
                Assert.That(Radio(Native, "scope-this").Attribute("checked")?.Value, Is.EqualTo("checked"), "This computer only by default, as before");
                Assert.That(ValueOf(Native, "beam-receive-port"), Is.EqualTo("8791"));
            }
            var (C, InContainer) = await Scene(Addresses: new List<(IPAddress, string)>(), More: Settings =>
            {
                Settings.ContainerMode = true;
                Settings.BeamSubnetList = () => new List<(IPAddress, int)> { (IPAddress.Parse("172.17.0.0"), 16) };
            });
            await using SystemHost _ = C;
            using Browser __ = InContainer;
            WebPage Setup = await Act(InContainer, "beamreceive");
            XElement Form = FormOf(Setup, "beamstart")!;
            Assert.That(Form.Descendants("input").Select(I => (string?)I.Attribute("name")), Is.EqualTo(new[] { "__RequestVerificationToken", "state", "address", "port" }), "the container's two fields only");
            Assert.That(HasId(Setup, "beam-destination") || Setup.Body.Contains(BeamFlowWording.DestinationQuestion, StringComparison.Ordinal), Is.False, "no destination question on the container's receive");
            Assert.That(ValueOf(Setup, "beam-receive-port"), Is.EqualTo("8791"));
        }

        [Test]
        public async Task D189_InCampertronsContainer_ThisComputerIsShownDisabledWithItsReason_AndAForgedChoiceIsRefused()
        {
            var (S, Owner) = await Scene(Addresses: new List<(IPAddress, string)>(), More: Settings =>
            {
                Settings.ContainerMode = true;
                Settings.BeamSubnetList = () => new List<(IPAddress, int)> { (IPAddress.Parse("172.17.0.0"), 16) };
            });
            await using SystemHost _ = S;
            using Browser __ = Owner;
            WebPage Where = await ToDestination(Owner);
            XElement This = Radio(Where, "beam-destination-this");
            Assert.That(((string?)This.Attribute("disabled"), This.Attribute("checked")), Is.EqualTo(("disabled", (XAttribute?)null)));
            Assert.That(Said(Where, "beam-destination-this-help"), Is.EqualTo(BeamFlowWording.DestinationThisComputerUnavailable), "the reason, where the choice is");
            Assert.That(Radio(Where, "beam-destination-another").Attribute("disabled"), Is.Null);
            Assert.That(Where.Body, Does.Not.Contain("172.17.").And.Not.Contain("Docker").And.Not.Contain(WebTransferWording.ProxyNote), "no Docker internals on the generic Send");
            WebPage Forged = await Act(Owner, "beamdestination", (TransferModel.DestinationField, TransferModel.DestinationThisComputer));
            Assert.That(Said(Forged, "beam-destination-error"), Is.EqualTo("Error: " + BeamFlowWording.DestinationThisComputerUnavailable));
            Assert.That(Focused(Forged), Is.EqualTo("beam-destination-another"), "the focus on the choice that can be taken");
            WebPage Target = await Destination(Owner, Forged, TransferModel.DestinationAnotherComputer);
            Assert.That(Said(Target, "beam-destination-instruction"), Is.EqualTo(BeamFlowWording.AnotherComputerInstruction));
            WebPage Review = await Act(Owner, "beamtarget", ("address", "192.168.1.20"), ("port", "8791"));
            Assert.That(Said(Review, "beam-destination-review"), Is.EqualTo("Destination: Another computer. The receiving Campertron's address 192.168.1.20, port 8791."));
        }
    }
}
