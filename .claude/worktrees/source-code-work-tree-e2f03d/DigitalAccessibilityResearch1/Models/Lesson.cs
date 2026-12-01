
using System.Collections.Generic;

namespace DigitalAccessibilityResearch1.Models
{
    // One question with four answer choices.
    public class QuizQuestion
    {
        public string Text { get; set; } = "";
        public List<string> Options { get; set; } = new();
        public int CorrectOption { get; set; }
        public string Explanation { get; set; } = "";
        public List<string> OptionExplanations { get; set; } = new();
    }

    public class Lesson
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public string Category { get; set; } = "";
        public int DurationMinutes { get; set; }
        public string DifficultyLevel { get; set; } = "Beginner";
        public string Content { get; set; } = "";
        public List<string> LearningObjectives { get; set; } = new();
        public string AccessibilityTip { get; set; } = "";
        public List<QuizQuestion> Questions { get; set; } = new();
    }
}
