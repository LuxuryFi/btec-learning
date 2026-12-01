using DigitalAccessibilityResearch1.Data;
using DigitalAccessibilityResearch1.Models;
using DigitalAccessibilityResearch1.Services;

namespace DigitalAccessibilityResearch1.Tests;

public class QuizScoringTests
{
    private static Lesson LessonWithAnswers(params int[] correct) => new()
    {
        Questions = correct.Select(c => new QuizQuestion
        {
            Text = "q", Options = new() { "a", "b", "c", "d" }, CorrectOption = c, Explanation = "e"
        }).ToList()
    };

    [Fact]
    public void Grade_counts_correct_answers_and_rounds_score()
    {
        var lesson = LessonWithAnswers(0, 1, 2);

        var result = QuizScoring.Grade(lesson, new[] { 0, 1, 3 });

        Assert.Equal(2, result.Correct);
        Assert.Equal(3, result.Total);
        Assert.Equal(67, result.Score);
        Assert.False(result.IsPerfect);
    }

    [Fact]
    public void Grade_perfect_score()
    {
        var result = QuizScoring.Grade(LessonWithAnswers(3, 2), new[] { 3, 2 });
        Assert.Equal(100, result.Score);
        Assert.True(result.IsPerfect);
    }

    [Theory]
    [InlineData(new[] { 0 })]            // too few answers
    [InlineData(new[] { 0, 1, 2 })]      // too many answers
    [InlineData(new[] { 0, 4 })]         // out of range
    [InlineData(new[] { -1, 0 })]        // negative
    public void Invalid_answers_are_rejected(int[] answers)
    {
        var lesson = LessonWithAnswers(0, 1);
        Assert.False(QuizScoring.AreAnswersValid(lesson, answers));
        Assert.Throws<ArgumentException>(() => QuizScoring.Grade(lesson, answers));
    }

    [Fact]
    public void Lesson_without_questions_cannot_be_submitted()
    {
        Assert.False(QuizScoring.AreAnswersValid(new Lesson(), Array.Empty<int>()));
    }
}

public class StreakCalculatorTests
{
    private static readonly DateTime Day1 = new(2026, 12, 1);

    [Fact]
    public void Start_stores_midnight_utc_kind()
    {
        var state = StreakCalculator.Start(new DateTime(2026, 12, 1, 15, 30, 0, DateTimeKind.Unspecified));
        Assert.Equal(DateTimeKind.Utc, state.LastActiveDate.Kind);
        Assert.Equal(TimeSpan.Zero, state.LastActiveDate.TimeOfDay);
        Assert.Equal(1, state.Current);
    }

    [Fact]
    public void Consecutive_day_increments_streak()
    {
        var next = StreakCalculator.RecordActivity(StreakCalculator.Start(Day1), Day1.AddDays(1));
        Assert.NotNull(next);
        Assert.Equal(2, next!.Value.Current);
        Assert.Equal(2, next.Value.Longest);
    }

    [Fact]
    public void Same_day_is_counted_once()
    {
        Assert.Null(StreakCalculator.RecordActivity(StreakCalculator.Start(Day1), Day1));
    }

    [Fact]
    public void Missed_day_resets_current_but_keeps_longest()
    {
        var state = new StreakCalculator.StreakState(StreakCalculator.AsStoredDate(Day1), 5, 5);
        var next = StreakCalculator.RecordActivity(state, Day1.AddDays(3));
        Assert.Equal(1, next!.Value.Current);
        Assert.Equal(5, next.Value.Longest);
    }

    [Theory]
    [InlineData(0, 4)]
    [InlineData(1, 4)]
    [InlineData(2, 0)]
    public void Current_streak_expires_after_a_missed_day(int daysLater, int expected)
    {
        var state = new StreakCalculator.StreakState(StreakCalculator.AsStoredDate(Day1), 4, 6);
        Assert.Equal(expected, StreakCalculator.CurrentDays(state, Day1.AddDays(daysLater)));
    }
}

public class MongoDbSettingsTests
{
    [Fact]
    public void Missing_connection_string_gives_a_helpful_error()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => new MongoDbSettings().Validate());
        Assert.Contains("README_MONGODB_SETUP.md", ex.Message);
    }

    [Fact]
    public void Database_is_added_and_atlas_users_keep_admin_auth_source()
    {
        var settings = new MongoDbSettings
        {
            ConnectionString = "mongodb://appUser:p%40ss@localhost:27017/?retryWrites=true",
            DatabaseName = "accesslearn"
        };

        var url = MongoDB.Driver.MongoUrl.Create(settings.BuildConnectionStringWithDatabase());

        Assert.Equal("accesslearn", url.DatabaseName);
        Assert.Equal("admin", url.AuthenticationSource);
        Assert.Equal("p@ss", url.Password);
    }

    [Fact]
    public void Atlas_srv_uri_keeps_its_options_and_existing_database_is_replaced()
    {
        var settings = new MongoDbSettings
        {
            ConnectionString = "mongodb+srv://u:secret@cluster0.abcde.mongodb.net/old?retryWrites=true&w=majority&appName=Cluster0",
            DatabaseName = "accesslearn"
        };

        var result = settings.BuildConnectionStringWithDatabase();

        Assert.Equal("mongodb+srv://u:secret@cluster0.abcde.mongodb.net/accesslearn?retryWrites=true&w=majority&appName=Cluster0&authSource=admin", result);
    }

    [Fact]
    public void Uri_without_credentials_gets_no_auth_source()
    {
        var settings = new MongoDbSettings { ConnectionString = "mongodb://localhost:27017", DatabaseName = "db1" };
        Assert.Equal("mongodb://localhost:27017/db1", settings.BuildConnectionStringWithDatabase());
    }

    [Fact]
    public void Explicit_auth_source_is_kept()
    {
        var settings = new MongoDbSettings
        {
            ConnectionString = "mongodb://u:p@localhost:27017/?authSource=custom",
            DatabaseName = "db1"
        };

        var url = MongoDB.Driver.MongoUrl.Create(settings.BuildConnectionStringWithDatabase());

        Assert.Equal("custom", url.AuthenticationSource);
    }
}
