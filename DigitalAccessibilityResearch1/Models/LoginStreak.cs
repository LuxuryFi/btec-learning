using System.ComponentModel.DataAnnotations;

namespace DigitalAccessibilityResearch1.Models;

public sealed class LoginStreak
{
    public int Id { get; set; }

    [Required, StringLength(450)]
    public string UserId { get; set; } = string.Empty;

    // Calendar date in Vietnam (midnight). Stored with DateTimeKind.Utc so the
    // MongoDB driver does not shift it by the server's local time zone.
    public DateTime LastLoginDate { get; set; }
    public int CurrentStreak { get; set; }
    public int LongestStreak { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
