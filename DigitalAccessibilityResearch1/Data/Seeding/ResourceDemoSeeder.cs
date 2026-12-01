using DigitalAccessibilityResearch1.Models;
using DigitalAccessibilityResearch1.Services.Resources;
using Microsoft.AspNetCore.Identity;
using MongoDB.Driver;

namespace DigitalAccessibilityResearch1.Data.Seeding;

/// <summary>
/// Development only: gives the demo learners (@demo.accesslearn.example) document opens, video progress
/// and a few saved moments, so Continue watching and the resource analytics have data to show.
/// Each resource is seeded once (SeedHistory "demo-activity:resource:{id}"), so resources added
/// later get demo activity at the next start, and real learners are never touched.
/// </summary>
public static class ResourceDemoSeeder
{
    private static readonly string[] MomentNotes =
    {
        "Good example to reuse in our project.",
        "Check this again before the quiz.",
        "Key definition.",
        "Compare with the lesson checklist.",
        "Show this part to the team."
    };

    public static async Task SeedAsync(MongoDbContext db, UserManager<ApplicationUser> users, IConfiguration configuration, int completionPercent, ILogger logger)
    {
        var options = configuration.GetSection(DemoSeedOptions.SectionName).Get<DemoSeedOptions>() ?? new();
        if (!options.Enabled) return;

        var suffix = "@" + DemoSeedOptions.EmailDomain;
        var learners = users.Users.ToList()
            .Where(u => u.Email != null && u.Email.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            .OrderBy(u => u.Email, StringComparer.Ordinal).ToList();
        if (learners.Count == 0) return;

        var resources = await db.LearningResources.Find(x => x.IsPublished && x.LessonId != null).ToListAsync();
        var done = (await db.SeedHistory.Find(x => x.Id.StartsWith("demo-activity:resource:")).ToListAsync()).Select(x => x.Id).ToHashSet();
        var attempts = await db.TaskAttempts.Find(x => x.UserId != null).ToListAsync();
        var seeded = 0;

        foreach (var resource in resources)
        {
            var historyId = $"demo-activity:resource:{resource.Id}";
            if (done.Contains(historyId)) continue;
            var duration = resource.Video?.DurationSeconds ?? 0;
            if (resource.IsVideo && duration <= 0) continue; // wait until the duration is known

            var rows = new List<ResourceProgress>();
            var moments = new List<(string UserId, VideoMoment Moment)>();
            for (var i = 0; i < learners.Count; i++)
            {
                var userId = learners[i].Id.ToString();
                var rng = new Random(resource.Id * 1000 + i);
                var studiedLesson = attempts.Any(a => a.UserId == userId && a.LessonId == resource.LessonId);
                if (rng.NextDouble() > (studiedLesson ? 0.75 : 0.15)) continue;

                var last = DateTime.UtcNow.AddDays(-rng.Next(0, 21)).AddMinutes(-rng.Next(0, 600));
                var row = new ResourceProgress
                {
                    UserId = userId,
                    ResourceId = resource.Id,
                    LessonId = resource.LessonId,
                    Kind = resource.Kind,
                    FirstOpenedUtc = last.AddDays(-rng.Next(0, 10)),
                    LastOpenedUtc = last,
                    OpenCount = rng.Next(1, 5)
                };

                if (resource.IsVideo)
                {
                    var buckets = VideoProgressRules.BucketCount(duration);
                    var roll = rng.NextDouble();
                    // About half finish, a third stop part-way, the rest only open the page.
                    var reached = roll < 0.5 ? buckets : roll < 0.85 ? (int)(buckets * (0.1 + rng.NextDouble() * 0.7)) : 0;
                    row.WatchedBuckets = Enumerable.Range(0, reached).ToList();
                    row.DurationSeconds = duration;
                    row.PositionSeconds = reached >= buckets ? duration : reached * VideoProgressRules.BucketSeconds;
                    if (VideoProgressRules.IsComplete(row.WatchedBuckets, duration, completionPercent))
                        row.CompletedUtc = last;
                    if (reached > 4 && rng.NextDouble() < 0.3)
                        moments.Add((userId, new VideoMoment
                        {
                            Id = Guid.NewGuid().ToString("N")[..12],
                            ResourceId = resource.Id,
                            Seconds = rng.Next(1, reached) * VideoProgressRules.BucketSeconds,
                            Note = MomentNotes[rng.Next(MomentNotes.Length)],
                            CreatedAtUtc = last
                        }));
                }
                rows.Add(row);
            }

            if (rows.Count > 0)
            {
                // Skip learners who already have real activity with this resource.
                var existing = (await db.ResourceProgress.Find(x => x.ResourceId == resource.Id).ToListAsync()).Select(x => x.UserId).ToHashSet();
                rows = rows.Where(r => !existing.Contains(r.UserId)).ToList();
            }
            if (rows.Count > 0)
            {
                var firstId = await db.ReserveIdsAsync("ResourceProgress", rows.Count);
                for (var k = 0; k < rows.Count; k++) rows[k].Id = firstId + k;
                await db.ResourceProgress.InsertManyAsync(rows);
                if (!resource.IsVideo)
                    await db.LearningResources.UpdateOneAsync(x => x.Id == resource.Id,
                        Builders<LearningResource>.Update.Inc(x => x.DownloadCount, rows.Sum(r => (long)r.OpenCount)));
            }

            foreach (var (userId, moment) in moments)
            {
                var update = Builders<LearningBookmark>.Update.Push(x => x.Moments, moment);
                var result = await db.LearningBookmarks.UpdateOneAsync(x => x.UserId == userId && x.LessonId == resource.LessonId, update);
                if (result.MatchedCount == 0)
                    await db.LearningBookmarks.InsertOneAsync(new LearningBookmark
                    {
                        Id = await db.NextIdAsync("LearningBookmarks"),
                        UserId = userId,
                        LessonId = resource.LessonId!.Value,
                        Moments = new() { moment },
                        UpdatedAtUtc = moment.CreatedAtUtc
                    });
            }

            await db.SeedHistory.InsertOneAsync(new MongoDbContext.SeedRecord { Id = historyId, Version = 1 });
            seeded++;
        }

        if (seeded > 0)
            logger.LogInformation("Demo resource activity added for {Count} resource(s).", seeded);
    }
}
