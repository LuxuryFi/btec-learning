using System;
using System.ComponentModel.DataAnnotations;

namespace DigitalAccessibilityResearch1.Models;

// One MongoDB document per lesson. The lesson and its question bank are embedded
// as a sub-document, so the quiz model stays the single source of truth.
public class LearningContentEntity
{
    public int Id { get; set; }

    [Required, StringLength(180)]
    public string Title { get; set; } = string.Empty;

    public Lesson Content { get; set; } = new();

    public bool IsPublished { get; set; }

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
