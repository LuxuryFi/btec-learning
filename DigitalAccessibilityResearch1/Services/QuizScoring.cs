using DigitalAccessibilityResearch1.Models;

namespace DigitalAccessibilityResearch1.Services;

/// <summary>
/// Grading rules shared by quiz submission and demo data generation,
/// so stored scores always follow the same definition.
/// </summary>
public static class QuizScoring
{
    public const int OptionCount = 4;

    public readonly record struct QuizResult(int Correct, int Total, int Score)
    {
        public bool IsPerfect => Total > 0 && Correct == Total;
    }

    /// <summary>One answer per question, each between 0 and 3.</summary>
    public static bool AreAnswersValid(Lesson lesson, IReadOnlyList<int>? answers) =>
        answers != null
        && lesson.Questions.Count > 0
        && answers.Count == lesson.Questions.Count
        && answers.All(a => a is >= 0 and < OptionCount);

    public static QuizResult Grade(Lesson lesson, IReadOnlyList<int> answers)
    {
        if (!AreAnswersValid(lesson, answers))
            throw new ArgumentException("Answers do not match the lesson's questions.", nameof(answers));

        var correct = lesson.Questions.Where((q, i) => q.CorrectOption == answers[i]).Count();
        var total = lesson.Questions.Count;
        var score = (int)Math.Round(correct * 100.0 / total);
        return new QuizResult(correct, total, score);
    }
}
