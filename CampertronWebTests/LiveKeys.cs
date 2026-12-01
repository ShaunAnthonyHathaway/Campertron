namespace CampertronWebTests
{
    // The keys the live pages' tests ask with when they mean another run, another refresh or another web UI: each one built so
    // that it differs from the key of this run (CI run 459's finding). A web UI's random name for its live pages is 16
    // lower-case hexadecimal characters (WebLive.NewInstance, WebResults.Instance); about one in 1,845 is digits only, and its
    // upper-case form is itself, so an upper-case "other" key was this run's own. Nothing here is random.
    internal static class LiveKeys
    {
        private const string Hex = "0123456789abcdef";

        // the name CI run 459 met: only digits, its own upper-case form
        internal const string AllDigits = "1912261598899226";

        // another valid instance: the first character the next hexadecimal digit (f becomes 0), the other fifteen kept
        internal static string AnotherInstance(string Instance)
        {
            Require(Instance);
            return Hex[(Hex.IndexOf(Instance[0]) + 1) % Hex.Length] + Instance.Substring(1);
        }

        // the instance in upper case only when that is another text (it has a letter); null when it would be the instance itself
        internal static string? UpperCase(string Instance)
        {
            Require(Instance);
            string Upper = Instance.ToUpperInvariant();
            return Upper == Instance ? null : Upper;
        }

        // a fixed instance the test asks with, unless it is this web UI's own: then another one
        internal static string NotThisInstance(string Fixed, string Instance)
        {
            Require(Fixed);
            Require(Instance);
            return Fixed == Instance ? AnotherInstance(Fixed) : Fixed;
        }

        internal static bool IsInstance(string Text) => Text.Length == 16 && Text.All(C => Hex.Contains(C));

        private static void Require(string Instance)
        {
            if (!IsInstance(Instance))
            {
                throw new ArgumentException("not 16 lower-case hexadecimal characters", nameof(Instance));
            }
        }
    }
}
