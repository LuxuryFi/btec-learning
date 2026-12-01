using System.Text;
using DigitalAccessibilityResearch1.Models;

namespace DigitalAccessibilityResearch1.Services.Ai;

/// <summary>
/// The readable text of a lesson (introduction, key terms, sections, summary) as sent to the AI.
/// Code examples are left out: they are not simplified and add many tokens.
/// </summary>
public static class LessonSourceText
{
    public static string Build(Lesson lesson)
    {
        var sb = new StringBuilder();
        sb.AppendLine(lesson.Content.Trim());
        if (lesson.KeyTerms.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("Key terms:");
            foreach (var term in lesson.KeyTerms) sb.AppendLine($"- {term.Term}: {term.Definition}");
        }
        foreach (var section in lesson.Sections)
        {
            sb.AppendLine();
            sb.AppendLine("## " + section.Heading);
            sb.AppendLine(section.Body.Trim());
        }
        if (!string.IsNullOrWhiteSpace(lesson.Summary))
        {
            sb.AppendLine();
            sb.AppendLine("## Summary");
            sb.AppendLine(lesson.Summary.Trim());
        }
        return sb.ToString().Trim();
    }
}
