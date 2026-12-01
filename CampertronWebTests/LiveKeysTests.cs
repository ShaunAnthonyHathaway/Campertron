namespace CampertronWebTests
{
    // LiveKeys, the live pages' tests' keys of another run (CI run 459's finding): each one another valid key for every
    // composition of the random name, digits only included, never by chance.
    public class LiveKeysTests
    {
        [TestCase(LiveKeys.AllDigits)]
        [TestCase("0000000000000000")]
        [TestCase("9999999999999999")]
        [TestCase("ffffffffffffffff")]
        [TestCase("a912261598899226")]
        [TestCase("0123456789abcdef")]
        public void AnotherInstance_ChangesExactlyOneCharacter_ToAnotherValidInstance(string Instance)
        {
            string Other = LiveKeys.AnotherInstance(Instance);
            Assert.That(Other, Is.Not.EqualTo(Instance));
            Assert.That(LiveKeys.IsInstance(Other), Is.True, "16 lower-case hexadecimal characters: " + Other);
            Assert.That(Enumerable.Range(0, 16).Count(I => Other[I] != Instance[I]), Is.EqualTo(1), "one character changed");
            Assert.That(Other + "-2", Is.Not.EqualTo(Instance + "-2"), "another run's key, the run's number kept");
        }

        [TestCase(LiveKeys.AllDigits, null)]
        [TestCase("0000000000000000", null)]
        [TestCase("a912261598899226", "A912261598899226")]
        [TestCase("ffffffffffffffff", "FFFFFFFFFFFFFFFF")]
        public void UpperCase_IsAnotherText_OnlyWhenTheInstanceHasALetter(string Instance, string? Expected)
        {
            Assert.That(LiveKeys.UpperCase(Instance), Is.EqualTo(Expected));
        }

        [Test]
        public void TheAllDigitName_OfCIRun459_IsItsOwnUpperCase_ButNeverItsOwnOther()
        {
            string Key = LiveKeys.AllDigits + "-2";
            Assert.That(LiveKeys.AllDigits.ToUpperInvariant() + "-2", Is.EqualTo(Key), "the earlier construction: the run's own key");
            Assert.That(LiveKeys.UpperCase(LiveKeys.AllDigits), Is.Null, "no upper-case key where it would be the run's own");
            string Other = LiveKeys.AnotherInstance(LiveKeys.AllDigits) + "-2";
            Assert.That(Other, Is.Not.EqualTo(Key));
            Assert.That(Other, Is.EqualTo("2912261598899226-2"));
        }

        [Test]
        public void NotThisInstance_KeepsTheFixedName_UnlessItIsThisWebUIs()
        {
            Assert.That(LiveKeys.NotThisInstance("0000000000000000", LiveKeys.AllDigits), Is.EqualTo("0000000000000000"));
            Assert.That(LiveKeys.NotThisInstance("0000000000000000", "0000000000000000"), Is.EqualTo("1000000000000000"));
            Assert.That(LiveKeys.NotThisInstance(LiveKeys.AllDigits, LiveKeys.AllDigits), Is.EqualTo("2912261598899226"));
        }

        [TestCase("")]
        [TestCase("191226159889922")]
        [TestCase("19122615988992260")]
        [TestCase("A912261598899226")]
        [TestCase("g912261598899226")]
        [TestCase("1912261598899226-2")]
        public void ATextThatIsNoInstance_IsRefused(string Text)
        {
            Assert.That(LiveKeys.IsInstance(Text), Is.False);
            Assert.That(() => LiveKeys.AnotherInstance(Text), Throws.ArgumentException);
            Assert.That(() => LiveKeys.UpperCase(Text), Throws.ArgumentException);
            Assert.That(() => LiveKeys.NotThisInstance(Text, LiveKeys.AllDigits), Throws.ArgumentException);
            Assert.That(() => LiveKeys.NotThisInstance(LiveKeys.AllDigits, Text), Throws.ArgumentException);
        }
    }
}
