using System.Text.Json;
using DigitalAccessibilityResearch1.Controllers;
using DigitalAccessibilityResearch1.Models;
using Microsoft.EntityFrameworkCore;

namespace DigitalAccessibilityResearch1.Services;

public class LearningCatalog
{
    private readonly ApplicationDbContext _db;

    public LearningCatalog(ApplicationDbContext db) => _db = db;

    public static string Serialize(Lesson lesson) => JsonSerializer.Serialize(lesson);

    public static Lesson? Deserialize(LearningContentEntity row)
    {
        try
        {
            var lesson = JsonSerializer.Deserialize<Lesson>(row.ContentJson);
            if (lesson == null) return null;
            lesson.Id = row.Id;
            lesson.Title = row.Title;
            lesson.Questions ??= new();
            lesson.LearningObjectives ??= new();
            foreach (var question in lesson.Questions)
            {
                question.Options ??= new();
                question.OptionExplanations ??= new();
            }
            return lesson;
        }
        catch (JsonException) { return null; }
    }

    public async Task<List<Lesson>> GetAllAsync(bool includeUnpublished = false)
    {
        var query = _db.LearningContents.AsNoTracking();
        if (!includeUnpublished) query = query.Where(x => x.IsPublished);
        var records = await query.OrderBy(x => x.Id).ToListAsync();
        return records.Select(Deserialize)
            .Where(x => x != null && (includeUnpublished || x.Questions.Count > 0))
            .Select(x => x!).ToList();
    }

    public async Task<Lesson?> GetAsync(int id, bool includeUnpublished = false)
    {
        var row = await _db.LearningContents.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && (includeUnpublished || x.IsPublished));
        var lesson = row == null ? null : Deserialize(row);
        return lesson != null && (includeUnpublished || lesson.Questions.Count > 0)
            ? lesson : null;
    }

    public async Task SaveAsync(LearningContentEntity row, Lesson lesson)
    {
        row.Title = lesson.Title.Trim();
        row.ContentJson = Serialize(lesson);
        row.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public static async Task SeedAsync(ApplicationDbContext db)
    {
        if (await db.LearningContents.AnyAsync()) return;
        foreach (var lesson in LearningController.SeedLessons)
        {
            db.LearningContents.Add(new LearningContentEntity
            {
                Id = lesson.Id,
                Title = lesson.Title,
                ContentJson = Serialize(lesson),
                IsPublished = true,
                UpdatedAtUtc = DateTime.UtcNow
            });
        }
        await db.SaveChangesAsync();
    }
}
