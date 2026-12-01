namespace DigitalAccessibilityResearch1.Services;

/// <summary>Pure daily-streak rules (dates are calendar days, time ignored).</summary>
public static class StreakCalculator
{
    public readonly record struct StreakState(DateTime LastActiveDate, int Current, int Longest);

    /// <summary>Normalises a calendar date to midnight with Kind=Utc for storage.</summary>
    public static DateTime AsStoredDate(DateTime date) => DateTime.SpecifyKind(date.Date, DateTimeKind.Utc);

    public static StreakState Start(DateTime today) => new(AsStoredDate(today), 1, 1);

    /// <summary>Returns null when the activity was already counted for that day (or is in the past).</summary>
    public static StreakState? RecordActivity(StreakState state, DateTime today)
    {
        var gap = (today.Date - state.LastActiveDate.Date).Days;
        if (gap <= 0) return null;
        var current = gap == 1 ? state.Current + 1 : 1;
        return new StreakState(AsStoredDate(today), current, Math.Max(state.Longest, current));
    }

    /// <summary>The active streak expires once a whole day is missed.</summary>
    public static int CurrentDays(StreakState state, DateTime today)
    {
        var gap = (today.Date - state.LastActiveDate.Date).Days;
        return gap is >= 0 and <= 1 ? state.Current : 0;
    }
}
