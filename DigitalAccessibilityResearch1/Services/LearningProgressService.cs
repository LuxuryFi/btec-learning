using System.Text.Json;
using DigitalAccessibilityResearch1.Data;
using DigitalAccessibilityResearch1.Models;
using MongoDB.Driver;

namespace DigitalAccessibilityResearch1.Services;

/// <summary>
/// Single source of truth for learning-progress rules (pass mark, latest attempt,
/// per-question accuracy). Calculations are static and pure so they can be unit tested;
/// the instance methods only load data.
/// </summary>
public sealed class LearningProgressService
{
    /// <summary>A quiz score at or above this percentage counts as passed.</summary>
    public const int PassMark = 70;

    private readonly MongoDbContext _db;

    public LearningProgressService(MongoDbContext db) => _db = db;

    public static bool IsPassed(int score) => score >= PassMark;

    /// <summary>Quiz attempts only (excludes the legacy single-question demo task).</summary>
    public Task<List<TaskAttempt>> GetQuizAttemptsAsync(string userId) =>
        _db.TaskAttempts.Find(x => x.UserId == userId && x.TotalQuestions > 0).ToListAsync();

    /// <summary>Returns the attempt only if it belongs to the user, so ids cannot be used to read others' results.</summary>
    public async Task<TaskAttempt?> GetAttemptForUserAsync(string userId, int attemptId) =>
        await _db.TaskAttempts.Find(x => x.Id == attemptId && x.UserId == userId).FirstOrDefaultAsync();

    /// <summary>Reads stored answers and checks they still match the lesson's question bank.</summary>
    public static bool TryReadAnswers(TaskAttempt attempt, Lesson lesson, out List<int> answers)
    {
        answers = new List<int>();
        try
        {
            var parsed = JsonSerializer.Deserialize<List<int>>(attempt.SelectedAnswer);
            if (parsed == null || !QuizScoring.AreAnswersValid(lesson, parsed)) return false;
            answers = parsed;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public static TaskAttempt? LatestAttempt(IEnumerable<TaskAttempt> attempts, int lessonId) =>
        attempts.Where(a => a.LessonId == lessonId).OrderByDescending(a => a.CompletedAtUtc).FirstOrDefault();

    public sealed record RecommendationItem(Lesson Lesson, int? LatestScore);

    /// <summary>Not attempted first, then latest score below the pass mark (lowest first), then the rest.</summary>
    public static List<RecommendationItem> BuildRecommendations(IReadOnlyList<Lesson> lessons, IReadOnlyList<TaskAttempt> attempts) =>
        lessons
            .Select(l => new RecommendationItem(l, LatestAttempt(attempts, l.Id)?.Score))
            .OrderBy(x => x.LatestScore == null ? 0 : IsPassed(x.LatestScore.Value) ? 2 : 1)
            .ThenBy(x => x.LatestScore ?? 0)
            .ToList();

    public static AchievementsPageViewModel BuildAchievements(
        IReadOnlyList<Lesson> lessons, IReadOnlyList<TaskAttempt> attempts, StreakSummary streak)
    {
        var ids = lessons.Select(x => x.Id).ToHashSet();
        return new AchievementsPageViewModel
        {
            TotalAttempts = attempts.Count,
            TotalLessons = lessons.Count,
            AttemptedLessons = attempts.Select(x => x.LessonId).Where(ids.Contains).Distinct().Count(),
            PassedLessons = attempts.Where(x => IsPassed(x.Score)).Select(x => x.LessonId).Where(ids.Contains).Distinct().Count(),
            PerfectScore = attempts.Any(x => x.Score == 100),
            Streak = streak
        };
    }

    public static List<LessonInsightViewModel> BuildInsights(IReadOnlyList<Lesson> lessons, IReadOnlyList<TaskAttempt> attempts)
    {
        var results = new List<LessonInsightViewModel>();
        foreach (var lesson in lessons)
        {
            var history = attempts.Where(x => x.LessonId == lesson.Id).ToList();
            var row = new LessonInsightViewModel
            {
                LessonId = lesson.Id,
                Title = lesson.Title,
                AttemptCount = history.Count,
                AverageScore = history.Count == 0 ? 0 : history.Average(x => x.Score),
                AverageSeconds = history.Where(x => x.DurationSeconds.HasValue)
                    .Select(x => (double)x.DurationSeconds!.Value).DefaultIfEmpty(0).Average()
            };

            // Parse each attempt once; historic answers that no longer match are ignored.
            var answerSets = history
                .Select(a => TryReadAnswers(a, lesson, out var answers) ? answers : null)
                .Where(a => a != null)
                .Select(a => a!)
                .ToList();

            for (var i = 0; i < lesson.Questions.Count; i++)
            {
                row.Questions.Add(new QuestionInsightViewModel
                {
                    Number = i + 1,
                    Question = lesson.Questions[i].Text,
                    Answered = answerSets.Count,
                    Correct = answerSets.Count(a => a[i] == lesson.Questions[i].CorrectOption)
                });
            }
            results.Add(row);
        }
        return results;
    }
}
