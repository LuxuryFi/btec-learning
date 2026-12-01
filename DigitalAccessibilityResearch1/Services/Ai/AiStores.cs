using DigitalAccessibilityResearch1.Data;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;

namespace DigitalAccessibilityResearch1.Services.Ai;

/// <summary>
/// Cached AI output, keyed by prompt version + model + a hash of the source content.
/// Only features whose prompts contain no learner data are cached, so entries are shared by all learners.
/// </summary>
public sealed class AiResponseCacheEntry
{
    [BsonId] public string Id { get; set; } = string.Empty;
    public string Feature { get; set; } = string.Empty;
    public string PromptVersion { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int LessonId { get; set; }

    /// <summary>The validated result, serialised as JSON.</summary>
    public string PayloadJson { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>Usage metadata only: never prompt or response text.</summary>
public sealed class AiUsageLogEntry
{
    public ObjectId Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Feature { get; set; } = string.Empty;
    public string Outcome { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public long LatencyMs { get; set; }
    public int? PromptTokens { get; set; }
    public int? CompletionTokens { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public static class AiOutcomes
{
    public const string Success = "Success";
    public const string CacheHit = "CacheHit";

    /// <summary>Outcomes that consumed a provider call and therefore count towards the daily limit.</summary>
    public static readonly string[] ProviderCalls = { Success, nameof(AiFailureKind.InvalidResponse) };
}

public interface IAiResponseCache
{
    Task<AiResponseCacheEntry?> GetAsync(string key, CancellationToken cancellationToken);
    Task SetAsync(AiResponseCacheEntry entry, CancellationToken cancellationToken);
}

public interface IAiUsageLog
{
    Task RecordAsync(AiUsageLogEntry entry, CancellationToken cancellationToken);
    Task<long> CountProviderCallsSinceAsync(string userId, DateTime sinceUtc, CancellationToken cancellationToken);
}

public sealed class MongoAiResponseCache : IAiResponseCache
{
    private readonly MongoDbContext _db;
    public MongoAiResponseCache(MongoDbContext db) => _db = db;

    public async Task<AiResponseCacheEntry?> GetAsync(string key, CancellationToken cancellationToken) =>
        await _db.AiResponseCache.Find(x => x.Id == key).FirstOrDefaultAsync(cancellationToken);

    public Task SetAsync(AiResponseCacheEntry entry, CancellationToken cancellationToken) =>
        _db.AiResponseCache.ReplaceOneAsync(x => x.Id == entry.Id, entry, new ReplaceOptions { IsUpsert = true }, cancellationToken);
}

public sealed class MongoAiUsageLog : IAiUsageLog
{
    private readonly MongoDbContext _db;
    public MongoAiUsageLog(MongoDbContext db) => _db = db;

    public Task RecordAsync(AiUsageLogEntry entry, CancellationToken cancellationToken) =>
        _db.AiUsageLogs.InsertOneAsync(entry, cancellationToken: cancellationToken);

    public Task<long> CountProviderCallsSinceAsync(string userId, DateTime sinceUtc, CancellationToken cancellationToken) =>
        _db.AiUsageLogs.CountDocumentsAsync(
            x => x.UserId == userId && x.CreatedAtUtc >= sinceUtc && AiOutcomes.ProviderCalls.Contains(x.Outcome),
            cancellationToken: cancellationToken);
}
