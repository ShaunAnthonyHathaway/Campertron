using System.Security.Cryptography;

namespace CampertronLibrary.function.Transfer.Beam
{
    // Beam's one-use pairing code (D143 point 3, D145, D146; v0.4.0-beam.md §Pairing code and ceremony): 12 characters of the
    // web setup code's 30 (the capital letters without I, L, O and U, the digits without 0 and 1), about 58.88 bits.
    //  - Made by the cryptographic generator, each character through a call that returns a uniform index and so has no modulo
    //    bias (RandomNumberGenerator.GetInt32); never System.Random, a time, a counter or a byte reduced modulo 30.
    //  - Entered text is normalized in exactly one way: every ASCII space and hyphen removed, every ASCII lower-case letter made
    //    upper case; the result must be exactly 12 characters of the alphabet. Nothing else is accepted: no look-alike is mapped,
    //    no character outside ASCII, no Unicode normalization. Its 12 ASCII bytes are the code's one byte representation.
    // A code is never in an exception, a result, a line, a file or an argument; the callers clear its characters and bytes.
    internal static class BeamCode
    {
        internal const string Alphabet = "ABCDEFGHJKMNPQRSTVWXYZ23456789";
        internal const int Length = 12;
        // a text longer than this is refused before it is looked at (a code with a hyphen or a space around every character is shorter)
        internal const int MaxEnteredLength = 64;

        // a new code; the caller clears it
        internal static char[] Generate()
        {
            char[] Code = new char[Length];
            for (int i = 0; i < Length; i++)
            {
                Code[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
            }
            return Code;
        }

        // the code as it is shown: XXXX-XXXX-XXXX; the caller clears it
        internal static char[] Display(ReadOnlySpan<char> Code)
        {
            if (Code.Length != Length)
            {
                throw new ArgumentException("A code has 12 characters.", nameof(Code));
            }
            char[] Shown = new char[Length + 2];
            Code.Slice(0, 4).CopyTo(Shown.AsSpan(0));
            Shown[4] = '-';
            Code.Slice(4, 4).CopyTo(Shown.AsSpan(5));
            Shown[9] = '-';
            Code.Slice(8, 4).CopyTo(Shown.AsSpan(10));
            return Shown;
        }

        // the code's 12 ASCII bytes, or null for a text that is not a code after the normalization; the caller clears them
        internal static byte[]? Normalize(ReadOnlySpan<char> Entered)
        {
            if (Entered.Length > MaxEnteredLength)
            {
                return null;
            }
            Span<byte> Code = stackalloc byte[Length];
            int Count = 0;
            bool Valid = true;
            foreach (char C in Entered)
            {
                if (C == ' ' || C == '-')
                {
                    continue;
                }
                char Upper = C >= 'a' && C <= 'z' ? (char)(C - ('a' - 'A')) : C;
                if (Upper > 127 || Alphabet.IndexOf(Upper) < 0 || Count == Length)
                {
                    Valid = false;
                    break;
                }
                Code[Count++] = (byte)Upper;
            }
            byte[]? Result = Valid && Count == Length ? Code.ToArray() : null;
            CryptographicOperations.ZeroMemory(Code);
            return Result;
        }
    }
}
