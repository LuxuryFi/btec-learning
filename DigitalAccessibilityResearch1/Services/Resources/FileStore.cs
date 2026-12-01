using DigitalAccessibilityResearch1.Models;
using Microsoft.Extensions.Options;

namespace DigitalAccessibilityResearch1.Services.Resources;

public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    /// <summary>Folder for Admin uploads, outside wwwroot. Relative paths are resolved from the content root.</summary>
    public string UploadPath { get; set; } = "App_Data/storage";

    /// <summary>Repository folder with committed videos, captions and documents (read-only for the app).</summary>
    public string MediaPath { get; set; } = "Media";

    public int MaxDocumentMegabytes { get; set; } = 20;
    public int MaxVideoMegabytes { get; set; } = 500;
    public int MaxCaptionKilobytes { get; set; } = 1024;

    /// <summary>Request size limit for the upload form (video plus two caption files).</summary>
    public const long UploadRequestLimitBytes = 520L * 1024 * 1024;
}

/// <summary>
/// Stores resource files by key. Business logic only sees keys, so another provider
/// (for example cloud blob storage) can replace the local one without other changes.
/// </summary>
public interface IFileStore
{
    /// <summary>Saves the stream under a new random name and returns its key.</summary>
    Task<string> SaveAsync(Stream content, string folder, string extension, CancellationToken cancellationToken = default);

    /// <summary>Opens a seekable read stream, or null when the file does not exist.</summary>
    Stream? OpenRead(string key);

    bool Exists(string key);
    long? GetSize(string key);

    /// <summary>Deletes an uploaded file. Repository (media/) files are never deleted by the app.</summary>
    Task DeleteAsync(string key);

    /// <summary>Lists stored keys under a prefix ("uploads/" or "media/").</summary>
    IEnumerable<string> List(string prefix);
}

public sealed class LocalFileStore : IFileStore
{
    private static readonly string[] UploadFolders = { "documents", "videos", "captions" };
    private readonly string _uploadRoot;
    private readonly string _mediaRoot;

    public LocalFileStore(IOptions<StorageOptions> options, IWebHostEnvironment environment)
        : this(Resolve(environment.ContentRootPath, options.Value.UploadPath), Resolve(environment.ContentRootPath, options.Value.MediaPath)) { }

    public LocalFileStore(string uploadRoot, string mediaRoot)
    {
        _uploadRoot = Path.GetFullPath(uploadRoot);
        _mediaRoot = Path.GetFullPath(mediaRoot);
    }

    public string MediaRoot => _mediaRoot;

    private static string Resolve(string contentRoot, string path) =>
        Path.IsPathRooted(path) ? path : Path.Combine(contentRoot, path);

    public async Task<string> SaveAsync(Stream content, string folder, string extension, CancellationToken cancellationToken = default)
    {
        if (!UploadFolders.Contains(folder)) throw new ArgumentException("Unknown upload folder.", nameof(folder));
        if (!FileTypes.IsKnownExtension(extension)) throw new ArgumentException("Unsupported extension.", nameof(extension));
        var key = $"{FileStoreKeys.UploadPrefix}{folder}/{Guid.NewGuid():N}{extension}";
        var path = ToPath(key)!;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".part";
        try
        {
            await using (var target = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
                await content.CopyToAsync(target, cancellationToken);
            File.Move(temp, path);
        }
        catch
        {
            if (File.Exists(temp)) File.Delete(temp);
            throw;
        }
        return key;
    }

    public Stream? OpenRead(string key)
    {
        var path = ToPath(key);
        return path != null && File.Exists(path)
            ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true)
            : null;
    }

    public bool Exists(string key) => ToPath(key) is { } path && File.Exists(path);

    public long? GetSize(string key) => ToPath(key) is { } path && File.Exists(path) ? new FileInfo(path).Length : null;

    public Task DeleteAsync(string key)
    {
        if (key.StartsWith(FileStoreKeys.UploadPrefix, StringComparison.Ordinal) && ToPath(key) is { } path && File.Exists(path))
            File.Delete(path);
        return Task.CompletedTask;
    }

    public IEnumerable<string> List(string prefix)
    {
        var (root, keyPrefix) = prefix == FileStoreKeys.MediaPrefix ? (_mediaRoot, FileStoreKeys.MediaPrefix)
            : prefix == FileStoreKeys.UploadPrefix ? (_uploadRoot, FileStoreKeys.UploadPrefix)
            : throw new ArgumentException("Unknown prefix.", nameof(prefix));
        if (!Directory.Exists(root)) return Array.Empty<string>();
        return Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Where(f => !f.EndsWith(".part", StringComparison.OrdinalIgnoreCase))
            .Select(f => keyPrefix + Path.GetRelativePath(root, f).Replace('\\', '/'))
            .ToList();
    }

    /// <summary>
    /// Maps a key to a physical path inside the matching root. Keys with "..", rooted parts or
    /// anything that resolves outside the root return null (path traversal protection).
    /// </summary>
    public string? ToPath(string key)
    {
        if (string.IsNullOrWhiteSpace(key) || key.Contains('\\') || key.Contains(':') || key.Contains("..")) return null;
        string root, relative;
        if (key.StartsWith(FileStoreKeys.UploadPrefix, StringComparison.Ordinal)) { root = _uploadRoot; relative = key[FileStoreKeys.UploadPrefix.Length..]; }
        else if (key.StartsWith(FileStoreKeys.MediaPrefix, StringComparison.Ordinal)) { root = _mediaRoot; relative = key[FileStoreKeys.MediaPrefix.Length..]; }
        else return null;
        if (relative.Length == 0 || relative.StartsWith('/')) return null;
        var full = Path.GetFullPath(Path.Combine(root, relative));
        var rootWithSeparator = root.EndsWith(Path.DirectorySeparatorChar) ? root : root + Path.DirectorySeparatorChar;
        return full.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase) ? full : null;
    }
}
