using System.Text.Json;
using DigitalAccessibilityResearch1.Models;
using DigitalAccessibilityResearch1.Services;
using MongoDB.Driver;

namespace DigitalAccessibilityResearch1.Data.Seeding;

/// <summary>
/// Loads lessons from Data/Seed/lessons.json. Each seed lesson is inserted once:
/// lessons edited or deleted by an Admin are never overwritten or recreated.
/// To add content, append a lesson with a new title to the JSON file.
/// </summary>
public static class ContentSeeder
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public static string DefaultSeedFilePath =>
        Path.Combine(AppContext.BaseDirectory, "Data", "Seed", "lessons.json");

    public static List<Lesson> LoadSeedLessons(string? path = null) =>
        LoadSeedEntries(path).Select(e => e.Lesson).ToList();

    /// <summary>Each seed lesson with its optional "seedVersion" (default 1). Raise the version to deliver new structured content.</summary>
    public static List<(Lesson Lesson, int Version)> LoadSeedEntries(string? path = null)
    {
        var file = path ?? DefaultSeedFilePath;
        if (!File.Exists(file))
            throw new FileNotFoundException("Lesson seed file not found.", file);
        using var stream = File.OpenRead(file);
        using var document = JsonDocument.Parse(stream, new JsonDocumentOptions
        {
            CommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        });
        return document.RootElement.EnumerateArray().Select(element =>
        {
            var lesson = element.Deserialize<Lesson>(JsonOptions) ?? new Lesson();
            var version = element.TryGetProperty("seedVersion", out var v) && v.TryGetInt32(out var n) ? n : 1;
            return (lesson, version);
        }).ToList();
    }

    /// <summary>Returns human-readable problems; an empty list means the lesson is valid.</summary>
    public static List<string> Validate(Lesson lesson)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(lesson.Title)) errors.Add("Title is required.");
        if (lesson.Title.Length > 180) errors.Add("Title is longer than 180 characters.");
        if (string.IsNullOrWhiteSpace(lesson.Description)) errors.Add("Description is required.");
        if (string.IsNullOrWhiteSpace(lesson.Category)) errors.Add("Category is required.");
        if (string.IsNullOrWhiteSpace(lesson.Content)) errors.Add("Content is required.");
        if (lesson.Content.Length > 15000) errors.Add("Content is longer than 15000 characters.");
        if (lesson.DurationMinutes is < 1 or > 240) errors.Add("DurationMinutes must be 1-240.");
        if (lesson.LearningObjectives == null || lesson.LearningObjectives.Count == 0) errors.Add("At least one learning objective is required.");
        if (lesson.Questions == null || lesson.Questions.Count == 0) { errors.Add("At least one question is required."); return errors; }
        if (lesson.Questions.Count > 50) errors.Add("Maximum 50 questions per lesson.");

        for (var i = 0; i < lesson.Questions.Count; i++)
        {
            var q = lesson.Questions[i];
            var at = $"Question {i + 1}";
            if (string.IsNullOrWhiteSpace(q.Text)) errors.Add($"{at}: text is required.");
            if (q.Options == null || q.Options.Count != QuizScoring.OptionCount || q.Options.Any(string.IsNullOrWhiteSpace))
                errors.Add($"{at}: exactly {QuizScoring.OptionCount} non-empty options are required.");
            else if (q.Options.Distinct(StringComparer.OrdinalIgnoreCase).Count() != q.Options.Count)
                errors.Add($"{at}: options must be different.");
            if (q.CorrectOption is < 0 or >= QuizScoring.OptionCount) errors.Add($"{at}: CorrectOption must be 0-3.");
            if (string.IsNullOrWhiteSpace(q.Explanation)) errors.Add($"{at}: explanation is required.");
            if (q.OptionExplanations is { Count: > 0 } && q.OptionExplanations.Count != QuizScoring.OptionCount)
                errors.Add($"{at}: OptionExplanations must be empty or have exactly {QuizScoring.OptionCount} entries.");
        }

        foreach (var term in lesson.KeyTerms ?? new())
            if (string.IsNullOrWhiteSpace(term.Term) || string.IsNullOrWhiteSpace(term.Definition))
                errors.Add("Key terms need both a term and a definition.");
        foreach (var part in lesson.Sections ?? new())
        {
            if (string.IsNullOrWhiteSpace(part.Heading)) errors.Add("Every section needs a heading.");
            if (!LessonSectionKinds.All.Contains(part.Kind)) errors.Add($"Section '{part.Heading}': unknown kind '{part.Kind}'.");
            if (string.IsNullOrWhiteSpace(part.Body) && (part.CodeExamples?.Count ?? 0) == 0)
                errors.Add($"Section '{part.Heading}' is empty.");
            foreach (var code in part.CodeExamples ?? new())
                if (string.IsNullOrWhiteSpace(code.Code)) errors.Add($"Section '{part.Heading}' has an empty code example.");
        }
        foreach (var item in lesson.SelfCheck ?? new())
            if (string.IsNullOrWhiteSpace(item.Question) || string.IsNullOrWhiteSpace(item.Answer))
                errors.Add("Self-check items need a question and an answer.");
        foreach (var reference in lesson.References ?? new())
        {
            if (string.IsNullOrWhiteSpace(reference.Title)) errors.Add("References need a title.");
            if (!LessonText.IsHttpUrl(reference.Url)) errors.Add($"Reference '{reference.Title}' needs a full http(s) URL.");
            if (reference.AccessedOn.Length > 0 && !DateOnly.TryParseExact(reference.AccessedOn, "yyyy-MM-dd", out _))
                errors.Add($"Reference '{reference.Title}': accessed date must be yyyy-MM-dd.");
        }
        return errors;
    }

    public static string SeedKey(Lesson lesson) => "lesson:" + lesson.Title.Trim().ToUpperInvariant();

    /// <summary>
    /// New seed lessons are created once. When a lesson's seedVersion is raised, an existing copy
    /// receives the new structured content only if it has none yet, so Admin edits are never
    /// overwritten. Questions are never changed by an upgrade (attempt history depends on them).
    /// Returns the number of lessons created or enriched.
    /// </summary>
    public static async Task<int> SeedLessonsAsync(MongoDbContext db, LearningCatalog catalog, ILogger logger)
    {
        var applied = (await db.SeedHistory.Find(x => x.Id.StartsWith("lesson:")).ToListAsync())
            .ToDictionary(x => x.Id, x => Math.Max(1, x.Version));
        var rows = (await catalog.GetRowsAsync())
            .GroupBy(x => x.Title.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        int created = 0, enriched = 0;
        foreach (var (lesson, version) in LoadSeedEntries())
        {
            var key = SeedKey(lesson);
            var seededBefore = applied.TryGetValue(key, out var appliedVersion);
            if (seededBefore && appliedVersion >= version) continue;

            var errors = Validate(lesson);
            if (errors.Count > 0)
            {
                logger.LogWarning("Skipping seed lesson '{Title}': {Errors}", lesson.Title, string.Join(" ", errors));
                continue;
            }

            rows.TryGetValue(lesson.Title.Trim(), out var row);
            if (!seededBefore && row == null)
            {
                lesson.Questions.ForEach(q => q.OptionExplanations ??= new());
                await catalog.CreateAsync(lesson, isPublished: true);
                created++;
            }
            else if (seededBefore && row != null && lesson.HasStructuredContent)
            {
                var stored = LearningCatalog.ToLesson(row);
                if (!stored.HasStructuredContent)
                {
                    stored.KeyTerms = lesson.KeyTerms;
                    stored.Sections = lesson.Sections;
                    stored.Summary = lesson.Summary;
                    stored.SelfCheck = lesson.SelfCheck;
                    stored.References = lesson.References;
                    await catalog.SaveAsync(row, stored);
                    enriched++;
                }
            }

            await db.SeedHistory.ReplaceOneAsync(x => x.Id == key,
                new MongoDbContext.SeedRecord { Id = key, AppliedAtUtc = DateTime.UtcNow, Version = version },
                new ReplaceOptions { IsUpsert = true });
        }

        if (created + enriched > 0)
            logger.LogInformation("Lesson seed: {Created} created, {Enriched} given structured content.", created, enriched);
        return created + enriched;
    }
}
