using System.IO.Compression;
using System.Text;

namespace DigitalAccessibilityResearch1.Services.Resources;

public enum FileCategory { Document, Video, Caption }

public sealed record FileTypeInfo(string Extension, string ContentType, FileCategory Category, string Label, bool Inline);

public sealed record FileCheckResult(bool Ok, string Error, FileTypeInfo? Type)
{
    public static FileCheckResult Fail(string error) => new(false, error, null);
}

/// <summary>
/// The allow-list of resource file types and their content checks. The extension decides the
/// expected type; the file content must then match it (the browser-supplied MIME type is ignored).
/// Formats that can carry scripts or macros (HTML, SVG, .docm, legacy Office, archives) are not accepted.
/// </summary>
public static class FileTypes
{
    private static readonly Dictionary<string, FileTypeInfo> Types = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = new(".pdf", "application/pdf", FileCategory.Document, "PDF", true),
        [".docx"] = new(".docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document", FileCategory.Document, "Word", false),
        [".pptx"] = new(".pptx", "application/vnd.openxmlformats-officedocument.presentationml.presentation", FileCategory.Document, "PowerPoint", false),
        [".xlsx"] = new(".xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", FileCategory.Document, "Excel", false),
        [".txt"] = new(".txt", "text/plain; charset=utf-8", FileCategory.Document, "Text", false),
        [".md"] = new(".md", "text/markdown; charset=utf-8", FileCategory.Document, "Markdown text", false),
        [".csv"] = new(".csv", "text/csv; charset=utf-8", FileCategory.Document, "CSV", false),
        [".mp4"] = new(".mp4", "video/mp4", FileCategory.Video, "MP4 video", true),
        [".webm"] = new(".webm", "video/webm", FileCategory.Video, "WebM video", true),
        [".vtt"] = new(".vtt", "text/vtt; charset=utf-8", FileCategory.Caption, "WebVTT captions", true),
    };

    private static readonly Dictionary<string, string> OfficeMainParts = new(StringComparer.OrdinalIgnoreCase)
    {
        [".docx"] = "word/document.xml",
        [".pptx"] = "ppt/presentation.xml",
        [".xlsx"] = "xl/workbook.xml",
    };

    public static IEnumerable<string> ExtensionsFor(FileCategory category) =>
        Types.Values.Where(t => t.Category == category).Select(t => t.Extension);

    public static string AcceptAttribute(FileCategory category) => string.Join(",", ExtensionsFor(category));

    public static bool IsKnownExtension(string extension) => Types.ContainsKey(extension);

    public static FileTypeInfo? Get(string extension) => Types.TryGetValue(extension, out var info) ? info : null;

    public static long MaxBytes(FileCategory category, StorageOptions options) => category switch
    {
        FileCategory.Video => options.MaxVideoMegabytes * 1024L * 1024,
        FileCategory.Caption => options.MaxCaptionKilobytes * 1024L,
        _ => options.MaxDocumentMegabytes * 1024L * 1024
    };

    /// <summary>Removes folders and unsafe characters from an uploaded name; it is only ever used for display and downloads.</summary>
    public static string SafeDisplayName(string? fileName)
    {
        var name = Path.GetFileName((fileName ?? "").Replace('\\', '/').Split('/').Last());
        var clean = new string(name.Where(c => !char.IsControl(c) && c is not ('"' or '<' or '>' or '|' or '*' or '?' or ':')).ToArray()).Trim();
        if (clean.Length > 120) clean = clean[..120];
        return clean.Length == 0 ? "file" : clean;
    }

    /// <summary>Checks the extension, size and content signature of a file. The stream must be seekable; its position is reset.</summary>
    public static FileCheckResult Check(string? fileName, Stream content, long length, FileCategory expected, StorageOptions options)
    {
        var extension = Path.GetExtension(fileName ?? "").ToLowerInvariant();
        var type = Get(extension);
        if (type == null || type.Category != expected)
            return FileCheckResult.Fail($"This file type is not accepted. Allowed: {string.Join(", ", ExtensionsFor(expected))}.");
        if (length <= 0) return FileCheckResult.Fail("The file is empty.");
        var max = MaxBytes(expected, options);
        if (length > max) return FileCheckResult.Fail($"The file is larger than the {FormatSize(max)} limit.");
        if (!content.CanSeek) return FileCheckResult.Fail("The file could not be read.");

        try
        {
            content.Position = 0;
            var ok = extension switch
            {
                ".pdf" => StartsWith(content, "%PDF-"u8),
                ".docx" or ".pptx" or ".xlsx" => IsOfficeOpenXml(content, OfficeMainParts[extension]),
                ".txt" or ".md" or ".csv" => IsUtf8Text(content, length),
                ".mp4" => HasMp4Signature(content),
                ".webm" => StartsWith(content, new byte[] { 0x1A, 0x45, 0xDF, 0xA3 }),
                ".vtt" => IsWebVtt(content, length),
                _ => false
            };
            return ok ? new FileCheckResult(true, "", type)
                : FileCheckResult.Fail($"The file content does not match a {type.Label} file.");
        }
        finally
        {
            content.Position = 0;
        }
    }

    public static string FormatSize(long bytes) => bytes switch
    {
        >= 1024L * 1024 * 1024 => $"{bytes / (1024d * 1024 * 1024):0.#} GB",
        >= 1024L * 1024 => $"{bytes / (1024d * 1024):0.#} MB",
        >= 1024 => $"{bytes / 1024d:0} KB",
        _ => $"{bytes} bytes"
    };

    private static bool StartsWith(Stream stream, ReadOnlySpan<byte> signature)
    {
        Span<byte> buffer = stackalloc byte[signature.Length];
        return stream.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false) == buffer.Length && buffer.SequenceEqual(signature);
    }

    private static bool HasMp4Signature(Stream stream)
    {
        Span<byte> buffer = stackalloc byte[12];
        return stream.ReadAtLeast(buffer, 12, throwOnEndOfStream: false) == 12 && buffer.Slice(4, 4).SequenceEqual("ftyp"u8);
    }

    private static bool IsOfficeOpenXml(Stream stream, string mainPart)
    {
        if (!StartsWith(stream, "PK\x03\x04"u8)) return false;
        stream.Position = 0;
        try
        {
            using var zip = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
            if (zip.Entries.Count > 10_000) return false; // zip bomb guard
            var names = zip.Entries.Select(e => e.FullName).ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (!names.Contains("[Content_Types].xml") || !names.Contains(mainPart)) return false;
            // Macro-enabled content is rejected even when renamed to .docx/.pptx/.xlsx.
            return !names.Any(n => n.EndsWith("vbaProject.bin", StringComparison.OrdinalIgnoreCase));
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }

    private static bool IsUtf8Text(Stream stream, long length)
    {
        var sample = new byte[(int)Math.Min(length, 1024 * 1024)];
        var read = stream.ReadAtLeast(sample, sample.Length, throwOnEndOfStream: false);
        var span = sample.AsSpan(0, read);
        if (span.Contains((byte)0)) return false;
        try
        {
            new UTF8Encoding(false, true).GetString(TrimIncompleteUtf8(span));
            return true;
        }
        catch (DecoderFallbackException)
        {
            return false;
        }
    }

    // A 1 MB sample may cut a multi-byte character in half; drop that tail before decoding.
    private static ReadOnlySpan<byte> TrimIncompleteUtf8(ReadOnlySpan<byte> span)
    {
        var end = span.Length;
        for (var i = 1; i <= 3 && end - i >= 0; i++)
        {
            var b = span[end - i];
            if ((b & 0xC0) == 0x80) continue; // continuation byte
            var needed = (b & 0xE0) == 0xC0 ? 2 : (b & 0xF0) == 0xE0 ? 3 : (b & 0xF8) == 0xF0 ? 4 : 1;
            return needed > i ? span[..(end - i)] : span;
        }
        return span;
    }

    private static bool IsWebVtt(Stream stream, long length)
    {
        if (!IsUtf8Text(stream, length)) return false;
        stream.Position = 0;
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var first = reader.ReadLine() ?? "";
        return first.TrimStart('﻿').StartsWith("WEBVTT", StringComparison.Ordinal);
    }
}
