using DigitalAccessibilityResearch1.Models;
using Microsoft.EntityFrameworkCore;

namespace DigitalAccessibilityResearch1.Services;

public sealed class LoginStreakService
{
    private readonly ApplicationDbContext _db;

    public LoginStreakService(ApplicationDbContext db) => _db = db;

    // Use Vietnam time consistently for all users in this student project.
    public static DateTime VietnamToday()
    {
        TimeZoneInfo zone;
        try { zone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time"); }
        catch (TimeZoneNotFoundException)
        {
            zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Bangkok");
        }
        return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone).Date;
    }

    // Called after successful registration/login AND on authenticated page visits.
    // Multiple visits in one day only count once.
    public async Task MarkActivityAsync(string? userId)
    {
        if (string.IsNullOrWhiteSpace(userId)) return;
        var today = VietnamToday();
        var row = await _db.LoginStreaks.FirstOrDefaultAsync(x => x.UserId == userId);
        if (row is null)
        {
            _db.LoginStreaks.Add(new LoginStreak
            {
                UserId = userId,
                LastLoginDate = today,
                CurrentStreak = 1,
                LongestStreak = 1,
                UpdatedAtUtc = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
            return;
        }

        var gap = (today - row.LastLoginDate.Date).Days;
        if (gap <= 0) return;
        row.CurrentStreak = gap == 1 ? row.CurrentStreak + 1 : 1;
        row.LongestStreak = Math.Max(row.LongestStreak, row.CurrentStreak);
        row.LastLoginDate = today;
        row.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task<StreakSummary> GetSummaryAsync(string? userId)
    {
        if (string.IsNullOrWhiteSpace(userId)) return new StreakSummary();
        var row = await _db.LoginStreaks.AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == userId);
        if (row == null) return new StreakSummary();

        var gap = (VietnamToday() - row.LastLoginDate.Date).Days;
        return new StreakSummary
        {
            // If missed more than one day, the active streak has expired.
            CurrentDays = gap is >= 0 and <= 1 ? row.CurrentStreak : 0,
            LongestDays = row.LongestStreak
        };
    }
}
