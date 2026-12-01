using DigitalAccessibilityResearch1.Models;
using DigitalAccessibilityResearch1.Services.Ai;
using Microsoft.Extensions.Options;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Driver;

namespace DigitalAccessibilityResearch1.Data;

/// <summary>
/// Single access point for the application's MongoDB collections.
/// Identity users and roles are stored by AspNetCore.Identity.Mongo in the
/// "Users" and "Roles" collections of the same database.
/// </summary>
public sealed class MongoDbContext
{
    public const string UsersCollectionName = "Users";
    public const string RolesCollectionName = "Roles";

    private static int _conventionsRegistered;

    public MongoDbContext(IMongoClient client, IOptions<MongoDbSettings> options)
    {
        Database = client.GetDatabase(options.Value.DatabaseName);
    }

    public IMongoDatabase Database { get; }

    public IMongoCollection<LearningContentEntity> LearningContents =>
        Database.GetCollection<LearningContentEntity>("LearningContents");

    public IMongoCollection<TaskAttempt> TaskAttempts =>
        Database.GetCollection<TaskAttempt>("TaskAttempts");

    public IMongoCollection<LearningBookmark> LearningBookmarks =>
        Database.GetCollection<LearningBookmark>("LearningBookmarks");

    public IMongoCollection<LoginStreak> LoginStreaks =>
        Database.GetCollection<LoginStreak>("LoginStreaks");

    public IMongoCollection<SurveyResponse> SurveyResponses =>
        Database.GetCollection<SurveyResponse>("SurveyResponses");

    public IMongoCollection<LearningResume> LearningResumes =>
        Database.GetCollection<LearningResume>("LearningResumes");

    public IMongoCollection<WeeklyPlan> WeeklyPlans =>
        Database.GetCollection<WeeklyPlan>("WeeklyPlans");

    public IMongoCollection<AccessibilityScan> AccessibilityScans =>
        Database.GetCollection<AccessibilityScan>("AccessibilityScans");

    public IMongoCollection<QuestionDraft> QuestionDrafts =>
        Database.GetCollection<QuestionDraft>("QuestionDrafts");

    public IMongoCollection<AiResponseCacheEntry> AiResponseCache =>
        Database.GetCollection<AiResponseCacheEntry>("AiResponseCache");

    public IMongoCollection<AiUsageLogEntry> AiUsageLogs =>
        Database.GetCollection<AiUsageLogEntry>("AiUsageLogs");

    public IMongoCollection<LearningResource> LearningResources =>
        Database.GetCollection<LearningResource>("LearningResources");

    public IMongoCollection<ResourceProgress> ResourceProgress =>
        Database.GetCollection<ResourceProgress>("ResourceProgress");

    private IMongoCollection<IdCounter> Counters =>
        Database.GetCollection<IdCounter>("Counters");

    /// <summary>
    /// Must run before any collection is used so the conventions apply to every class map.
    /// Ignoring unknown fields lets older app versions read documents written by newer ones.
    /// </summary>
    public static void RegisterConventions()
    {
        if (Interlocked.Exchange(ref _conventionsRegistered, 1) == 1) return;
        ConventionRegistry.Register(
            "AccessLearnConventions",
            new ConventionPack { new IgnoreExtraElementsConvention(true) },
            type => type.Namespace?.StartsWith("DigitalAccessibilityResearch1", StringComparison.Ordinal) == true);
    }

    /// <summary>
    /// MongoDB has no auto-increment. Lessons, attempts and other records keep the
    /// integer ids used in URLs and references, so ids come from an atomic counter.
    /// </summary>
    public Task<int> NextIdAsync(string sequenceName, CancellationToken cancellationToken = default) =>
        ReserveIdsAsync(sequenceName, 1, cancellationToken);

    /// <summary>Atomically reserves <paramref name="count"/> consecutive ids and returns the first one.</summary>
    public async Task<int> ReserveIdsAsync(string sequenceName, int count, CancellationToken cancellationToken = default)
    {
        if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
        var counter = await Counters.FindOneAndUpdateAsync(
            Builders<IdCounter>.Filter.Eq(x => x.Id, sequenceName),
            Builders<IdCounter>.Update.Inc(x => x.Value, count),
            new FindOneAndUpdateOptions<IdCounter> { IsUpsert = true, ReturnDocument = ReturnDocument.After },
            cancellationToken);
        return counter.Value - count + 1;
    }

    /// <summary>Records which one-time seed items were applied, so deleted seed content is not recreated.</summary>
    public IMongoCollection<SeedRecord> SeedHistory =>
        Database.GetCollection<SeedRecord>("SeedHistory");

    public sealed class SeedRecord
    {
        [BsonId] public string Id { get; set; } = string.Empty;
        public DateTime AppliedAtUtc { get; set; } = DateTime.UtcNow;

        /// <summary>Seed content version applied (records created before versioning read as 0 = version 1).</summary>
        public int Version { get; set; }
    }

    public async Task EnsureIndexesAsync(CancellationToken cancellationToken = default)
    {
        await TaskAttempts.Indexes.CreateManyAsync(new[]
        {
            new CreateIndexModel<TaskAttempt>(Builders<TaskAttempt>.IndexKeys
                .Ascending(x => x.UserId).Descending(x => x.CompletedAtUtc)),
            new CreateIndexModel<TaskAttempt>(Builders<TaskAttempt>.IndexKeys.Ascending(x => x.LessonId))
        }, cancellationToken);

        await LearningBookmarks.Indexes.CreateOneAsync(new CreateIndexModel<LearningBookmark>(
            Builders<LearningBookmark>.IndexKeys.Ascending(x => x.UserId).Ascending(x => x.LessonId),
            new CreateIndexOptions { Unique = true }), cancellationToken: cancellationToken);

        await LoginStreaks.Indexes.CreateOneAsync(new CreateIndexModel<LoginStreak>(
            Builders<LoginStreak>.IndexKeys.Ascending(x => x.UserId),
            new CreateIndexOptions { Unique = true }), cancellationToken: cancellationToken);

        await LearningContents.Indexes.CreateOneAsync(new CreateIndexModel<LearningContentEntity>(
            Builders<LearningContentEntity>.IndexKeys.Ascending(x => x.IsPublished)), cancellationToken: cancellationToken);

        await SurveyResponses.Indexes.CreateOneAsync(new CreateIndexModel<SurveyResponse>(
            Builders<SurveyResponse>.IndexKeys.Ascending(x => x.UserId)), cancellationToken: cancellationToken);

        await LearningResumes.Indexes.CreateOneAsync(new CreateIndexModel<LearningResume>(
            Builders<LearningResume>.IndexKeys.Ascending(x => x.UserId).Ascending(x => x.LessonId),
            new CreateIndexOptions { Unique = true }), cancellationToken: cancellationToken);

        await WeeklyPlans.Indexes.CreateOneAsync(new CreateIndexModel<WeeklyPlan>(
            Builders<WeeklyPlan>.IndexKeys.Ascending(x => x.UserId).Ascending(x => x.WeekStart),
            new CreateIndexOptions { Unique = true }), cancellationToken: cancellationToken);

        await QuestionDrafts.Indexes.CreateOneAsync(new CreateIndexModel<QuestionDraft>(
            Builders<QuestionDraft>.IndexKeys.Ascending(x => x.LessonId).Ascending(x => x.Status)), cancellationToken: cancellationToken);

        await LearningResources.Indexes.CreateManyAsync(new[]
        {
            new CreateIndexModel<LearningResource>(Builders<LearningResource>.IndexKeys
                .Ascending(x => x.LessonId).Ascending(x => x.IsPublished).Ascending(x => x.Order)),
            new CreateIndexModel<LearningResource>(Builders<LearningResource>.IndexKeys
                .Ascending(x => x.Kind).Ascending(x => x.IsPublished)),
            new CreateIndexModel<LearningResource>(Builders<LearningResource>.IndexKeys.Ascending("File.Key"))
        }, cancellationToken);

        await ResourceProgress.Indexes.CreateManyAsync(new[]
        {
            new CreateIndexModel<ResourceProgress>(Builders<ResourceProgress>.IndexKeys
                .Ascending(x => x.UserId).Ascending(x => x.ResourceId), new CreateIndexOptions { Unique = true }),
            new CreateIndexModel<ResourceProgress>(Builders<ResourceProgress>.IndexKeys
                .Ascending(x => x.UserId).Descending(x => x.LastOpenedUtc)),
            new CreateIndexModel<ResourceProgress>(Builders<ResourceProgress>.IndexKeys.Ascending(x => x.ResourceId))
        }, cancellationToken);

        // Usage metadata is kept for 90 days, then MongoDB deletes it automatically.
        await AiUsageLogs.Indexes.CreateManyAsync(new[]
        {
            new CreateIndexModel<AiUsageLogEntry>(Builders<AiUsageLogEntry>.IndexKeys
                .Ascending(x => x.UserId).Ascending(x => x.CreatedAtUtc)),
            new CreateIndexModel<AiUsageLogEntry>(Builders<AiUsageLogEntry>.IndexKeys.Ascending(x => x.CreatedAtUtc),
                new CreateIndexOptions { ExpireAfter = TimeSpan.FromDays(90) })
        }, cancellationToken);

        // AspNetCore.Identity.Mongo (v9+) no longer creates these lookup indexes itself.
        var users = Database.GetCollection<ApplicationUser>(UsersCollectionName);
        await users.Indexes.CreateManyAsync(new[]
        {
            new CreateIndexModel<ApplicationUser>(Builders<ApplicationUser>.IndexKeys.Ascending(x => x.NormalizedUserName),
                new CreateIndexOptions { Unique = true, Sparse = true }),
            new CreateIndexModel<ApplicationUser>(Builders<ApplicationUser>.IndexKeys.Ascending(x => x.NormalizedEmail))
        }, cancellationToken);
    }

    public static bool IsDuplicateKey(MongoWriteException ex) =>
        ex.WriteError?.Category == ServerErrorCategory.DuplicateKey;

    private sealed class IdCounter
    {
        [BsonId] public string Id { get; set; } = string.Empty;
        public int Value { get; set; }
    }
}
