using System.Security.Claims;
using System.Text.Json;
using DigitalAccessibilityResearch1.Models;
using DigitalAccessibilityResearch1.Services;
using Microsoft.AspNetCore.Identity;
using MongoDB.Driver;

namespace DigitalAccessibilityResearch1.Data.Seeding;

public sealed class DemoSeedOptions
{
    public const string SectionName = "DemoSeed";

    /// <summary>Off by default. Turn on only for local demos / testing.</summary>
    public bool Enabled { get; set; }

    /// <summary>Shared password for the demo learner accounts (User Secrets only).</summary>
    public string Password { get; set; } = string.Empty;

    public int LearnerCount { get; set; } = 24;

    public const string EmailDomain = "demo.accesslearn.example";
}

/// <summary>
/// Creates clearly-marked demo learners (emails @demo.accesslearn.example) with
/// quiz attempts, bookmarks, streaks and survey answers so dashboards have data.
/// Scores are produced by the real grading code. Learners that already exist are skipped.
/// </summary>
public static class DemoDataSeeder
{
    private static readonly string[] Names =
    {
        "Nguyễn Minh An", "Trần Thu Hà", "Lê Quốc Bảo", "Phạm Ngọc Lan", "Hoàng Gia Huy", "Võ Thanh Tâm",
        "Đặng Khánh Linh", "Bùi Đức Anh", "Đỗ Phương Thảo", "Ngô Hải Nam", "Dương Mỹ Duyên", "Lý Tuấn Kiệt",
        "Phan Bảo Ngọc", "Vũ Hoàng Long", "Trịnh Yến Nhi", "Mai Quang Vinh", "Hồ Thảo Vy", "Tạ Minh Khoa",
        "Châu Ngọc Trâm", "Lâm Gia Bảo", "Kiều Anh Thư", "Quách Đăng Khôi", "Tôn Nữ Mai", "La Thành Đạt",
        "Alex Morgan", "Sam Taylor", "Jordan Lee", "Riley Chen", "Casey Nguyen", "Taylor Brooks"
    };

    private static readonly string[] Comments =
    {
        "Keyboard navigation worked well and the focus outline was easy to see.",
        "The text was a little small on my phone until I used the A+ button.",
        "Chữ hơi nhỏ trên điện thoại, nhưng phóng to vẫn đọc tốt.",
        "Good contrast, the colours are comfortable to read.",
        "I liked listening with the speech feature while reading.",
        "The quiz timer made me a bit nervous.",
        "Câu hỏi rõ ràng, phần giải thích dễ hiểu.",
        "Would like more examples with real websites.",
        "Navigation between questions was easy with Tab and Space.",
        "Âm thanh đọc bài hơi nhanh, mong có chỉnh tốc độ.",
        "Màu nền tương phản tốt, dễ đọc lâu.",
        "Some questions felt very similar to each other.",
        "The explanations after the quiz helped me understand my mistakes."
    };

    private static readonly string[] Notes =
    {
        "Remember: 4.5:1 for normal text, 3:1 for large text.",
        "Review this before the group presentation.",
        "Ôn lại phần này trước khi làm bài kiểm tra.",
        "Good examples to use in our report.",
        "Test our project site with only the keyboard.",
        "Check every form field has a visible label.",
        "Ghi chú: không dùng màu sắc làm dấu hiệu duy nhất."
    };

    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        var options = configuration.GetSection(DemoSeedOptions.SectionName).Get<DemoSeedOptions>() ?? new();
        if (!options.Enabled) return;
        if (string.IsNullOrWhiteSpace(options.Password))
        {
            logger.LogWarning("DemoSeed is enabled but DemoSeed:Password is empty; demo learners were not created.");
            return;
        }

        var db = services.GetRequiredService<MongoDbContext>();
        var catalog = services.GetRequiredService<LearningCatalog>();
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var lessons = await catalog.GetAllAsync();
        if (lessons.Count == 0) return;

        var count = Math.Clamp(options.LearnerCount, 1, Names.Length);
        var today = LoginStreakService.VietnamToday();
        var created = 0;

        for (var i = 1; i <= count; i++)
        {
            var email = $"learner{i:00}@{DemoSeedOptions.EmailDomain}";
            if (await users.FindByEmailAsync(email) != null) continue;

            // Per-learner seed keeps each learner's data stable across machines.
            var rng = new Random(9000 + i);
            var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true };
            var result = await users.CreateAsync(user, options.Password);
            if (!result.Succeeded)
            {
                logger.LogWarning("Demo learner {Email} not created: {Errors}", email,
                    string.Join("; ", result.Errors.Select(e => e.Description)));
                continue;
            }
            await users.AddToRoleAsync(user, "User");
            await users.AddClaimAsync(user, new Claim("FullName", Names[i - 1]));

            var userId = user.Id.ToString();
            var attempts = BuildAttempts(rng, userId, lessons, today);
            if (attempts.Count > 0)
            {
                var firstId = await db.ReserveIdsAsync("TaskAttempts", attempts.Count);
                for (var k = 0; k < attempts.Count; k++) attempts[k].Id = firstId + k;
                await db.TaskAttempts.InsertManyAsync(attempts);
            }

            var bookmarks = lessons.OrderBy(_ => rng.Next()).Take(rng.Next(0, 4)).ToList();
            if (bookmarks.Count > 0)
            {
                var firstId = await db.ReserveIdsAsync("LearningBookmarks", bookmarks.Count);
                await db.LearningBookmarks.InsertManyAsync(bookmarks.Select((lesson, k) => new LearningBookmark
                {
                    Id = firstId + k,
                    UserId = userId,
                    LessonId = lesson.Id,
                    Notes = Notes[rng.Next(Notes.Length)],
                    UpdatedAtUtc = DateTime.UtcNow.AddDays(-rng.Next(0, 20))
                }));
            }

            var streak = BuildStreak(attempts, today);
            if (streak != null)
            {
                await db.LoginStreaks.InsertOneAsync(new LoginStreak
                {
                    Id = await db.NextIdAsync("LoginStreaks"),
                    UserId = userId,
                    LastLoginDate = streak.Value.LastActiveDate,
                    CurrentStreak = streak.Value.Current,
                    LongestStreak = streak.Value.Longest,
                    UpdatedAtUtc = DateTime.UtcNow
                });
            }

            if (rng.NextDouble() < 0.6)
            {
                await db.SurveyResponses.InsertOneAsync(new SurveyResponse
                {
                    Id = await db.NextIdAsync("SurveyResponses"),
                    UserId = userId,
                    EaseOfUse = Rating(rng),
                    Readability = Rating(rng),
                    Navigation = Rating(rng),
                    TaskCompletion = Rating(rng),
                    Difficulties = rng.NextDouble() < 0.5 ? Comments[rng.Next(Comments.Length)] : null,
                    SubmittedAtUtc = DateTime.UtcNow.AddDays(-rng.Next(0, 30))
                });
            }
            created++;
        }

        if (created > 0)
            logger.LogInformation("Created {Count} demo learners (@{Domain}).", created, DemoSeedOptions.EmailDomain);
    }

    private static List<TaskAttempt> BuildAttempts(Random rng, string userId, List<Lesson> lessons, DateTime today)
    {
        var skill = 0.45 + rng.NextDouble() * 0.45; // probability of a correct answer
        var attempts = new List<TaskAttempt>();

        foreach (var lesson in lessons)
        {
            if (rng.NextDouble() > 0.7) continue; // not every learner tries every lesson
            var tries = rng.Next(1, 4);
            var day = rng.Next(3, 40);
            for (var t = 0; t < tries; t++)
            {
                day = Math.Max(0, day - rng.Next(0, 6));
                var chance = Math.Min(0.97, skill + 0.1 * t); // learners improve on retries
                var answers = lesson.Questions.Select(q =>
                    rng.NextDouble() < chance ? q.CorrectOption : WrongOption(rng, q.CorrectOption)).ToList();
                var result = QuizScoring.Grade(lesson, answers);

                // Vietnam calendar day -> a UTC timestamp during that day (08:00-21:59 local).
                var localTime = today.AddDays(-day).AddHours(rng.Next(8, 22)).AddMinutes(rng.Next(0, 60));
                attempts.Add(new TaskAttempt
                {
                    LessonId = lesson.Id,
                    TaskName = lesson.Title,
                    SelectedAnswer = JsonSerializer.Serialize(answers),
                    CorrectCount = result.Correct,
                    TotalQuestions = result.Total,
                    IsCorrect = result.IsPerfect,
                    Score = result.Score,
                    DurationSeconds = rng.Next(lesson.Questions.Count * 12, lesson.Questions.Count * 75),
                    EaseOfUseRating = rng.NextDouble() < 0.65 ? Rating(rng) : null,
                    StudentFeedback = rng.NextDouble() < 0.3 ? Comments[rng.Next(Comments.Length)] : null,
                    CompletedAtUtc = DateTime.SpecifyKind(localTime.AddHours(-7), DateTimeKind.Utc),
                    UserId = userId
                });
            }
        }
        return attempts.OrderBy(x => x.CompletedAtUtc).ToList();
    }

    private static StreakCalculator.StreakState? BuildStreak(List<TaskAttempt> attempts, DateTime today)
    {
        var days = attempts.Select(a => a.CompletedAtUtc.AddHours(7).Date).Distinct().OrderBy(d => d).ToList();
        if (days.Count == 0) return null;
        var state = StreakCalculator.Start(days[0]);
        foreach (var day in days.Skip(1))
            state = StreakCalculator.RecordActivity(state, day) ?? state;
        return state;
    }

    private static int WrongOption(Random rng, int correct)
    {
        var pick = rng.Next(0, QuizScoring.OptionCount - 1);
        return pick >= correct ? pick + 1 : pick;
    }

    // Skewed towards 3-5, like typical usability ratings.
    private static int Rating(Random rng) => rng.NextDouble() switch
    {
        < 0.05 => 1,
        < 0.15 => 2,
        < 0.40 => 3,
        < 0.75 => 4,
        _ => 5
    };
}
