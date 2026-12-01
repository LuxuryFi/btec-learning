using System;
using System.ComponentModel.DataAnnotations;
namespace DigitalAccessibilityResearch1.Models;
public class LearningBookmark
{
    public int Id { get; set; }
    [Required, StringLength(450)] public string UserId { get; set; } = "";
    public int LessonId { get; set; }
    [StringLength(1500)] public string Notes { get; set; } = "";
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Saved video moments of this lesson's videos (newest last, at most <see cref="MaxMoments"/>).</summary>
    public List<VideoMoment> Moments { get; set; } = new();

    public const int MaxMoments = 50;
}
