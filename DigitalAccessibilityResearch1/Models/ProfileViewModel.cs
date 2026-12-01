namespace DigitalAccessibilityResearch1.Models;

public sealed class ProfileViewModel
{
    public string Name { get; set; } = "Student";
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = "User";
    public int QuizAttempts { get; set; }
    public double AverageScore { get; set; }
    public int SavedLessons { get; set; }
    public StreakSummary Streak { get; set; } = new();
}
