using DigitalAccessibilityResearch1.Data;
using DigitalAccessibilityResearch1.Models;
using Microsoft.Extensions.Caching.Memory;
using MongoDB.Driver;

namespace DigitalAccessibilityResearch1.Services;

public sealed class LoginStreakService
{
    private readonly MongoDbContext _db;
    private readonly IMemoryCache? _cache;

    // The cache lets repeated page views on the same day skip the database round trip.
    public LoginStreakService(MongoDbContext db, IMemoryCache? cache = null)
    {
        _db = db;
        _cache = cache;
    }

    // Use Vietnam time consistently for all users in this student project.
    public static readonly TimeZoneInfo VietnamZone = FindVietnamZone();

    private static TimeZoneInfo FindVietnamZone()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.FindSystemTimeZoneById("Asia/Bangkok"); }
    }

    public static DateTime VietnamToday() => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, VietnamZone).Date;

    // Called after successful registration/login AND on authenticated page visits.
    // Multiple visits in one day only count once.
    public async Task MarkActivityAsync(string? userId)
    {
        if (string.IsNullOrWhiteSpace(userId)) return;
        var today = VietnamToday();
        var cacheKey = $"streak-marked:{userId}:{today:yyyyMMdd}";
        if (_cache?.TryGetValue(cacheKey, out _) == true) return;

        await RecordActivityAsync(userId, today);
        _cache?.Set(cacheKey, true, TimeSpan.FromHours(25));
    }

    private async Task RecordActivityAsync(string userId, DateTime today)
    {
        var row = await _db.LoginStreaks.Find(x => x.UserId == userId).FirstOrDefaultAsync();
        if (row is null)
        {
            var start = StreakCalculator.Start(today);
            try
            {
                await _db.LoginStreaks.InsertOneAsync(new LoginStreak
                {
                    Id = await _db.NextIdAsync("LoginStreaks"),
                    UserId = userId,
                    LastLoginDate = start.LastActiveDate,
                    CurrentStreak = start.Current,
                    LongestStreak = start.Longest,
                    UpdatedAtUtc = DateTime.UtcNow
                });
            }
            catch (MongoWriteException ex) when (MongoDbContext.IsDuplicateKey(ex))
            {
                // A parallel request created the row first; today is already counted.
            }
            return;
        }

        var next = StreakCalculator.RecordActivity(
            new StreakCalculator.StreakState(row.LastLoginDate, row.CurrentStreak, row.LongestStreak), today);
        if (next is null) return;

        // Only apply if no parallel request already advanced the date.
        await _db.LoginStreaks.UpdateOneAsync(
            x => x.Id == row.Id && x.LastLoginDate == row.LastLoginDate,
            Builders<LoginStreak>.Update
                .Set(x => x.LastLoginDate, next.Value.LastActiveDate)
                .Set(x => x.CurrentStreak, next.Value.Current)
                .Set(x => x.LongestStreak, next.Value.Longest)
                .Set(x => x.UpdatedAtUtc, DateTime.UtcNow));
    }

    public async Task<StreakSummary> GetSummaryAsync(string? userId)
    {
        if (string.IsNullOrWhiteSpace(userId)) return new StreakSummary();
        var row = await _db.LoginStreaks.Find(x => x.UserId == userId).FirstOrDefaultAsync();
        if (row == null) return new StreakSummary();

        var state = new StreakCalculator.StreakState(row.LastLoginDate, row.CurrentStreak, row.LongestStreak);
        return new StreakSummary
        {
            CurrentDays = StreakCalculator.CurrentDays(state, VietnamToday()),
            LongestDays = row.LongestStreak
        };
    }
}
