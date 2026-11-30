using System.Security.Cryptography;
using CampertronLibrary.function.Transfer.Beam;

namespace CampertronUnitTests.function.Beam
{
    // The code key, the key schedule, the proofs and the records (v0.4.0's phase 21a; D146; v0.4.0-beam.md §The code key, §The
    // key schedule, §Proofs, records and the receipt): every value against the known-answer vectors of beam-vectors.py, the
    // platform's HKDF against RFC 5869's own test cases, and each input, label, role, counter and byte shown to matter.
    public class BeamKeyScheduleTests
    {
        private static BeamSessionKeys Keys() => BeamSessionKeys.Derive(BeamVectors.CodeKey, BeamVectors.Z, BeamVectors.SessionId);

        [Test]
        public void TheCodeSaltAndTheCodeKey_AreTheVectors_ExactlySixHundredThousandIterations()
        {
            byte[] Salt = BeamCrypto.CodeSalt(BeamVectors.Transcript);
            Assert.That(Salt, Is.EqualTo(BeamVectors.CodeSalt));
            Assert.That(Salt, Is.EqualTo(SHA256.HashData("Campertron Beam 1 code salt"u8.ToArray().Concat(BeamVectors.Transcript).ToArray())));
            byte[] Code = BeamCode.Normalize(BeamVectors.EnteredCode)!;
            Assert.That(Code, Is.EqualTo(System.Text.Encoding.ASCII.GetBytes(BeamVectors.Code)));
            byte[] CodeKey = BeamCrypto.CodeKey(Code, Salt);
            Assert.That(CodeKey, Is.EqualTo(BeamVectors.CodeKey));
            Assert.That(CodeKey, Has.Length.EqualTo(32));
            // another count, another function's output length or another salt is another key
            Assert.That(Rfc2898DeriveBytes.Pbkdf2(Code, Salt, 599_999, HashAlgorithmName.SHA256, 32), Is.Not.EqualTo(BeamVectors.CodeKey));
            Assert.That(Rfc2898DeriveBytes.Pbkdf2(Code, Salt, 600_000, HashAlgorithmName.SHA512, 32), Is.Not.EqualTo(BeamVectors.CodeKey));
            Assert.That(BeamCrypto.CodeKey(Code, SHA256.HashData(BeamVectors.Transcript)), Is.Not.EqualTo(BeamVectors.CodeKey), "the salt without its domain label");
            Assert.That(BeamCrypto.CodeKey("TESTCDE23457"u8, Salt), Is.Not.EqualTo(BeamVectors.CodeKey));
            Assert.Throws<ArgumentException>(() => BeamCrypto.CodeKey("SHORT"u8, Salt));
            Assert.Throws<ArgumentException>(() => BeamCrypto.CodeKey(Code, new byte[16]));
        }

        [Test]
        public void TheFirstDesignsReceiverOnlySalt_IsNotTheSalt_AndFieldsUsedAgainWithANewNonceGiveAnotherCodeKey()
        {
            byte[] Code = System.Text.Encoding.ASCII.GetBytes(BeamVectors.Code);
            // a salt the receiver alone could choose (its nonce, or a digest of its own fields) never gives the code key
            byte[] ReceiverOnly = BeamVectors.ReceiverNonce;
            Assert.That(BeamCrypto.CodeKey(Code, ReceiverOnly), Is.Not.EqualTo(BeamVectors.CodeKey));
            Assert.That(BeamCrypto.CodeKey(Code, SHA256.HashData(BeamVectors.Welcome)), Is.Not.EqualTo(BeamVectors.CodeKey));
            // the receiver's fields used again with a new sender nonce, and the sender's with a new receiver nonce
            byte[] NewNonce = SHA256.HashData("a new nonce"u8);
            var Hello = new BeamHello(new ushort[] { 1 }, BeamVectors.SenderNonce, BeamVectors.SenderPublicKey);
            var Welcome = new BeamWelcome(1, BeamVectors.ReceiverNonce, BeamVectors.ReceiverPublicKey, BeamVectors.PackageLimit);
            byte[] WithNewSender = BeamTranscript.Build(new BeamHello(new ushort[] { 1 }, NewNonce, BeamVectors.SenderPublicKey), Welcome)!;
            byte[] WithNewReceiver = BeamTranscript.Build(Hello, new BeamWelcome(1, NewNonce, BeamVectors.ReceiverPublicKey, BeamVectors.PackageLimit))!;
            byte[] KeyOne = BeamCrypto.CodeKey(Code, BeamCrypto.CodeSalt(WithNewSender));
            byte[] KeyTwo = BeamCrypto.CodeKey(Code, BeamCrypto.CodeSalt(WithNewReceiver));
            Assert.That(KeyOne, Is.Not.EqualTo(BeamVectors.CodeKey));
            Assert.That(KeyTwo, Is.Not.EqualTo(BeamVectors.CodeKey));
            Assert.That(KeyOne, Is.Not.EqualTo(KeyTwo));
            // and an old proof fails under either
            using BeamSessionKeys Old = Keys();
            using BeamSessionKeys Other = BeamSessionKeys.Derive(KeyOne, BeamVectors.Z, BeamTranscript.SessionId(WithNewSender));
            Assert.That(BeamCrypto.SameProof(BeamCrypto.SenderProof(Other.SenderProofKey, BeamTranscript.SessionId(WithNewSender)), BeamVectors.SenderProof), Is.False);
            Assert.That(Other.SenderProofKey, Is.Not.EqualTo(Old.SenderProofKey));
        }

        // RFC 5869, Appendix A: test cases 1, 2 and 3 (SHA-256)
        [TestCase("0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b", "000102030405060708090a0b0c", "f0f1f2f3f4f5f6f7f8f9", 42,
            "077709362c2e32df0ddc3f0dc47bba6390b6c73bb50f9c3122ec844ad7c2b3e5",
            "3cb25f25faacd57a90434f64d0362f2a2d2d0a90cf1a5a4c5db02d56ecc4c5bf34007208d5b887185865")]
        [TestCase("000102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f202122232425262728292a2b2c2d2e2f303132333435363738393a3b3c3d3e3f404142434445464748494a4b4c4d4e4f",
            "606162636465666768696a6b6c6d6e6f707172737475767778797a7b7c7d7e7f808182838485868788898a8b8c8d8e8f909192939495969798999a9b9c9d9e9fa0a1a2a3a4a5a6a7a8a9aaabacadaeaf",
            "b0b1b2b3b4b5b6b7b8b9babbbcbdbebfc0c1c2c3c4c5c6c7c8c9cacbcccdcecfd0d1d2d3d4d5d6d7d8d9dadbdcdddedfe0e1e2e3e4e5e6e7e8e9eaebecedeeeff0f1f2f3f4f5f6f7f8f9fafbfcfdfeff", 82,
            "06a6b88c5853361a06104c9ceb35b45cef760014904671014a193f40c15fc244",
            "b11e398dc80327a1c8e7f78c596a49344f012eda2d4efad8a050cc4c19afa97c59045a99cac7827271cb41c65e590e09da3275600c2f09b8367793a9aca3db71cc30c58179ec3e87c14c01d5c1f3434f1d87")]
        [TestCase("0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b", "", "", 42,
            "19ef24a32c717b167f33a91d6f648bdf96596776afdb6377ac434c1c293ccb04",
            "8da4e775a563c18f715f802a063c5a31b8a11f5c5ee1879ec3454e5f3c738d2d9d201395faa4b61a96c8")]
        public void ThePlatformsHkdf_GivesRfc5869sTestCases(string Ikm, string Salt, string Info, int Length, string Prk, string Okm)
        {
            byte[] Extracted = HKDF.Extract(HashAlgorithmName.SHA256, Convert.FromHexString(Ikm), Convert.FromHexString(Salt));
            Assert.That(Convert.ToHexStringLower(Extracted), Is.EqualTo(Prk));
            Assert.That(Convert.ToHexStringLower(HKDF.Expand(HashAlgorithmName.SHA256, Extracted, Length, Convert.FromHexString(Info))), Is.EqualTo(Okm));
        }

        [Test]
        public void ThePrkAndTheFiveKeys_AreTheVectors_EachDistinct_EachWithItsOwnLabel()
        {
            Assert.That(HKDF.Extract(HashAlgorithmName.SHA256, ikm: BeamVectors.Z, salt: BeamVectors.CodeKey), Is.EqualTo(BeamVectors.Prk), "the code key is the salt, z the input");
            Assert.That(HKDF.Extract(HashAlgorithmName.SHA256, ikm: BeamVectors.CodeKey, salt: BeamVectors.Z), Is.Not.EqualTo(BeamVectors.Prk), "the two never exchanged");
            using BeamSessionKeys Derived = Keys();
            Assert.That(Derived.SenderProofKey, Is.EqualTo(BeamVectors.SenderProofKey));
            Assert.That(Derived.ReceiverProofKey, Is.EqualTo(BeamVectors.ReceiverProofKey));
            Assert.That(Derived.SenderRecordKey, Is.EqualTo(BeamVectors.SenderRecordKey));
            Assert.That(Derived.ReceiverRecordKey, Is.EqualTo(BeamVectors.ReceiverRecordKey));
            Assert.That(Derived.PackageKey, Is.EqualTo(BeamVectors.PackageKey));
            byte[][] All = { Derived.SenderProofKey, Derived.ReceiverProofKey, Derived.SenderRecordKey, Derived.ReceiverRecordKey, Derived.PackageKey };
            Assert.That(All.Select(Convert.ToHexString).Distinct().Count(), Is.EqualTo(5));
            Assert.That(All.All(K => K.Length == 32), Is.True);
            // each key is its own label, a zero byte and sid under the PRK, and no other label gives it
            string[] Labels = { "Campertron Beam 1 sender proof key", "Campertron Beam 1 receiver proof key", "Campertron Beam 1 sender record key", "Campertron Beam 1 receiver record key", "Campertron Beam 1 package key" };
            for (int i = 0; i < 5; i++)
            {
                byte[] Info = System.Text.Encoding.ASCII.GetBytes(Labels[i]).Append((byte)0).Concat(BeamVectors.SessionId).ToArray();
                Assert.That(HKDF.Expand(HashAlgorithmName.SHA256, BeamVectors.Prk, 32, Info), Is.EqualTo(All[i]), Labels[i]);
                byte[] WithoutZero = System.Text.Encoding.ASCII.GetBytes(Labels[i]).Concat(BeamVectors.SessionId).ToArray();
                Assert.That(HKDF.Expand(HashAlgorithmName.SHA256, BeamVectors.Prk, 32, WithoutZero), Is.Not.EqualTo(All[i]));
            }
            char[] Text = new char[64];
            Derived.PackageKeyText(Text);
            Assert.That(new string(Text), Is.EqualTo(Convert.ToHexStringLower(BeamVectors.PackageKey)));
            Assert.Throws<ArgumentException>(() => Derived.PackageKeyText(new char[63]));
        }

        [Test]
        public void NeitherSecretAlone_NorAnotherSession_GivesTheKeys_AndDisposalClearsThem()
        {
            using BeamSessionKeys Right = Keys();
            byte[] OtherCodeKey = SHA256.HashData("another code key"u8);
            byte[] OtherZ = SHA256.HashData("another z"u8);
            byte[] OtherSid = SHA256.HashData("another session"u8);
            foreach ((string Name, BeamSessionKeys Other) in new[]
            {
                ("the key agreement alone", BeamSessionKeys.Derive(OtherCodeKey, BeamVectors.Z, BeamVectors.SessionId)),
                ("the code alone", BeamSessionKeys.Derive(BeamVectors.CodeKey, OtherZ, BeamVectors.SessionId)),
                ("a code key of zeros", BeamSessionKeys.Derive(new byte[32], BeamVectors.Z, BeamVectors.SessionId)),
                ("a z of zeros", BeamSessionKeys.Derive(BeamVectors.CodeKey, new byte[32], BeamVectors.SessionId)),
                ("another session", BeamSessionKeys.Derive(BeamVectors.CodeKey, BeamVectors.Z, OtherSid))
            })
            {
                Assert.That(Other.SenderProofKey, Is.Not.EqualTo(Right.SenderProofKey), Name);
                Assert.That(Other.ReceiverProofKey, Is.Not.EqualTo(Right.ReceiverProofKey), Name);
                Assert.That(Other.SenderRecordKey, Is.Not.EqualTo(Right.SenderRecordKey), Name);
                Assert.That(Other.ReceiverRecordKey, Is.Not.EqualTo(Right.ReceiverRecordKey), Name);
                Assert.That(Other.PackageKey, Is.Not.EqualTo(Right.PackageKey), Name);
                Other.Dispose();
            }
            Assert.Throws<ArgumentException>(() => BeamSessionKeys.Derive(new byte[31], BeamVectors.Z, BeamVectors.SessionId));
            BeamSessionKeys Cleared = Keys();
            Cleared.Dispose();
            Assert.That(new[] { Cleared.SenderProofKey, Cleared.ReceiverProofKey, Cleared.SenderRecordKey, Cleared.ReceiverRecordKey, Cleared.PackageKey }.All(K => K.All(B => B == 0)), Is.True);
        }

        [Test]
        public void TheProofs_AreTheVectors_TheSendersFirst_TheReceiversOverIt_EachWithItsRole()
        {
            using BeamSessionKeys Derived = Keys();
            byte[] Sid = BeamVectors.SessionId;
            byte[] Sender = BeamCrypto.SenderProof(Derived.SenderProofKey, Sid);
            byte[] Receiver = BeamCrypto.ReceiverProof(Derived.ReceiverProofKey, Sid, Sender);
            Assert.That(Sender, Is.EqualTo(BeamVectors.SenderProof));
            Assert.That(Receiver, Is.EqualTo(BeamVectors.ReceiverProof));
            Assert.That(Sender, Is.EqualTo(HMACSHA256.HashData(BeamVectors.SenderProofKey, "Campertron Beam 1 sender proof\0"u8.ToArray().Concat(Sid).ToArray())));
            Assert.That(Receiver, Is.EqualTo(HMACSHA256.HashData(BeamVectors.ReceiverProofKey, "Campertron Beam 1 receiver proof\0"u8.ToArray().Concat(Sid).Concat(Sender).ToArray())));
            Assert.That(BeamCrypto.SameProof(Sender, BeamVectors.SenderProof), Is.True);
            // the wrong role's key or label, another session, another sender's proof under the receiver's
            Assert.That(BeamCrypto.SenderProof(Derived.ReceiverProofKey, Sid), Is.Not.EqualTo(Sender));
            Assert.That(BeamCrypto.ReceiverProof(Derived.SenderProofKey, Sid, Sender), Is.Not.EqualTo(Receiver));
            Assert.That(BeamCrypto.SenderProof(Derived.SenderProofKey, SHA256.HashData("another session"u8)), Is.Not.EqualTo(Sender));
            byte[] OtherSender = (byte[])Sender.Clone();
            OtherSender[0] ^= 1;
            Assert.That(BeamCrypto.ReceiverProof(Derived.ReceiverProofKey, Sid, OtherSender), Is.Not.EqualTo(Receiver), "the receiver's proof covers the sender's");
            // a proof reflected to its sender is not the other side's
            Assert.That(BeamCrypto.SameProof(Sender, Receiver), Is.False);
            // altered, cut, extended
            Assert.That(BeamCrypto.SameProof(OtherSender, BeamVectors.SenderProof), Is.False);
            Assert.That(BeamCrypto.SameProof(Sender.AsSpan(0, 31), BeamVectors.SenderProof), Is.False);
            Assert.That(BeamCrypto.SameProof(Sender.Append((byte)0).ToArray(), BeamVectors.SenderProof), Is.False);
            Assert.That(BeamCrypto.SameProof(Array.Empty<byte>(), Array.Empty<byte>()), Is.False);
        }

        [Test]
        public void ProofsAreCompared_InFixedTime_AndNowhereElseByOrdinaryEquality()
        {
            string Crypto = File.ReadAllText(BeamTesting.ProductSources().Single(F => Path.GetFileName(F) == "BeamCrypto.cs"));
            Assert.That(Crypto, Does.Contain("CryptographicOperations.FixedTimeEquals(Left, Right)"));
            string Session = File.ReadAllText(BeamTesting.ProductSources().Single(F => Path.GetFileName(F) == "BeamSession.cs"));
            Assert.That(Session.Split("BeamCrypto.SameProof(Expected, Body)").Length - 1, Is.EqualTo(2), "the sender's check and the receiver's");
            Assert.That(Session, Does.Contain("CryptographicOperations.FixedTimeEquals(Receipt.AsSpan(1), PackageHash)"));
            Assert.That(Session, Does.Not.Contain("Expected.SequenceEqual").And.Not.Contain("Expected.AsSpan().SequenceEqual").And.Not.Contain("Expected =="));
        }

        [Test]
        public void TheRecords_AreTheVectors_TheCiphertextThenTheTag_UnderEachDirectionsKey()
        {
            byte[] Sid = BeamVectors.SessionId;
            byte[] PackageRecord = new BeamRecords(BeamVectors.SenderRecordKey, Sid).Seal(BeamMessageType.Package, BeamVectors.Package);
            Assert.That(PackageRecord, Is.EqualTo(BeamVectors.PackageRecord));
            Assert.That(PackageRecord, Has.Length.EqualTo(BeamVectors.Package.Length + 16));
            Assert.That(SHA256.HashData(BeamVectors.Package), Is.EqualTo(BeamVectors.PackageHash));
            byte[] Receipt = new[] { BeamVectors.ReceiptCode }.Concat(BeamVectors.PackageHash).ToArray();
            Assert.That(Receipt, Is.EqualTo(BeamVectors.Receipt));
            Assert.That(new BeamRecords(BeamVectors.ReceiverRecordKey, Sid).Seal(BeamMessageType.Receipt, Receipt), Is.EqualTo(BeamVectors.ReceiptRecord));
            Assert.That(new BeamRecords(BeamVectors.SenderRecordKey, Sid).Open(BeamMessageType.Package, BeamVectors.PackageRecord), Is.EqualTo(BeamVectors.Package));
            Assert.That(new BeamRecords(BeamVectors.ReceiverRecordKey, Sid).Open(BeamMessageType.Receipt, BeamVectors.ReceiptRecord), Is.EqualTo(BeamVectors.Receipt));
            // the associated data: the label, a zero byte, sid, the type, the body length as 4 big-endian bytes
            byte[] Aad = BeamCrypto.AssociatedData(Sid, BeamMessageType.Package, 0x01020304);
            Assert.That(Aad, Is.EqualTo("Campertron Beam 1 record\0"u8.ToArray().Concat(Sid).Concat(new byte[] { 5, 1, 2, 3, 4 }).ToArray()));
            // the same bytes from the platform's cipher directly: a nonce of 4 zero bytes and the 8-byte big-endian counter
            byte[] Body = new byte[BeamVectors.Package.Length + 16];
            using (var Cipher = new AesGcm(BeamVectors.SenderRecordKey, 16))
            {
                Cipher.Encrypt(new byte[12], BeamVectors.Package, Body.AsSpan(0, BeamVectors.Package.Length), Body.AsSpan(BeamVectors.Package.Length), BeamCrypto.AssociatedData(Sid, BeamMessageType.Package, Body.Length));
            }
            Assert.That(Body, Is.EqualTo(BeamVectors.PackageRecord));
        }

        [Test]
        public void ARecord_OpensOnlyAsItWasSealed_AnyOtherKeyTypeSessionCounterLengthOrByteGivesNothing()
        {
            byte[] Sid = BeamVectors.SessionId;
            byte[] Key = BeamVectors.SenderRecordKey;
            byte[] Record = BeamVectors.PackageRecord;
            Assert.That(BeamCrypto.Open(Key, 0, BeamMessageType.Package, Sid, Record), Is.EqualTo(BeamVectors.Package));
            Assert.That(BeamCrypto.Open(BeamVectors.ReceiverRecordKey, 0, BeamMessageType.Package, Sid, Record), Is.Null, "the other direction's key");
            Assert.That(BeamCrypto.Open(BeamVectors.PackageKey, 0, BeamMessageType.Package, Sid, Record), Is.Null, "the package key protects no record");
            Assert.That(BeamCrypto.Open(Key, 0, BeamMessageType.Receipt, Sid, Record), Is.Null, "another type");
            Assert.That(BeamCrypto.Open(Key, 0, BeamMessageType.Package, SHA256.HashData("another session"u8), Record), Is.Null, "another session");
            Assert.That(BeamCrypto.Open(Key, 1, BeamMessageType.Package, Sid, Record), Is.Null, "another counter");
            Assert.That(BeamCrypto.Open(Key, 0, BeamMessageType.Package, Sid, Record.AsSpan(0, Record.Length - 1)), Is.Null, "cut");
            Assert.That(BeamCrypto.Open(Key, 0, BeamMessageType.Package, Sid, Record.Append((byte)0).ToArray()), Is.Null, "a trailing byte");
            Assert.That(BeamCrypto.Open(Key, 0, BeamMessageType.Package, Sid, Record.AsSpan(0, 15)), Is.Null, "shorter than a tag");
            for (int At = 0; At < Record.Length; At++)
            {
                byte[] Changed = (byte[])Record.Clone();
                Changed[At] ^= 0x80;
                Assert.That(BeamCrypto.Open(Key, 0, BeamMessageType.Package, Sid, Changed), Is.Null, "byte " + At + (At >= Record.Length - 16 ? " (the tag)" : " (the ciphertext)"));
            }
        }

        [Test]
        public void ADirectionsCounter_StartsAtZero_MovesOnlyForward_NeverRepeatsAndNeverWraps()
        {
            byte[] Sid = BeamVectors.SessionId;
            byte[] Key = BeamVectors.SenderRecordKey;
            var Sealing = new BeamRecords(Key, Sid);
            byte[] First = Sealing.Seal(BeamMessageType.Package, BeamVectors.Package);
            byte[] Second = Sealing.Seal(BeamMessageType.Package, BeamVectors.Package);
            Assert.That(First, Is.EqualTo(BeamVectors.PackageRecord));
            Assert.That(Second, Is.Not.EqualTo(First), "the same plaintext under the next counter");
            Assert.That(BeamCrypto.Open(Key, 1, BeamMessageType.Package, Sid, Second), Is.EqualTo(BeamVectors.Package));
            var Opening = new BeamRecords(Key, Sid);
            Assert.That(Opening.Open(BeamMessageType.Package, Second), Is.Null, "a record skipped: the second is not the first");
            Assert.That(Opening.Open(BeamMessageType.Package, First), Is.Not.Null, "a failed record does not move the counter");
            Assert.That(Opening.Open(BeamMessageType.Package, First), Is.Null, "a record repeated");
            Assert.That(Opening.Open(BeamMessageType.Package, Second), Is.Not.Null);
            Assert.That(Opening.Open(BeamMessageType.Package, First), Is.Null, "a record of before");
            // the last counter is used once and then nothing more
            var Last = new BeamRecords(Key, Sid, ulong.MaxValue);
            byte[] Final = Last.Seal(BeamMessageType.Package, new byte[] { 1 });
            Assert.That(BeamCrypto.Open(Key, ulong.MaxValue, BeamMessageType.Package, Sid, Final), Is.EqualTo(new byte[] { 1 }));
            Assert.Throws<InvalidOperationException>(() => Last.Seal(BeamMessageType.Package, new byte[] { 1 }));
            var LastOpening = new BeamRecords(Key, Sid, ulong.MaxValue);
            Assert.That(LastOpening.Open(BeamMessageType.Package, Final), Is.Not.Null);
            Assert.Throws<InvalidOperationException>(() => LastOpening.Open(BeamMessageType.Package, Final));
            Assert.Throws<ArgumentException>(() => new BeamRecords(new byte[16], Sid));
        }
    }
}
