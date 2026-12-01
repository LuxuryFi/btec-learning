using System;
using System.ComponentModel.DataAnnotations;

namespace DigitalAccessibilityResearch1.Models;

// EF Core stores each lesson and its question bank as JSON.
// This preserves the original lesson structure without duplicating the quiz model.
public class LearningContentEntity
{
    public int Id { get; set; }

    [Required, StringLength(180)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string ContentJson { get; set; } = "{}";

    public bool IsPublished { get; set; }

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
