
using System;
using System.ComponentModel.DataAnnotations;

namespace DigitalAccessibilityResearch1.Models
{
    public class TaskAttempt
    {
        public int Id { get; set; }
        public int LessonId { get; set; }

        [Required, StringLength(150)]
        public string TaskName { get; set; } = "";

        // Answers are stored as JSON, e.g. [0,1,2,3].
        [Required, StringLength(4000)]
        public string SelectedAnswer { get; set; } = "";

        public bool IsCorrect { get; set; }
        public int CorrectCount { get; set; }
        public int TotalQuestions { get; set; }
        public int Score { get; set; }
        public int? DurationSeconds { get; set; }

        [Range(1, 5)]
        public int? EaseOfUseRating { get; set; }

        [StringLength(500)]
        public string? StudentFeedback { get; set; }

        public DateTime CompletedAtUtc { get; set; } = DateTime.UtcNow;

        [StringLength(450)]
        public string? UserId { get; set; }
    }
}
