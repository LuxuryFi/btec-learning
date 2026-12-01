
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

        // Optional structured content (M3). Lessons without these fields render as before:
        // Content is the introduction, followed by any of the parts below.
        public List<GlossaryTerm> KeyTerms { get; set; } = new();
        public List<LessonSection> Sections { get; set; } = new();
        public string Summary { get; set; } = "";
        public List<SelfCheckQuestion> SelfCheck { get; set; } = new();
        public List<LessonReference> References { get; set; } = new();

        public bool HasStructuredContent =>
            KeyTerms.Count > 0 || Sections.Count > 0 || SelfCheck.Count > 0 || References.Count > 0
            || !string.IsNullOrWhiteSpace(Summary);
    }

    public class GlossaryTerm
    {
        public string Term { get; set; } = "";
        public string Definition { get; set; } = "";
    }

    /// <summary>Kinds follow the lesson template: explanation, real-world scenario, worked example, accessibility perspective.</summary>
    public static class LessonSectionKinds
    {
        public const string Explanation = "Explanation";
        public const string Scenario = "Scenario";
        public const string Example = "Example";
        public const string Accessibility = "Accessibility";
        public static readonly string[] All = { Explanation, Scenario, Example, Accessibility };
    }

    public class LessonSection
    {
        public string Heading { get; set; } = "";
        public string Kind { get; set; } = LessonSectionKinds.Explanation;

        /// <summary>Plain text. Paragraphs are separated by a blank line; lines starting with "- " form a list.</summary>
        public string Body { get; set; } = "";
        public List<CodeExample> CodeExamples { get; set; } = new();
    }

    public class CodeExample
    {
        /// <summary>Short language label shown to users, e.g. "HTML", "CSS".</summary>
        public string Language { get; set; } = "";
        public string Caption { get; set; } = "";
        public string Code { get; set; } = "";
    }

    public class SelfCheckQuestion
    {
        public string Question { get; set; } = "";
        public string Answer { get; set; } = "";
    }

    public class LessonReference
    {
        public string Title { get; set; } = "";
        public string Publisher { get; set; } = "";
        public string Url { get; set; } = "";
        /// <summary>yyyy-MM-dd</summary>
        public string AccessedOn { get; set; } = "";
    }
}
