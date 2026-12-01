using DigitalAccessibilityResearch1.Data.Seeding;
using DigitalAccessibilityResearch1.Models;

namespace DigitalAccessibilityResearch1.Tests;

public class SeedContentTests
{
    private static readonly List<Lesson> Lessons = ContentSeeder.LoadSeedLessons();

    public static IEnumerable<object[]> LessonTitles() => Lessons.Select(l => new object[] { l.Title });

    [Fact]
    public void Seed_file_contains_many_lessons()
    {
        Assert.True(Lessons.Count >= 16, $"Expected at least 16 seed lessons, found {Lessons.Count}.");
        Assert.True(Lessons.Sum(l => l.Questions.Count) >= 130);
    }

    [Fact]
    public void Seed_titles_are_unique()
    {
        var duplicates = Lessons.GroupBy(l => l.Title.Trim(), StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        Assert.Empty(duplicates);
    }

    [Theory]
    [MemberData(nameof(LessonTitles))]
    public void Every_seed_lesson_passes_validation(string title)
    {
        var lesson = Lessons.Single(l => l.Title == title);
        Assert.Empty(ContentSeeder.Validate(lesson));
    }

    [Theory]
    [MemberData(nameof(LessonTitles))]
    public void Option_feedback_marks_the_correct_option(string title)
    {
        var lesson = Lessons.Single(l => l.Title == title);
        foreach (var (q, i) in lesson.Questions.Select((q, i) => (q, i)))
        {
            if (q.OptionExplanations is not { Count: 4 }) continue;
            Assert.True(q.OptionExplanations[q.CorrectOption].StartsWith("Correct", StringComparison.Ordinal),
                $"'{title}' question {i + 1}: feedback for the correct option should start with 'Correct'.");
            for (var o = 0; o < 4; o++)
                if (o != q.CorrectOption)
                    Assert.False(q.OptionExplanations[o].StartsWith("Correct", StringComparison.Ordinal),
                        $"'{title}' question {i + 1}: wrong option {o} is labelled as correct.");
        }
    }

    [Theory]
    [MemberData(nameof(LessonTitles))]
    public void Correct_answers_are_not_always_in_the_same_position(string title)
    {
        var lesson = Lessons.Single(l => l.Title == title);
        Assert.True(lesson.Questions.Select(q => q.CorrectOption).Distinct().Count() >= 3,
            $"'{title}' should spread correct answers over at least three positions.");
    }

    [Fact]
    public void Validate_reports_broken_questions()
    {
        var lesson = new Lesson
        {
            Title = "Broken", Description = "d", Category = "c", Content = "x", DurationMinutes = 5,
            LearningObjectives = new() { "o" },
            Questions = new()
            {
                new QuizQuestion { Text = "q", Options = new() { "a", "b", "c" }, CorrectOption = 5, Explanation = "" }
            }
        };

        var errors = ContentSeeder.Validate(lesson);

        Assert.Contains(errors, e => e.Contains("exactly 4"));
        Assert.Contains(errors, e => e.Contains("CorrectOption"));
        Assert.Contains(errors, e => e.Contains("explanation"));
    }
}
