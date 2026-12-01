namespace DigitalAccessibilityResearch1.Models;

public sealed class AchievementBadgeViewModel
{
    public string Icon { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Theme { get; set; } = "";
    public int Value { get; set; }
    public int Target { get; set; } = 1;
    public bool Earned => Target > 0 && Value >= Target;
    public int Percent => Target <= 0 ? 0 : (int)Math.Round(100.0 * Math.Min(Value, Target) / Target);
}

public sealed class AchievementsPageViewModel
{
    public int TotalAttempts { get; set; }
    public int TotalLessons { get; set; }
    public int AttemptedLessons { get; set; }
    public int PassedLessons { get; set; }
    public bool PerfectScore { get; set; }
    public StreakSummary Streak { get; set; } = new();

    public List<AchievementBadgeViewModel> Badges =>
    [
        new() { Icon="✦", Title="First Steps", Description="Complete your first quiz", Theme="gold", Value=TotalAttempts, Target=1 },
        new() { Icon="★", Title="Perfect Score", Description="Get 100% in a quiz", Theme="blue", Value=PerfectScore ? 1 : 0, Target=1 },
        new() { Icon="◈", Title="Learning Explorer", Description="Try every available lesson", Theme="purple", Value=AttemptedLessons, Target=Math.Max(1,TotalLessons) },
        new() { Icon="✓", Title="Accessibility Champion", Description="Pass all available lessons", Theme="green", Value=PassedLessons, Target=Math.Max(1,TotalLessons) },
        new() { Icon="⚡", Title="Dedicated Learner", Description="Complete five quizzes", Theme="teal", Value=TotalAttempts, Target=5 },
        new() { Icon="🔥", Title="Streak Starter", Description="Be active on three consecutive days", Theme="orange", Value=Streak.LongestDays, Target=3 },
        new() { Icon="🌟", Title="Weekly Fire", Description="Build a seven-day streak", Theme="violet", Value=Streak.LongestDays, Target=7 }
    ];
}
