using System.Diagnostics;

namespace CampertronWebTests
{
    // .github/test-network/hang-evidence.py, CI's keeper of a failed run's hang evidence (CI run 461's investigation, D155), run on
    // folders of the test's own: the watchdogs' evidence kept as it is, the runner's sequence of tests rewritten as names only,
    // never a dump; a value, a path, a non-text file, a size or a count over its limit refuses everything (nothing kept, exit 2).
    [NonParallelizable]
    public class HangEvidenceScriptTests
    {
        private const string EvidenceName = "hang-evidence-20261201205234000-1.txt";
        private const string GoodEvidence = "=== Campertron hang evidence (D155) ===\nwatch: a web host's stop; expired after 60.0 s (bound 60 s)\n"
            + "test: Receive_TheSharedSendWithThePagesCode_ArrivesInTheImportsSteps_AndOnlyTheLocalConfirmationApplies\nprobe: host on port 41234: transfer step Apply, shutting down\n"
            + "  +   1234.5ms op12   web:TransferShutdownBegan 4\n=== end ===\n";
        private const string SequenceXml = "﻿<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<TestSequence>\n"
            + "  <Test Name=\"CampertronWebTests.AppIconTests.TheFavicon_IsTheIcon\" Source=\"/home/runner/work/Campertron/CampertronWebTests.dll\" />\n"
            + "  <Test Name=\"CampertronWebTests.LiveKeysTests.UpperCase_IsAnotherText(&quot;a912261598899226&quot;,&quot;A912261598899226&quot;)\" Source=\"/home/runner/x.dll\" />\n"
            + "</TestSequence>\n";

        private string Work = string.Empty;

        [SetUp]
        public void SetUp()
        {
            Work = Path.Join(Path.GetTempPath(), "CampertronHangEvidence-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Join(Work, "evidence"));
            Directory.CreateDirectory(Path.Join(Work, "repo", "CampertronWebTests", "TestResults", "43bf5736-da57-43be-8886-d48d1b586db6"));
        }

        [TearDown]
        public void TearDown() => Directory.Delete(Work, true);

        private string Evidence(string Name) => Path.Join(Work, "evidence", Name);
        private string Results(string Name) => Path.Join(Work, "repo", "CampertronWebTests", "TestResults", "43bf5736-da57-43be-8886-d48d1b586db6", Name);
        private string Out => Path.Join(Work, "out");

        private (int Code, string Said) Keep()
        {
            var Info = new ProcessStartInfo("python3") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            foreach (string Argument in new[] { "-I", Script(), "--from", Path.Join(Work, "evidence"), "--sequence-root", Path.Join(Work, "repo"), "--out", Out })
            {
                Info.ArgumentList.Add(Argument);
            }
            using Process Run = Process.Start(Info)!;
            Task<string> Output = Run.StandardOutput.ReadToEndAsync();
            Task<string> Error = Run.StandardError.ReadToEndAsync();
            Assert.That(Run.WaitForExit(30_000), Is.True, "the keeper ends");
            return (Run.ExitCode, Output.Result + Error.Result);
        }

        private static string Script()
        {
            string Root = AppContext.BaseDirectory;
            while (!File.Exists(Path.Join(Root, "Campertron.sln")))
            {
                Root = Path.GetDirectoryName(Root) ?? throw new InvalidOperationException("The repository was not found.");
            }
            return Path.Join(Root, ".github", "test-network", "hang-evidence.py");
        }

        private string[] Kept() => Directory.Exists(Out) ? Directory.GetFiles(Out).Select(F => Path.GetFileName(F)).Order(StringComparer.Ordinal).ToArray() : Array.Empty<string>();

        [Test]
        public void TheEvidence_IsKeptAsItIs_TheSequenceAsNamesOnly_AndADumpNever()
        {
            File.WriteAllText(Evidence(EvidenceName), GoodEvidence);
            File.WriteAllText(Evidence("notes.txt"), "not evidence");
            File.WriteAllText(Results("Sequence_c3b17e93a5ec45e2bc5db1257d0d34ff.xml"), SequenceXml);
            File.WriteAllBytes(Results("dotnet_186_20261201T205234_hangdump.dmp"), new byte[] { 0x4d, 0x44, 0x4d, 0x50, 0x63, 0x6e, 0x72, 0x79, 0x2d });
            (int Code, string Said) = Keep();
            Assert.That(Code, Is.Zero, Said);
            Assert.That(Kept(), Is.EqualTo(new[] { EvidenceName, "manifest.txt", "sequence-1.txt" }), "nothing else: no dump, no other file");
            Assert.That(File.ReadAllText(Path.Join(Out, EvidenceName)), Is.EqualTo(GoodEvidence));
            Assert.That(File.ReadAllText(Path.Join(Out, "sequence-1.txt")), Is.EqualTo("CampertronWebTests.AppIconTests.TheFavicon_IsTheIcon\nCampertronWebTests.LiveKeysTests.UpperCase_IsAnotherText(...)\n"),
                "names only: no path, no argument");
            Assert.That(File.ReadAllText(Path.Join(Out, "manifest.txt")), Does.Contain("hang dumps not kept: 1"));
            Assert.That(Said, Does.Contain("hang evidence kept: 2 file(s); hang dumps not kept: 1"));
        }

        [Test]
        public void NoEvidence_KeepsNothing_AndIsNoFailure()
        {
            (int Code, string Said) = Keep();
            Assert.That(Code, Is.Zero, Said);
            Assert.That(Kept(), Is.Empty);
        }

        [TestCase("a canary", "probe: cnry-peer-smtp-5150\n")]
        [TestCase("a pairing code", "probe: K7QX-M4RT-9ZPH\n")]
        [TestCase("a path", "probe: /home/runner/work/Campertron/General.yaml\n")]
        [TestCase("a key", "probe: q9Zr4Tx7Kp2Wm8Lb5Vn3Hs6Yd\n")]
        [TestCase("a quote", "probe: \"value\"\n")]
        [TestCase("not plain text", "probe: café\n")]
        public void AnEvidenceFileWithAValue_RefusesEverything(string What, string Line)
        {
            File.WriteAllText(Evidence(EvidenceName), GoodEvidence);
            File.WriteAllText(Evidence("hang-evidence-20261201205234000-2.txt"), GoodEvidence + Line);
            (int Code, string Said) = Keep();
            Assert.That(Code, Is.EqualTo(2), What + ": " + Said);
            Assert.That(Kept(), Is.Empty, "nothing kept, the good file neither");
            Assert.That(Said, Does.StartWith("hang evidence refused, nothing kept: "));
            Assert.That(Said, Does.Not.Contain(Line.Trim()), "the reason names no content");
        }

        [Test]
        public void ASequenceWithASecretInANamesArgument_IsKeptWithoutTheArgument_ButOneInAName_RefusesEverything()
        {
            File.WriteAllText(Results("Sequence_c3b17e93a5ec45e2bc5db1257d0d34ff.xml"), SequenceXml.Replace("&quot;a912261598899226&quot;", "&quot;cnry-peer-smtp-5150&quot;", StringComparison.Ordinal));
            (int Code, string Said) = Keep();
            Assert.That(Code, Is.Zero, Said);
            Assert.That(File.ReadAllText(Path.Join(Out, "sequence-1.txt")), Does.Not.Contain("cnry-"));
            Directory.Delete(Out, true);
            File.WriteAllText(Results("Sequence_c3b17e93a5ec45e2bc5db1257d0d34ff.xml"), SequenceXml.Replace("TheFavicon_IsTheIcon", "Cnry-Name", StringComparison.Ordinal));
            (Code, Said) = Keep();
            Assert.That(Code, Is.EqualTo(2), Said);
            Assert.That(Kept(), Is.Empty);
        }

        [Test]
        public void AFileOverItsSize_TooManyFiles_OrTooMuchInAll_RefusesEverything()
        {
            File.WriteAllText(Evidence(EvidenceName), string.Concat(Enumerable.Repeat("probe: a line of words\n", 12_000)));
            Assert.That(Keep().Code, Is.EqualTo(2), "a file over 256 KiB");
            Assert.That(Kept(), Is.Empty);
            File.Delete(Evidence(EvidenceName));
            for (int I = 1; I <= 33; I++)
            {
                File.WriteAllText(Evidence("hang-evidence-20261201205234000-" + I + ".txt"), GoodEvidence);
            }
            Assert.That(Keep().Code, Is.EqualTo(2), "more than 32 files");
            Assert.That(Kept(), Is.Empty);
            foreach (string File_ in Directory.GetFiles(Path.Join(Work, "evidence")))
            {
                File.Delete(File_);
            }
            for (int I = 1; I <= 5; I++)
            {
                File.WriteAllText(Evidence("hang-evidence-20261201205234000-" + I + ".txt"), string.Concat(Enumerable.Repeat("probe: a line of words\n", 10_000)));
            }
            Assert.That(Keep().Code, Is.EqualTo(2), "over 1 MiB in all");
            Assert.That(Kept(), Is.Empty);
        }

        [Test]
        public void AnOutputFolderThatHoldsSomething_IsAUsageProblem()
        {
            Directory.CreateDirectory(Out);
            File.WriteAllText(Path.Join(Out, "left.txt"), "x");
            Assert.That(Keep().Code, Is.EqualTo(1));
        }
    }
}
