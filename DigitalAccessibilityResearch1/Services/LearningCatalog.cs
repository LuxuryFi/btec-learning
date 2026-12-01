using DigitalAccessibilityResearch1.Data;
using DigitalAccessibilityResearch1.Models;
using MongoDB.Driver;

namespace DigitalAccessibilityResearch1.Services;

public class LearningCatalog
{
    private readonly MongoDbContext _db;

    public LearningCatalog(MongoDbContext db) => _db = db;

    /// <summary>Builds the lesson view of a stored document, filling in missing lists.</summary>
    public static Lesson ToLesson(LearningContentEntity row)
    {
        var lesson = row.Content ?? new Lesson();
        lesson.Id = row.Id;
        lesson.Title = row.Title;
        lesson.Questions ??= new();
        lesson.LearningObjectives ??= new();
        lesson.KeyTerms ??= new();
        lesson.Sections ??= new();
        lesson.SelfCheck ??= new();
        lesson.References ??= new();
        lesson.Summary ??= "";
        foreach (var section in lesson.Sections) section.CodeExamples ??= new();
        foreach (var question in lesson.Questions)
        {
            question.Options ??= new();
            question.OptionExplanations ??= new();
        }
        return lesson;
    }

    public async Task<List<LearningContentEntity>> GetRowsAsync() =>
        await _db.LearningContents.Find(FilterDefinition<LearningContentEntity>.Empty)
            .SortBy(x => x.Id).ToListAsync();

    public async Task<LearningContentEntity?> GetRowAsync(int id) =>
        await _db.LearningContents.Find(x => x.Id == id).FirstOrDefaultAsync();

    public async Task<List<Lesson>> GetAllAsync(bool includeUnpublished = false)
    {
        var filter = includeUnpublished
            ? FilterDefinition<LearningContentEntity>.Empty
            : Builders<LearningContentEntity>.Filter.Eq(x => x.IsPublished, true);
        var records = await _db.LearningContents.Find(filter).SortBy(x => x.Id).ToListAsync();
        return records.Select(ToLesson)
            .Where(x => includeUnpublished || x.Questions.Count > 0)
            .ToList();
    }

    public async Task<Lesson?> GetAsync(int id, bool includeUnpublished = false)
    {
        var row = await GetRowAsync(id);
        if (row == null || (!includeUnpublished && !row.IsPublished)) return null;
        var lesson = ToLesson(row);
        return includeUnpublished || lesson.Questions.Count > 0 ? lesson : null;
    }

    public async Task<int> CreateAsync(Lesson lesson, bool isPublished)
    {
        var row = new LearningContentEntity
        {
            Id = await _db.NextIdAsync("LearningContents"),
            IsPublished = isPublished
        };
        lesson.Id = row.Id;
        Apply(row, lesson);
        await _db.LearningContents.InsertOneAsync(row);
        return row.Id;
    }

    public async Task SaveAsync(LearningContentEntity row, Lesson lesson)
    {
        Apply(row, lesson);
        await _db.LearningContents.ReplaceOneAsync(x => x.Id == row.Id, row);
    }

    public Task DeleteAsync(int id) => _db.LearningContents.DeleteOneAsync(x => x.Id == id);

    private static void Apply(LearningContentEntity row, Lesson lesson)
    {
        lesson.Title = lesson.Title.Trim();
        lesson.Id = row.Id;
        row.Title = lesson.Title;
        row.Content = lesson;
        row.UpdatedAtUtc = DateTime.UtcNow;
    }
}
