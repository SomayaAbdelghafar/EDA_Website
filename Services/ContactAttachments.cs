using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using EDA_Website.Localization;

namespace EDA_Website.Services;

/// <summary>
/// Rules for the files a visitor may attach to the contact form (a plan or photos of the site).
/// The files are only e-mailed to the company, never stored on the server or shown on the site.
/// The same limits are checked in the browser first (data-eda-files in Contact.cshtml, site.js) and again here.
/// </summary>
public static partial class ContactAttachments
{
    public const int MaxFiles = 5;
    public const int MaxTotalMegabytes = 15;
    public const long MaxTotalBytes = MaxTotalMegabytes * 1024L * 1024L;

    /// <summary>Upper limit of the whole form post: the files plus the text fields. Kept well under Gmail's 25 MB per e-mail.</summary>
    public const long MaxRequestBytes = MaxTotalBytes + 2 * 1024L * 1024L;

    /// <summary>Allowed file extensions, for the file picker's accept attribute (photos, PDF and AutoCAD drawings).</summary>
    public static readonly IReadOnlyList<string> Extensions = [".jpg", ".jpeg", ".png", ".webp", ".heic", ".heif", ".pdf", ".dwg"];

    public static string Accept => string.Join(",", Extensions);

    /// <summary>The files actually chosen (a browser sends an empty part when none is).</summary>
    public static List<IFormFile> Chosen(IEnumerable<IFormFile>? files) => files?.Where(f => f.Length > 0).ToList() ?? [];

    /// <summary>The first problem with the files, as a message in the visitor's language, or null when they are fine.</summary>
    public static async Task<string?> FindProblemAsync(IReadOnlyList<IFormFile> files, CancellationToken cancellationToken = default)
    {
        if (files.Count > MaxFiles)
            return Translations.Format("Contact.Validation.AttachmentsTooMany", MaxFiles);
        if (files.Sum(f => f.Length) > MaxTotalBytes)
            return Translations.Format("Contact.Validation.AttachmentsTooLarge", MaxTotalMegabytes);
        foreach (var file in files)
        {
            if (await ContentTypeAsync(file, cancellationToken) is null)
                return Translations.Format("Contact.Validation.AttachmentType", FileName(file));
        }
        return null;
    }

    /// <summary>
    /// The file's real type, read from its first bytes, or null when the extension or the content is not allowed.
    /// Checking the content stops a program or script renamed to ".pdf" or ".jpg" from reaching the company's inbox.
    /// </summary>
    public static async Task<string?> ContentTypeAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        if (!Extensions.Contains(Path.GetExtension(FileName(file)).ToLowerInvariant()))
            return null;

        var head = new byte[1024];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAtLeastAsync(head, head.Length, throwOnEndOfStream: false, cancellationToken);
        return Detect(head.AsSpan(0, read));
    }

    // Phones sometimes save a photo with another image type's extension, so any allowed type is accepted
    // whatever the extension says; the e-mail then carries the real type.
    private static string? Detect(ReadOnlySpan<byte> head)
    {
        if (head.StartsWith(JpegMagic)) return "image/jpeg";
        if (head.StartsWith(PngMagic)) return "image/png";
        if (head.Length >= 12 && head.StartsWith("RIFF"u8) && head[8..12].SequenceEqual("WEBP"u8)) return "image/webp";
        if (head.Length >= 12 && head[4..8].SequenceEqual("ftyp"u8) && HeifBrands.Contains(Encoding.ASCII.GetString(head[8..12]))) return "image/heic";
        if (head.IndexOf("%PDF-"u8) >= 0) return "application/pdf"; // the header may follow a few bytes of padding
        if (head.StartsWith("AC10"u8)) return "image/vnd.dwg";       // AutoCAD R13 (1994) and later
        return null;
    }

    private static ReadOnlySpan<byte> JpegMagic => [0xFF, 0xD8, 0xFF];
    private static ReadOnlySpan<byte> PngMagic => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly HashSet<string> HeifBrands = ["heic", "heix", "hevc", "hevx", "heim", "heis", "hevm", "hevs", "mif1", "msf1"];

    /// <summary>The file's own name without any folder, cleaned for use in an e-mail and in messages.</summary>
    public static string FileName(IFormFile file)
    {
        var name = Path.GetFileName(file.FileName.Replace('\\', '/'));
        name = UnsafeChars().Replace(name, "_").Trim();
        if (name.Length > 100)
        {
            var extension = Path.GetExtension(name);
            name = name[..(100 - Math.Min(extension.Length, 10))] + extension[..Math.Min(extension.Length, 10)];
        }
        return name.Length == 0 ? "attachment" : name;
    }

    /// <summary>"1.4 MB" / "350 KB" (Latin digits, also in the Arabic e-mail).</summary>
    public static string Size(long bytes) =>
        bytes >= 1024 * 1024
            ? (bytes / (1024.0 * 1024.0)).ToString("0.#", CultureInfo.InvariantCulture) + " MB"
            : Math.Max(1, bytes / 1024).ToString(CultureInfo.InvariantCulture) + " KB";

    [GeneratedRegex(@"[\p{Cc}\p{Zl}\p{Zp}/:*?""<>|]")]
    private static partial Regex UnsafeChars();
}
