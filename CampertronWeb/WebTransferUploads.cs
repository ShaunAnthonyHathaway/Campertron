using CampertronLibrary.function.Transfer;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;
using Microsoft.Net.Http.Headers;

namespace CampertronWeb
{
    // why an upload gave no package's bytes to the page (the page says it in fixed words; the core's own refusal of the bytes is
    // its TransferFailure)
    internal enum WebUploadProblem
    {
        None,
        // no file was chosen: the browser sent the field without a file
        NoFile
    }

    // An upload of a settings package as the transfer page's upload handler gets it (v0.4.0's phase 19, D139): the one file's bytes
    // as the core's bounded read read them (at most the package limit, in memory), or the core's refusal of them, or no file
    // chosen. Never the browser's file name, extension, content type or length: none of them is trusted or kept.
    internal sealed class WebTransferUpload
    {
        internal WebTransferUpload(byte[]? Bytes, TransferFailure? Refused, WebUploadProblem Problem)
        {
            this.Bytes = Bytes;
            this.Refused = Refused;
            this.Problem = Problem;
        }
        internal byte[]? Bytes { get; }
        internal TransferFailure? Refused { get; }
        internal WebUploadProblem Problem { get; }
    }

    // The transfer page's upload (v0.4.0's phase 19, D139; v0.4.0-settings-transfer.md §Web adapter, §Limits): the one request of the
    // web UI with a larger body, and the one that holds a file. After the request checks, the rate limits and the sign-in (it runs
    // after authorization), before anything reads the body:
    //  - The upload (a POST to the transfer page whose handler is upload, multipart/form-data) may be up to UploadRequestBytes, the
    //    core's package limit and a fixed allowance for the form's fields and the multipart framing; every other request keeps the
    //    host's limit (CampertronWebHost.MaxRequestBytes). Kestrel stops a body that grows beyond it; a declared length beyond it
    //    is refused before it is read (WebSecurity.Methods).
    //  - The body is read here, not by ASP.NET Core's form reader (which keeps a large file in a temporary file on the disk): its
    //    sections one at a time, each section's headers bounded, the antiforgery token and the page's state as short text fields,
    //    and exactly one file field, whose bytes go straight to the core's bounded read (TransferPackageReader.ReadBoundedAsync: at
    //    most the package limit and one byte, in memory). Nothing of it is written to a disk or extracted. The text fields become
    //    the request's form, so the page's antiforgery check and its handler read them as any form; the bytes are this feature.
    //  - The browser's file name is bounded and never read beyond whether one was given; its extension, content type and length
    //    are never read. A field that is not one of the three, a field sent twice, a second file, a malformed body and a header
    //    beyond its bound refuse the request (400, the fixed page) with nothing read further and nothing kept.
    //  - Any other multipart body to the transfer page (another handler) is refused before it is read, so no handler of the page
    //    ever gets a file through the framework's form reader.
    // It holds no rule of a package: the bytes are the core's to judge.
    internal static class WebTransferUploads
    {
        // the core's package limit (1,048,576 bytes, the reader's own) and 65,536 bytes for the form's other fields and
        // the multipart framing: D139's approved limit of the upload's request, and of no other
        internal const long UploadRequestBytes = 1_114_112;
        // the multipart form's bounds: the sections (the token, the state, the file and room for nothing else), each section's
        // headers, a text field's bytes and the browser's file name's characters
        internal const int MaxSections = 3;
        internal const int MaxSectionHeaders = 4;
        internal const int MaxSectionHeadersBytes = 4096;
        internal const int MaxFieldBytes = 2048;
        internal const int MaxFileNameLength = 1024;
        internal const string FileField = "package";
        internal const string StateField = "state";
        internal const string TokenField = "__RequestVerificationToken";

        // a POST to the transfer page
        internal static bool IsTransferPost(HttpContext Context) =>
            HttpMethods.IsPost(Context.Request.Method) && Context.Request.Path.StartsWithSegments(TransferPagePath);

        internal const string TransferPagePath = "/settings/transfer";

        // the handler Razor Pages runs for the request: the first "handler" of the address (its own rule), so no second value
        // hides it from a check
        internal static string? Handler(HttpContext Context)
        {
            StringValues Values = Context.Request.Query["handler"];
            return Values.Count > 0 ? Values[0] : null;
        }

        internal static bool IsHandler(HttpContext Context, string Name) => string.Equals(Handler(Context), Name, StringComparison.OrdinalIgnoreCase);

        private static bool IsMultipart(HttpContext Context) =>
            MediaTypeHeaderValue.TryParse(Context.Request.ContentType, out MediaTypeHeaderValue? Type) && Type.MediaType.Equals("multipart/form-data", StringComparison.OrdinalIgnoreCase);

        // the upload: a multipart POST to the transfer page's upload handler (the only request whose body may be larger)
        internal static bool IsUpload(HttpContext Context) => IsTransferPost(Context) && IsHandler(Context, "upload") && IsMultipart(Context);

        // the largest body the request may have
        internal static long RequestLimit(HttpContext Context) => IsUpload(Context) ? UploadRequestBytes : CampertronWebHost.MaxRequestBytes;

        internal static Func<HttpContext, RequestDelegate, Task> Middleware() => async (Context, Next) =>
        {
            if (!IsTransferPost(Context) || !IsMultipart(Context))
            {
                await Next(Context);
                return;
            }
            if (!IsHandler(Context, "upload"))
            {
                await WebFixedPages.Write(Context, StatusCodes.Status400BadRequest);
                return;
            }
            IHttpMaxRequestBodySizeFeature? Size = Context.Features.Get<IHttpMaxRequestBodySizeFeature>();
            if (Size != null && !Size.IsReadOnly)
            {
                Size.MaxRequestBodySize = UploadRequestBytes;
            }
            (Dictionary<string, StringValues>? Fields, WebTransferUpload? Upload) = await Read(Context);
            if (Fields == null || Upload == null)
            {
                await WebFixedPages.Write(Context, StatusCodes.Status400BadRequest);
                return;
            }
            Context.Features.Set<IFormFeature>(new FormFeature(new FormCollection(Fields)));
            Context.Features.Set(Upload);
            await Next(Context);
        };

        // the multipart body, section by section: the text fields and the one file's bytes, or null for a body that is refused.
        // A body that grows beyond the request's limit is Kestrel's refusal (413, WebSecurity.Failures); the browser going away
        // ends the request (its cancellation)
        private static async Task<(Dictionary<string, StringValues>?, WebTransferUpload?)> Read(HttpContext Context)
        {
            string? Boundary = MediaTypeHeaderValue.TryParse(Context.Request.ContentType, out MediaTypeHeaderValue? Type)
                ? HeaderUtilities.RemoveQuotes(Type.Boundary).Value : null;
            if (string.IsNullOrEmpty(Boundary) || Boundary.Length > 70)
            {
                return (null, null);
            }
            var Reader = new MultipartReader(Boundary, Context.Request.Body)
            {
                HeadersCountLimit = MaxSectionHeaders,
                HeadersLengthLimit = MaxSectionHeadersBytes,
                BodyLengthLimit = UploadRequestBytes
            };
            var Fields = new Dictionary<string, StringValues>(StringComparer.Ordinal);
            WebTransferUpload? Upload = null;
            int Sections = 0;
            try
            {
                MultipartSection? Section;
                while ((Section = await Reader.ReadNextSectionAsync(Context.RequestAborted)) != null)
                {
                    if (++Sections > MaxSections || !ContentDispositionHeaderValue.TryParse(Section.ContentDisposition, out ContentDispositionHeaderValue? Disposition)
                        || !Disposition.DispositionType.Equals("form-data", StringComparison.OrdinalIgnoreCase))
                    {
                        return (null, null);
                    }
                    string Name = HeaderUtilities.RemoveQuotes(Disposition.Name).Value ?? string.Empty;
                    bool IsFile = Disposition.FileName.HasValue || Disposition.FileNameStar.HasValue;
                    if (IsFile)
                    {
                        if (Name != FileField || Upload != null || (Disposition.FileName.Length + Disposition.FileNameStar.Length) > MaxFileNameLength)
                        {
                            return (null, null);
                        }
                        Upload = await File(Section, Disposition, Context.RequestAborted);
                        continue;
                    }
                    if ((Name != StateField && Name != TokenField) || Fields.ContainsKey(Name))
                    {
                        return (null, null);
                    }
                    string? Value = await Text(Section, Context.RequestAborted);
                    if (Value == null)
                    {
                        return (null, null);
                    }
                    Fields[Name] = Value;
                }
            }
            catch (InvalidDataException)
            {
                //a malformed body or a header beyond its bound: its message is never shown
                return (null, null);
            }
            catch (IOException) when (!Context.RequestAborted.IsCancellationRequested)
            {
                //a body that ended before its last boundary
                return (null, null);
            }
            return (Fields, Upload ?? new WebTransferUpload(null, null, WebUploadProblem.NoFile));
        }

        // the file's bytes through the core's bounded read; a file field the browser sent without a file (no name, nothing in it)
        // is no file chosen
        private static async Task<WebTransferUpload> File(MultipartSection Section, ContentDispositionHeaderValue Disposition, CancellationToken Cancel)
        {
            (byte[]? Bytes, TransferFailure? Refused) = await TransferPackageReader.ReadBoundedAsync(Section.Body, Cancel);
            bool Named = !StringSegment.IsNullOrEmpty(HeaderUtilities.RemoveQuotes(Disposition.FileName)) || !StringSegment.IsNullOrEmpty(Disposition.FileNameStar);
            if (Bytes != null && Bytes.Length == 0 && !Named)
            {
                return new WebTransferUpload(null, null, WebUploadProblem.NoFile);
            }
            return new WebTransferUpload(Bytes, Refused, WebUploadProblem.None);
        }

        // a text field of at most MaxFieldBytes of UTF-8, or null
        private static async Task<string?> Text(MultipartSection Section, CancellationToken Cancel)
        {
            byte[] Buffer = new byte[MaxFieldBytes + 1];
            int Count = 0;
            int Read;
            while (Count < Buffer.Length && (Read = await Section.Body.ReadAsync(Buffer.AsMemory(Count, Buffer.Length - Count), Cancel)) > 0)
            {
                Count += Read;
            }
            if (Count > MaxFieldBytes)
            {
                return null;
            }
            try
            {
                return new System.Text.UTF8Encoding(false, true).GetString(Buffer, 0, Count);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }
}
