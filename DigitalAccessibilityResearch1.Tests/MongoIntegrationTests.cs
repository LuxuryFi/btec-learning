using DigitalAccessibilityResearch1.Data;
using DigitalAccessibilityResearch1.Data.Seeding;
using DigitalAccessibilityResearch1.Models;
using DigitalAccessibilityResearch1.Services;
using DigitalAccessibilityResearch1.Services.Ai;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace DigitalAccessibilityResearch1.Tests;

/// <summary>
/// Runs only when ACCESSLEARN_TEST_MONGODB holds a MongoDB connection string
/// (for example a separate Atlas user, or a local mongod). Otherwise the tests are reported as skipped.
/// </summary>
public sealed class MongoFactAttribute : FactAttribute
{
    public const string EnvironmentVariable = "ACCESSLEARN_TEST_MONGODB";

    public MongoFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(EnvironmentVariable)))
            Skip = $"Set {EnvironmentVariable} to run MongoDB integration tests.";
    }
}

/// <summary>Each test class instance uses its own throw-away database, dropped afterwards.</summary>
public sealed class MongoIntegrationTests : IAsyncLifetime
{
    private readonly string _databaseName = "accesslearn_test_" + Guid.NewGuid().ToString("N")[..12];
    private MongoClient? _client;
    private MongoDbContext _db = null!;
    private LearningCatalog _catalog = null!;

    public async Task InitializeAsync()
    {
        var connectionString = Environment.GetEnvironmentVariable(MongoFactAttribute.EnvironmentVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        MongoDbContext.RegisterConventions();
        _client = new MongoClient(connectionString);
        _db = new MongoDbContext(_client, Options.Create(new MongoDbSettings
        {
            ConnectionString = connectionString,
            DatabaseName = _databaseName
        }));
        _catalog = new LearningCatalog(_db);
        await _db.EnsureIndexesAsync();
    }

    public async Task DisposeAsync()
    {
        // Only ever cleans the uniquely named database created by this test run.
        // Dropping its collections (allowed for a readWrite user) makes MongoDB remove the empty database.
        if (_client == null || !_databaseName.StartsWith("accesslearn_test_", StringComparison.Ordinal)) return;
        var database = _client.GetDatabase(_databaseName);
        foreach (var name in await (await database.ListCollectionNamesAsync()).ToListAsync())
            await database.DropCollectionAsync(name);
    }

    [MongoFact]
    public async Task Ids_are_sequential_and_ranges_do_not_overlap()
    {
        Assert.Equal(1, await _db.NextIdAsync("Things"));
        Assert.Equal(2, await _db.NextIdAsync("Things"));
        Assert.Equal(3, await _db.ReserveIdsAsync("Things", 5));
        Assert.Equal(8, await _db.NextIdAsync("Things"));
        Assert.Equal(1, await _db.NextIdAsync("OtherThings"));
    }

    [MongoFact]
    public async Task Lessons_are_seeded_once_and_deleted_lessons_stay_deleted()
    {
        var expected = ContentSeeder.LoadSeedLessons().Count;

        Assert.Equal(expected, await ContentSeeder.SeedLessonsAsync(_db, _catalog, NullLogger.Instance));
        Assert.Equal(0, await ContentSeeder.SeedLessonsAsync(_db, _catalog, NullLogger.Instance));

        var all = await _catalog.GetAllAsync();
        Assert.Equal(expected, all.Count);
        Assert.Equal(Enumerable.Range(1, expected), all.Select(l => l.Id));

        await _catalog.DeleteAsync(all[0].Id);
        Assert.Equal(0, await ContentSeeder.SeedLessonsAsync(_db, _catalog, NullLogger.Instance));
        Assert.Equal(expected - 1, (await _catalog.GetAllAsync()).Count);
    }

    [MongoFact]
    public async Task Seed_upgrade_adds_structure_only_to_lessons_without_it()
    {
        await ContentSeeder.SeedLessonsAsync(_db, _catalog, NullLogger.Instance);
        var rows = await _catalog.GetRowsAsync();

        // Simulate a database seeded before version 2: no structure, history at version 1.
        var keyboardRow = rows.Single(r => r.Title == "Keyboard Navigation");
        var keyboard = LearningCatalog.ToLesson(keyboardRow);
        var questionsBefore = keyboard.Questions.Select(q => q.Text).ToList();
        keyboard.Sections = new(); keyboard.KeyTerms = new(); keyboard.SelfCheck = new(); keyboard.References = new(); keyboard.Summary = "";
        await _catalog.SaveAsync(keyboardRow, keyboard);

        // An Admin already wrote their own summary for the images lesson: it must be left alone.
        var imagesRow = rows.Single(r => r.Title == "Text Alternatives for Images");
        var images = LearningCatalog.ToLesson(imagesRow);
        images.Sections = new(); images.KeyTerms = new(); images.SelfCheck = new(); images.References = new(); images.Summary = "Admin summary";
        await _catalog.SaveAsync(imagesRow, images);

        foreach (var title in new[] { "Keyboard Navigation", "Text Alternatives for Images" })
        {
            var key = ContentSeeder.SeedKey(new Lesson { Title = title });
            await _db.SeedHistory.ReplaceOneAsync(x => x.Id == key, new MongoDbContext.SeedRecord { Id = key, Version = 1 });
        }

        Assert.Equal(1, await ContentSeeder.SeedLessonsAsync(_db, _catalog, NullLogger.Instance));

        var upgraded = (await _catalog.GetAllAsync()).Single(l => l.Title == "Keyboard Navigation");
        Assert.NotEmpty(upgraded.Sections);
        Assert.Contains(upgraded.Sections, s => s.CodeExamples.Count > 0);
        Assert.Equal(questionsBefore, upgraded.Questions.Select(q => q.Text));

        var untouched = (await _catalog.GetAllAsync()).Single(l => l.Title == "Text Alternatives for Images");
        Assert.Equal("Admin summary", untouched.Summary);
        Assert.Empty(untouched.Sections);

        Assert.Equal(0, await ContentSeeder.SeedLessonsAsync(_db, _catalog, NullLogger.Instance));
    }

    [MongoFact]
    public async Task Lesson_round_trips_with_questions_and_feedback()
    {
        await ContentSeeder.SeedLessonsAsync(_db, _catalog, NullLogger.Instance);
        var source = ContentSeeder.LoadSeedLessons().Single(l => l.Title == "Text Alternatives for Images");

        var stored = (await _catalog.GetAllAsync()).Single(l => l.Title == source.Title);

        Assert.Equal(source.Questions.Count, stored.Questions.Count);
        Assert.Equal(source.Questions[1].CorrectOption, stored.Questions[1].CorrectOption);
        Assert.Equal(source.Questions[1].OptionExplanations, stored.Questions[1].OptionExplanations);
        Assert.Equal(source.LearningObjectives, stored.LearningObjectives);
    }

    [MongoFact]
    public async Task Unpublished_lessons_are_hidden_from_learners()
    {
        var id = await _catalog.CreateAsync(new Lesson
        {
            Title = "Draft lesson",
            Questions = new() { new QuizQuestion { Text = "q", Options = new() { "a", "b", "c", "d" }, Explanation = "e" } }
        }, isPublished: false);

        Assert.Null(await _catalog.GetAsync(id));
        Assert.NotNull(await _catalog.GetAsync(id, includeUnpublished: true));
    }

    [MongoFact]
    public async Task Streak_date_survives_the_round_trip_without_time_zone_shift()
    {
        var service = new LoginStreakService(_db);

        await service.MarkActivityAsync("user-1");
        await service.MarkActivityAsync("user-1"); // same day: counted once

        var row = await _db.LoginStreaks.Find(x => x.UserId == "user-1").SingleAsync();
        Assert.Equal(LoginStreakService.VietnamToday(), row.LastLoginDate.Date);
        Assert.Equal(1, row.CurrentStreak);

        var summary = await service.GetSummaryAsync("user-1");
        Assert.Equal(1, summary.CurrentDays);
    }

    [MongoFact]
    public async Task Attempts_can_only_be_read_by_their_owner()
    {
        await _db.TaskAttempts.InsertOneAsync(new TaskAttempt { Id = 42, LessonId = 1, TaskName = "t", SelectedAnswer = "[0]", TotalQuestions = 1, UserId = "owner" });
        var progress = new LearningProgressService(_db);

        Assert.NotNull(await progress.GetAttemptForUserAsync("owner", 42));
        Assert.Null(await progress.GetAttemptForUserAsync("someone-else", 42));
    }

    [MongoFact]
    public async Task Ai_cache_round_trips_the_explanation_record()
    {
        var cache = new DigitalAccessibilityResearch1.Services.Ai.MongoAiResponseCache(_db);
        await cache.SetAsync(new DigitalAccessibilityResearch1.Services.Ai.AiResponseCacheEntry { Id = "k1", Feature = "f", PayloadJson = "{\"a\":1}" }, CancellationToken.None);

        var stored = await cache.GetAsync("k1", CancellationToken.None);

        Assert.Equal("{\"a\":1}", stored!.PayloadJson);
        Assert.Null(await cache.GetAsync("missing", CancellationToken.None));
    }

    [MongoFact]
    public async Task Ai_usage_counts_only_provider_calls_for_that_user_since_the_given_time()
    {
        var usage = new DigitalAccessibilityResearch1.Services.Ai.MongoAiUsageLog(_db);
        var now = DateTime.UtcNow;
        foreach (var (user, outcome, at) in new[]
                 {
                     ("u", "Success", now), ("u", "InvalidResponse", now), ("u", "CacheHit", now),
                     ("u", "Success", now.AddDays(-2)), ("other", "Success", now)
                 })
            await usage.RecordAsync(new DigitalAccessibilityResearch1.Services.Ai.AiUsageLogEntry { UserId = user, Outcome = outcome, CreatedAtUtc = at }, CancellationToken.None);

        Assert.Equal(2, await usage.CountProviderCallsSinceAsync("u", now.Date, CancellationToken.None));
    }

    [MongoFact]
    public async Task Ai_question_drafts_are_stored_pending_and_can_be_reviewed_only_once()
    {
        await ContentSeeder.SeedLessonsAsync(_db, _catalog, NullLogger.Instance);
        var lesson = (await _catalog.GetAllAsync()).Single(l => l.Title == "Keyboard Navigation");
        var client = new FakeAiClient
        {
            Respond = () => new(System.Text.Json.JsonSerializer.Serialize(new
            {
                questions = new[]
                {
                    new { text = "A custom Next control is a div. What is the simplest fix?", options = new[] { "Use a native button", "Add a red border", "Remove the control", "Use a span" }, correctOption = 0, explanation = "Buttons are focusable and work with Enter and Space.", optionFeedback = new[] { "Correct.", "Colour does not add keyboard support.", "Users still need it.", "A span is not focusable." } },
                    new { text = "Which key moves focus forward?", options = new[] { "Tab", "Caps Lock", "Print Screen", "Pause" }, correctOption = 0, explanation = "Duplicate of an existing question.", optionFeedback = new[] { "a", "b", "c", "d" } }
                }
            }), "m", 10, 10, 10)
        };
        var service = new QuestionDraftService(
            new AiFeatureRunner(client, new MemoryAiCache(), new MemoryAiUsage(), AiTestData.Options(), NullLogger<AiFeatureRunner>.Instance), _db);

        var result = await service.GenerateAsync("admin", lesson, 3, CancellationToken.None);

        Assert.Single(result.Drafts);
        Assert.Equal(1, result.Rejected); // the duplicate of an existing question
        var pending = await service.GetPendingAsync(lesson.Id);
        var draft = Assert.Single(pending);
        Assert.Equal("Use a native button", draft.Question.Options[draft.Question.CorrectOption]);
        Assert.Equal(lesson.Questions.Count, (await _catalog.GetAsync(lesson.Id))!.Questions.Count); // nothing published

        Assert.True(await service.MarkAsync(lesson.Id, draft.Id, QuestionDraftStatus.Accepted, "admin"));
        Assert.False(await service.MarkAsync(lesson.Id, draft.Id, QuestionDraftStatus.Rejected, "admin"));
        Assert.Empty(await service.GetPendingAsync(lesson.Id));
    }

    [MongoFact]
    public async Task Scans_are_saved_with_history_summaries_and_previous_lookup()
    {
        var service = new AccessibilityScanService(_db, _catalog);
        var allowed = new HashSet<string> { "/" };
        AccessibilityScan Build(int violations) => AccessibilityScanService.BuildScan(new ScanSubmission
        {
            Pages = { new PageSubmission { Url = "/", Violations = Enumerable.Range(0, violations).Select(i => new AxeRuleResult { Id = "rule-" + i, Impact = "serious" }).ToList() } }
        }, "admin", allowed, DateTime.UtcNow);

        var first = await service.SaveAsync(Build(3));
        var second = await service.SaveAsync(Build(1));

        var history = await service.GetHistoryAsync();
        Assert.Equal(new[] { second, first }, history.Select(s => s.Id));
        Assert.Equal(1, history[0].ViolationCount);
        Assert.Empty(history[0].Findings); // findings are not loaded for the list
        Assert.Equal(first, (await service.GetPreviousAsync(second))!.Id);
        Assert.Equal(3, (await service.GetAsync(first))!.Findings.Count);
    }

    [MongoFact]
    public async Task Reading_position_is_saved_and_kept_across_visits()
    {
        await ContentSeeder.SeedLessonsAsync(_db, _catalog, NullLogger.Instance);
        var lesson = (await _catalog.GetAllAsync()).First();
        var path = new LearningPathService(_db, _catalog, new LearningProgressService(_db));

        await path.RecordVisitAsync("u1", lesson.Id);
        Assert.True(await path.SaveAnchorAsync("u1", lesson.Id, "lesson-section-1", "Who relies on the keyboard"));
        Assert.False(await path.SaveAnchorAsync("u1", lesson.Id, "javascript:alert(1)", "x"));
        await path.RecordVisitAsync("u1", lesson.Id); // a later visit keeps the position

        var resume = await path.GetResumeAsync("u1", lesson.Id);
        Assert.Equal("lesson-section-1", resume!.Anchor);
        Assert.Single(await path.GetResumesAsync("u1"));

        var next = await path.GetContinueAsync("u1");
        Assert.Equal(lesson.Id, next!.Lesson.Id);
        Assert.Null(await path.GetContinueAsync("someone-else"));
    }

    [MongoFact]
    public async Task Weekly_plan_stays_the_same_during_the_week()
    {
        await ContentSeeder.SeedLessonsAsync(_db, _catalog, NullLogger.Instance);
        var path = new LearningPathService(_db, _catalog, new LearningProgressService(_db));

        var first = await path.BuildAsync("u2");
        Assert.Equal(LearningPathService.WeeklyTarget, first.WeeklyGoals.Count);
        Assert.All(first.WeeklyGoals, g => Assert.Equal(PlanItemStatus.NotStarted, g.Status));

        // Passing the first planned lesson marks it done instead of replacing it.
        var planned = first.WeeklyGoals[0].Lesson;
        await _db.TaskAttempts.InsertOneAsync(new TaskAttempt
        {
            Id = 900, LessonId = planned.Id, TaskName = planned.Title, SelectedAnswer = "[]",
            TotalQuestions = 10, CorrectCount = 9, Score = 90, UserId = "u2", CompletedAtUtc = DateTime.UtcNow
        });

        var second = await path.BuildAsync("u2");
        Assert.Equal(first.WeeklyGoals.Select(g => g.Lesson.Id), second.WeeklyGoals.Select(g => g.Lesson.Id));
        Assert.Equal(PlanItemStatus.Done, second.WeeklyGoals[0].Status);
        Assert.Equal(1, second.WeeklyDone);
        Assert.Equal(1, second.PassedLessons);
    }

    [MongoFact]
    public async Task Bookmark_index_prevents_duplicates_per_user_and_lesson()
    {
        await _db.LearningBookmarks.InsertOneAsync(new LearningBookmark { Id = 1, UserId = "u", LessonId = 1 });

        var ex = await Assert.ThrowsAsync<MongoWriteException>(() =>
            _db.LearningBookmarks.InsertOneAsync(new LearningBookmark { Id = 2, UserId = "u", LessonId = 1 }));
        Assert.True(MongoDbContext.IsDuplicateKey(ex));
    }
}
