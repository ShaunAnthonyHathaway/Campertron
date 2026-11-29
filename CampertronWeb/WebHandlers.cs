using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;

namespace CampertronWeb
{
    // The handler a request names (TD-71; business-rules-settings §31; ER-38): one identity for every check of the web UI that
    // depends on it, the one Razor Pages runs. Razor Pages takes a handler's name from the address alone (no page's route has a
    // handler part, which WebHandlerTests guards; a "handler" field in a form's body is no handler): the first value of the
    // query's "handler", whose key and value are read decoded and the key without regard to case (the request's own query, the
    // collection Razor Pages reads), the name compared with the page's handlers without regard to case; an empty name, or one
    // the page does not have, runs the page's own handler for the method (none on some pages: WebPageRules refuses that).
    //  - Refused: an address that names a handler other than once, as one word of at most MaxLength ASCII letters: the key twice
    //    (also with the same name, also in another case or encoded), an empty name, a name of other characters or one too long.
    //    Such a request is refused after the rate limits and before the sign-in (WebSecurity.Handlers: 400, the fixed page), so no
    //    page runs a handler chosen from several; nothing of its text is kept or shown.
    //  - Name and Is: the handler Razor Pages runs as the address names it, its first value. The rate limits (CampertronWebHost)
    //    and the transfer page's upload (WebTransferUploads) count and check by it alone, never by the query's whole text, so
    //    every request, a refused one too, is counted by the handler a page would run. No limit's partition holds a handler's
    //    text: each is a fixed word and the client's address.
    internal static class WebHandlers
    {
        internal const string Key = "handler";
        // the longest handler name an address may give: every page's handler is a word of ASCII letters far shorter (WebHandlerTests)
        internal const int MaxLength = 32;

        // whether the address names its handler in a way the web UI refuses: other than once, or other than one short word
        internal static bool IsRefused(HttpRequest Request) =>
            Request.Query.TryGetValue(Key, out StringValues Values) && (Values.Count != 1 || !IsWord(Values[0]));

        private static bool IsWord(string? Value)
        {
            if (string.IsNullOrEmpty(Value) || Value.Length > MaxLength)
            {
                return false;
            }
            foreach (char Letter in Value)
            {
                if (!char.IsAsciiLetter(Letter))
                {
                    return false;
                }
            }
            return true;
        }

        // the handler Razor Pages runs as the address names it (the first value; an empty one is the page's own handler), or null
        internal static string? Name(HttpRequest Request) =>
            Request.Query.TryGetValue(Key, out StringValues Values) && Values.Count > 0 ? Values[0] : null;

        // whether the handler Razor Pages runs is the page's handler of this name (compared as Razor Pages compares them)
        internal static bool Is(HttpRequest Request, string Handler) => string.Equals(Name(Request), Handler, StringComparison.OrdinalIgnoreCase);
    }
}
