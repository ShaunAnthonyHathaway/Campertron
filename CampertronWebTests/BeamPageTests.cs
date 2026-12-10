using System.Net;
using System.Net.Sockets;
using System.Xml.Linq;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using CampertronLibrary.function.Transfer.Beam.Flow;
using CampertronLibrary.function.Transfer.Flow;
using CampertronWeb.Pages;
using static CampertronWebTests.TransferPageTests;
using SystemHost = CampertronWebTests.SystemPageTests.SystemHost;

namespace CampertronWebTests
{
    // Beam in the web UI (v0.4.0's phase 23, D154; business-rules-settings §51): the transfer page's Send settings by Beam… and Receive
    // settings by Beam… over the shared flow, against the shared flow's own send and receiver (the interactive console's and the desktop
    // GUI's, which both use it), each with a settings folder of its own, on loopback only. Canaries stand for every secret, and every
    // answer, console line and the code's places are searched for them. Nothing reaches another computer, a real settings folder or the
    // user's home folder.
    [NonParallelizable]
    public partial class BeamPageTests
    {
        internal const string CodeCanaryPattern = "[A-Z2-9]{4}-[A-Z2-9]{4}-[A-Z2-9]{4}";
        internal static readonly TimeSpan Long = TimeSpan.FromSeconds(30);
        private TransferPageTests Seams = null!;
        private HangScope Hang = null!;

        [SetUp]
        public void SetUp()
        {
            Hang = new HangScope();
            Seams = new TransferPageTests();
            Seams.SetUp();
            //the apply's stages into the trace, by their fixed names (a test that sets its own seam replaces this one)
            TransferApply.Step = (Name, Path_) => Hang.Trace.Stage(Name);
        }

        [TearDown]
        public void TearDown() => Hang.TearDown(() => Seams.TearDown());

        // ---- the scene ----

        // the transfer page's scene (a web UI with a password; General.yaml, Email.yaml with its canary password, Ntfy.yaml with its
        // canary topic, two search files, Camp.History; a signed-in browser), Beam's clock and address list as a test gives them
        internal static Task<(SystemHost S, Browser Owner)> Scene(bool Files = true, TimeProvider? Time = null, IReadOnlyList<(IPAddress, string)>? Addresses = null,
            Action<WebHostSettings>? More = null, string WebYaml = WebText) =>
            TransferPageTests.Scene(Files, WebYaml: WebYaml, More: Settings =>
            {
                Settings.BeamTime = Time;
                if (Addresses != null)
                {
                    Settings.BeamAddressList = () => Addresses;
                }
                More?.Invoke(Settings);
            });

        internal static int FreePort() => ConsoleBeamProcessTests.FreePort();
        internal static bool CanBind(IPAddress Address, int Port) => ConsoleBeamProcessTests.CanBind(Address, Port);
        internal static bool Free(int Port) => CanBind(IPAddress.Loopback, Port) && CanBind(IPAddress.IPv6Loopback, Port);

        // a peer's settings folder: General.yaml, Email.yaml (a canary password), Ntfy.yaml (a canary topic) and one search file
        internal const string PeerSmtp = "cnry-peer-smtp-5150";
        internal const string PeerTopic = "cnry-peer-topic-8812";
        internal const string PeerGeneral = "outputTo: HtmlFile\nrefreshRidbDataDayInterval: 9\nautoRefresh: false\n";
        internal const string PeerSearch = "displayName: Beamed trip\nautoRun: false\ncampgroundID: '232447'\n";

        internal static string PeerFolder(bool WithSecrets = true)
        {
            string Folder = WebTestHost.NewFolder();
            File.WriteAllText(Path.Join(Folder, "General.yaml"), PeerGeneral);
            File.WriteAllText(Path.Join(Folder, "Beamed.yaml"), PeerSearch);
            if (WithSecrets)
            {
                File.WriteAllText(Path.Join(Folder, "Email.yaml"), "smtpServer: mail.peer.invalid\nsmtpPort: 587\nsmtpUsername: peer\nsmtpPassword: " + PeerSmtp
                    + "\nsendToAddressList:\n  - peer@example.invalid\nsendFromAddress: peer@example.invalid\n");
                WriteOwnerOnly(Path.Join(Folder, "Ntfy.yaml"), "enabled: false\nserver: https://ntfy.peer.invalid\ntopic: " + PeerTopic + "\n");
            }
            return Folder;
        }

        // the shared flow's send from a peer's folder (every file and search; the secrets chosen), with the code typed
        internal static async Task<BeamSendOutcome> PeerSend(string Folder, int Port, string Code, string Address = "127.0.0.1", params TransferSecretKind[] Secrets)
        {
            using var App = new BeamApplication();
            var Choices = new TransferExportChoices(TransferExport.Offer(Folder));
            foreach (TransferSecretKind Secret in Secrets)
            {
                Assert.That(Choices.Choose(Secret, true), Is.Null, "the peer's secret " + Secret);
            }
            HangTrace.Active?.Mark(HangPoint.PeerSendStarted);
            (BeamSendFlow? Flow, string? Refusal) = BeamSendFlow.Start(App, Folder, Choices.Selection(), Address, Port, Code);
            Assert.That(Refusal, Is.Null);
            BeamSendOutcome Outcome = await Flow!.Completion.WaitAsync(Long);
            HangTrace.Active?.Mark(HangPoint.PeerSendEnded, Outcome.Delivered ? 1 : 0);
            Flow.Dispose();
            return Outcome;
        }

        // the shared flow's receiver of a peer (this computer only), its code as its screen shows it
        internal sealed class PeerReceiver : IDisposable
        {
            internal BeamApplication App { get; } = new BeamApplication();
            internal BeamReceiveFlow Flow { get; private set; } = null!;
            internal string Code { get; private set; } = string.Empty;
            internal int Port { get; private set; }

            internal static PeerReceiver Start(int Port)
            {
                var Peer = new PeerReceiver { Port = Port };
                (BeamReceiveFlow? Flow, string? Refusal) = BeamReceiveFlow.Start(Peer.App, false, null, Port);
                Assert.That(Refusal, Is.Null, "the peer's receiver");
                Peer.Flow = Flow!;
                char[] Code = Flow!.CopyCode()!;
                Peer.Code = new string(Code);
                Array.Clear(Code);
                return Peer;
            }

            // what arrived, once the receiver ended as a delivery
            internal async Task<TransferPackage?> Arrived()
            {
                await Flow.Completion.WaitAsync(Long);
                return Flow.TakePackage()?.Use();
            }

            public void Dispose()
            {
                Flow?.Dispose();
                App.Dispose();
            }
        }

        // ---- the page ----

        // Receive settings by Beam…, then Start the receiver (this computer only unless an address is chosen); the page that follows
        internal static async Task<WebPage> Listen(Browser Owner, int Port, string? NetworkAddress = null)
        {
            WebPage Setup = await Owner.Get(Address);
            if (FormOf(Setup, "beamstart") == null)
            {
                Setup = await Act(Owner, "beamreceive");
            }
            Assert.That(FormOf(Setup, "beamstart"), Is.Not.Null, Setup.Body);
            var Fields = new List<(string, string)> { ("port", Port.ToString(System.Globalization.CultureInfo.InvariantCulture)) };
            Fields.Add(("scope", NetworkAddress == null ? TransferModel.ScopeThisComputer : TransferModel.ScopeLocalNetwork));
            if (NetworkAddress != null)
            {
                Fields.Add(("address", NetworkAddress));
            }
            HangTrace.Active?.Mark(HangPoint.ReceiverStartAsked);
            WebPage Listening = await Act(Owner, "beamstart", Fields.ToArray());
            HangTrace.Active?.Mark(HangPoint.ReceiverListening, FormOf(Listening, "beamstop") == null ? 0 : 1);
            return Listening;
        }

        // the code as the receiver's page shows it
        internal static string CodeOf(WebPage Page)
        {
            string? Code = Said(Page, "beam-code");
            Assert.That(Code, Does.Match("^" + CodeCanaryPattern + "$"), "the code on the receiver's page: " + Page.Body);
            //that a code was shown, never the code
            HangTrace.Active?.Mark(HangPoint.CodeShown);
            return Code!;
        }

        // the owner's page once its receiver or send ended (its end taken into the page's steps)
        internal static async Task<WebPage> Settled(Browser Owner, SystemHost S)
        {
            var Clock = System.Diagnostics.Stopwatch.StartNew();
            while (true)
            {
                WebPage Page = await Owner.Get(Address);
                if (FormOf(Page, "beamstop") == null && FormOf(Page, "beamcancel") == null)
                {
                    HangTrace.Active?.Mark(HangPoint.ArrivedTaken);
                    return Page;
                }
                Assert.That(Clock.Elapsed, Is.LessThan(Long), "the activity ended: " + Page.Body);
                await Task.Delay(25);
            }
        }

        // the owner's page once it shows what the condition looks for (a state the receiver publishes after an event the test saw from
        // the other side), bounded
        internal static async Task<WebPage> PageUntil(Browser Owner, Func<WebPage, bool> Shows)
        {
            var Clock = System.Diagnostics.Stopwatch.StartNew();
            while (true)
            {
                WebPage Page = await Owner.Get(Address);
                if (Shows(Page) || Clock.Elapsed >= Long)
                {
                    return Page;
                }
                //four a second at most: within the web UI's 240 requests a minute from a client for the whole bound
                await Task.Delay(250);
            }
        }

        // Send settings by Beam… with the Export's choices (secrets as given), where the receiving Campertron is (since D189:
        // Another computer, which takes any address a receiver shows), its address and port, the review
        internal static async Task<WebPage> SendToReview(Browser Owner, string ReceiverAddress, int Port, params string[] Secrets)
        {
            WebPage Choices = await Owner.Get(Address);
            if (FormOf(Choices, "choose") == null && FormOf(Choices, "beamsend") == null)
            {
                //a result shows Done first
                await Act(Owner, "cancel");
            }
            if (FormOf(Choices, "choose") == null)
            {
                Choices = await Act(Owner, "beamsend");
            }
            Assert.That(FormOf(Choices, "choose"), Is.Not.Null, Choices.Body);
            WebPage Where = await Act(Owner, "choose", Checked(Choices, "choose").Concat(Secrets.Select(S => ("secret", S))).Append(("action", "continue")).ToArray());
            WebPage Target = await Destination(Owner, Where, TransferModel.DestinationAnotherComputer);
            return await Act(Owner, "beamtarget", ("address", ReceiverAddress), ("port", Port.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }

        // the destination's question answered (D189): This computer or Another computer; the page of what that choice needs
        internal static async Task<WebPage> Destination(Browser Owner, WebPage Where, string Kind)
        {
            Assert.That(FormOf(Where, "beamdestination"), Is.Not.Null, Where.Body);
            WebPage Target = await Act(Owner, "beamdestination", (TransferModel.DestinationField, Kind));
            Assert.That(FormOf(Target, "beamtarget"), Is.Not.Null, Target.Body);
            return Target;
        }

        // Send now from the review, with the code and the confirmation
        internal static Task<WebPage> SendNow(Browser Owner, string Code, bool Confirm = true) =>
            Act(Owner, "beamsendnow", Confirm ? new[] { ("code", Code), ("confirm", TransferModel.ConfirmValue) } : new[] { ("code", Code) });

        // what the import of what arrived would change, then its confirmation and apply
        internal static async Task<WebPage> PreviewAndApply(Browser Owner)
        {
            WebPage Choices = await Owner.Get(Address);
            WebPage Preview = await Act(Owner, "select", Checked(Choices, "select").Append(("action", "show")).ToArray());
            Assert.That(FormOf(Preview, "apply"), Is.Not.Null, Preview.Body);
            return await Act(Owner, "apply", ("confirm", TransferModel.ConfirmValue));
        }

        // ---- the flows ----

        // Receive: This computer only by default, the code on the owner's page only, a peer's send with that code, what arrived in the
        // import's own steps (the same preview, its confirmation unchecked, the core's apply), the receiver gone and its port free
        [Test]
        public async Task Receive_TheSharedSendWithThePagesCode_ArrivesInTheImportsSteps_AndOnlyTheLocalConfirmationApplies()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            string Peer = PeerFolder();
            try
            {
                int Port = FreePort();
                Dictionary<string, string> Before = Contents(S.Folder);
                Assert.That(S.Host.Service<WebBeam>().Made, Is.False, "the web UI's own start makes no Beam");
                WebPage Setup = await Act(Owner, "beamreceive");
                Assert.That(Focused(Setup), Is.EqualTo("step-heading"));
                Assert.That(Setup.Xml().Descendants("input").Single(I => (string?)I.Attribute("id") == "scope-this").Attribute("checked")?.Value, Is.EqualTo("checked"), "This computer only by default");
                Assert.That(Setup.Xml().Descendants("input").Single(I => (string?)I.Attribute("id") == "beam-receive-port").Attribute("value")?.Value, Is.EqualTo("8791"), "8791 to start with");
                Assert.That(Free(Port), Is.True, "nothing listens before Start");

                WebPage Listening = await Listen(Owner, Port);
                Assert.That(Focused(Listening), Is.EqualTo("status"));
                string Code = CodeOf(Listening);
                Assert.That(Free(Port), Is.False, "it listens");
                Assert.That(CanBind(IPAddress.Loopback, Port) || CanBind(IPAddress.IPv6Loopback, Port), Is.False, "on both loopback addresses");
                Assert.That(Said(Listening, "beam-where"), Is.EqualTo(BeamFlowWording.Where(false, new[] { "127.0.0.1", "::1" })));
                Assert.That(Said(Listening, "beam-port-shown"), Is.EqualTo(BeamFlowWording.Port(Port)));

                BeamSendOutcome Sent = await PeerSend(Peer, Port, Code.ToLowerInvariant().Replace("-", " "), "127.0.0.1");
                Assert.That(Sent.Delivered, Is.True, string.Join(" ", Sent.Words));
                WebPage Arrived = await Settled(Owner, S);
                Assert.That(Focused(Arrived), Is.EqualTo("status"));
                Assert.That(Said(Arrived, "came-by-beam"), Is.EqualTo(BeamFlowWording.CameByBeam));
                Assert.That(FormOf(Arrived, "select"), Is.Not.Null, "the import's own choices");
                Assert.That(Arrived.Body, Does.Not.Contain(Code), "the code is gone once it was used");
                Assert.That(Free(Port), Is.True, "the port closed at the pairing");
                Assert.That(Contents(S.Folder), Is.EqualTo(Before), "nothing written by a delivery");

                WebPage Choices = await Owner.Get(Address);
                WebPage Preview = await Act(Owner, "select", Checked(Choices, "select").Append(("action", "show")).ToArray());
                S.Host.Trace.Mark(HangPoint.PreviewShown);
                Assert.That(Said(Preview, "came-by-beam"), Is.EqualTo(BeamFlowWording.CameByBeam));
                Assert.That(Preview.Xml().Descendants("input").Single(I => (string?)I.Attribute("id") == "confirm-apply").Attribute("checked"), Is.Null, "unchecked by default");
                WebPage NotConfirmed = await Act(Owner, "apply");
                Assert.That(Notice(NotConfirmed), Does.Contain(WebTransferWording.ApplyNotConfirmed));
                Assert.That(Contents(S.Folder), Is.EqualTo(Before), "nothing without the confirmation");
                S.Host.Trace.Mark(HangPoint.ConfirmSubmitted);
                S.Host.Trace.Mark(HangPoint.ApplyAsked);
                WebPage Applied = await Act(Owner, "apply", ("confirm", TransferModel.ConfirmValue));
                S.Host.Trace.Mark(HangPoint.ApplyAnswered);
                Assert.That(Said(Applied, "result"), Is.EqualTo("Info: " + TransferImportWording.Applied));
                Assert.That(File.ReadAllText(S.In("Beamed.yaml")), Is.EqualTo(PeerSearch), "the search file added");
                Assert.That(File.ReadAllText(S.In("Alpha.yaml")), Is.EqualTo(ResultsPageTests.Search("First trip")), "a search the package did not hold is never deleted");
                Assert.That(File.ReadAllText(S.In("General.yaml")), Does.Contain("refreshRidbDataDayInterval: 9").And.Contain("lastRidbDataRefresh: 2026-11-20"), "this computer's keys kept");
                Assert.That(File.ReadAllText(S.In("General.yaml")), Does.Contain("outputTo: HtmlFile"), "an outputTo the core's gate does not judge, taken");
                Assert.That(File.ReadAllText(S.In("Email.yaml")), Does.Contain(SmtpCanary), "no secret was sent, so the receiver's own stays");
                AssertNothingSecret(S, Owner, Code, Applied.Body, Listening.Body, Arrived.Body);
            }
            finally
            {
                Directory.Delete(Peer, true);
            }
        }

        // Send: the Export's choices with no secret by default, the receiver's address and port, the review's summary, the code in a
        // password field the page never fills in, the confirmation; a delivery said as delivery only; the peer has exactly the package
        [Test]
        public async Task Send_TheExportsChoices_ToTheSharedReceiver_IsDeliveryOnly_AndTheCodeIsNeverWrittenBack()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            int Port = FreePort();
            using PeerReceiver Peer = PeerReceiver.Start(Port);
            WebPage Choices = await Act(Owner, "beamsend");
            Assert.That(Choices.Xml().Descendants("input").Where(I => (string?)I.Attribute("name") == "secret" && I.Attribute("checked") != null), Is.Empty, "no secret by default");
            Assert.That(Said(Choices, "step-heading"), Is.EqualTo(BeamFlowWording.SendTitle));
            WebPage Review = await SendToReview(Owner, "127.0.0.1", Port);
            Assert.That(Said(Review, "beam-summary"), Is.EqualTo(BeamFlowWording.SendSummary("127.0.0.1", Port, 5)));
            Assert.That(Said(Review, "beam-secrets"), Is.EqualTo(BeamFlowWording.SendNoSecret));
            Assert.That(Said(Review, "delivery-only"), Is.EqualTo(BeamFlowWording.DeliveryOnly));
            XElement Field = Review.Xml().Descendants("input").Single(I => (string?)I.Attribute("id") == "beam-code");
            Assert.That(((string?)Field.Attribute("type"), (string?)Field.Attribute("value"), (string?)Field.Attribute("autocomplete")), Is.EqualTo(("password", (string?)null, "one-time-code")));
            Assert.That(Review.Xml().Descendants("input").Single(I => (string?)I.Attribute("id") == "confirm-send").Attribute("checked"), Is.Null, "unchecked by default");

            WebPage NotConfirmed = await SendNow(Owner, Peer.Code, Confirm: false);
            Assert.That(Notice(NotConfirmed), Does.Contain(WebTransferWording.SendNotConfirmed));
            Assert.That(NotConfirmed.Body, Does.Not.Contain(Peer.Code), "never written back");
            WebPage Sending = await SendNow(Owner, Peer.Code);
            Assert.That(Sending.Body, Does.Not.Contain(Peer.Code));
            TransferPackage? Got = await Peer.Arrived();
            Assert.That(Got, Is.Not.Null);
            Assert.That(Got!.Entries.Select(E => E.Name).OrderBy(N => N, StringComparer.Ordinal), Is.EqualTo(new[] { "Alpha.yaml", "Bravo.yaml", "Email.yaml", "General.yaml", "Ntfy.yaml" }.OrderBy(N => N, StringComparer.Ordinal)));
            Assert.That(Got.HasSecret, Is.False);
            Assert.That(string.Join("\n", Got.Entries.Select(E => E.Text)), Does.Not.Contain(SmtpCanary).And.Not.Contain(TopicCanary).And.Not.Contain("lastRidbDataRefresh"));
            WebPage Result = await Settled(Owner, S);
            Assert.That(Said(Result, "status"), Is.EqualTo("Info: The receiver has the settings. They are applied only if the person at the receiver confirms them there."));
            Assert.That(Items(Result, "after"), Is.EqualTo(new[] { BeamFlowWording.DeliveryOnly }));
            Assert.That(Result.Body, Does.Not.Contain(TransferImportWording.Applied).And.Not.Contain("was applied"), "the sender never learns or claims an apply");
            Assert.That(Focused(Result), Is.EqualTo("status"));
            AssertNothingSecret(S, Owner, Peer.Code, Result.Body, Sending.Body);
        }

        // a secret by its own box only, said conspicuously in the review; the package encrypted with the session's key and opened by the
        // receiver by itself (no passphrase anywhere); an environment-only secret can't be chosen; Web.yaml and Camp.History never sent
        [Test]
        public async Task Send_ASecretChosenByItsOwnBox_IsSaidInTheReview_AndTravelsEncryptedForThisTransfer()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            NtfyToken.GetEnvironment = Name => EnvCanary;
            int Port = FreePort();
            using PeerReceiver Peer = PeerReceiver.Start(Port);
            WebPage Choices = await Act(Owner, "beamsend");
            XElement Token = Choices.Xml().Descendants("input").Single(I => (string?)I.Attribute("id") == "secret-NtfyToken");
            Assert.That(Token.Attribute("disabled"), Is.Not.Null, "a secret only in an environment variable can't be chosen");
            Assert.That(Choices.Body, Does.Not.Contain("Web.yaml\"").And.Not.Contain("value=\"Camp.History\""));
            WebPage Review = await SendToReview(Owner, "127.0.0.1", Port, "SmtpPassword", "NtfyTopic");
            Assert.That(Said(Review, "beam-secrets"), Is.EqualTo("Warning: " + BeamFlowWording.SendSecrets(new[] { TransferWording.SecretWords(TransferSecretKind.SmtpPassword), TransferWording.SecretWords(TransferSecretKind.NtfyTopic) })));
            await SendNow(Owner, Peer.Code);
            TransferPackage? Got = await Peer.Arrived();
            Assert.That(Got, Is.Not.Null);
            Assert.That(Got!.HasSecret, Is.True);
            Assert.That(Got.Entries.Where(E => E.IsSecret).Select(E => E.Kind), Is.EquivalentTo(new[] { TransferEntryKind.SecretSmtpPassword, TransferEntryKind.SecretNtfyTopic }));
            Assert.That(Got.Entries.Any(E => E.Text.Contains(EnvCanary, StringComparison.Ordinal)), Is.False, "never an environment value");
            WebPage Result = await Settled(Owner, S);
            Assert.That(Said(Result, "status"), Does.StartWith("Info: The receiver has the settings."));
            AssertNothingSecret(S, Owner, Peer.Code, Result.Body, Review.Body);
            Assert.That(Review.Body, Does.Not.Contain(SmtpCanary).And.Not.Contain(TopicCanary), "a chosen secret is never shown");
        }

        // A secret-bearing package received: the preview names each carried secret by its kind (never its value), a partial choice keeps
        // the receiver's own values, the ntfy topic lands only in an owner-only Ntfy.yaml, and outputTo follows the core's gate
        [Test]
        public async Task Receive_ASecretBearingPackage_PartialChoices_KeepTheReceiversValues_AndTheTopicStaysProtected()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            string Peer = PeerFolder();
            File.WriteAllText(Path.Join(Peer, "General.yaml"), "outputTo: Ntfy\nrefreshRidbDataDayInterval: 9\nautoRefresh: false\n");
            HashSet<string> TempBefore = Directory.GetFiles(Path.GetTempPath()).ToHashSet(StringComparer.Ordinal);
            try
            {
                int Port = FreePort();
                string Code = CodeOf(await Listen(Owner, Port));
                BeamSendOutcome Sent = await PeerSend(Peer, Port, Code, "::1", TransferSecretKind.SmtpPassword, TransferSecretKind.NtfyTopic);
                Assert.That(Sent.Delivered, Is.True, "IPv6 loopback");
                WebPage Arrived = await Settled(Owner, S);
                Assert.That(Arrived.Xml().Descendants("input").Where(I => (string?)I.Attribute("name") == "secret").Select(I => (string?)I.Attribute("value")), Is.EquivalentTo(new[] { "SmtpPassword", "NtfyTopic" }));
                Assert.That(FormOf(Arrived, "passphrase") ?? FormOf(Arrived, "unlock"), Is.Null, "no passphrase is ever asked for a Beam package");
                //Email.yaml left out: the receiver's own Email.yaml and password stay; the topic taken
                List<(string, string)> Chosen = Checked(Arrived, "select").Where(C => C.Item2 != "Email.yaml" && C.Item2 != "SmtpPassword").ToList();
                WebPage Preview = await Act(Owner, "select", Chosen.Append(("action", "show")).ToArray());
                Assert.That(Preview.Body, Does.Not.Contain(PeerSmtp).And.Not.Contain(PeerTopic), "a carried secret is named, never shown");
                Assert.That(Preview.Text(), Does.Contain(TransferWording.SecretWords(TransferSecretKind.NtfyTopic) + " will be imported into Ntfy.yaml"), "named by its kind");
                WebPage Applied = await Act(Owner, "apply", ("confirm", TransferModel.ConfirmValue));
                Assert.That(Said(Applied, "result"), Is.EqualTo("Info: " + TransferImportWording.Applied), Applied.Body);
                Assert.That(File.ReadAllText(S.In("Email.yaml")), Is.EqualTo(EmailText), "the receiver-kept Email.yaml");
                Assert.That(File.ReadAllText(S.In("Ntfy.yaml")), Does.Contain(PeerTopic), "the topic taken");
                if (!OperatingSystem.IsWindows())
                {
                    Assert.That(File.GetUnixFileMode(S.In("Ntfy.yaml")) & (UnixFileMode.GroupRead | UnixFileMode.OtherRead), Is.EqualTo((UnixFileMode)0), "owner-only");
                }
                Assert.That(File.ReadAllText(S.In("General.yaml")), Does.Contain("outputTo: Console"), "outputTo Ntfy excluded by the core's gate: the package's Ntfy.yaml is not enabled");
                Assert.That(File.ReadAllText(S.In("Ntfy.yaml")), Does.Contain("enabled: false"), "the package's Ntfy.yaml taken");
                AssertNothingSecret(S, Owner, Code, Applied.Body, Preview.Body, Arrived.Body);
                //what arrived lived in memory only: no new file of the temporary folder holds a secret it carried
                foreach ((string New, string Text) in NewTextFiles(Path.GetTempPath(), TempBefore))
                {
                    Assert.That(Text, Does.Not.Contain(PeerSmtp).And.Not.Contain(PeerTopic), "a temporary file with a secret that arrived: " + New);
                }
            }
            finally
            {
                Directory.Delete(Peer, true);
            }
        }

        // ---- shared checks ----

        // The folder's files that were not there before, read, but only regular files that hold something: never a named pipe or a
        // socket. Every .NET process makes its debugger's named pipes in the temporary folder, and opening one for reading waits for a
        // writer that may never come: under load, with other processes starting, this scan once waited for good (D155, §EX). A pipe
        // or a socket has no size, and an empty file holds no secret.
        internal static IEnumerable<(string Path, string Text)> NewTextFiles(string Folder, IReadOnlySet<string> Before)
        {
            foreach (FileInfo File_ in new DirectoryInfo(Folder).EnumerateFiles())
            {
                if (Before.Contains(File_.FullName) || File_.Attributes.HasFlag(FileAttributes.ReparsePoint) || File_.Length == 0)
                {
                    continue;
                }
                string Text;
                try
                {
                    Text = File.ReadAllText(File_.FullName);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    continue;
                }
                yield return (File_.FullName, Text);
            }
        }

        // no secret, canary, path or pairing code in the bodies given, the console's lines, the page now, or the web UI's own state
        internal static void AssertNothingSecret(SystemHost S, Browser Owner, string Code, params string[] Bodies)
        {
            foreach (string Body in Bodies)
            {
                Assert.That(Body, Does.Not.Contain(SmtpCanary).And.Not.Contain(TopicCanary).And.Not.Contain(PeerSmtp).And.Not.Contain(PeerTopic).And.Not.Contain(EnvCanary)
                    .And.Not.Contain(S.Folder));
            }
            string Lines = string.Join("\n", S.Host.Lines.Concat(S.Host.Warnings).Concat(S.Host.Errors));
            Assert.That(Lines, Does.Not.Contain(Code).And.Not.Contain(Code.Replace("-", "")).And.Not.Contain(SmtpCanary).And.Not.Contain(PeerSmtp), "no code or secret in a console line");
        }
    }
}
