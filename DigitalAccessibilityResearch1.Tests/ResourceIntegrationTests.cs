using System.Text;
using DigitalAccessibilityResearch1.Data;
using DigitalAccessibilityResearch1.Data.Seeding;
using DigitalAccessibilityResearch1.Models;
using DigitalAccessibilityResearch1.Services;
using DigitalAccessibilityResearch1.Services.Resources;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace DigitalAccessibilityResearch1.Tests;

/// <summary>Learning resources against a real MongoDB (throw-away database, see MongoFactAttribute).</summary>
public sealed class ResourceIntegrationTests : IAsyncLifetime
{
    private readonly string _databaseName = "accesslearn_test_" + Guid.NewGuid().ToString("N")[..12];
    private readonly string _root = Path.Combine(Path.GetTempPath(), "accesslearn-res-" + Guid.NewGuid().ToString("N")[..8]);
    private MongoClient? _client;
    private MongoDbContext _db = null!;
    private LearningCatalog _catalog = null!;
    private LocalFileStore _store = null!;
    private ResourceService _resources = null!;

    public async Task InitializeAsync()
    {
        var connectionString = Environment.GetEnvironmentVariable(MongoFactAttribute.EnvironmentVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;
        MongoDbContext.RegisterConventions();
        _client = new MongoClient(connectionString);
        _db = new MongoDbContext(_client, Options.Create(new MongoDbSettings { ConnectionString = connectionString, DatabaseName = _databaseName }));
        _catalog = new LearningCatalog(_db);
        _store = new LocalFileStore(Path.Combine(_root, "uploads"), Path.Combine(_root, "media"));
        _resources = new ResourceService(_db, _store, _catalog, Options.Create(new VideoOptions { CompletionPercent = 90 }));
        await _db.EnsureIndexesAsync();
        await ContentSeeder.SeedLessonsAsync(_db, _catalog, NullLogger.Instance);
    }

    public async Task DisposeAsync()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
        if (_client == null || !_databaseName.StartsWith("accesslearn_test_", StringComparison.Ordinal)) return;
        var database = _client.GetDatabase(_databaseName);
        foreach (var name in await (await database.ListCollectionNamesAsync()).ToListAsync())
            await database.DropCollectionAsync(name);
    }

    private async Task<LearningResource> NewVideoAsync(int lessonId, double duration = 100)
    {
        var resource = new LearningResource
        {
            LessonId = lessonId, Kind = ResourceKinds.Video, Title = "Video", IsPublished = true,
            Video = new VideoDetails { Source = VideoSources.YouTube, YouTubeId = "3f31oufqFSM", DurationSeconds = duration }
        };
        await _resources.CreateAsync(resource);
        return resource;
    }

    [MongoFact]
    public async Task Video_progress_counts_each_segment_once_and_completes_at_the_threshold()
    {
        var lesson = (await _catalog.GetAllAsync())[0];
        var video = await NewVideoAsync(lesson.Id);

        var first = await _resources.SaveVideoProgressAsync("u1", video, 50, 100, Enumerable.Range(0, 10));
        Assert.Equal(50, first.Percent);
        Assert.False(first.Completed);

        // Same segments again (second tab, retry) do not add anything.
        Assert.Equal(50, (await _resources.SaveVideoProgressAsync("u1", video, 50, 100, Enumerable.Range(0, 10))).Percent);
        // Out-of-range and garbage segments are ignored; the position is clamped to the video.
        Assert.Equal(50, (await _resources.SaveVideoProgressAsync("u1", video, 999, 100, new[] { 25, -1, 400 })).Percent);
        Assert.Equal(100, (await _resources.GetProgressAsync("u1", video.Id))!.PositionSeconds);

        var done = await _resources.SaveVideoProgressAsync("u1", video, 90, 100, Enumerable.Range(10, 8));
        Assert.Equal(90, done.Percent);
        Assert.True(done.Completed);
        var stored = await _resources.GetProgressAsync("u1", video.Id);
        Assert.NotNull(stored!.CompletedUtc);

        await _resources.RestartAsync("u1", video.Id);
        stored = await _resources.GetProgressAsync("u1", video.Id);
        Assert.Equal(0, stored!.PositionSeconds);
        Assert.NotNull(stored.CompletedUtc); // restarting keeps completion
        Assert.Null(await _resources.GetProgressAsync("u2", video.Id)); // other learners are not affected
    }

    [MongoFact]
    public async Task Unknown_duration_is_learned_from_the_first_viewer()
    {
        var lesson = (await _catalog.GetAllAsync())[0];
        var video = await NewVideoAsync(lesson.Id, duration: 0);
        await _resources.SaveVideoProgressAsync("u1", video, 10, 60, new[] { 0, 1 });
        Assert.Equal(60, (await _resources.GetAsync(video.Id))!.Video!.DurationSeconds);
        // Later reports cannot change it.
        var reloaded = (await _resources.GetAsync(video.Id))!;
        await _resources.SaveVideoProgressAsync("u2", reloaded, 10, 9999, new[] { 0 });
        Assert.Equal(60, (await _resources.GetAsync(video.Id))!.Video!.DurationSeconds);
    }

    [MongoFact]
    public async Task Checkpoint_answers_are_practice_and_do_not_create_quiz_attempts()
    {
        var lesson = (await _catalog.GetAllAsync())[0];
        var video = await NewVideoAsync(lesson.Id);
        video.Video!.Checkpoints = VideoText.ParseCheckpoints("00:30 2", 100, lesson.Questions).Items;
        await _resources.SaveAsync(video);

        var correctOption = lesson.Questions[1].CorrectOption;
        var wrong = await _resources.AnswerCheckpointAsync("u1", video, lesson, 1, (correctOption + 1) % lesson.Questions[1].Options.Count);
        Assert.False(wrong!.Correct);
        Assert.Equal(correctOption, wrong.CorrectOption);
        var right = await _resources.AnswerCheckpointAsync("u1", video, lesson, 1, correctOption);
        Assert.True(right!.Correct);
        Assert.Null(await _resources.AnswerCheckpointAsync("u1", video, lesson, 0, 0)); // not a checkpoint of this video

        var progress = await _resources.GetProgressAsync("u1", video.Id);
        Assert.Single(progress!.Checkpoints); // the newest answer replaces the old one
        Assert.True(progress.Checkpoints[0].Correct);
        Assert.Equal(0, await _db.TaskAttempts.CountDocumentsAsync(FilterDefinition<TaskAttempt>.Empty));
    }

    [MongoFact]
    public async Task Moments_live_in_the_lesson_bookmark_and_are_capped()
    {
        var lesson = (await _catalog.GetAllAsync())[0];
        var video = await NewVideoAsync(lesson.Id);
        var first = await _resources.AddMomentAsync("u1", lesson.Id, video.Id, 12.34, new string('x', 900));
        Assert.Equal(500, first.Note.Length);
        Assert.Equal(12.3, first.Seconds);

        var bookmark = await _db.LearningBookmarks.Find(x => x.UserId == "u1" && x.LessonId == lesson.Id).SingleAsync();
        Assert.Single(bookmark.Moments);
        Assert.Equal("", bookmark.Notes);

        for (var i = 0; i < LearningBookmark.MaxMoments + 5; i++)
            await _resources.AddMomentAsync("u1", lesson.Id, video.Id, i, "m" + i);
        var moments = await _resources.GetMomentsAsync("u1", lesson.Id, video.Id);
        Assert.Equal(LearningBookmark.MaxMoments, moments.Count);
        Assert.DoesNotContain(moments, m => m.Id == first.Id); // the oldest ones were dropped

        await _resources.DeleteMomentAsync("u2", moments[0].Id); // another user cannot delete it
        Assert.Equal(LearningBookmark.MaxMoments, (await _resources.GetMomentsAsync("u1", lesson.Id, video.Id)).Count);
        await _resources.DeleteMomentAsync("u1", moments[0].Id);
        Assert.Equal(LearningBookmark.MaxMoments - 1, (await _resources.GetMomentsAsync("u1", lesson.Id, video.Id)).Count);
        Assert.Equal(1, await _db.LearningBookmarks.CountDocumentsAsync(FilterDefinition<LearningBookmark>.Empty));
    }

    [MongoFact]
    public async Task Resources_with_learner_activity_cannot_be_deleted_and_files_are_removed_otherwise()
    {
        var lesson = (await _catalog.GetAllAsync())[0];
        var key = await _store.SaveAsync(new MemoryStream(Encoding.ASCII.GetBytes("%PDF-1.7")), "documents", ".pdf");
        var document = new LearningResource { LessonId = lesson.Id, Title = "Doc", IsPublished = true, File = new StoredFile { Key = key, Extension = ".pdf" } };
        await _resources.CreateAsync(document);

        await _resources.RecordOpenAsync("u1", document);
        await _resources.RecordOpenAsync("u1", document);
        Assert.Equal(2, (await _resources.GetAsync(document.Id))!.DownloadCount);
        Assert.Equal(2, (await _resources.GetProgressAsync("u1", document.Id))!.OpenCount);
        Assert.NotNull(await _resources.DeleteAsync(document));
        Assert.True(_store.Exists(key));

        var unused = new LearningResource { LessonId = lesson.Id, Title = "Unused", File = new StoredFile { Key = await _store.SaveAsync(new MemoryStream(new byte[] { 1 }), "documents", ".pdf") } };
        await _resources.CreateAsync(unused);
        Assert.Null(await _resources.DeleteAsync(unused));
        Assert.False(_store.Exists(unused.File!.Key));
        Assert.Null(await _resources.GetAsync(unused.Id, includeUnpublished: true));

        var orphan = await _store.SaveAsync(new MemoryStream(new byte[] { 1 }), "documents", ".pdf");
        Assert.Contains(orphan, (await _resources.CheckStorageAsync()).OrphanUploads);
        Assert.Equal(1, await _resources.DeleteOrphanUploadsAsync());
        Assert.True(_store.Exists(key));
    }

    [MongoFact]
    public async Task Media_folder_is_registered_once_and_manifest_changes_are_applied()
    {
        var media = Path.Combine(_root, "media");
        Directory.CreateDirectory(Path.Combine(media, "videos"));
        Directory.CreateDirectory(Path.Combine(media, "documents"));
        var mp4 = new byte[] { 0, 0, 0, 0x10, (byte)'f', (byte)'t', (byte)'y', (byte)'p', (byte)'i', (byte)'s', (byte)'o', (byte)'m', 0, 0, 0, 0 };
        File.WriteAllBytes(Path.Combine(media, "videos", "demo.mp4"), mp4);
        File.WriteAllBytes(Path.Combine(media, "videos", "extra-clip.mp4"), mp4);
        File.WriteAllText(Path.Combine(media, "documents", "notes.md"), "# Notes");
        File.WriteAllText(Path.Combine(media, "documents", "fake.pdf"), "not a pdf");
        void WriteManifest(string title) => File.WriteAllText(Path.Combine(media, "media.json"),
            "{ \"resources\": [ { \"file\": \"videos/demo.mp4\", \"lesson\": \"Keyboard Navigation\", \"title\": \"" + title + "\", \"publish\": true, " +
            "\"narrationDescribesVisuals\": true, \"durationSeconds\": 120, \"chapters\": [\"00:00 Start\", \"01:00 Middle\"], \"checkpoints\": [\"00:30 1\"] } ] }");
        WriteManifest("Demo");
        var options = new StorageOptions();

        await MediaLibrarySeeder.SyncAsync(_db, _store, _catalog, options, NullLogger.Instance);
        var all = await _resources.GetAllAsync();
        Assert.Equal(3, all.Count); // demo, extra-clip, notes.md (fake.pdf fails the content check)
        var demo = all.Single(r => r.File!.Key == "media/videos/demo.mp4");
        Assert.False(demo.IsPublished); // no captions yet, so publishing is blocked
        Assert.Equal(2, demo.Video!.Chapters.Count);
        Assert.Single(demo.Video.Checkpoints);
        Assert.Equal("Keyboard Navigation", (await _catalog.GetAsync(demo.LessonId!.Value))!.Title);
        Assert.All(all.Where(r => r.Id != demo.Id), r => { Assert.False(r.IsPublished); Assert.Null(r.LessonId); });

        // Captions pushed later: the blocked publish is retried at the next start.
        File.WriteAllText(Path.Combine(media, "videos", "demo.vi.vtt"), "WEBVTT\n\n00:00.000 --> 00:02.000\nXin chào");
        await MediaLibrarySeeder.SyncAsync(_db, _store, _catalog, options, NullLogger.Instance);
        demo = (await _resources.GetAsync(demo.Id, includeUnpublished: true))!;
        Assert.True(demo.IsPublished);
        Assert.Equal("vi", demo.Video!.Captions.Single().Language);
        Assert.Equal(3, (await _resources.GetAllAsync()).Count);

        // Admin unpublishes; an unchanged manifest does not override that, a changed one is applied.
        demo.IsPublished = false;
        await _resources.SaveAsync(demo);
        await MediaLibrarySeeder.SyncAsync(_db, _store, _catalog, options, NullLogger.Instance);
        Assert.False((await _resources.GetAsync(demo.Id, includeUnpublished: true))!.IsPublished);
        WriteManifest("Demo v2");
        await MediaLibrarySeeder.SyncAsync(_db, _store, _catalog, options, NullLogger.Instance);
        demo = (await _resources.GetAsync(demo.Id, includeUnpublished: true))!;
        Assert.Equal("Demo v2", demo.Title);
        Assert.True(demo.IsPublished);

        // Repository files are never deleted through the app.
        Assert.NotNull(await _resources.DeleteAsync(demo));
    }

    [MongoFact]
    public async Task Recent_resources_hide_unpublished_ones_and_feed_continue_watching()
    {
        var lessons = await _catalog.GetAllAsync();
        var video = await NewVideoAsync(lessons[0].Id);
        var hidden = await NewVideoAsync(lessons[1].Id);
        await _resources.SaveVideoProgressAsync("u1", video, 40, 100, Enumerable.Range(0, 8));
        await _resources.SaveVideoProgressAsync("u1", hidden, 40, 100, Enumerable.Range(0, 8));
        hidden.IsPublished = false;
        await _resources.SaveAsync(hidden);

        var recent = await _resources.GetRecentAsync("u1");
        Assert.Equal(new[] { video.Id }, recent.Select(r => r.Resource.Id));
        var next = ResourceService.ChooseContinueWatching(recent);
        Assert.Equal(40, next!.ResumeAt);
        Assert.Equal(40, next.PercentWatched);
    }
}
