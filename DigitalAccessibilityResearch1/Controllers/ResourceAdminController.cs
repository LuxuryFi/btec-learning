using System.Security.Claims;
using DigitalAccessibilityResearch1.Models;
using DigitalAccessibilityResearch1.Services;
using DigitalAccessibilityResearch1.Services.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace DigitalAccessibilityResearch1.Controllers;

/// <summary>Admin management of lesson documents and videos, storage check and resource analytics.</summary>
[Authorize(Roles = "Admin")]
public class ResourceAdminController : Controller
{
    private readonly ResourceService _resources;
    private readonly IFileStore _store;
    private readonly LearningCatalog _catalog;
    private readonly StorageOptions _storage;

    public ResourceAdminController(ResourceService resources, IFileStore store, LearningCatalog catalog, IOptions<StorageOptions> storage)
    {
        _resources = resources;
        _store = store;
        _catalog = catalog;
        _storage = storage.Value;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? lessonId)
    {
        var lessons = await _catalog.GetAllAsync(includeUnpublished: true);
        var resources = await _resources.GetAllAsync();
        if (lessonId is { } id) resources = resources.Where(r => r.LessonId == id).ToList();
        ViewBag.Lessons = lessons;
        ViewBag.LessonId = lessonId;
        return View(resources);
    }

    [HttpGet]
    public async Task<IActionResult> Create(string kind = ResourceKinds.Document, int? lessonId = null)
    {
        var form = new ResourceEditViewModel
        {
            Kind = kind == ResourceKinds.Video ? ResourceKinds.Video : ResourceKinds.Document,
            LessonId = lessonId
        };
        return await FormView(form);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var resource = await _resources.GetAsync(id, includeUnpublished: true);
        if (resource == null) return NotFound();
        var video = resource.Video;
        return await FormView(new ResourceEditViewModel
        {
            Id = resource.Id,
            Kind = resource.Kind,
            VideoSource = video?.Source ?? VideoSources.Upload,
            LessonId = resource.LessonId,
            Title = resource.Title,
            Description = resource.Description,
            IsRequired = resource.IsRequired,
            Order = resource.Order,
            IsPublished = resource.IsPublished,
            YouTubeUrl = video?.YouTubeId is { Length: > 0 } yt ? $"https://www.youtube.com/watch?v={yt}" : null,
            DurationSeconds = video?.DurationSeconds ?? 0,
            ChaptersText = video == null ? null : VideoText.FormatChapters(video.Chapters),
            CheckpointsText = video == null ? null : VideoText.FormatCheckpoints(video.Checkpoints),
            NarrationDescribesVisuals = video?.NarrationDescribesVisuals ?? false,
            YouTubeHasCaptions = video?.YouTubeHasCaptions ?? false,
            SourceUrl = video?.SourceUrl
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(StorageOptions.UploadRequestLimitBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = StorageOptions.UploadRequestLimitBytes)]
    public Task<IActionResult> Create(ResourceEditViewModel form) => Save(form);

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(StorageOptions.UploadRequestLimitBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = StorageOptions.UploadRequestLimitBytes)]
    public Task<IActionResult> Edit(ResourceEditViewModel form) => Save(form);

    private async Task<IActionResult> Save(ResourceEditViewModel form)
    {
        LearningResource resource;
        if (form.Id is { } id)
        {
            var found = await _resources.GetAsync(id, includeUnpublished: true);
            if (found == null) return NotFound();
            resource = found;
        }
        else
        {
            resource = new LearningResource
            {
                Kind = form.Kind == ResourceKinds.Video ? ResourceKinds.Video : ResourceKinds.Document,
                UploadedBy = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? ""
            };
            if (resource.IsVideo)
                resource.Video = new VideoDetails { Source = form.VideoSource == VideoSources.YouTube ? VideoSources.YouTube : VideoSources.Upload };
        }
        form.Kind = resource.Kind;
        if (resource.Video != null) form.VideoSource = resource.Video.Source;

        Lesson? lesson = null;
        if (form.LessonId is { } lessonId)
        {
            lesson = await _catalog.GetAsync(lessonId, includeUnpublished: true);
            if (lesson == null) ModelState.AddModelError(nameof(form.LessonId), "Choose an existing lesson.");
        }

        var newKeys = new List<string>();
        var replacedKeys = new List<string>();
        try
        {
            // ---- main file
            if (form.File is { Length: > 0 } upload)
            {
                if (resource.IsFromRepository || resource.IsYouTube)
                    ModelState.AddModelError(nameof(form.File), resource.IsYouTube ? "YouTube videos have no file." : "This video is managed in the repository folder Media.");
                else
                {
                    var category = resource.IsVideo ? FileCategory.Video : FileCategory.Document;
                    await using var stream = upload.OpenReadStream();
                    var check = FileTypes.Check(upload.FileName, stream, upload.Length, category, _storage);
                    if (!check.Ok) ModelState.AddModelError(nameof(form.File), check.Error);
                    else
                    {
                        double? duration = check.Type!.Extension == ".mp4" ? Mp4Duration.Read(stream) : null;
                        stream.Position = 0;
                        var key = await _store.SaveAsync(stream, resource.IsVideo ? "videos" : "documents", check.Type.Extension);
                        newKeys.Add(key);
                        if (resource.File != null) replacedKeys.Add(resource.File.Key);
                        resource.File = new StoredFile
                        {
                            Key = key,
                            OriginalName = FileTypes.SafeDisplayName(upload.FileName),
                            ContentType = check.Type.ContentType,
                            Extension = check.Type.Extension,
                            Size = upload.Length
                        };
                        if (resource.Video != null && duration is > 0) form.DurationSeconds = duration.Value;
                    }
                }
            }

            if (resource.IsVideo)
            {
                var video = resource.Video!;
                if (video.Source == VideoSources.YouTube)
                {
                    var youTubeId = YouTubeLink.ExtractId(form.YouTubeUrl);
                    if (youTubeId == null) ModelState.AddModelError(nameof(form.YouTubeUrl), "Enter a YouTube video link, for example https://www.youtube.com/watch?v=…");
                    else video.YouTubeId = youTubeId;
                }
                if (form.DurationSeconds > 0) video.DurationSeconds = Math.Round(form.DurationSeconds, 2);

                // ---- captions
                foreach (var (language, file, remove) in new[] { ("en", form.CaptionEn, form.RemoveCaptionEn), ("vi", form.CaptionVi, form.RemoveCaptionVi) })
                {
                    var current = video.Captions.FirstOrDefault(c => c.Language == language);
                    if (file is { Length: > 0 })
                    {
                        var field = language == "en" ? nameof(form.CaptionEn) : nameof(form.CaptionVi);
                        await using var stream = file.OpenReadStream();
                        var check = FileTypes.Check(file.FileName, stream, file.Length, FileCategory.Caption, _storage);
                        if (!check.Ok) { ModelState.AddModelError(field, check.Error); continue; }
                        using (var reader = new StreamReader(stream, leaveOpen: true))
                            if (VttParser.Parse(await reader.ReadToEndAsync()).Count == 0) { ModelState.AddModelError(field, "The caption file has no valid cues (\"00:00:01.000 --> 00:00:04.000\" followed by text)."); continue; }
                        stream.Position = 0;
                        var key = await _store.SaveAsync(stream, "captions", ".vtt");
                        newKeys.Add(key);
                        if (current != null) { replacedKeys.Add(current.File.Key); video.Captions.Remove(current); }
                        video.Captions.Add(new CaptionTrack
                        {
                            Language = language,
                            File = new StoredFile { Key = key, OriginalName = FileTypes.SafeDisplayName(file.FileName), ContentType = check.Type!.ContentType, Extension = ".vtt", Size = file.Length }
                        });
                    }
                    else if (remove && current != null && !current.File.Key.StartsWith(FileStoreKeys.MediaPrefix, StringComparison.Ordinal))
                    {
                        replacedKeys.Add(current.File.Key);
                        video.Captions.Remove(current);
                    }
                }
                video.Captions = video.Captions.OrderBy(c => c.Language == "en" ? 0 : 1).ToList();

                var chapters = VideoText.ParseChapters(form.ChaptersText, video.DurationSeconds);
                foreach (var error in chapters.Errors) ModelState.AddModelError(nameof(form.ChaptersText), error);
                video.Chapters = chapters.Items;

                if (!string.IsNullOrWhiteSpace(form.CheckpointsText) && lesson == null)
                    ModelState.AddModelError(nameof(form.CheckpointsText), "Questions during the video come from the lesson quiz, so choose a lesson first.");
                var checkpoints = VideoText.ParseCheckpoints(form.CheckpointsText, video.DurationSeconds, lesson?.Questions ?? new());
                if (lesson != null) foreach (var error in checkpoints.Errors) ModelState.AddModelError(nameof(form.CheckpointsText), error);
                video.Checkpoints = checkpoints.Items;

                video.NarrationDescribesVisuals = form.NarrationDescribesVisuals;
                video.YouTubeHasCaptions = form.YouTubeHasCaptions;
                video.SourceUrl = string.IsNullOrWhiteSpace(form.SourceUrl) ? ""
                    : Uri.TryCreate(form.SourceUrl.Trim(), UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps ? uri.ToString() : "";
                if (!string.IsNullOrWhiteSpace(form.SourceUrl) && video.SourceUrl.Length == 0)
                    ModelState.AddModelError(nameof(form.SourceUrl), "Use a full https:// link.");
            }

            resource.LessonId = lesson?.Id;
            resource.Title = (form.Title ?? "").Trim();
            resource.Description = (form.Description ?? "").Trim();
            resource.IsRequired = form.IsRequired;
            resource.Order = form.Order;
            if (form.IsPublished)
                foreach (var problem in ResourceRules.PublishProblems(resource))
                    ModelState.AddModelError(nameof(form.IsPublished), "To publish: " + problem);
            resource.IsPublished = form.IsPublished;

            if (!ModelState.IsValid)
            {
                foreach (var key in newKeys) await _store.DeleteAsync(key);
                form.Existing = form.Id is { } existingId ? await _resources.GetAsync(existingId, includeUnpublished: true) : null;
                return await FormView(form);
            }

            if (form.Id == null) await _resources.CreateAsync(resource);
            else await _resources.SaveAsync(resource);
            foreach (var key in replacedKeys) await _store.DeleteAsync(key); // only after the record points to the new files
        }
        catch
        {
            foreach (var key in newKeys) await _store.DeleteAsync(key);
            throw;
        }

        TempData["AdminMessage"] = form.Id == null ? $"“{resource.Title}” added." : $"“{resource.Title}” saved.";
        return RedirectToAction(nameof(Index), new { lessonId = resource.LessonId });
    }

    private async Task<IActionResult> FormView(ResourceEditViewModel form)
    {
        form.Lessons = await _catalog.GetAllAsync(includeUnpublished: true);
        if (form.Id is { } id) form.Existing ??= await _resources.GetAsync(id, includeUnpublished: true);
        ViewBag.Storage = _storage;
        return View("Form", form);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var resource = await _resources.GetAsync(id, includeUnpublished: true);
        if (resource == null) return NotFound();
        var error = await _resources.DeleteAsync(resource);
        if (error != null) TempData["AdminError"] = error;
        else TempData["AdminMessage"] = $"“{resource.Title}” deleted.";
        return RedirectToAction(nameof(Index), new { lessonId = resource.LessonId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetPublished(int id, bool published)
    {
        var resource = await _resources.GetAsync(id, includeUnpublished: true);
        if (resource == null) return NotFound();
        var problems = published ? ResourceRules.PublishProblems(resource) : new List<string>();
        if (problems.Count > 0)
            TempData["AdminError"] = $"“{resource.Title}” cannot be published yet: {string.Join(" ", problems)}";
        else
        {
            resource.IsPublished = published;
            await _resources.SaveAsync(resource);
            TempData["AdminMessage"] = $"“{resource.Title}” {(published ? "published" : "unpublished")}.";
        }
        return RedirectToAction(nameof(Index), new { lessonId = resource.LessonId });
    }

    [HttpGet]
    public async Task<IActionResult> StorageCheck() => View(await _resources.CheckStorageAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteOrphans()
    {
        var count = await _resources.DeleteOrphanUploadsAsync();
        TempData["AdminMessage"] = $"{count} unused uploaded file(s) deleted.";
        return RedirectToAction(nameof(StorageCheck));
    }

    [HttpGet]
    public async Task<IActionResult> Analytics() => View(await _resources.BuildAnalyticsAsync());
}
