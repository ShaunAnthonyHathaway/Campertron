using System.Buffers.Binary;
using System.Security.Cryptography;
using CampertronLibrary.function.Transfer.Beam;

namespace CampertronUnitTests.function.Beam
{
    // The first two messages and the canonical transcript (v0.4.0's phase 21a; D146; v0.4.0-beam.md §The canonical transcript,
    // §Protocol messages): the exact bytes of the known-answer vectors (beam-vectors.py, an independent calculation), one
    // reading of every field, every noncanonical value refused, and a transcript that every field changes.
    public class BeamTranscriptTests
    {
        private static BeamHello Hello(ushort[]? Versions = null) => new BeamHello(Versions ?? new ushort[] { 1 }, BeamVectors.SenderNonce, BeamVectors.SenderPublicKey);
        private static BeamWelcome Welcome(ushort Version = 1, uint Limit = BeamVectors.PackageLimit) => new BeamWelcome(Version, BeamVectors.ReceiverNonce, BeamVectors.ReceiverPublicKey, Limit);

        [Test]
        public void TheConstants_AreProtocolOnes_ExactLabelsAndLengths()
        {
            Assert.That(BeamProtocol.Version, Is.EqualTo(1));
            Assert.That(System.Text.Encoding.ASCII.GetString(BeamProtocol.TranscriptLabel), Is.EqualTo("Campertron Beam 1 transcript"));
            Assert.That(BeamProtocol.TranscriptLabel.Length, Is.EqualTo(28));
            Assert.That(System.Text.Encoding.ASCII.GetString(BeamProtocol.CodeSaltLabel), Is.EqualTo("Campertron Beam 1 code salt"));
            Assert.That(BeamProtocol.CodeSaltLabel.Length, Is.EqualTo(27));
            Assert.That(System.Text.Encoding.ASCII.GetString(BeamProtocol.SenderRole), Is.EqualTo("sender"));
            Assert.That(System.Text.Encoding.ASCII.GetString(BeamProtocol.ReceiverRole), Is.EqualTo("receiver"));
            Assert.That(System.Text.Encoding.ASCII.GetString(BeamProtocol.Mark), Is.EqualTo("CAMPERTRON-BEAM\0"));
            Assert.That(BeamProtocol.Mark.Length, Is.EqualTo(16));
            Assert.That(BeamProtocol.HelloFixedBytes, Is.EqualTo(114));
            Assert.That(BeamProtocol.MaxHelloBytes, Is.EqualTo(130));
            Assert.That(BeamProtocol.WelcomeBytes, Is.EqualTo(103));
            Assert.That(BeamProtocol.TranscriptFixedBytes, Is.EqualTo(243));
            Assert.That(BeamProtocol.MaxTranscriptBytes, Is.EqualTo(259));
            Assert.That(BeamProtocol.MaxPackageBytes, Is.EqualTo(1_048_576));
            Assert.That(BeamProtocol.ReceiptBytes, Is.EqualTo(49));
            Assert.That(BeamProtocol.CodeKeyIterations, Is.EqualTo(600_000));
            Assert.That(new[] { (byte)BeamMessageType.Hello, (byte)BeamMessageType.Welcome, (byte)BeamMessageType.SenderProof, (byte)BeamMessageType.ReceiverProof, (byte)BeamMessageType.Package, (byte)BeamMessageType.Receipt, (byte)BeamMessageType.Refusal },
                Is.EqualTo(new byte[] { 1, 2, 3, 4, 5, 6, 7 }));
        }

        [Test]
        public void TheHelloAndTheWelcome_AreTheVectorsBytes_AndReadBackAsTheirValues()
        {
            Assert.That(Hello().Write(), Is.EqualTo(BeamVectors.Hello));
            Assert.That(Welcome().Write(), Is.EqualTo(BeamVectors.Welcome));
            BeamHello Read = BeamHello.Parse(BeamVectors.Hello)!;
            Assert.That(Read.Versions, Is.EqualTo(new ushort[] { 1 }));
            Assert.That(Read.Nonce, Is.EqualTo(BeamVectors.SenderNonce));
            Assert.That(Read.PublicKey, Is.EqualTo(BeamVectors.SenderPublicKey));
            BeamWelcome ReadWelcome = BeamWelcome.Parse(BeamVectors.Welcome)!;
            Assert.That(ReadWelcome.Version, Is.EqualTo(1));
            Assert.That(ReadWelcome.Nonce, Is.EqualTo(BeamVectors.ReceiverNonce));
            Assert.That(ReadWelcome.PublicKey, Is.EqualTo(BeamVectors.ReceiverPublicKey));
            Assert.That(ReadWelcome.PackageLimit, Is.EqualTo(1_048_576u));
        }

        [Test]
        public void TheTranscript_IsTheVectorsBytes_FieldByField_BigEndian()
        {
            byte[] T = BeamTranscript.Build(Hello(), Welcome())!;
            Assert.That(T, Is.EqualTo(BeamVectors.Transcript));
            Assert.That(T, Has.Length.EqualTo(245));
            Assert.That(BeamTranscript.SessionId(T), Is.EqualTo(BeamVectors.SessionId));
            // the layout, read independently of the builder
            int At = 0;
            Assert.That(T.AsSpan(At, 28).ToArray(), Is.EqualTo("Campertron Beam 1 transcript"u8.ToArray()));
            At += 28;
            Assert.That(T.AsSpan(At, 2).ToArray(), Is.EqualTo(new byte[] { 0, 1 }), "the selected version, big-endian");
            At += 2;
            Assert.That(T[At++], Is.EqualTo(1));
            Assert.That(T.AsSpan(At, 2).ToArray(), Is.EqualTo(new byte[] { 0, 1 }));
            At += 2;
            Assert.That(T.AsSpan(At, 6).ToArray(), Is.EqualTo("sender"u8.ToArray()));
            At += 6;
            Assert.That(T.AsSpan(At, 32).ToArray(), Is.EqualTo(BeamVectors.SenderNonce));
            At += 32;
            Assert.That(T.AsSpan(At, 65).ToArray(), Is.EqualTo(BeamVectors.SenderPublicKey));
            At += 65;
            Assert.That(T.AsSpan(At, 8).ToArray(), Is.EqualTo("receiver"u8.ToArray()));
            At += 8;
            Assert.That(T.AsSpan(At, 32).ToArray(), Is.EqualTo(BeamVectors.ReceiverNonce));
            At += 32;
            Assert.That(T.AsSpan(At, 65).ToArray(), Is.EqualTo(BeamVectors.ReceiverPublicKey));
            At += 65;
            Assert.That(T.AsSpan(At, 4).ToArray(), Is.EqualTo(new byte[] { 0x00, 0x10, 0x00, 0x00 }), "1,048,576, big-endian");
            Assert.That(At + 4, Is.EqualTo(T.Length));
        }

        [Test]
        public void EveryCountOfOfferedVersions_GivesItsExactSize_AndEightTheVectorsGreatestTranscript()
        {
            for (int Count = 1; Count <= 8; Count++)
            {
                ushort[] Versions = Enumerable.Range(1, Count).Select(V => (ushort)V).ToArray();
                byte[] Body = Hello(Versions).Write();
                Assert.That(Body, Has.Length.EqualTo(114 + 2 * Count));
                Assert.That(BeamHello.Parse(Body)!.Versions, Is.EqualTo(Versions));
                Assert.That(BeamTranscript.Build(Hello(Versions), Welcome())!, Has.Length.EqualTo(243 + 2 * Count));
            }
            byte[] Eight = BeamTranscript.Build(Hello(new ushort[] { 1, 2, 3, 4, 5, 6, 7, 8 }), Welcome(Limit: 1))!;
            Assert.That(Eight, Is.EqualTo(BeamVectors.TranscriptOfEightVersions));
            Assert.That(Eight, Has.Length.EqualTo(BeamProtocol.MaxTranscriptBytes));
            Assert.That(BeamTranscript.SessionId(Eight), Is.EqualTo(BeamVectors.SessionIdOfEightVersions));
            Assert.That(BeamCrypto.CodeSalt(Eight), Is.EqualTo(BeamVectors.CodeSaltOfEightVersions));
        }

        private static IEnumerable<TestCaseData> NoncanonicalVersions()
        {
            yield return new TestCaseData(Array.Empty<ushort>()).SetName("NoVersion");
            yield return new TestCaseData(new ushort[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 }).SetName("NineVersions");
            yield return new TestCaseData(new ushort[] { 1, 1 }).SetName("AVersionTwice");
            yield return new TestCaseData(new ushort[] { 2, 1 }).SetName("VersionsDescending");
            yield return new TestCaseData(new ushort[] { 1, 3, 2 }).SetName("VersionsNotAscending");
            yield return new TestCaseData(new ushort[] { 0 }).SetName("VersionZero");
        }

        [TestCaseSource(nameof(NoncanonicalVersions))]
        public void OfferedVersionsThatAreNotCanonical_AreNeverWritten_ReadOrPutInATranscript(ushort[] Versions)
        {
            BeamHello Bad = Hello(Versions);
            Assert.That(Bad.IsCanonical, Is.False);
            Assert.Throws<InvalidOperationException>(() => Bad.Write());
            Assert.That(BeamTranscript.Build(Bad, Welcome()), Is.Null);
            if (Versions.Length >= 1 && Versions.Length <= 8)
            {
                // the same values on the wire
                byte[] Body = new byte[114 + 2 * Versions.Length];
                BeamProtocol.Mark.CopyTo(Body);
                Body[16] = (byte)Versions.Length;
                for (int i = 0; i < Versions.Length; i++)
                {
                    BinaryPrimitives.WriteUInt16BigEndian(Body.AsSpan(17 + 2 * i), Versions[i]);
                }
                BeamVectors.SenderNonce.CopyTo(Body, 17 + 2 * Versions.Length);
                BeamVectors.SenderPublicKey.CopyTo(Body, 49 + 2 * Versions.Length);
                Assert.That(BeamHello.Parse(Body), Is.Null);
            }
        }

        [Test]
        public void ASelectedVersion_ThatWasNotOffered_GivesNoTranscript_AndAPackageLimitOutsideItsRangeNoWelcome()
        {
            Assert.That(BeamTranscript.Build(Hello(new ushort[] { 1 }), Welcome(Version: 2)), Is.Null);
            Assert.That(BeamTranscript.Build(Hello(new ushort[] { 2, 3 }), Welcome(Version: 1)), Is.Null);
            Assert.That(BeamTranscript.Build(Hello(new ushort[] { 1, 2 }), Welcome(Version: 2)), Is.Not.Null, "the builder takes any offered version; the sessions speak only 1");
            foreach (uint Limit in new uint[] { 0, 1_048_577, uint.MaxValue })
            {
                Assert.That(Welcome(Limit: Limit).IsCanonical, Is.False);
                Assert.Throws<InvalidOperationException>(() => Welcome(Limit: Limit).Write());
                byte[] Body = BeamVectors.Welcome;
                BinaryPrimitives.WriteUInt32BigEndian(Body.AsSpan(99), Limit);
                Assert.That(BeamWelcome.Parse(Body), Is.Null);
            }
            foreach (uint Limit in new uint[] { 1, 2, 1_048_575, 1_048_576 })
            {
                Assert.That(BeamWelcome.Parse(Welcome(Limit: Limit).Write())!.PackageLimit, Is.EqualTo(Limit));
            }
            Assert.That(Welcome(Version: 0).IsCanonical, Is.False);
        }

        [Test]
        public void AMessageCutAtAnyByte_OrWithATrailingByte_OrAnotherMark_IsNoMessage()
        {
            byte[] HelloBytes = BeamVectors.Hello;
            byte[] WelcomeBytes = BeamVectors.Welcome;
            for (int Length = 0; Length < HelloBytes.Length; Length++)
            {
                Assert.That(BeamHello.Parse(HelloBytes.AsSpan(0, Length)), Is.Null, "Hello cut at " + Length);
            }
            for (int Length = 0; Length < WelcomeBytes.Length; Length++)
            {
                Assert.That(BeamWelcome.Parse(WelcomeBytes.AsSpan(0, Length)), Is.Null, "Welcome cut at " + Length);
            }
            Assert.That(BeamHello.Parse(HelloBytes.Append((byte)0).ToArray()), Is.Null);
            Assert.That(BeamHello.Parse(HelloBytes.Concat(new byte[] { 0, 2 }).ToArray()), Is.Null, "two more bytes are no second version: the count says one");
            Assert.That(BeamWelcome.Parse(WelcomeBytes.Append((byte)0).ToArray()), Is.Null);
            for (int At = 0; At < 16; At++)
            {
                byte[] Marked = BeamVectors.Hello;
                Marked[At] ^= 0x01;
                Assert.That(BeamHello.Parse(Marked), Is.Null, "the mark's byte " + At);
            }
            // a count that says more or fewer versions than the bytes hold
            byte[] Miscounted = BeamVectors.Hello;
            Miscounted[16] = 2;
            Assert.That(BeamHello.Parse(Miscounted), Is.Null);
            // fields in another order are other values: the nonce and the key exchanged give no canonical key
            byte[] Reordered = BeamVectors.Hello;
            BeamVectors.SenderPublicKey.AsSpan(0, 32).CopyTo(Reordered.AsSpan(19));
            BeamVectors.SenderNonce.CopyTo(Reordered.AsSpan(19 + 65 - 32));
            Assert.That(BeamHello.Parse(Reordered), Is.Null);
        }

        [Test]
        public void ASingleBit_InAnyFieldOfTheTranscript_ChangesTheSessionsIdentityAndTheCodeSalt()
        {
            byte[] T = BeamVectors.Transcript;
            var Sids = new HashSet<string> { Convert.ToHexString(BeamTranscript.SessionId(T)) };
            var Salts = new HashSet<string> { Convert.ToHexString(BeamCrypto.CodeSalt(T)) };
            for (int At = 0; At < T.Length; At++)
            {
                byte[] Changed = (byte[])T.Clone();
                Changed[At] ^= (byte)(1 << (At % 8));
                Assert.That(Sids.Add(Convert.ToHexString(BeamTranscript.SessionId(Changed))), Is.True, "sid at byte " + At);
                Assert.That(Salts.Add(Convert.ToHexString(BeamCrypto.CodeSalt(Changed))), Is.True, "salt at byte " + At);
            }
            Assert.That(Sids, Has.Count.EqualTo(T.Length + 1));
        }

        [Test]
        public void EachValueOfTheFirstTwoMessages_ChangesTheTranscript_AndAnotherNonceOnEitherSideGivesAnotherSalt()
        {
            byte[] Base = BeamTranscript.Build(Hello(), Welcome())!;
            byte[] OtherNonce = SHA256.HashData("another nonce"u8);
            using BeamKeyPair OtherKey = BeamKeyPair.Create();
            var Variants = new Dictionary<string, byte[]>
            {
                ["the sender's nonce"] = BeamTranscript.Build(new BeamHello(new ushort[] { 1 }, OtherNonce, BeamVectors.SenderPublicKey), Welcome())!,
                ["the receiver's nonce"] = BeamTranscript.Build(Hello(), new BeamWelcome(1, OtherNonce, BeamVectors.ReceiverPublicKey, BeamVectors.PackageLimit))!,
                ["the sender's key"] = BeamTranscript.Build(new BeamHello(new ushort[] { 1 }, BeamVectors.SenderNonce, OtherKey.PublicKey), Welcome())!,
                ["the receiver's key"] = BeamTranscript.Build(Hello(), new BeamWelcome(1, BeamVectors.ReceiverNonce, OtherKey.PublicKey, BeamVectors.PackageLimit))!,
                ["the offered versions"] = BeamTranscript.Build(Hello(new ushort[] { 1, 2 }), Welcome())!,
                ["the selected version"] = BeamTranscript.Build(Hello(new ushort[] { 1, 2 }), Welcome(Version: 2))!,
                ["the package limit"] = BeamTranscript.Build(Hello(), Welcome(Limit: 1_048_575))!,
                // the roles exchanged: the receiver's values in the sender's place
                ["the roles"] = BeamTranscript.Build(new BeamHello(new ushort[] { 1 }, BeamVectors.ReceiverNonce, BeamVectors.ReceiverPublicKey), new BeamWelcome(1, BeamVectors.SenderNonce, BeamVectors.SenderPublicKey, BeamVectors.PackageLimit))!
            };
            var Salts = new HashSet<string> { Convert.ToHexString(BeamCrypto.CodeSalt(Base)) };
            foreach ((string Name, byte[] T) in Variants)
            {
                Assert.That(T, Is.Not.EqualTo(Base), Name);
                Assert.That(Salts.Add(Convert.ToHexString(BeamCrypto.CodeSalt(T))), Is.True, Name);
            }
            // the same values always the same bytes
            Assert.That(BeamTranscript.Build(Hello(), Welcome()), Is.EqualTo(Base));
        }

        private static byte[] Point(string X, string Y) => new byte[] { 4 }.Concat(Convert.FromHexString(X)).Concat(Convert.FromHexString(Y)).ToArray();
        private const string Prime = "FFFFFFFF00000001000000000000000000000000FFFFFFFFFFFFFFFFFFFFFFFF";
        private const string Zero = "0000000000000000000000000000000000000000000000000000000000000000";

        [Test]
        public void APublicKey_IsOnlyTheUncompressedPointOnTheCurve_EveryOtherEncodingRefused()
        {
            byte[] Key = BeamVectors.SenderPublicKey;
            Assert.That(BeamPoint.IsCanonical(Key), Is.True);
            Assert.That(BeamPoint.IsCanonical(BeamVectors.ReceiverPublicKey), Is.True);
            string X = Convert.ToHexString(Key.AsSpan(1, 32)), Y = Convert.ToHexString(Key.AsSpan(33, 32));
            // another first byte: compressed (2, 3), hybrid (6, 7), infinity's (0) and any other
            foreach (byte First in new byte[] { 0x00, 0x02, 0x03, 0x05, 0x06, 0x07, 0xFF })
            {
                byte[] Other = (byte[])Key.Clone();
                Other[0] = First;
                Assert.That(BeamPoint.IsCanonical(Other), Is.False, "first byte " + First);
            }
            // another length: a compressed point's 33 bytes, one byte short, one more, none, infinity's one byte
            foreach (byte[] Other in new[] { new byte[] { 2 }.Concat(Key.AsSpan(1, 32).ToArray()).ToArray(), Key.AsSpan(0, 64).ToArray(), Key.Append((byte)0).ToArray(), Array.Empty<byte>(), new byte[] { 0 } })
            {
                Assert.That(BeamPoint.IsCanonical(Other), Is.False, "length " + Other.Length);
            }
            // a coordinate that is not below the prime
            Assert.That(BeamPoint.IsCanonical(Point(Prime, Y)), Is.False);
            Assert.That(BeamPoint.IsCanonical(Point(X, Prime)), Is.False);
            Assert.That(BeamPoint.IsCanonical(Point(new string('F', 64), Y)), Is.False);
            // a point of the curve whose x-coordinate is written as x + p: the same point, not its canonical encoding
            Assert.That(BeamPoint.IsCanonical(BeamVectors.SmallXPoint), Is.True);
            Assert.That(BeamPoint.IsCanonical(BeamVectors.SmallXPointAliased), Is.False);
            Assert.That(BeamVectors.SmallXPointAliased.AsSpan(33).ToArray(), Is.EqualTo(BeamVectors.SmallXPoint.AsSpan(33).ToArray()), "the same y");
            // off the curve
            Assert.That(BeamPoint.IsCanonical(Point(Zero, Zero)), Is.False);
            byte[] Off = (byte[])Key.Clone();
            Off[64] ^= 0x01;
            Assert.That(BeamPoint.IsCanonical(Off), Is.False);
            // a noncanonical key is in no message and no transcript
            Assert.That(new BeamHello(new ushort[] { 1 }, BeamVectors.SenderNonce, Off).IsCanonical, Is.False);
            byte[] HelloBody = BeamVectors.Hello;
            HelloBody[^1] ^= 0x01;
            Assert.That(BeamHello.Parse(HelloBody), Is.Null);
            byte[] WelcomeBody = BeamVectors.Welcome;
            WelcomeBody[34] = 0x02;
            Assert.That(BeamWelcome.Parse(WelcomeBody), Is.Null);
        }

        [Test]
        public void TheKeyAgreement_RefusesAKeyThatIsNotCanonical_OrIsOnesOwn_AndBothSidesAgree()
        {
            using BeamKeyPair Sender = BeamKeyPair.FromParameters(BeamTesting.Key(BeamVectors.SenderPrivateKey, BeamVectors.SenderPublicKey));
            using BeamKeyPair Receiver = BeamKeyPair.FromParameters(BeamTesting.Key(BeamVectors.ReceiverPrivateKey, BeamVectors.ReceiverPublicKey));
            Assert.That(Sender.PublicKey, Is.EqualTo(BeamVectors.SenderPublicKey));
            Assert.That(Receiver.PublicKey, Is.EqualTo(BeamVectors.ReceiverPublicKey));
            byte[] Z = Sender.DeriveZ(Receiver.PublicKey)!;
            Assert.That(Z, Is.EqualTo(BeamVectors.Z), "z = SHA-256(x), x the 32 big-endian bytes the independent calculation gives");
            Assert.That(Z, Is.EqualTo(SHA256.HashData(BeamVectors.SharedX)));
            Assert.That(Receiver.DeriveZ(Sender.PublicKey), Is.EqualTo(Z));
            Assert.That(Sender.DeriveZ(Sender.PublicKey), Is.Null, "a key reflected to its owner");
            byte[] Off = BeamVectors.ReceiverPublicKey;
            Off[40] ^= 0x10;
            Assert.That(Sender.DeriveZ(Off), Is.Null);
            Assert.That(Sender.DeriveZ(Point(Zero, Zero)), Is.Null);
            Assert.That(Sender.DeriveZ(BeamVectors.SmallXPoint), Is.Not.Null);
            Assert.That(Sender.DeriveZ(BeamVectors.SmallXPointAliased), Is.Null, "an encoding that is not canonical is refused before the platform sees it");
            Assert.That(Sender.DeriveZ(BeamVectors.ReceiverPublicKey.AsSpan(0, 64)), Is.Null);
            // new key pairs for every session
            using BeamKeyPair One = BeamKeyPair.Create();
            using BeamKeyPair Two = BeamKeyPair.Create();
            Assert.That(One.PublicKey, Is.Not.EqualTo(Two.PublicKey));
            Assert.That(BeamPoint.IsCanonical(One.PublicKey), Is.True);
            Assert.That(One.DeriveZ(Two.PublicKey), Is.EqualTo(Two.DeriveZ(One.PublicKey)));
        }
    }
}
