using CampertronLibrary.function.Base;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using CampertronUnitTests.function.Beam;
using CampertronUnitTests.function.Transfer;
using BF = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording;
using F = CampertronLibrary.function.Transfer.Flow.TransferFlowWording;
using W = CampertronLibrary.function.Interactive.Transfer.InteractiveTransferWording;

namespace CampertronUnitTests.function.Interactive
{
    // v0.7.1's notification settings by Beam between two consoles (its PR 5, D205): the Export's own package of format 2 in
    // Beam's unchanged protocol 1, what it needs said in the send's summary before the y, and the receiver's own import of it
    public partial class InteractiveBeamTests
    {
        [Test]
        public async Task ConsoleToConsole_TheNotificationSettings_ArriveAsTheExportsFormatTwo_AndNoCredentialIsShown()
        {
            Func<string, string?> Original = PushoverCredentials.GetEnvironment;
            PushoverCredentials.GetEnvironment = Name => null;
            try
            {
                File.WriteAllText(Path.Join(Sender, "Pushover.yaml"), "enabled: true\nappToken: " + TransferTestBase.PushoverTokenCanary + "\nuserKey: " + TransferTestBase.PushoverUserCanary + "\n");
                int Port = Free();
                (MenuTerminal Receiving, Func<MenuTerminal> Sending, Func<Task<int>> SenderRun) = ConsoleToConsole(Port,
                    new object[] { P("SECRET the Pushover application token: left out"), P("SECRET the Pushover user key: left out"), P(W.ContinueSend) },
                    new object[] { P(W.ShowPreview), P(W.ApplyChoice), Yes });
                Assert.That(await Console_(Receiving, Receiver).WaitAsync(BeamTesting.Guard), Is.Zero);
                Assert.That(await SenderRun().WaitAsync(BeamTesting.Guard), Is.Zero);
                MenuTerminal Sent = Sending();

                List<string> Said = Sent.Texts;
                int Secrets = Said.IndexOf(BF.SendSecrets(new[] { "the Pushover application token", "the Pushover user key" }));
                Assert.That(Secrets, Is.GreaterThan(0));
                Assert.That(Said[Secrets + 1], Is.EqualTo(F.NeedsNewer(2, new[] { "Pushover's settings" })), "in the summary, before the y");
                Assert.That(Said.IndexOf("Info: The receiver has the settings. They are applied only if the person at the receiver confirms them there."), Is.GreaterThan(Secrets));
                Assert.That(Receiving.Texts, Does.Contain("  Pushover.yaml turns Pushover on for this computer. Only Output Notifications looks at that.").And.Contain("Info: " + TransferImportWording.Applied));
                PushoverConfig Got = Yaml.LoadSettingsText<PushoverConfig>(File.ReadAllText(Path.Join(Receiver, "Pushover.yaml")))!;
                Assert.That((Got.Enabled, Got.AppToken, Got.UserKey), Is.EqualTo((true, (string?)null, (string?)null)));
                Assert.That((SecretFileText(Receiver, "Pushover.token."), SecretFileText(Receiver, "Pushover.user.")), Is.EqualTo((TransferTestBase.PushoverTokenCanary, TransferTestBase.PushoverUserCanary)));
                AssertNoCanary(Receiving, Sent);
                //TD-96: what came by Beam, on its screen and in the preview, was encrypted for this one transfer, never with a passphrase
                List<string> Package = Receiving.Texts.Where(T => T.Contains("This settings package was made by Campertron ", StringComparison.Ordinal)).ToList();
                Assert.That(Package, Has.Count.GreaterThanOrEqualTo(2), "the arrival's screen and the preview");
                Assert.That(Package.All(T => T.EndsWith(" (package format 2). It was encrypted for this one transfer.", StringComparison.Ordinal)), Is.True, string.Join("\n", Package));
                Assert.That(Receiving.Texts.Any(T => T.EndsWith(" It was encrypted with a passphrase.", StringComparison.Ordinal)), Is.False);
            }
            finally
            {
                PushoverCredentials.GetEnvironment = Original;
            }
        }
    }
}
