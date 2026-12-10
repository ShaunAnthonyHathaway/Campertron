using System.Text.RegularExpressions;
using CampertronLibrary.function.Transfer.Beam;
using CampertronLibrary.function.Transfer.Beam.Flow;
using CampertronWeb.Pages;

namespace CampertronWebTests
{
    // The container's Beam receive in web mode's release smoke test (v0.6.1, D188; .github/release-policy/web-smoke.py, its
    // container mode's second part). The smoke test walks the released web UI's transfer page with words, ids, form actions and
    // field names it holds as text. These tests compare them with the web UI's and the library's own, and the image metadata it
    // expects with the Dockerfile, so a change that the smoke test would refuse fails here, in every pull request's CI.
    public class BeamContainerSmokeContractTests
    {
        private static string Root()
        {
            string Folder = TestContext.CurrentContext.TestDirectory;
            while (!File.Exists(Path.Join(Folder, "Campertron.sln")))
            {
                Folder = Path.GetDirectoryName(Folder) ?? throw new AssertionException("the repository was not found above the test folder");
            }
            return Folder;
        }

        private static string Read(params string[] Parts) => File.ReadAllText(Path.Join(new[] { Root() }.Concat(Parts).ToArray()));
        private static string Harness() => Read(".github", "release-policy", "web-smoke.py");

        private static string Constant(string Name)
        {
            Match Found = Regex.Match(Harness(), "^" + Name + " = \"([^\"\\\\]*)\"\\r?$", RegexOptions.Multiline);
            Assert.That(Found.Success, Is.True, "web-smoke.py has no constant " + Name);
            return Found.Groups[1].Value;
        }

        private static string[] Tuple(string Name)
        {
            Match Found = Regex.Match(Harness(), "^" + Name + " = \\(([^)\\r\\n]*)\\)\\r?$", RegexOptions.Multiline);
            Assert.That(Found.Success, Is.True, "web-smoke.py has no tuple " + Name);
            return Regex.Matches(Found.Groups[1].Value, "\"([^\"]*)\"").Select(M => M.Groups[1].Value).ToArray();
        }

        // the smoke test's own part of the script: from its heading to the script's entry
        private static string BeamPart()
        {
            string Text = Harness();
            int From = Text.IndexOf("# ---- a container's Beam receive (v0.6.1, decision D188) ----\n\nclass Visitor", StringComparison.Ordinal);
            int To = Text.IndexOf("\ndef main(", StringComparison.Ordinal);
            Assert.That(From > 0 && To > From, Is.True, "web-smoke.py has the container's Beam receive before its entry");
            return Text.Substring(From, To - From);
        }

        [Test]
        public void TheImagesMetadata_IsTheDockerfiles_TwoDocumentedPorts_NeitherPublished_TheEntrypointAndUserUnchanged()
        {
            string Dockerfile = Read("CampertronConsole", "Dockerfile");
            string[] Instructions = Dockerfile.Split('\n').Select(L => L.TrimEnd('\r')).Where(L => L.Length > 0 && !L.TrimStart().StartsWith('#')).ToArray();
            string[] Exposed = Instructions.Where(L => L.StartsWith("EXPOSE", StringComparison.Ordinal)).ToArray();
            Assert.That(Exposed, Is.EqualTo(new[] { "EXPOSE 8790", "EXPOSE 8791" }), "the web UI's port and the Beam port, each on its own line, and no other");
            Assert.That(Tuple("IMAGE_EXPOSED_PORTS"), Is.EqualTo(new[] { "8790/tcp", "8791/tcp" }));
            Assert.That(Regex.Matches(Dockerfile, @"\b879[01]\b/udp|EXPOSE[^\n]*udp", RegexOptions.IgnoreCase), Is.Empty, "TCP only");
            Assert.That(Instructions.Where(L => L.StartsWith("ENTRYPOINT", StringComparison.Ordinal)), Is.EqualTo(new[] { "ENTRYPOINT [\"dotnet\", \"CampertronConsole.dll\"]" }));
            Assert.That(Tuple("IMAGE_ENTRYPOINT"), Is.EqualTo(new[] { "dotnet", "CampertronConsole.dll" }));
            Assert.That(Instructions.Where(L => L.StartsWith("USER", StringComparison.Ordinal)).Last(), Is.EqualTo("USER app"), "the image's user, last set, is app (UID 1654)");
            Assert.That(Constant("IMAGE_USER"), Is.EqualTo("app"));
            Assert.That(Instructions.Any(L => Regex.IsMatch(L, @"^(HEALTHCHECK|VOLUME|CMD)\b")), Is.False, "no health check, volume or command was added");
            Assert.That(Dockerfile, Does.Not.Contain("--publish").And.Not.Contain("-p 879").And.Not.Contain("0.0.0.0").And.Not.Contain("DOTNET_RUNNING_IN_CONTAINER="),
                "a Dockerfile can't publish a port, and it sets no container variable of its own");
            // the Beam port is the library's fixed container port and the default host port, never web mode's
            Match Port = Regex.Match(Harness(), "^BEAM_CONTAINER_PORT = (\\d+)\\r?$", RegexOptions.Multiline);
            Assert.That(Port.Success && int.Parse(Port.Groups[1].Value) == BeamContainerRules.ListenPort && BeamContainerRules.DefaultHostPort == BeamContainerRules.ListenPort, Is.True);
            Assert.That(BeamContainerRules.ListenPort, Is.EqualTo(8791).And.Not.EqualTo(CampertronLibrary.function.WebAccess.WebArguments.DefaultPort));
        }

        [Test]
        public void TheWords_AreTheLibrarysAndTheWebUis()
        {
            Assert.That(Constant("TRANSFER_PATH"), Is.EqualTo("/settings/transfer"));
            Assert.That(Read("CampertronWeb", "Pages", "Transfer.cshtml"), Does.StartWith("@page \"" + Constant("TRANSFER_PATH") + "\""));
            Assert.That(Constant("CONFIRM_VALUE"), Is.EqualTo(TransferModel.ConfirmValue));
            Assert.That(Constant("BEAM_ADDRESS_LINE").Replace("{address}", "192.0.2.7"), Is.EqualTo(BeamFlowWording.Where(true, new[] { "192.0.2.7" })));
            Assert.That(Constant("BEAM_PORT_LINE").Replace("{port}", "45678"), Is.EqualTo(BeamFlowWording.Port(45678)));
            Assert.That(Constant("BEAM_TIME_LEFT_LINE"), Is.EqualTo(BeamFlowWording.TimeLeft(TimeSpan.FromMinutes(10))).And.EqualTo(BeamFlowWording.TimeLeft(TimeSpan.FromSeconds(9 * 60 + 1))),
                "a receiver that just started has more than nine of its ten minutes left");
            Assert.That(Constant("BEAM_DELIVERED"), Is.EqualTo(BeamFlowWording.SendStep(BeamSendStep.Delivered)));
            Assert.That(Constant("BEAM_STOPPED"), Is.EqualTo(BeamWording.ReceiverWords(BeamOutcome.Cancelled, BeamProblem.ReceiverStopped))
                .And.EqualTo(BeamWording.ReceiverWords(BeamOutcome.Cancelled, BeamProblem.Cancelled)));
            // since v0.6.1's Send correction (D189): the sender's destination question, its field and Another computer's value
            Assert.That((Constant("BEAM_DESTINATION_QUESTION"), Constant("BEAM_DESTINATION_FIELD"), Constant("BEAM_DESTINATION_ANOTHER")),
                Is.EqualTo((BeamFlowWording.DestinationQuestion, TransferModel.DestinationField, TransferModel.DestinationAnotherComputer)));
            Assert.That(Harness(), Does.Contain("BEAM_DESTINATION_THIS_DISABLED = r'<input type=\"radio\" id=\"beam-destination-this\" name=\"" + TransferModel.DestinationField + "\" value=\"" + TransferModel.DestinationThisComputer + "\"[^>]* disabled=\"disabled\"'"));
            string[] Native = Tuple("BEAM_NATIVE_WORDS");
            Assert.That(Native, Has.Length.EqualTo(2));
            Assert.That(Native[0], Is.EqualTo(BeamFlowWording.ThisComputerOnly));
            Assert.That(BeamFlowWording.LocalNetwork.StartsWith(Native[1], StringComparison.Ordinal), Is.True, "the native scope's second word begins the choice's label");
            // none of a container's own sentences holds a word the smoke test refuses on a container's page
            foreach (string Sentence in new[] { BeamFlowWording.ContainerListens, BeamFlowWording.ContainerSenderConnects, BeamFlowWording.ContainerTrustedNetwork,
                BeamFlowWording.ContainerAddressField, BeamFlowWording.ContainerAddressHelp, BeamFlowWording.ContainerPortField, BeamFlowWording.ContainerPortHelp })
            {
                Assert.That(Native.Any(Sentence.Contains) || Sentence.Contains("0.0.0.0") || Sentence.Contains("[::]"), Is.False, Sentence);
            }
        }

        [Test]
        public void ThePairingCodesPattern_TakesEveryCodeTheReceiverShows()
        {
            string Pattern = Constant("PAIRING_CODE");
            Assert.That(BeamCode.Alphabet.All(C => Regex.IsMatch(C.ToString(), "^[A-Z2-9]$")), Is.True);
            for (int i = 0; i < 50; i++)
            {
                char[] Code = BeamCode.Generate();
                Assert.That(Regex.IsMatch(new string(BeamCode.Display(Code)), "^" + Pattern + "$"), Is.True);
            }
        }

        [Test]
        public void TheIdsFormsAndFields_AreTheTransferPagesAndTheSignInsOwn()
        {
            string Page = Read("CampertronWeb", "Pages", "Transfer.cshtml"), Part = BeamPart();
            string[] Ids = Regex.Matches(Part, "(?:element|attribute)\\((?:setup|listening|arrived|stopped|page), \"([a-z-]+)\"").Select(M => M.Groups[1].Value).Distinct().ToArray();
            Assert.That(Ids, Is.EquivalentTo(new[] { "beam-receive-address", "beam-receive-port", "beam-code", "beam-where", "beam-port-shown", "beam-copy-address", "beam-copy-port",
                "beam-time-left", "status" }));
            foreach (string Id in Ids)
            {
                Assert.That(Page, Does.Contain("id=\"" + Id + "\""), Id);
            }
            Assert.That(Constant("BEAM_CAME_BY_BEAM_ID"), Is.EqualTo("came-by-beam"));
            Assert.That(Page, Does.Contain("<p id=\"came-by-beam\">@BeamFlowWording.CameByBeam</p>"));
            Assert.That(Page, Does.Contain("id=\"beam-copy-address\" data-copy-text=\"@(R.Addresses.FirstOrDefault() ?? string.Empty)\"")
                .And.Contain("id=\"beam-copy-port\" data-copy-text=\"@Invariant(R.Port)\""), "Copy copies the view's address and port: in a container the advertised ones");
            Assert.That(Page, Does.Contain("<p class=\"beam-code-text\" id=\"beam-code\" aria-hidden=\"true\">@Code</p>"));
            string[] Handlers = Regex.Matches(Part, "(?:act|has_form)\\((?:[a-z_.()]+, )?\"([a-z]+)\"").Select(M => M.Groups[1].Value)
                .Concat(Regex.Matches(Part, "\\?handler=([a-z]+)\"").Select(M => M.Groups[1].Value)).Distinct().ToArray();
            Assert.That(Handlers, Is.EquivalentTo(new[] { "beamreceive", "beamstart", "beamstop", "beamsend", "choose", "beamdestination", "beamtarget", "beamsendnow", "beamcancel", "select", "cancel" }));
            foreach (string Handler in Handlers)
            {
                Assert.That(Page, Does.Contain("<form method=\"post\" action=\"/settings/transfer?handler=" + Handler + "\" novalidate=\"novalidate\">"), Handler);
            }
            // the fields the smoke test sends: the receiver's two, the sender's four, the choices' button, and the password's
            foreach (string Field in new[] { "id=\"beam-receive-address\" name=\"address\"", "id=\"beam-receive-port\" name=\"port\"", "id=\"beam-address\" name=\"address\"",
                "<input type=\"radio\" id=\"beam-destination-this\" name=\"@TransferModel.DestinationField\" value=\"@TransferModel.DestinationThisComputer\"",
                "disabled=\"@(ThisUnavailable == null ? null : \"disabled\")\"",
                "<input type=\"radio\" id=\"beam-destination-another\" name=\"@TransferModel.DestinationField\" value=\"@TransferModel.DestinationAnotherComputer\"",
                "id=\"beam-port\" name=\"port\"", "id=\"beam-code\" name=\"code\"", "id=\"confirm-send\" name=\"confirm\" value=\"@TransferModel.ConfirmValue\"",
                "name=\"action\" value=\"continue\"", "<input type=\"hidden\" name=\"state\" value=\"@State\" />" })
            {
                Assert.That(Page, Does.Contain(Field), Field);
            }
            string Setup = Read("CampertronWeb", "Pages", "Setup.cshtml"), SignIn = Read("CampertronWeb", "Pages", "SignIn.cshtml");
            Assert.That(Setup, Does.Contain("<form method=\"post\" action=\"/setup\" novalidate=\"novalidate\">").And.Contain("name=\"Code\"").And.Contain("name=\"Password\"").And.Contain("name=\"Repeat\""));
            Assert.That(SignIn, Does.Contain("<form method=\"post\" action=\"@Model.FormAction\" novalidate=\"novalidate\">").And.Contain("name=\"Password\""));
            Assert.That(Part, Does.Contain("[(\"Code\", setup_code), (\"Password\", password), (\"Repeat\", password)]").And.Contain("\"/signin\", [(\"Password\", password)], exact=False"));
        }

        [Test]
        public void TheSmokeTest_PublishesOnLoopbackOnly_NeverPullsBuildsOrPushes_AndIsAlwaysRunByContainerMode()
        {
            string Part = BeamPart(), Text = Harness();
            Assert.That(Regex.Matches(Part, "\"--publish\", \"([^\"]*)\"").Select(M => M.Groups[1].Value).Distinct(), Is.EqualTo(new[] { "127.0.0.1::%d" }),
                "each published port on this computer's loopback address, its host port Docker's choice");
            Assert.That(Regex.Matches(Part, "\"--pull\", \"([a-z]+)\"").Select(M => M.Groups[1].Value).Distinct(), Is.EqualTo(new[] { "never" }));
            Assert.That(Regex.Matches(Part, "\"--network\", \"([a-z]+)\"").Select(M => M.Groups[1].Value), Is.EquivalentTo(new[] { "host", "none" }),
                "the sender in this computer's namespace (its web UI told 127.0.0.1), the cleanup without a network; the receiver on Docker's bridge");
            Assert.That(Part, Does.Contain("args.image, \"--web\", \"--listen\", \"127.0.0.1\", \"--port\", str(sender_port))"));
            Assert.That(Part, Does.Not.Contain("\"push\"").And.Not.Contain("\"build\"").And.Not.Contain("\"pull\"").And.Not.Contain("\"tag\"").And.Not.Contain("\"login\"")
                .And.Not.Contain("--privileged").And.Not.Contain("environ").And.Not.Contain("getenv").And.Not.Contain("\"--env\"").And.Not.Contain("ghcr.io"));
            Assert.That(Part, Does.Contain("expect(opened == 0 and datagrams == 0,"), "the receiver's own namespace opened no connection and sent no datagram");
            Assert.That(Part, Does.Contain("(\"address\", \"127.0.0.1\"), (\"port\", str(beam_port))").And.Contain("(\"address\", \"127.0.0.1\"), (\"port\", str(port))"),
                "the receiver advertises, and the sender is given, 127.0.0.1 and the published host port alone");
            // container mode calls it, always: once, after web mode's own checks, with no option, variable or condition
            Assert.That(Regex.Matches(Text, @"container_beam\("), Has.Count.EqualTo(2), "its definition and one call");
            Assert.That(Text, Does.Contain("    if failure is not None:\n        raise failure\n    # since v0.6.1 (decision D188) container mode always goes on to a container's Beam receive: no option leaves it out\n    container_beam(args)\n    say(\"passed\")\n"));
            Assert.That(Regex.IsMatch(Text, @"add_argument\(""--[a-z-]*beam"), Is.False, "no option of the command line names Beam");
            string Workflow = Read(".github", "workflows", "release.yml");
            Assert.That(Regex.Matches(Workflow, @"python3 -I \.github/release-policy/web-smoke\.py container --image (campertron-smoke(?:-arm64)?:local) --version ""\$VERSION"" --icon assets/icon/campertron\.ico\n")
                .Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "campertron-smoke:local", "campertron-smoke-arm64:local" }),
                "the release workflow's two container steps run container mode on the validated amd64 and arm64 images, unchanged");
        }

        [Test]
        public void TheSearchTheSenderSends_IsASearchFileTheWebUiLists()
        {
            Match Found = Regex.Match(Harness(), "^SMOKE_SEARCH = \\((.*?)\\)\\r?$", RegexOptions.Multiline | RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True);
            string Text = string.Concat(Regex.Matches(Found.Groups[1].Value, "\"([^\"]*)\"").Select(M => M.Groups[1].Value)).Replace("\\n", "\n").Replace("%s", "smoke0123456789abcdef");
            Assert.That(Text, Is.EqualTo(ResultsPageTests.Search("smoke0123456789abcdef", AutoRun: false, Campground: "232447")), "the tests' own search file, not enabled, so nothing would ever run it");
        }
    }
}
