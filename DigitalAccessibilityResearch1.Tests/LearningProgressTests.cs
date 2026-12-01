using System.Text.Json;
using DigitalAccessibilityResearch1.Models;
using DigitalAccessibilityResearch1.Services;

namespace DigitalAccessibilityResearch1.Tests;

public class LearningProgressTests
{
    private static Lesson L(int id, params int[] correct) => new()
    {
        Id = id,
        Title = "Lesson " + id,
        Questions = correct.Select(c => new QuizQuestion
        {
            Text = "q", Options = new() { "a", "b", "c", "d" }, CorrectOption = c, Explanation = "e"
        }).ToList()
    };

    private static TaskAttempt A(int lessonId, int score, int day, params int[] answers) => new()
    {
        LessonId = lessonId,
        Score = score,
        TotalQuestions = Math.Max(1, answers.Length),
        SelectedAnswer = JsonSerializer.Serialize(answers),
        CompletedAtUtc = new DateTime(2026, 11, day, 0, 0, 0, DateTimeKind.Utc)
    };

    [Theory]
    [InlineData(69, false)]
    [InlineData(70, true)]
    [InlineData(100, true)]
    public void Pass_mark_is_seventy_percent(int score, bool passed) =>
        Assert.Equal(passed, LearningProgressService.IsPassed(score));

    [Fact]
    public void Recommendations_put_unattempted_first_then_failed_by_lowest_latest_score()
    {
        var lessons = new[] { L(1, 0), L(2, 0), L(3, 0), L(4, 0) };
        var attempts = new[]
        {
            A(1, 90, 1),
            A(2, 20, 1), A(2, 60, 5),   // latest 60 → review
            A(3, 90, 1), A(3, 40, 6)    // latest 40 → review, ranks before 60
        };

        var items = LearningProgressService.BuildRecommendations(lessons, attempts);

        Assert.Equal(new[] { 4, 3, 2, 1 }, items.Select(x => x.Lesson.Id));
        Assert.Equal(new int?[] { null, 40, 60, 90 }, items.Select(x => x.LatestScore));
    }

    [Fact]
    public void Achievements_count_attempted_and_passed_lessons_that_still_exist()
    {
        var lessons = new[] { L(1, 0), L(2, 0) };
        var attempts = new[] { A(1, 100, 1), A(1, 50, 2), A(2, 60, 2), A(99, 100, 3) };

        var model = LearningProgressService.BuildAchievements(lessons, attempts, new StreakSummary { LongestDays = 4 });

        Assert.Equal(4, model.TotalAttempts);
        Assert.Equal(2, model.AttemptedLessons);  // lesson 99 no longer exists
        Assert.Equal(1, model.PassedLessons);     // passed lesson 1 at least once
        Assert.True(model.PerfectScore);
        Assert.Equal(4, model.Streak.LongestDays);
    }

    [Fact]
    public void Insights_count_per_question_and_skip_answers_that_do_not_match_the_lesson()
    {
        var lesson = L(1, 0, 1);
        var attempts = new[]
        {
            A(1, 100, 1, 0, 1),
            A(1, 50, 2, 0, 2),
            A(1, 0, 3, 0, 1, 2),          // wrong length: ignored
            new TaskAttempt { LessonId = 1, TotalQuestions = 2, SelectedAnswer = "not json" }
        };

        var row = LearningProgressService.BuildInsights(new[] { lesson }, attempts).Single();

        Assert.Equal(4, row.AttemptCount);
        Assert.Equal(new[] { 2, 2 }, row.Questions.Select(q => q.Answered));
        Assert.Equal(new[] { 2, 1 }, row.Questions.Select(q => q.Correct));
    }

    [Fact]
    public void TryReadAnswers_rejects_out_of_range_and_malformed_data()
    {
        var lesson = L(1, 0, 1);
        Assert.True(LearningProgressService.TryReadAnswers(A(1, 0, 1, 3, 0), lesson, out var ok));
        Assert.Equal(new[] { 3, 0 }, ok);
        Assert.False(LearningProgressService.TryReadAnswers(A(1, 0, 1, 4, 0), lesson, out _));
        Assert.False(LearningProgressService.TryReadAnswers(new TaskAttempt { SelectedAnswer = "[" }, lesson, out _));
    }
}
