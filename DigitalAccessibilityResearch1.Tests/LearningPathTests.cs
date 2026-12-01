using DigitalAccessibilityResearch1.Models;
using DigitalAccessibilityResearch1.Services;

namespace DigitalAccessibilityResearch1.Tests;

public class LearningPathTests
{
    private static readonly DateTime Monday = new(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc);

    private static Lesson L(int id, string difficulty = "Beginner") => new() { Id = id, Title = "Lesson " + id, DifficultyLevel = difficulty, DurationMinutes = 10 };

    // Vietnam is UTC+7: 03:00 UTC is 10:00 local on the same date.
    private static TaskAttempt A(int lessonId, int score, DateTime localDate) => new()
    {
        LessonId = lessonId, Score = score, TotalQuestions = 1,
        CompletedAtUtc = DateTime.SpecifyKind(localDate.Date.AddHours(3), DateTimeKind.Utc)
    };

    private static LearningResume R(int lessonId, DateTime localDate, string anchor = "") => new()
    {
        LessonId = lessonId, Anchor = anchor, AnchorLabel = anchor.Length > 0 ? "Section" : "",
        LastVisitedUtc = DateTime.SpecifyKind(localDate.Date.AddHours(3), DateTimeKind.Utc)
    };

    [Theory]
    [InlineData("2026-12-02", "2026-11-30")] // Wednesday
    [InlineData("2026-12-06", "2026-11-30")] // Sunday belongs to the week that started on Monday
    [InlineData("2026-11-30", "2026-11-30")] // Monday
    public void Weeks_start_on_monday(string date, string expected)
    {
        var start = LearningPathService.WeekStartOf(DateTime.Parse(date));
        Assert.Equal(DateTime.Parse(expected), start);
        Assert.Equal(DateTimeKind.Utc, start.Kind);
    }

    [Fact]
    public void Plan_prioritises_review_then_started_then_new_lessons_by_difficulty()
    {
        var lessons = new[] { L(1), L(2), L(3, "Advanced"), L(4), L(5, "Intermediate"), L(6) };
        var attempts = new[] { A(1, 90, Monday.AddDays(-10)), A(2, 40, Monday.AddDays(-3)), A(4, 65, Monday.AddDays(-2)) };
        var resumes = new[] { R(6, Monday.AddDays(-1)) };

        var plan = LearningPathService.ChoosePlanLessons(lessons, attempts, resumes, target: 5);

        // 1 is passed (excluded); 2 (40%) and 4 (65%) need review; 6 was started; then 5 (Intermediate) before 3 (Advanced).
        Assert.Equal(new[] { 2, 4, 6, 5, 3 }, plan);
        Assert.Equal(new[] { 2, 4, 6 }, LearningPathService.ChoosePlanLessons(lessons, attempts, resumes));
    }

    [Fact]
    public void Checklist_status_reflects_this_weeks_activity()
    {
        var lessons = new[] { L(1), L(2), L(3), L(4) };
        var attempts = new[]
        {
            A(1, 40, Monday.AddDays(-5)), A(1, 85, Monday.AddDays(1)),   // passed this week -> Done
            A(2, 50, Monday.AddDays(2)),                                  // failed this week -> In progress
            A(4, 95, Monday.AddDays(-3))                                  // passed last week only -> not done this week
        };
        var resumes = new[] { R(3, Monday.AddDays(-7)) };                // visited last week only

        var goals = LearningPathService.BuildWeeklyGoals(new[] { 1, 2, 3, 4, 99 }, lessons, attempts, resumes, Monday);

        Assert.Equal(4, goals.Count); // lesson 99 no longer exists
        Assert.Equal(PlanItemStatus.Done, goals[0].Status);
        Assert.Contains("85%", goals[0].Reason);
        Assert.Equal(PlanItemStatus.InProgress, goals[1].Status);
        Assert.Contains("below the 70% pass mark", goals[1].Reason);
        Assert.Equal(PlanItemStatus.NotStarted, goals[2].Status);
        Assert.Contains("started", goals[2].Reason);
        Assert.Equal(PlanItemStatus.NotStarted, goals[3].Status);
    }

    [Fact]
    public void Weak_questions_come_from_existing_per_question_accuracy()
    {
        var insights = new[]
        {
            new LessonInsightViewModel
            {
                LessonId = 1, Title = "One",
                Questions =
                {
                    new QuestionInsightViewModel { Number = 1, Question = "q1", Answered = 4, Correct = 1 },  // 25%
                    new QuestionInsightViewModel { Number = 2, Question = "q2", Answered = 2, Correct = 2 },  // 100%
                    new QuestionInsightViewModel { Number = 3, Question = "q3", Answered = 0, Correct = 0 },  // never answered
                    new QuestionInsightViewModel { Number = 4, Question = "q4", Answered = 3, Correct = 1 }   // 33%
                }
            }
        };

        var weak = LearningPathService.FindWeakQuestions(insights);

        Assert.Equal(new[] { "q1", "q4" }, weak.Select(w => w.Question));
        Assert.Equal(25, weak[0].Accuracy);
    }

    [Fact]
    public void Continue_skips_lessons_finished_after_the_last_visit()
    {
        var lessons = new[] { L(1), L(2), L(3) };
        var resumes = new[]
        {
            R(1, Monday.AddDays(3), "lesson-section-2"), // most recent, but passed afterwards
            R(2, Monday.AddDays(2), "not-a-valid-anchor"),
            R(3, Monday.AddDays(1), "lesson-quiz")
        };
        var attempts = new[] { A(1, 100, Monday.AddDays(4)) };

        var next = LearningPathService.ChooseContinue(resumes, lessons, attempts);

        Assert.Equal(2, next!.Lesson.Id);
        Assert.Equal("", next.Anchor); // invalid anchors are never used in links
    }

    [Fact]
    public void Continue_is_null_when_nothing_is_in_progress()
    {
        Assert.Null(LearningPathService.ChooseContinue(Array.Empty<LearningResume>(), new[] { L(1) }, Array.Empty<TaskAttempt>()));
    }

    [Theory]
    [InlineData("lesson-section-3", true)]
    [InlineData("lesson-terms", true)]
    [InlineData("lesson-quiz", true)]
    [InlineData("lesson-section-", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("lesson-content-title", false)]
    [InlineData(null, false)]
    public void Only_known_lesson_anchors_are_accepted(string? anchor, bool valid) =>
        Assert.Equal(valid, LearningPathService.IsValidAnchor(anchor));
}
