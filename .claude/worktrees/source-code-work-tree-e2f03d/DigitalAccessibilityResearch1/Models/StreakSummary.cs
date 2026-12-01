namespace DigitalAccessibilityResearch1.Models;

public sealed class StreakSummary
{
    public int CurrentDays { get; set; }
    public int LongestDays { get; set; }
    public bool UnlockedThreeDayBadge => LongestDays >= 3;
    public int DaysUntilUnlock => Math.Max(0, 3 - CurrentDays);
}
