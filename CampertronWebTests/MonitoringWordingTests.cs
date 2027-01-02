using CampertronLibrary.function.Forms;
using System.Net.Mail;
using CampertronLibrary.function.RecDotOrg.monitoring;

namespace CampertronWebTests
{
    // The monitoring page's words for why a monitoring stopped and why a start did not start it (v0.3.0's PR 8, D98;
    // WebMonitoringWording): fixed words of each kind, the providers' and the secrets' own (the test notification's for a
    // failed email, ntfy's, the password's and the token's sources'), never an exception's message, a server's answer, a
    // recipient, a secret, an address or a path; a failed send keeps D76's rule in words (not recorded, no automatic restart).
    public class MonitoringWordingTests
    {
        private const string Secret = "s3cret-detail someone@example.invalid /home/someone/.config/password Bearer tk_123";

        private static void AssertSafe(IReadOnlyList<string> Lines)
        {
            string All = string.Join("\n", Lines);
            Assert.That(All, Does.Not.Contain("s3cret").And.Not.Contain("someone@").And.Not.Contain("/home/").And.Not.Contain("tk_123").And.Not.Contain("   at "));
            Assert.That(Lines, Has.All.Not.Empty);
        }

        private static IReadOnlyList<string> Said(NotificationProvider Provider, Exception Error) => Notifications.Of(Provider).FailureLines(Error, new CampertronInternalConfig());

        [Test]
        public void AFailedEmail_IsSaidAsTheTestEmailSaysIt()
        {
            IReadOnlyList<string> Lines = Said(NotificationProvider.Email, new SmtpException((SmtpStatusCode)535, Secret));
            AssertSafe(Lines);
            Assert.That(Lines[0], Is.EqualTo("the email could not be sent: the SMTP server refused the sign-in or wants a secure connection first (SMTP 535)."));
            Assert.That(Lines[1], Is.EqualTo("Check the server, port, user name and password in Email.yaml."));
            //wrapped as Parallel.ForEach or a send wraps it
            IReadOnlyList<string> Wrapped = Said(NotificationProvider.Email, new AggregateException(new InvalidOperationException(Secret, new SmtpException(SmtpStatusCode.MailboxUnavailable, Secret))));
            AssertSafe(Wrapped);
            Assert.That(Wrapped[0], Is.EqualTo("the email could not be sent: the SMTP server refused an address of the email (SMTP 550)."));
            Assert.That(Wrapped[1], Is.EqualTo("Check sendFromAddress and sendToAddressList in Email.yaml."));
        }

        [Test]
        public void AFailedNtfyNotification_IsSaidInNtfysOwnWords()
        {
            IReadOnlyList<string> Lines = Said(NotificationProvider.Ntfy, new NtfyException(NtfyFailure.Unauthorized, 401));
            AssertSafe(Lines);
            Assert.That(Lines[0], Is.EqualTo("the ntfy notification could not be sent: the ntfy server wants an access token, or refused the one sent (HTTP 401)."));
            Assert.That(Lines[1], Is.EqualTo("Check the token in tokenFile or CAMPERTRON_NTFY_TOKEN, and that it may publish to the topic."));
        }

        [Test]
        public void ASecretsSourceThatCantBeUsedAtASend_IsSaidInItsSourcesWords()
        {
            IReadOnlyList<string> Password = Said(NotificationProvider.Email, new SmtpPasswordException(SmtpPasswordResult.Failed(SmtpPasswordSource.File, SmtpPasswordProblem.FileMissing)));
            AssertSafe(Password);
            Assert.That(Password[0], Does.StartWith("the email could not be sent: the SMTP password can't be used: "));
            IReadOnlyList<string> Token = Said(NotificationProvider.Ntfy, new NtfyTokenException(NtfyTokenResult.Failed(NtfyTokenSource.File, NtfyTokenProblem.FileMissing)));
            AssertSafe(Token);
            Assert.That(Token[0], Does.StartWith("the ntfy notification could not be sent: "));
        }

        [Test]
        public void AnUnexpectedProblem_IsSaidWithoutItsDetails()
        {
            IReadOnlyList<string> Unexpected = MonitoringWording.Failure(new InvalidOperationException(Secret));
            AssertSafe(Unexpected);
            Assert.That(Unexpected[0], Is.EqualTo("an unexpected problem stopped the monitoring (InvalidOperationException)."));
            Assert.That(Unexpected[1], Is.EqualTo("What was delivered before it is marked as notified; nothing else is."));
        }

        [Test]
        public void AStartThatThrew_SaysTheFileAndTheValidationsWords_NeverTheMessage()
        {
            Exception Noted(Exception Error, string File)
            {
                ConsoleUi.NoteFile(Error, "/home/someone/.local/share/CampertronConfig/" + File);
                return Error;
            }
            var Diagnostic = new ConfigDiagnostic(ConfigCode.InvalidChoice, ConfigSeverity.Error, ConfigFileKind.Email, "Email.yaml", "smtpPort", null, 0, 0, "smtpPort must be a whole number from 1 to 65535.");
            IReadOnlyList<string> Refused = MonitoringWording.StartFailed(Noted(new ConfigValidationException(Secret, new[] { Diagnostic }), "Email.yaml"), "email mode", WebMonitoringWording.Host);
            AssertSafe(Refused);
            Assert.That(Refused[0], Is.EqualTo("email mode can't start: Email.yaml can't be used: smtpPort must be a whole number from 1 to 65535."));
            Assert.That(Refused.Last(), Is.EqualTo("Nothing was searched or sent."));

            var Yaml = new YamlDotNet.Core.YamlException(new YamlDotNet.Core.Mark(10, 3, 7), new YamlDotNet.Core.Mark(12, 3, 9), Secret);
            IReadOnlyList<string> Broken = MonitoringWording.StartFailed(Noted(new InvalidDataException(Secret, Yaml), "Trip.yaml"), "ntfy mode", WebMonitoringWording.Host);
            AssertSafe(Broken);
            Assert.That(Broken[0], Is.EqualTo("ntfy mode can't start: Trip.yaml can't be read: it is not valid YAML (line 3, column 7)."));

            IReadOnlyList<string> Unreadable = MonitoringWording.StartFailed(Noted(new IOException(Secret), "General.yaml"), "email mode", WebMonitoringWording.Host);
            AssertSafe(Unreadable);
            Assert.That(Unreadable[0], Is.EqualTo("email mode can't start: General.yaml can't be read or used (IOException)."));

            IReadOnlyList<string> Unexpected = MonitoringWording.StartFailed(new InvalidOperationException(Secret), "email mode", WebMonitoringWording.Host);
            AssertSafe(Unexpected);
            Assert.That(Unexpected[0], Is.EqualTo("email mode can't start: an unexpected problem stopped the start (InvalidOperationException)."));
        }
    }
}
