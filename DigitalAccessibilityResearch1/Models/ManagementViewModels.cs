using System.ComponentModel.DataAnnotations;

namespace DigitalAccessibilityResearch1.Models;

public class LessonEditViewModel
{
    public int Id { get; set; }
    [Required, StringLength(180)] public string Title { get; set; } = "";
    [Required, StringLength(600)] public string Description { get; set; } = "";
    [Required, StringLength(100)] public string Category { get; set; } = "";
    [Required, StringLength(50)] public string DifficultyLevel { get; set; } = "Beginner";
    [Range(1,240)] public int DurationMinutes { get; set; } = 10;
    [Required, StringLength(15000)] public string Content { get; set; } = "";
    [StringLength(3000)] public string? LearningObjectivesText { get; set; } = "";
    [StringLength(800)] public string? AccessibilityTip { get; set; } = "";
    public bool IsPublished { get; set; }

    // Optional structured content (see the format help on the lesson form).
    [StringLength(4000)] public string? KeyTermsText { get; set; } = "";
    [StringLength(40000)] public string? SectionsText { get; set; } = "";
    [StringLength(2000)] public string? Summary { get; set; } = "";
    [StringLength(6000)] public string? SelfCheckText { get; set; } = "";
    [StringLength(6000)] public string? ReferencesText { get; set; } = "";
}

public class QuestionEditViewModel
{
    [Range(1, int.MaxValue)] public int LessonId { get; set; }
    public int Index { get; set; } = -1; // -1 = new question
    [Required, StringLength(1500)] public string Text { get; set; } = "";
    [Required, StringLength(500)] public string OptionA { get; set; } = "";
    [Required, StringLength(500)] public string OptionB { get; set; } = "";
    [Required, StringLength(500)] public string OptionC { get; set; } = "";
    [Required, StringLength(500)] public string OptionD { get; set; } = "";
    [Range(0,3)] public int CorrectOption { get; set; }
    [Required, StringLength(2000)] public string Explanation { get; set; } = "";
    [StringLength(1200)] public string? FeedbackA { get; set; }
    [StringLength(1200)] public string? FeedbackB { get; set; }
    [StringLength(1200)] public string? FeedbackC { get; set; }
    [StringLength(1200)] public string? FeedbackD { get; set; }

    /// <summary>Set when the form was opened from an AI draft; the draft is marked accepted on save.</summary>
    public int? DraftId { get; set; }
}

public class LessonInsightViewModel
{
    public int LessonId { get; set; }
    public string Title { get; set; } = "";
    public int AttemptCount { get; set; }
    public double AverageScore { get; set; }
    public double AverageSeconds { get; set; }
    public List<QuestionInsightViewModel> Questions { get; set; } = new();
}

public class QuestionInsightViewModel
{
    public int Number { get; set; }
    public string Question { get; set; } = "";
    public int Answered { get; set; }
    public int Correct { get; set; }
    public int Incorrect => Answered - Correct;
    public double Accuracy => Answered == 0 ? 0 : 100.0 * Correct / Answered;
}

public class FeedbackSummaryViewModel
{
    public int Attempts { get; set; }
    public int Responses { get; set; }
    public int Ratings { get; set; }
    public double AverageRating { get; set; }
    public int[] Distribution { get; set; } = new int[5];
    public List<LessonFeedbackViewModel> Lessons { get; set; } = new();
    public List<FeedbackThemeViewModel> Themes { get; set; } = new();
}
public class LessonFeedbackViewModel
{
    public string Title { get; set; } = "";
    public int Responses { get; set; }
    public int Ratings { get; set; }
    public double AverageRating { get; set; }
    public int LowRatings { get; set; }
}
public class FeedbackThemeViewModel
{
    public string Name { get; set; } = "";
    public int Mentions { get; set; }
}
public class UserRoleViewModel
{
    public string Id { get; set; } = "";
    public string Email { get; set; } = "";
    public string Roles { get; set; } = "";
    public bool IsAdmin { get; set; }
}
