using System.Text;
using DigitalAccessibilityResearch1.Data;
using DigitalAccessibilityResearch1.Models;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace DigitalAccessibilityResearch1.Services.Resources;

public sealed class VideoOptions
{
    public const string SectionName = "Video";

    /// <summary>A video counts as completed when at least this share of it was actually played.</summary>
    public int CompletionPercent { get; set; } = 90;
}

/// <summary>
/// Lesson documents and videos, and each learner's activity with them. Activity (opens, video
/// position, watched segments, checkpoint answers) lives in ResourceProgress; saved video moments
/// live in the lesson bookmark. Lesson completion stays the quiz pass mark (LearningProgressService).
/// </summary>
public sealed class ResourceService
{
    public static readonly string[] CaptionLanguages = { "en", "vi" };

    private readonly MongoDbContext _db;
    private readonly IFileStore _store;
    private readonly LearningCatalog _catalog;
    private readonly int _completionPercent;

    public ResourceService(MongoDbContext db, IFileStore store, LearningCatalog catalog, IOptions<VideoOptions> video)
    {
        _db = db;
        _store = store;
        _catalog = catalog;
        _completionPercent = Math.Clamp(video.Value.CompletionPercent, 50, 100);
    }

    public int CompletionPercent => _completionPercent;

    public static string LanguageLabel(string language) => language == "vi" ? "Tiếng Việt" : "English";

    // ------------------------------------------------------------------ queries

    private static FilterDefinition<LearningResource> Visible(bool includeUnpublished) =>
        includeUnpublished ? Builders<LearningResource>.Filter.Empty : Builders<LearningResource>.Filter.Eq(x => x.IsPublished, true);

    private static IOrderedFindFluent<LearningResource, LearningResource> Sorted(IFindFluent<LearningResource, LearningResource> find) =>
        find.SortByDescending(x => x.IsRequired).ThenBy(x => x.Order).ThenBy(x => x.Id);

    public async Task<LearningResource?> GetAsync(int id, bool includeUnpublished = false)
    {
        var resource = await _db.LearningResources.Find(x => x.Id == id).FirstOrDefaultAsync();
        return resource != null && (includeUnpublished || resource.IsPublished) ? resource : null;
    }

    public Task<List<LearningResource>> GetAllAsync() =>
        _db.LearningResources.Find(FilterDefinition<LearningResource>.Empty).SortBy(x => x.LessonId).ThenBy(x => x.Order).ThenBy(x => x.Id).ToListAsync();

    public Task<List<LearningResource>> GetForLessonAsync(int lessonId, bool includeUnpublished = false) =>
        Sorted(_db.LearningResources.Find(Visible(includeUnpublished) & Builders<LearningResource>.Filter.Eq(x => x.LessonId, lessonId))).ToListAsync();

    public Task<List<LearningResource>> GetForLessonsAsync(IEnumerable<int> lessonIds) =>
        Sorted(_db.LearningResources.Find(Visible(false) & Builders<LearningResource>.Filter.In(x => x.LessonId, lessonIds.Select(id => (int?)id)))).ToListAsync();

    public Task<List<LearningResource>> GetPublishedAsync() => Sorted(_db.LearningResources.Find(Visible(false))).ToListAsync();

    /// <summary>A resource is visible to learners when it is published and its lesson (if any) is published.</summary>
    public async Task<(LearningResource? Resource, Lesson? Lesson)> GetVisibleAsync(int id, bool isAdmin)
    {
        var resource = await GetAsync(id, includeUnpublished: isAdmin);
        if (resource == null) return (null, null);
        if (resource.LessonId is not { } lessonId) return (resource, null);
        var lesson = await _catalog.GetAsync(lessonId, includeUnpublished: isAdmin);
        return lesson == null && !isAdmin ? (null, null) : (resource, lesson);
    }

    public async Task<List<ResourceListItem>> ToItemsAsync(string? userId, IReadOnlyList<LearningResource> resources, IReadOnlyList<Lesson>? lessons = null)
    {
        var progress = string.IsNullOrEmpty(userId) || resources.Count == 0
            ? new List<ResourceProgress>()
            : await GetProgressAsync(userId, resources.Select(r => r.Id));
        lessons ??= await _catalog.GetAllAsync();
        return resources.Select(r => new ResourceListItem
        {
            Resource = r,
            Progress = progress.FirstOrDefault(p => p.ResourceId == r.Id),
            Lesson = r.LessonId is { } id ? lessons.FirstOrDefault(l => l.Id == id) : null
        }).ToList();
    }

    /// <summary>Published resources of published lessons, plus general library resources.</summary>
    public static List<LearningResource> OnlyVisibleLessons(IEnumerable<LearningResource> resources, IReadOnlyList<Lesson> publishedLessons) =>
        resources.Where(r => r.LessonId == null || publishedLessons.Any(l => l.Id == r.LessonId)).ToList();

    // ------------------------------------------------------------------ admin

    public async Task<int> CreateAsync(LearningResource resource)
    {
        resource.Id = await _db.NextIdAsync("LearningResources");
        resource.CreatedAtUtc = resource.UpdatedAtUtc = DateTime.UtcNow;
        await _db.LearningResources.InsertOneAsync(resource);
        return resource.Id;
    }

    public Task SaveAsync(LearningResource resource)
    {
        resource.UpdatedAtUtc = DateTime.UtcNow;
        return _db.LearningResources.ReplaceOneAsync(x => x.Id == resource.Id, resource);
    }

    public async Task<bool> HasActivityAsync(int resourceId) =>
        await _db.ResourceProgress.Find(x => x.ResourceId == resourceId).AnyAsync()
        || await _db.LearningBookmarks.Find(Builders<LearningBookmark>.Filter.ElemMatch(x => x.Moments, m => m.ResourceId == resourceId)).AnyAsync();

    /// <summary>Deletes a resource without learner activity, and its uploaded files. Returns an error message otherwise.</summary>
    public async Task<string?> DeleteAsync(LearningResource resource)
    {
        if (resource.IsFromRepository)
            return "This video comes from the repository folder Media. Unpublish it here, and remove the file from the folder to retire it.";
        if (await HasActivityAsync(resource.Id))
            return "Learners have already used this resource; unpublish it instead of deleting, so their history is kept.";
        await _db.LearningResources.DeleteOneAsync(x => x.Id == resource.Id);
        foreach (var key in FileKeys(resource)) await _store.DeleteAsync(key);
        return null;
    }

    public static IEnumerable<string> FileKeys(LearningResource resource)
    {
        if (resource.File != null) yield return resource.File.Key;
        foreach (var caption in resource.Video?.Captions ?? new()) yield return caption.File.Key;
    }

    public async Task<StorageCheckViewModel> CheckStorageAsync()
    {
        var resources = await GetAllAsync();
        var referenced = resources.SelectMany(FileKeys).ToHashSet(StringComparer.Ordinal);
        return new StorageCheckViewModel
        {
            TotalResources = resources.Count,
            MissingFiles = resources.Where(r => FileKeys(r).Any(k => !_store.Exists(k))).ToList(),
            OrphanUploads = _store.List(FileStoreKeys.UploadPrefix).Where(k => !referenced.Contains(k)).OrderBy(k => k).ToList(),
            UnregisteredMedia = _store.List(FileStoreKeys.MediaPrefix)
                .Where(k => k.StartsWith(FileStoreKeys.MediaPrefix + "videos/", StringComparison.Ordinal) || k.StartsWith(FileStoreKeys.MediaPrefix + "documents/", StringComparison.Ordinal))
                .Where(k => FileTypes.Get(Path.GetExtension(k)) is { Category: not FileCategory.Caption })
                .Where(k => !referenced.Contains(k)).OrderBy(k => k).ToList()
        };
    }

    public async Task<int> DeleteOrphanUploadsAsync()
    {
        var check = await CheckStorageAsync();
        foreach (var key in check.OrphanUploads) await _store.DeleteAsync(key);
        return check.OrphanUploads.Count;
    }

    // ------------------------------------------------------------------ captions

    public async Task<List<CaptionCue>> ReadCuesAsync(LearningResource resource, string language)
    {
        var track = resource.Video?.Captions.FirstOrDefault(c => c.Language == language);
        if (track == null) return new();
        await using var stream = _store.OpenRead(track.File.Key);
        if (stream == null) return new();
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return VttParser.Parse(await reader.ReadToEndAsync());
    }

    // ------------------------------------------------------------------ learner activity

    public Task<List<ResourceProgress>> GetProgressAsync(string userId, IEnumerable<int> resourceIds) =>
        _db.ResourceProgress.Find(Builders<ResourceProgress>.Filter.Eq(x => x.UserId, userId)
            & Builders<ResourceProgress>.Filter.In(x => x.ResourceId, resourceIds)).ToListAsync();

    public async Task<ResourceProgress?> GetProgressAsync(string userId, int resourceId) =>
        await _db.ResourceProgress.Find(x => x.UserId == userId && x.ResourceId == resourceId).FirstOrDefaultAsync();

    /// <summary>Counts an open (document preview/download or video page view). Downloads also increase the public counter.</summary>
    public async Task RecordOpenAsync(string userId, LearningResource resource)
    {
        await UpsertProgressAsync(userId, resource, Builders<ResourceProgress>.Update
            .Inc(x => x.OpenCount, 1)
            .Set(x => x.LastOpenedUtc, DateTime.UtcNow));
        if (!resource.IsVideo)
            await _db.LearningResources.UpdateOneAsync(x => x.Id == resource.Id, Builders<LearningResource>.Update.Inc(x => x.DownloadCount, 1));
    }

    public sealed record VideoProgressResult(int Percent, bool Completed, double Duration);

    /// <summary>
    /// Saves the playback position and the segments actually played. Segments are added with
    /// $addToSet, so repeated or parallel saves (two tabs) never double count.
    /// </summary>
    public async Task<VideoProgressResult> SaveVideoProgressAsync(string userId, LearningResource resource, double position, double reportedDuration, IEnumerable<int> buckets)
    {
        var duration = resource.Video?.DurationSeconds is > 0 and var known ? known
            : double.IsFinite(reportedDuration) && reportedDuration is > 0 and <= VideoProgressRules.MaxDurationSeconds ? reportedDuration : 0;

        // The first learner's browser reports the length of videos whose duration is not stored yet.
        if (resource.Video != null && resource.Video.DurationSeconds <= 0 && duration > 0)
        {
            resource.Video.DurationSeconds = Math.Round(duration, 2);
            await _db.LearningResources.UpdateOneAsync(x => x.Id == resource.Id && x.Video!.DurationSeconds <= 0,
                Builders<LearningResource>.Update.Set(x => x.Video!.DurationSeconds, resource.Video.DurationSeconds));
        }

        var safePosition = double.IsFinite(position) ? Math.Clamp(position, 0, duration > 0 ? duration : VideoProgressRules.MaxDurationSeconds) : 0;
        var clean = VideoProgressRules.CleanBuckets(buckets, duration);
        var update = Builders<ResourceProgress>.Update
            .Set(x => x.PositionSeconds, Math.Round(safePosition, 1))
            .Set(x => x.DurationSeconds, duration)
            .Set(x => x.LastOpenedUtc, DateTime.UtcNow);
        if (clean.Count > 0) update = update.AddToSetEach(x => x.WatchedBuckets, clean);
        await UpsertProgressAsync(userId, resource, update);

        var progress = await GetProgressAsync(userId, resource.Id);
        var percent = progress == null ? 0 : VideoProgressRules.PercentWatched(progress.WatchedBuckets, duration);
        var completed = progress?.CompletedUtc != null;
        if (!completed && progress != null && VideoProgressRules.IsComplete(progress.WatchedBuckets, duration, _completionPercent))
        {
            await _db.ResourceProgress.UpdateOneAsync(x => x.Id == progress.Id && x.CompletedUtc == null,
                Builders<ResourceProgress>.Update.Set(x => x.CompletedUtc, DateTime.UtcNow));
            completed = true;
        }
        return new VideoProgressResult(percent, completed, duration);
    }

    /// <summary>"Watch again from the start": keeps completion and watched segments, resets the position.</summary>
    public Task RestartAsync(string userId, int resourceId) =>
        _db.ResourceProgress.UpdateOneAsync(x => x.UserId == userId && x.ResourceId == resourceId,
            Builders<ResourceProgress>.Update.Set(x => x.PositionSeconds, 0));

    public sealed record CheckpointResult(bool Correct, int CorrectOption, string Explanation);

    /// <summary>
    /// Grades one in-video question. It is practice: the answer is kept with the video progress and
    /// does not create a quiz attempt, so lesson scores and the pass mark are unaffected.
    /// </summary>
    public async Task<CheckpointResult?> AnswerCheckpointAsync(string userId, LearningResource resource, Lesson? lesson, int questionIndex, int selected)
    {
        var checkpoint = resource.Video?.Checkpoints.FirstOrDefault(c => c.QuestionIndex == questionIndex);
        var question = checkpoint == null ? null : VideoText.ResolveQuestion(checkpoint, lesson);
        if (question == null || selected < 0 || selected >= question.Options.Count) return null;

        var correct = selected == question.CorrectOption;
        var answer = new CheckpointAnswer { QuestionIndex = questionIndex, Selected = selected, Correct = correct, AnsweredUtc = DateTime.UtcNow };
        await UpsertProgressAsync(userId, resource, Builders<ResourceProgress>.Update.Set(x => x.LastOpenedUtc, DateTime.UtcNow));
        await _db.ResourceProgress.UpdateOneAsync(x => x.UserId == userId && x.ResourceId == resource.Id,
            Builders<ResourceProgress>.Update.PullFilter(x => x.Checkpoints, c => c.QuestionIndex == questionIndex));
        await _db.ResourceProgress.UpdateOneAsync(x => x.UserId == userId && x.ResourceId == resource.Id,
            Builders<ResourceProgress>.Update.Push(x => x.Checkpoints, answer));

        var explanation = selected < question.OptionExplanations.Count && !string.IsNullOrWhiteSpace(question.OptionExplanations[selected])
            ? question.OptionExplanations[selected]
            : question.Explanation;
        return new CheckpointResult(correct, question.CorrectOption, explanation);
    }

    private async Task UpsertProgressAsync(string userId, LearningResource resource, UpdateDefinition<ResourceProgress> update)
    {
        var result = await _db.ResourceProgress.UpdateOneAsync(x => x.UserId == userId && x.ResourceId == resource.Id, update);
        if (result.MatchedCount > 0) return;
        try
        {
            await _db.ResourceProgress.InsertOneAsync(new ResourceProgress
            {
                Id = await _db.NextIdAsync("ResourceProgress"),
                UserId = userId,
                ResourceId = resource.Id,
                LessonId = resource.LessonId,
                Kind = resource.Kind,
                FirstOpenedUtc = DateTime.UtcNow,
                LastOpenedUtc = DateTime.UtcNow
            });
        }
        catch (MongoWriteException ex) when (MongoDbContext.IsDuplicateKey(ex))
        {
            // Created by a parallel request; apply the update below.
        }
        await _db.ResourceProgress.UpdateOneAsync(x => x.UserId == userId && x.ResourceId == resource.Id, update);
    }

    /// <summary>Recently opened resources, newest first (only ones still visible to learners).</summary>
    public async Task<List<ResourceListItem>> GetRecentAsync(string userId, int max = 5)
    {
        var progress = await _db.ResourceProgress.Find(x => x.UserId == userId)
            .SortByDescending(x => x.LastOpenedUtc).Limit(max * 3).ToListAsync();
        if (progress.Count == 0) return new();
        var lessons = await _catalog.GetAllAsync();
        var resources = OnlyVisibleLessons(await _db.LearningResources.Find(
            Builders<LearningResource>.Filter.In(x => x.Id, progress.Select(p => p.ResourceId)) & Visible(false)).ToListAsync(), lessons);
        return progress
            .Select(p => (Progress: p, Resource: resources.FirstOrDefault(r => r.Id == p.ResourceId)))
            .Where(x => x.Resource != null)
            .Take(max)
            .Select(x => new ResourceListItem
            {
                Resource = x.Resource!,
                Progress = x.Progress,
                Lesson = x.Resource!.LessonId is { } id ? lessons.FirstOrDefault(l => l.Id == id) : null
            }).ToList();
    }

    /// <summary>The most recently watched video that is started but not completed.</summary>
    public static ResourceListItem? ChooseContinueWatching(IEnumerable<ResourceListItem> recent) =>
        recent.FirstOrDefault(i => i.Resource.IsVideo && !i.IsCompleted && i.ResumeAt > 0);

    // ------------------------------------------------------------------ saved moments (in the lesson bookmark)

    public async Task<List<VideoMoment>> GetMomentsAsync(string userId, int lessonId, int resourceId)
    {
        var bookmark = await _db.LearningBookmarks.Find(x => x.UserId == userId && x.LessonId == lessonId).FirstOrDefaultAsync();
        return (bookmark?.Moments ?? new()).Where(m => m.ResourceId == resourceId).OrderBy(m => m.Seconds).ToList();
    }

    /// <summary>Saves a moment in the lesson's bookmark, creating the bookmark when needed. Keeps the newest moments.</summary>
    public async Task<VideoMoment> AddMomentAsync(string userId, int lessonId, int resourceId, double seconds, string? note)
    {
        var clean = (note ?? "").Trim();
        if (clean.Length > 500) clean = clean[..500];
        var moment = new VideoMoment
        {
            Id = Guid.NewGuid().ToString("N")[..12],
            ResourceId = resourceId,
            Seconds = Math.Round(Math.Max(0, seconds), 1),
            Note = clean,
            CreatedAtUtc = DateTime.UtcNow
        };
        var update = Builders<LearningBookmark>.Update
            .PushEach(x => x.Moments, new[] { moment }, slice: -LearningBookmark.MaxMoments)
            .Set(x => x.UpdatedAtUtc, DateTime.UtcNow);
        var result = await _db.LearningBookmarks.UpdateOneAsync(x => x.UserId == userId && x.LessonId == lessonId, update);
        if (result.MatchedCount == 0)
        {
            try
            {
                await _db.LearningBookmarks.InsertOneAsync(new LearningBookmark
                {
                    Id = await _db.NextIdAsync("LearningBookmarks"),
                    UserId = userId,
                    LessonId = lessonId,
                    Moments = new() { moment },
                    UpdatedAtUtc = DateTime.UtcNow
                });
            }
            catch (MongoWriteException ex) when (MongoDbContext.IsDuplicateKey(ex))
            {
                await _db.LearningBookmarks.UpdateOneAsync(x => x.UserId == userId && x.LessonId == lessonId, update);
            }
        }
        return moment;
    }

    public Task DeleteMomentAsync(string userId, string momentId) =>
        _db.LearningBookmarks.UpdateOneAsync(
            Builders<LearningBookmark>.Filter.Eq(x => x.UserId, userId) & Builders<LearningBookmark>.Filter.ElemMatch(x => x.Moments, m => m.Id == momentId),
            Builders<LearningBookmark>.Update.PullFilter(x => x.Moments, m => m.Id == momentId));

    // ------------------------------------------------------------------ analytics

    public async Task<List<ResourceAnalyticsRow>> BuildAnalyticsAsync()
    {
        var resources = await GetAllAsync();
        var progress = await _db.ResourceProgress.Find(FilterDefinition<ResourceProgress>.Empty).ToListAsync();
        var attempts = await _db.TaskAttempts.Find(x => x.UserId != null).ToListAsync();
        var lessons = await _catalog.GetAllAsync(includeUnpublished: true);
        return resources.Select(r => BuildRow(r, progress.Where(p => p.ResourceId == r.Id).ToList(), attempts, lessons)).ToList();
    }

    public static ResourceAnalyticsRow BuildRow(LearningResource resource, IReadOnlyList<ResourceProgress> progress,
        IReadOnlyList<TaskAttempt> attempts, IReadOnlyList<Lesson> lessons)
    {
        var lessonTitle = resource.LessonId is { } lessonId ? lessons.FirstOrDefault(l => l.Id == lessonId)?.Title ?? $"Lesson {lessonId}" : "General library";
        if (!resource.IsVideo)
            return new ResourceAnalyticsRow { Resource = resource, LessonTitle = lessonTitle, Learners = progress.Count, Opens = progress.Sum(p => (long)p.OpenCount) };

        double DurationOf(ResourceProgress p) => resource.Video?.DurationSeconds is > 0 and var d ? d : p.DurationSeconds;
        var started = progress.Where(p => p.WatchedBuckets.Count > 0).ToList();
        var completed = started.Where(p => p.CompletedUtc != null).ToList();
        var dropOffs = started.Where(p => p.CompletedUtc == null && VideoProgressRules.BucketCount(DurationOf(p)) > 0)
            .Select(p => (int)Math.Round((p.WatchedBuckets.Max() + 1) * 100.0 / VideoProgressRules.BucketCount(DurationOf(p))))
            .OrderBy(x => x).ToList();

        int? AverageLatestScore(IEnumerable<string> userIds)
        {
            if (resource.LessonId is not { } id) return null;
            var scores = userIds
                .Select(u => attempts.Where(a => a.UserId == u && a.LessonId == id).OrderByDescending(a => a.CompletedAtUtc).FirstOrDefault())
                .Where(a => a != null).Select(a => a!.Score).ToList();
            return scores.Count >= 3 ? (int)Math.Round(scores.Average()) : null;
        }

        var completedUsers = completed.Select(p => p.UserId).ToHashSet();
        return new ResourceAnalyticsRow
        {
            Resource = resource,
            LessonTitle = lessonTitle,
            Learners = progress.Count,
            Opens = progress.Sum(p => (long)p.OpenCount),
            Started = started.Count,
            Completed = completed.Count,
            AveragePercent = started.Count == 0 ? 0 : (int)Math.Round(started.Average(p => VideoProgressRules.PercentWatched(p.WatchedBuckets, DurationOf(p)))),
            MedianDropOffPercent = dropOffs.Count == 0 ? null : Math.Min(100, dropOffs[dropOffs.Count / 2]),
            QuizScoreCompleted = AverageLatestScore(completedUsers),
            QuizScoreNotCompleted = AverageLatestScore(started.Select(p => p.UserId).Where(u => !completedUsers.Contains(u)))
        };
    }
}
