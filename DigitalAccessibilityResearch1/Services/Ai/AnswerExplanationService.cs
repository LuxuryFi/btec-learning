using DigitalAccessibilityResearch1.Models;

namespace DigitalAccessibilityResearch1.Services.Ai;

public sealed class AnswerExplanationResult
{
    public required Lesson Lesson { get; init; }
    public required int QuestionIndex { get; init; }
    public required int SelectedOption { get; init; }
    public int? AttemptId { get; set; }

    /// <summary>Null when the AI explanation is unavailable; the view then shows the lesson's own explanation.</summary>
    public AnswerExplanation? Explanation { get; init; }
    public AiFailureKind? Failure { get; init; }
    public bool FromCache { get; init; }
    public IReadOnlyList<Lesson> RelatedLessons { get; set; } = Array.Empty<Lesson>();

    public QuizQuestion Question => Lesson.Questions[QuestionIndex];

    public string? FallbackMessage => Failure == null ? null : AiFeatureRunner.FallbackMessage(Failure);
}

/// <summary>Explains an incorrect quiz answer with AI, grounded in the lesson and question.</summary>
public sealed class AnswerExplanationService
{
    private readonly AiFeatureRunner _runner;

    public AnswerExplanationService(AiFeatureRunner runner) => _runner = runner;

    public bool IsAvailable => _runner.IsAvailable;

    public async Task<AnswerExplanationResult> ExplainAsync(
        string userId, Lesson lesson, int questionIndex, int selectedOption, CancellationToken cancellationToken)
    {
        if (questionIndex < 0 || questionIndex >= lesson.Questions.Count)
            throw new ArgumentOutOfRangeException(nameof(questionIndex));
        var question = lesson.Questions[questionIndex];
        if (selectedOption < 0 || selectedOption >= question.Options.Count)
            throw new ArgumentOutOfRangeException(nameof(selectedOption));
        if (selectedOption == question.CorrectOption)
            throw new ArgumentException("Only incorrect answers are explained.", nameof(selectedOption));

        var grounding = AnswerExplanationPrompt.GroundingText(lesson, questionIndex);
        var result = await _runner.RunAsync(new AiFeatureRequest<AnswerExplanation>
        {
            UserId = userId,
            Feature = AnswerExplanationPrompt.Feature,
            PromptVersion = AnswerExplanationPrompt.Version,
            LessonId = lesson.Id,
            CacheKey = AnswerExplanationPrompt.CacheKey(_runner.Options.Model, lesson, questionIndex, selectedOption),
            BuildMessages = () => AnswerExplanationPrompt.Build(lesson, questionIndex, selectedOption, _runner.Options.MaxLessonContentChars),
            Parse = (string raw, out AnswerExplanation? value, out string error) =>
                AnswerExplanationPrompt.TryParse(raw, grounding, out value, out error)
        }, cancellationToken);

        return new AnswerExplanationResult
        {
            Lesson = lesson,
            QuestionIndex = questionIndex,
            SelectedOption = selectedOption,
            Explanation = result.Value,
            Failure = result.Failure,
            FromCache = result.FromCache
        };
    }
}
