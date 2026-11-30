using System.Security.Cryptography;
using CampertronLibrary.function.Transfer.Beam;
using CampertronLibrary.function.WebAccess;

namespace CampertronUnitTests.function.Beam
{
    // Beam's pairing code (v0.4.0's phase 21a; D143 point 3, D145, D146; v0.4.0-beam.md §Pairing code and ceremony): the exact
    // alphabet, 12 characters from the cryptographic generator through the unbiased call, and the one normalization of an
    // entered text. Every code here is synthetic.
    public class BeamCodeTests
    {
        [Test]
        public void TheAlphabet_IsExactlyTheThirtyCharacters_OfTheSetupCode()
        {
            Assert.That(BeamCode.Alphabet, Is.EqualTo("ABCDEFGHJKMNPQRSTVWXYZ23456789"));
            Assert.That(BeamCode.Alphabet, Has.Length.EqualTo(30));
            Assert.That(BeamCode.Alphabet.Distinct().Count(), Is.EqualTo(30));
            Assert.That(BeamCode.Alphabet, Is.EqualTo(WebSetupCode.Alphabet), "the setup code's established alphabet (D92)");
            Assert.That(BeamCode.Alphabet.Intersect("ILOU01"), Is.Empty);
            Assert.That(BeamCode.Length, Is.EqualTo(12));
            // 30^12 codes: 58.88 bits
            Assert.That(Math.Pow(30, 12), Is.EqualTo(531_441_000_000_000_000d));
            Assert.That(12 * Math.Log2(30), Is.EqualTo(58.88).Within(0.005));
        }

        [Test]
        public void ANewCode_HasTwelveCharactersOfTheAlphabet_AndEveryCharacterAppearsInEveryPosition()
        {
            var Seen = Enumerable.Range(0, BeamCode.Length).Select(_ => new HashSet<char>()).ToArray();
            var Codes = new HashSet<string>();
            for (int i = 0; i < 2000; i++)
            {
                char[] Code = BeamCode.Generate();
                Assert.That(Code, Has.Length.EqualTo(BeamCode.Length));
                Assert.That(Code.All(C => BeamCode.Alphabet.Contains(C)), Is.True);
                for (int At = 0; At < Code.Length; At++)
                {
                    Seen[At].Add(Code[At]);
                }
                Codes.Add(new string(Code));
            }
            Assert.That(Codes, Has.Count.EqualTo(2000), "2,000 codes of 30^12 never repeat");
            // 2,000 draws of 30 characters: a character missing from a position has a chance of about 30 * (29/30)^2000, below 10^-28
            Assert.That(Seen.All(S => S.Count == BeamCode.Alphabet.Length), Is.True);
        }

        [Test]
        public void TheGeneration_UsesTheCryptographicGeneratorsUnbiasedCall_AndNothingElse()
        {
            string Source = File.ReadAllText(BeamTesting.ProductSources().Single(F => Path.GetFileName(F) == "BeamCode.cs"));
            Assert.That(Source, Does.Contain("Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)]"));
            foreach (string Banned in new[] { "new Random", "Random.Shared", "% Alphabet", "% 30", "GetBytes(", "DateTime", "Environment.Tick" })
            {
                Assert.That(Source, Does.Not.Contain(Banned), Banned);
            }
            // the call returns an index below 30 and no other
            for (int i = 0; i < 1000; i++)
            {
                Assert.That(RandomNumberGenerator.GetInt32(30), Is.InRange(0, 29));
            }
        }

        [TestCase("TESTCDE23456")]
        [TestCase("testcde23456")]
        [TestCase("test-cde2-3456")]
        [TestCase("TEST CDE2 3456")]
        [TestCase(" t-e-s-t c-d-e-2 3-4-5-6 ")]
        [TestCase("test-cde2 3456")]
        public void AnEnteredCode_IsNormalized_ToItsTwelveUpperCaseAsciiBytes(string Entered)
        {
            byte[]? Code = BeamCode.Normalize(Entered);
            Assert.That(Code, Is.EqualTo("TESTCDE23456"u8.ToArray()));
        }

        [TestCase("")]
        [TestCase("TESTCDE2345")]                 // too short
        [TestCase("TESTCDE234567")]               // too long
        [TestCase("TESTCDE2345O")]                // a look-alike is never mapped: O
        [TestCase("TESTCDE2345I")]
        [TestCase("TESTCDE2345L")]
        [TestCase("TESTCDE2345U")]
        [TestCase("TESTCDE23450")]
        [TestCase("TESTCDE23451")]
        [TestCase("TESTCDE2345٠")]           // an Arabic-Indic digit
        [TestCase("ＴESTCDE23456")]           // a full-width T
        [TestCase("TESTCDE2345É")]           // a letter outside ASCII
        [TestCase("TEST–CDE2–3456")]    // an en dash is not an ASCII hyphen
        [TestCase("TEST CDE23456")]          // a no-break space is not an ASCII space
        [TestCase("TEST\tCDE23456")]
        [TestCase("TEST_CDE2_3456")]
        [TestCase("TESTCDE2345!")]
        public void ATextThatIsNotACode_IsRefused_NothingMappedOrGuessed(string Entered)
        {
            Assert.That(BeamCode.Normalize(Entered), Is.Null);
        }

        [Test]
        public void EveryCharacterOutsideTheAlphabet_IsRefused_AndEveryCharacterOfItAccepted()
        {
            for (int C = 0; C <= 0x2FF; C++)
            {
                char Character = (char)C;
                if (Character == ' ' || Character == '-')
                {
                    continue;
                }
                byte[]? Code = BeamCode.Normalize("TESTCDE2345" + Character);
                char Upper = Character >= 'a' && Character <= 'z' ? char.ToUpperInvariant(Character) : Character;
                bool InAlphabet = C < 128 && BeamCode.Alphabet.Contains(Upper);
                Assert.That(Code != null, Is.EqualTo(InAlphabet), "U+" + C.ToString("X4"));
            }
        }

        [Test]
        public void AnOverlongText_IsRefusedBeforeItIsLookedAt_AndTheShownFormIsThreeGroupsOfFour()
        {
            Assert.That(BeamCode.Normalize(new string('-', BeamCode.MaxEnteredLength + 1)), Is.Null);
            Assert.That(BeamCode.Normalize(new string(' ', BeamCode.MaxEnteredLength - 12) + "TESTCDE23456"), Is.Not.Null);
            Assert.That(new string(BeamCode.Display("TESTCDE23456")), Is.EqualTo("TEST-CDE2-3456"));
            Assert.That(BeamCode.Normalize(BeamCode.Display(BeamCode.Generate())), Is.Not.Null);
            Assert.Throws<ArgumentException>(() => BeamCode.Display("SHORT"));
        }

        [Test]
        public void TheAttemptsOfAReceiverStart_EndItAfterFiveFailedProofs_OrTwentyConnections()
        {
            var Attempts = new BeamAttempts();
            for (int i = 0; i < 4; i++)
            {
                Assert.That(Attempts.Connection(), Is.True);
                Attempts.FailedProof();
                Assert.That(Attempts.Ended, Is.False);
            }
            Assert.That(Attempts.FailedProofsLeft, Is.EqualTo(1));
            Attempts.Connection();
            Attempts.FailedProof();
            Assert.That(Attempts.Ended, Is.True);
            Assert.That(Attempts.Connection(), Is.False, "an ended receiver serves no connection");
            Assert.That(Attempts.FailedProofs, Is.EqualTo(5));

            var Scans = new BeamAttempts();
            for (int i = 0; i < 20; i++)
            {
                Assert.That(Scans.Connection(), Is.True);
            }
            Assert.That(Scans.Ended, Is.True);
            Assert.That(Scans.Connection(), Is.False);
            Assert.That(Scans.Connections, Is.EqualTo(20));
            Assert.That(BeamProtocol.MaxFailedProofs, Is.EqualTo(5));
            Assert.That(BeamProtocol.MaxConnections, Is.EqualTo(20));
            Assert.That(BeamProtocol.FailedProofPause, Is.EqualTo(TimeSpan.FromSeconds(1)));
            Assert.That(BeamProtocol.ReceiverLifetime, Is.EqualTo(TimeSpan.FromMinutes(10)));
        }
    }
}
