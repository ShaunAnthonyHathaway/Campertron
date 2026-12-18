using CampertronLibrary.function.Base;
using CampertronLibrary.function.Transfer.Beam.Flow;
using static CampertronWebTests.SystemPageTests;
using static CampertronWebTests.TransferPageTests;

namespace CampertronWebTests
{
    // v0.7.1's notification settings by Beam between two web UIs (its PR 5, D205): what the receiver needs is said on the review
    // before its confirmation; the receiving page's own import, after its confirmation, applies them into files of its own
    public partial class BeamPageTests
    {
        [Test]
        public async Task WebToWeb_TheNotificationSettings_SayWhatTheyNeedBeforeTheSend_AndArriveWithBothCredentials()
        {
            Func<string, string?> Original = PushoverCredentials.GetEnvironment;
            PushoverCredentials.GetEnvironment = Name => null;
            try
            {
                var (Receiving, Owner) = await Scene();
                await using SystemHost _ = Receiving;
                using Browser __ = Owner;
                var (Sending, Sender) = await Scene();
                await using SystemHost ___ = Sending;
                using Browser ____ = Sender;
                WriteOwnerOnly(Sending.In("Pushover.yaml"), PushoverText);
                int Port = FreePort();
                string Code = CodeOf(await Listen(Owner, Port));
                WebPage Review = await SendToReview(Sender, "127.0.0.1", Port, "PushoverToken", "PushoverUser");
                Assert.That(Said(Review, "beam-secrets"), Is.EqualTo("Warning: " + BeamFlowWording.SendSecrets(new[] { "the Pushover application token", "the Pushover user key" })));
                Assert.That(Said(Review, "needs-newer"), Is.EqualTo(NeedsPushover));
                await SendNow(Sender, Code);
                WebPage Delivered = await Settled(Sender, Sending);
                Assert.That(Said(Delivered, "status"), Does.StartWith("Info: The receiver has the settings."));
                WebPage Arrived = await Settled(Owner, Receiving);
                Assert.That(Said(Arrived, "came-by-beam"), Is.Not.Null);
                //TD-96: what came by Beam was encrypted for this one transfer, never with a passphrase; in the preview too
                const string ForThisTransfer = " (package format 2). It was encrypted for this one transfer.";
                Assert.That(Said(Arrived, "package-words"), Does.StartWith("This settings package was made by Campertron ").And.EndWith(ForThisTransfer));
                WebPage Previewed = await Act(Owner, "select", Checked(await Owner.Get(TransferPageTests.Address), "select").Append(("action", "show")).ToArray());
                Assert.That(FormOf(Previewed, "apply"), Is.Not.Null, Previewed.Body);
                Assert.That(Previewed.Body, Does.Contain(ForThisTransfer).And.Not.Contain("It was encrypted with a passphrase."));
                WebPage Applied = await Act(Owner, "apply", ("confirm", CampertronWeb.Pages.TransferModel.ConfirmValue));
                string Text = File.ReadAllText(Receiving.In("Pushover.yaml"));
                PushoverConfig Got = Yaml.LoadSettingsText<PushoverConfig>(Text)!;
                Assert.That(PushoverCredentials.All.Select(C => PushoverCredentials.Resolve(Got, C).Value), Is.EqualTo(new[] { PushoverToken, PushoverUser }));
                AssertNothingSecret(Receiving, Owner, Code, Review.Body, Delivered.Body, Arrived.Body, Applied.Body);
                Assert.That(new[] { Text, Review.Body, Delivered.Body, Arrived.Body, Applied.Body }.Any(T => T.Contains(PushoverToken) || T.Contains(PushoverUser)), Is.False, "a credential is in a page or the settings file");
            }
            finally
            {
                PushoverCredentials.GetEnvironment = Original;
            }
        }
    }
}
