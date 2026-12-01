using System.Security.Claims;
using System.Text;
using DigitalAccessibilityResearch1.Models;
using DigitalAccessibilityResearch1.Services;
using DigitalAccessibilityResearch1.Services.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace DigitalAccessibilityResearch1.Controllers;

/// <summary>
/// Learning documents and videos for learners: the resource library, document details and
/// downloads, the video page, and the video activity endpoints (progress, moments, questions).
/// Files are only served through this controller, after checking sign-in and publication.
/// </summary>
[Authorize]
public class ResourcesController : Controller
{
    private readonly ResourceService _resources;
    private readonly IFileStore _store;
    private readonly LearningCatalog _catalog;

    public ResourcesController(ResourceService resources, IFileStore store, LearningCatalog catalog)
    {
        _resources = resources;
        _store = store;
        _catalog = catalog;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private bool IsAdmin => User.IsInRole("Admin");

    [HttpGet]
    public async Task<IActionResult> Index(string? search, int? lessonId, string? category, string? kind)
    {
        var lessons = await _catalog.GetAllAsync();
        var resources = ResourceService.OnlyVisibleLessons(await _resources.GetPublishedAsync(), lessons);
        var items = await _resources.ToItemsAsync(UserId, resources, lessons);

        IEnumerable<ResourceListItem> filtered = items;
        if (!string.IsNullOrWhiteSpace(search))
            filtered = filtered.Where(i => i.Resource.Title.Contains(search, StringComparison.OrdinalIgnoreCase)
                || i.Resource.Description.Contains(search, StringComparison.OrdinalIgnoreCase)
                || (i.Lesson?.Title.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false));
        if (lessonId is { } id) filtered = filtered.Where(i => i.Resource.LessonId == id);
        if (!string.IsNullOrWhiteSpace(category)) filtered = filtered.Where(i => i.Lesson?.Category == category);
        if (kind is ResourceKinds.Document or ResourceKinds.Video) filtered = filtered.Where(i => i.Resource.Kind == kind);

        return View(new ResourceLibraryViewModel
        {
            Items = filtered.OrderBy(i => i.Lesson?.Id ?? int.MaxValue).ThenByDescending(i => i.Resource.IsRequired).ThenBy(i => i.Resource.Order).ToList(),
            Recent = await _resources.GetRecentAsync(UserId),
            Lessons = lessons,
            Categories = lessons.Select(l => l.Category).Distinct().OrderBy(c => c).ToList(),
            Search = search ?? "",
            LessonId = lessonId,
            Category = category ?? "",
            Kind = kind ?? ""
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var (resource, lesson) = await _resources.GetVisibleAsync(id, IsAdmin);
        if (resource == null) return NotFound();
        if (resource.IsVideo) return RedirectToAction(nameof(Watch), new { id });

        var item = (await _resources.ToItemsAsync(UserId, new[] { resource }))[0];
        return View(new DocumentDetailsViewModel
        {
            Item = item,
            FileAvailable = resource.File != null && _store.Exists(resource.File.Key),
            Related = await RelatedAsync(resource)
        });
    }

    [HttpGet]
    public async Task<IActionResult> Watch(int id, double? t, [FromServices] LearningPathService path)
    {
        var (resource, lesson) = await _resources.GetVisibleAsync(id, IsAdmin);
        if (resource == null) return NotFound();
        if (!resource.IsVideo) return RedirectToAction(nameof(Details), new { id });

        await _resources.RecordOpenAsync(UserId, resource);
        if (lesson != null) await path.RecordVisitAsync(UserId, lesson.Id); // counts as studying the lesson this week

        var item = (await _resources.ToItemsAsync(UserId, new[] { resource }))[0];
        var transcripts = new List<TranscriptViewModel>();
        foreach (var track in resource.Video!.Captions)
        {
            var cues = await _resources.ReadCuesAsync(resource, track.Language);
            if (cues.Count > 0)
                transcripts.Add(new TranscriptViewModel { Language = track.Language, Label = ResourceService.LanguageLabel(track.Language), Cues = cues });
        }

        var checkpoints = resource.Video.Checkpoints
            .Select(c => (Checkpoint: c, Question: VideoText.ResolveQuestion(c, lesson)))
            .Where(x => x.Question != null)
            .Select(x => new CheckpointViewModel
            {
                Checkpoint = x.Checkpoint,
                Question = x.Question!,
                Answer = item.Progress?.Checkpoints.FirstOrDefault(a => a.QuestionIndex == x.Checkpoint.QuestionIndex)
            }).ToList();

        return View(new WatchViewModel
        {
            Item = item,
            Transcripts = transcripts,
            Checkpoints = checkpoints,
            Moments = lesson == null ? Array.Empty<VideoMoment>() : await _resources.GetMomentsAsync(UserId, lesson.Id, resource.Id),
            Related = await RelatedAsync(resource),
            CompletionPercent = _resources.CompletionPercent,
            RequestedStart = t is >= 0 and < VideoProgressRules.MaxDurationSeconds ? Math.Floor(t.Value) : null
        });
    }

    private async Task<List<ResourceListItem>> RelatedAsync(LearningResource resource)
    {
        if (resource.LessonId is not { } lessonId) return new();
        var others = (await _resources.GetForLessonAsync(lessonId)).Where(r => r.Id != resource.Id).ToList();
        return await _resources.ToItemsAsync(UserId, others);
    }

    /// <summary>
    /// Streams a document or video with HTTP range support (seeking, resumable downloads).
    /// PDFs and videos open in the browser unless download=true; other types are always downloads.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> File(int id, bool download = false)
    {
        var (resource, _) = await _resources.GetVisibleAsync(id, IsAdmin);
        if (resource?.File == null) return NotFound();
        var type = FileTypes.Get(resource.File.Extension);
        var stream = type == null ? null : _store.OpenRead(resource.File.Key);
        if (stream == null)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return View("FileMissing", resource);
        }

        // Count a document once per request, not for every range chunk a PDF viewer asks for.
        var range = Request.Headers.Range.ToString();
        if (!resource.IsVideo && (range.Length == 0 || range.StartsWith("bytes=0-", StringComparison.Ordinal)))
            await _resources.RecordOpenAsync(UserId, resource);

        Response.Headers.XContentTypeOptions = "nosniff";
        // Every request goes back to the server, so access is checked again (for example after signing out on a shared computer).
        Response.Headers.CacheControl = "private, no-cache";
        var name = DownloadName(resource);
        if (type!.Inline && !download)
        {
            Response.Headers.ContentDisposition = new ContentDispositionHeaderValue("inline") { FileNameStar = name }.ToString();
            return File(stream, type.ContentType, enableRangeProcessing: true);
        }
        return File(stream, type.ContentType, name, enableRangeProcessing: true);
    }

    private static string DownloadName(LearningResource resource)
    {
        var baseName = Path.GetFileNameWithoutExtension(FileTypes.SafeDisplayName(resource.File!.OriginalName));
        return (baseName.Length == 0 ? "resource" : baseName) + resource.File.Extension;
    }

    [HttpGet]
    public async Task<IActionResult> Caption(int id, string lang = "en")
    {
        var (resource, _) = await _resources.GetVisibleAsync(id, IsAdmin);
        var track = resource?.Video?.Captions.FirstOrDefault(c => c.Language == lang);
        var stream = track == null ? null : _store.OpenRead(track.File.Key);
        if (stream == null) return NotFound();
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(stream, "text/vtt; charset=utf-8");
    }

    [HttpGet]
    public async Task<IActionResult> Transcript(int id, string lang = "en")
    {
        var (resource, _) = await _resources.GetVisibleAsync(id, IsAdmin);
        if (resource == null || !resource.IsVideo) return NotFound();
        var cues = await _resources.ReadCuesAsync(resource, lang);
        if (cues.Count == 0) return NotFound();
        var text = VttParser.ToTranscript($"{resource.Title} — transcript ({ResourceService.LanguageLabel(lang)})", cues);
        var name = $"transcript-{resource.Id}-{(lang == "vi" ? "vi" : "en")}.txt";
        return File(new UTF8Encoding(true).GetBytes(text), "text/plain; charset=utf-8", name);
    }

    // ------------------------------------------------------------------ video activity (called by video-player.js)

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Progress(int resourceId, double position, double duration, string? buckets)
    {
        var (resource, _) = await _resources.GetVisibleAsync(resourceId, IsAdmin);
        if (resource == null || !resource.IsVideo) return NotFound();
        var result = await _resources.SaveVideoProgressAsync(UserId, resource, position, duration, VideoProgressRules.ParseBuckets(buckets));
        return Json(new { percent = result.Percent, completed = result.Completed });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Restart(int resourceId)
    {
        var (resource, _) = await _resources.GetVisibleAsync(resourceId, IsAdmin);
        if (resource == null) return NotFound();
        await _resources.RestartAsync(UserId, resourceId);
        return NoContent();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveMoment(int resourceId, double seconds, string? note)
    {
        var (resource, _) = await _resources.GetVisibleAsync(resourceId, IsAdmin);
        if (resource?.LessonId is not { } lessonId || !resource.IsVideo) return NotFound();
        if (!double.IsFinite(seconds) || seconds < 0) return BadRequest();
        var moment = await _resources.AddMomentAsync(UserId, lessonId, resourceId, seconds, note);
        if (IsFetch()) return Json(new { id = moment.Id, seconds = moment.Seconds, time = TimeText.Format(moment.Seconds), note = moment.Note });
        TempData["ResourceMessage"] = $"Moment {TimeText.Format(moment.Seconds)} saved to your bookmarks.";
        return RedirectToAction(nameof(Watch), new { id = resourceId, t = Math.Floor(moment.Seconds) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteMoment(string momentId, int? resourceId, string? returnTo)
    {
        if (string.IsNullOrWhiteSpace(momentId) || momentId.Length > 32) return BadRequest();
        await _resources.DeleteMomentAsync(UserId, momentId);
        if (IsFetch()) return NoContent();
        TempData["BookmarkMessage"] = "Saved moment removed.";
        return returnTo == "Watch" && resourceId is { } id
            ? RedirectToAction(nameof(Watch), new { id })
            : RedirectToAction("Bookmarks", "Learning");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkpoint(int resourceId, int questionIndex, int selected)
    {
        var (resource, lesson) = await _resources.GetVisibleAsync(resourceId, IsAdmin);
        if (resource == null || !resource.IsVideo) return NotFound();
        var result = await _resources.AnswerCheckpointAsync(UserId, resource, lesson, questionIndex, selected);
        if (result == null) return BadRequest();
        return Json(new { correct = result.Correct, correctOption = result.CorrectOption, explanation = result.Explanation });
    }

    private bool IsFetch() => Request.Headers["X-Requested-With"] == "fetch";
}
