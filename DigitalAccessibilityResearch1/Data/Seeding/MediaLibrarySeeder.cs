using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using DigitalAccessibilityResearch1.Models;
using DigitalAccessibilityResearch1.Services;
using DigitalAccessibilityResearch1.Services.Resources;
using MongoDB.Driver;

namespace DigitalAccessibilityResearch1.Data.Seeding;

/// <summary>
/// Registers the files committed to the repository folder Media (videos with their WebVTT captions,
/// and documents), so every machine that pulls the repository gets the same resources.
///
/// - Media/media.json (optional) describes resources: lesson, title, chapters, questions, publish.
///   An entry is applied when it is new or when its content changes.
/// - Any other video or document file is registered as an unpublished draft that Admin can finish.
/// - Captions are found by name: name.vtt (English), name.en.vtt, name.vi.vtt.
/// </summary>
public static class MediaLibrarySeeder
{
    public const string ManifestFileName = "media.json";
    private static readonly string[] ScannedFolders = { "videos", "documents" };
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    public sealed class Manifest
    {
        public List<ManifestEntry> Resources { get; set; } = new();
    }

    public sealed class ManifestEntry
    {
        /// <summary>Path inside Media, e.g. "videos/keyboard-demo.mp4" or "documents/checklist.md".</summary>
        public string? File { get; set; }

        /// <summary>YouTube link or id (instead of File).</summary>
        public string? YouTube { get; set; }

        /// <summary>Caption base path inside Media for YouTube videos, e.g. "videos/w3c-perspectives" (finds .en.vtt/.vi.vtt).</summary>
        public string? Captions { get; set; }

        /// <summary>Lesson title (exact, case-insensitive). Empty = general library.</summary>
        public string? Lesson { get; set; }
        public string? Title { get; set; }
        public string? Description { get; set; }
        public bool Required { get; set; }
        public int Order { get; set; }
        public bool Publish { get; set; }
        public List<string> Chapters { get; set; } = new();

        /// <summary>"02:15 3" = at 2:15 ask quiz question 3 of the lesson.</summary>
        public List<string> Checkpoints { get; set; } = new();
        public bool NarrationDescribesVisuals { get; set; }
        public bool YouTubeHasCaptions { get; set; }
        public string? SourceUrl { get; set; }
        public double? DurationSeconds { get; set; }

        [JsonIgnore] public string Hash { get; set; } = "";
    }

    public static async Task SyncAsync(MongoDbContext db, LocalFileStore store, LearningCatalog catalog, StorageOptions options, ILogger logger)
    {
        if (!Directory.Exists(store.MediaRoot))
        {
            logger.LogInformation("Media folder {Folder} not found; no repository media to register.", store.MediaRoot);
            return;
        }

        var lessons = await catalog.GetAllAsync(includeUnpublished: true);
        var existing = await db.LearningResources.Find(FilterDefinition<LearningResource>.Empty).ToListAsync();
        var mediaKeys = store.List(FileStoreKeys.MediaPrefix).ToHashSet(StringComparer.Ordinal);
        var manifest = ReadManifest(store.MediaRoot, logger);
        var handledKeys = new HashSet<string>(StringComparer.Ordinal);
        int created = 0, updated = 0;

        foreach (var entry in manifest)
        {
            try
            {
                var (resource, isNew, applied) = await ApplyEntryAsync(db, store, options, entry, existing, mediaKeys, lessons, logger);
                if (resource == null) continue;
                if (resource.File != null) handledKeys.Add(resource.File.Key);
                if (isNew) created++; else if (applied) updated++;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or MongoException)
            {
                logger.LogWarning(ex, "Media entry {Entry} was skipped.", entry.File ?? entry.YouTube);
            }
        }

        // Files without a manifest entry become drafts (or get their captions refreshed).
        foreach (var key in mediaKeys.Where(k => !handledKeys.Contains(k)).OrderBy(k => k))
        {
            var relative = key[FileStoreKeys.MediaPrefix.Length..];
            var folder = relative.Split('/')[0];
            var type = FileTypes.Get(Path.GetExtension(relative));
            if (!ScannedFolders.Contains(folder) || type == null || type.Category == FileCategory.Caption) continue;

            var resource = existing.FirstOrDefault(r => r.File?.Key == key);
            if (resource == null)
            {
                resource = await RegisterFileAsync(db, store, options, key, type, logger);
                if (resource == null) continue;
                existing.Add(resource);
                created++;
            }
            if (resource.IsVideo && RefreshCaptions(store, resource, Path.ChangeExtension(relative, null)!.Replace('\\', '/')))
                await SaveAsync(db, resource);
        }

        if (created + updated > 0)
            logger.LogInformation("Media folder: {Created} resource(s) registered, {Updated} updated from {Manifest}.", created, updated, ManifestFileName);
    }

    public static List<ManifestEntry> ReadManifest(string mediaRoot, ILogger logger)
    {
        var path = Path.Combine(mediaRoot, ManifestFileName);
        if (!File.Exists(path)) return new();
        try
        {
            var text = File.ReadAllText(path);
            var manifest = JsonSerializer.Deserialize<Manifest>(text, JsonOptions) ?? new Manifest();
            foreach (var entry in manifest.Resources)
                entry.Hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(entry))))[..16];
            return manifest.Resources;
        }
        catch (JsonException ex)
        {
            logger.LogWarning("Media/{File} is not valid JSON and was ignored: {Message}", ManifestFileName, ex.Message);
            return new();
        }
    }

    private static async Task<(LearningResource? Resource, bool IsNew, bool Applied)> ApplyEntryAsync(MongoDbContext db, LocalFileStore store, StorageOptions options,
        ManifestEntry entry, List<LearningResource> existing, HashSet<string> mediaKeys, IReadOnlyList<Lesson> lessons, ILogger logger)
    {
        LearningResource? resource;
        string? captionBase;
        var isNew = false;

        if (!string.IsNullOrWhiteSpace(entry.File))
        {
            var key = FileStoreKeys.MediaPrefix + entry.File.Trim().Replace('\\', '/');
            var type = FileTypes.Get(Path.GetExtension(key));
            if (!mediaKeys.Contains(key) || type == null || type.Category == FileCategory.Caption)
            {
                logger.LogWarning("Media/{File} listed in {Manifest} was not found or is not a video/document.", entry.File, ManifestFileName);
                return (null, false, false);
            }
            resource = existing.FirstOrDefault(r => r.File?.Key == key);
            if (resource == null)
            {
                resource = await RegisterFileAsync(db, store, options, key, type, logger);
                if (resource == null) return (null, false, false);
                existing.Add(resource);
                isNew = true;
            }
            captionBase = string.IsNullOrWhiteSpace(entry.Captions) ? Path.ChangeExtension(key[FileStoreKeys.MediaPrefix.Length..], null)!.Replace('\\', '/') : entry.Captions.Trim();
        }
        else if (YouTubeLink.ExtractId(entry.YouTube) is { } youTubeId)
        {
            resource = existing.FirstOrDefault(r => r.Video?.Source == VideoSources.YouTube && r.Video.YouTubeId == youTubeId);
            if (resource == null)
            {
                resource = new LearningResource
                {
                    Id = await db.NextIdAsync("LearningResources"),
                    Kind = ResourceKinds.Video,
                    Title = entry.Title ?? "YouTube video",
                    UploadedBy = "Media/media.json",
                    Video = new VideoDetails { Source = VideoSources.YouTube, YouTubeId = youTubeId }
                };
                await db.LearningResources.InsertOneAsync(resource);
                existing.Add(resource);
                isNew = true;
            }
            captionBase = entry.Captions?.Trim();
        }
        else
        {
            logger.LogWarning("An entry in Media/{Manifest} has neither a valid \"file\" nor a \"youTube\" value.", ManifestFileName);
            return (null, false, false);
        }

        var applied = resource.ManifestHash != entry.Hash;
        if (applied)
            ApplyMetadata(resource, entry, lessons, logger);
        if (resource.IsVideo && !string.IsNullOrEmpty(captionBase))
            RefreshCaptions(store, resource, captionBase);

        var publishBlocked = false;
        if (applied && entry.Publish)
        {
            var problems = ResourceRules.PublishProblems(resource);
            resource.IsPublished = problems.Count == 0;
            publishBlocked = problems.Count > 0;
            if (publishBlocked)
                logger.LogWarning("Media resource \"{Title}\" stays a draft: {Problems}", resource.Title, string.Join(" ", problems));
        }
        // A blocked publish (for example captions not pushed yet) is retried at the next startup.
        // Once applied, the entry is not re-applied, so Admin changes (such as unpublishing) are kept.
        resource.ManifestHash = publishBlocked ? "" : entry.Hash;
        await SaveAsync(db, resource);
        return (resource, isNew, applied);
    }

    private static void ApplyMetadata(LearningResource resource, ManifestEntry entry, IReadOnlyList<Lesson> lessons, ILogger logger)
    {
        Lesson? lesson = null;
        if (!string.IsNullOrWhiteSpace(entry.Lesson))
        {
            lesson = lessons.FirstOrDefault(l => l.Title.Equals(entry.Lesson.Trim(), StringComparison.OrdinalIgnoreCase));
            if (lesson == null) logger.LogWarning("Media resource \"{Title}\": lesson \"{Lesson}\" not found; it goes to the general library.", entry.Title, entry.Lesson);
        }
        resource.LessonId = lesson?.Id;
        if (!string.IsNullOrWhiteSpace(entry.Title)) resource.Title = entry.Title.Trim();
        resource.Description = (entry.Description ?? "").Trim();
        resource.IsRequired = entry.Required;
        resource.Order = entry.Order;
        if (!entry.Publish) resource.IsPublished = false;
        if (!resource.IsVideo) return;

        var video = resource.Video ??= new VideoDetails();
        if (entry.DurationSeconds is > 0) video.DurationSeconds = entry.DurationSeconds.Value;
        video.NarrationDescribesVisuals = entry.NarrationDescribesVisuals;
        video.YouTubeHasCaptions = entry.YouTubeHasCaptions;
        video.SourceUrl = Uri.TryCreate(entry.SourceUrl, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps ? uri.ToString() : "";

        var chapters = VideoText.ParseChapters(string.Join("\n", entry.Chapters), video.DurationSeconds);
        video.Chapters = chapters.Items;
        var checkpoints = VideoText.ParseCheckpoints(string.Join("\n", entry.Checkpoints), video.DurationSeconds, lesson?.Questions ?? new());
        video.Checkpoints = checkpoints.Items;
        foreach (var error in chapters.Errors.Concat(checkpoints.Errors))
            logger.LogWarning("Media resource \"{Title}\": {Error}", resource.Title, error);
    }

    private static async Task<LearningResource?> RegisterFileAsync(MongoDbContext db, LocalFileStore store, StorageOptions options, string key, FileTypeInfo type, ILogger logger)
    {
        await using var stream = store.OpenRead(key);
        if (stream == null) return null;
        var check = FileTypes.Check(key, stream, stream.Length, type.Category, options);
        if (!check.Ok)
        {
            logger.LogWarning("Media file {Key} was not registered: {Error}", key, check.Error);
            return null;
        }
        var isVideo = type.Category == FileCategory.Video;
        var resource = new LearningResource
        {
            Id = await db.NextIdAsync("LearningResources"),
            Kind = isVideo ? ResourceKinds.Video : ResourceKinds.Document,
            Title = ResourceRules.TitleFromFileName(key),
            UploadedBy = "Media folder",
            File = new StoredFile
            {
                Key = key,
                OriginalName = Path.GetFileName(key),
                ContentType = type.ContentType,
                Extension = type.Extension,
                Size = stream.Length
            },
            Video = isVideo ? new VideoDetails
            {
                Source = VideoSources.Media,
                DurationSeconds = type.Extension == ".mp4" ? Mp4Duration.Read(stream) ?? 0 : 0
            } : null,
            IsPublished = false
        };
        await db.LearningResources.InsertOneAsync(resource);
        return resource;
    }

    /// <summary>Points the caption tracks at name.vtt / name.en.vtt / name.vi.vtt when they exist. Returns true if anything changed.</summary>
    public static bool RefreshCaptions(IFileStore store, LearningResource resource, string basePath)
    {
        var found = new List<CaptionTrack>();
        foreach (var language in ResourceService.CaptionLanguages)
        {
            var candidates = language == "en"
                ? new[] { $"{basePath}.en.vtt", $"{basePath}.vtt" }
                : new[] { $"{basePath}.{language}.vtt" };
            var key = candidates.Select(c => FileStoreKeys.MediaPrefix + c).FirstOrDefault(store.Exists);
            if (key == null) continue;
            found.Add(new CaptionTrack
            {
                Language = language,
                File = new StoredFile { Key = key, OriginalName = Path.GetFileName(key), ContentType = "text/vtt; charset=utf-8", Extension = ".vtt", Size = store.GetSize(key) ?? 0 }
            });
        }
        if (found.Count == 0) return false; // keep captions uploaded through Admin

        var video = resource.Video ??= new VideoDetails();
        var changed = found.Count != video.Captions.Count
            || found.Zip(video.Captions).Any(p => p.First.Language != p.Second.Language || p.First.File.Key != p.Second.File.Key || p.First.File.Size != p.Second.File.Size);
        if (changed) video.Captions = found;
        return changed;
    }

    private static Task SaveAsync(MongoDbContext db, LearningResource resource)
    {
        resource.UpdatedAtUtc = DateTime.UtcNow;
        return db.LearningResources.ReplaceOneAsync(x => x.Id == resource.Id, resource);
    }
}
