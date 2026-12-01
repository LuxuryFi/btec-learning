using System.Security.Claims;
using DigitalAccessibilityResearch1.Data;
using DigitalAccessibilityResearch1.Models;
using DigitalAccessibilityResearch1.Services;
using DigitalAccessibilityResearch1.Services.Ai;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;

namespace DigitalAccessibilityResearch1.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly MongoDbContext _db;
    private readonly LearningCatalog _catalog;
    private readonly UserManager<ApplicationUser> _users;

    public AdminController(MongoDbContext db, LearningCatalog catalog, UserManager<ApplicationUser> users)
    {
        _db = db;
        _catalog = catalog;
        _users = users;
    }

    private Task<bool> LessonHasAttemptsAsync(int lessonId) =>
        _db.TaskAttempts.Find(x => x.LessonId == lessonId).AnyAsync();

    [HttpGet]
    public IActionResult Index() => RedirectToAction(nameof(Lessons));

    [HttpGet]
    public async Task<IActionResult> Lessons()
    {
        var rows = await _catalog.GetRowsAsync();
        ViewBag.TotalAttempts = await _db.TaskAttempts.CountDocumentsAsync(FilterDefinition<TaskAttempt>.Empty);
        ViewBag.TotalUsers = _users.Users.Count();
        return View(rows);
    }

    [HttpGet]
    public IActionResult CreateLesson() => View("LessonForm", new LessonEditViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateLesson(LessonEditViewModel form)
    {
        if (!ModelState.IsValid) return View("LessonForm", form);
        var lesson = new Lesson { Questions = new() };
        if (!TryCopyLesson(form, lesson)) return View("LessonForm", form);
        var id = await _catalog.CreateAsync(lesson, isPublished: false);
        TempData["AdminMessage"] = "Lesson created as draft. Add questions, then publish it.";
        return RedirectToAction(nameof(Questions), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> EditLesson(int id)
    {
        var row = await _catalog.GetRowAsync(id);
        if (row == null) return NotFound();
        var lesson = LearningCatalog.ToLesson(row);
        return View("LessonForm", new LessonEditViewModel
        {
            Id = row.Id, Title = lesson.Title, Description = lesson.Description,
            Category = lesson.Category, DifficultyLevel = lesson.DifficultyLevel,
            DurationMinutes = lesson.DurationMinutes, Content = lesson.Content,
            AccessibilityTip = lesson.AccessibilityTip, IsPublished = row.IsPublished,
            LearningObjectivesText = string.Join(Environment.NewLine, lesson.LearningObjectives),
            KeyTermsText = LessonText.FormatKeyTerms(lesson.KeyTerms),
            SectionsText = LessonText.FormatSections(lesson.Sections),
            Summary = lesson.Summary,
            SelfCheckText = LessonText.FormatSelfCheck(lesson.SelfCheck),
            ReferencesText = LessonText.FormatReferences(lesson.References)
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditLesson(LessonEditViewModel form)
    {
        if (!ModelState.IsValid) return View("LessonForm", form);
        var row = await _catalog.GetRowAsync(form.Id);
        if (row == null) return NotFound();
        var lesson = LearningCatalog.ToLesson(row);
        if (!TryCopyLesson(form, lesson)) return View("LessonForm", form);
        if (form.IsPublished && lesson.Questions.Count == 0)
        {
            ModelState.AddModelError(nameof(form.IsPublished), "Add at least one question before publishing.");
            return View("LessonForm", form);
        }
        row.IsPublished = form.IsPublished;
        await _catalog.SaveAsync(row, lesson);
        TempData["AdminMessage"] = "Lesson updated.";
        return RedirectToAction(nameof(Lessons));
    }

    /// <summary>Copies the form into the lesson; returns false (with ModelState errors) if structured text is invalid.</summary>
    private bool TryCopyLesson(LessonEditViewModel form, Lesson lesson)
    {
        var errors = new List<string>();
        var keyTerms = LessonText.ParseKeyTerms(form.KeyTermsText, errors);
        var sections = LessonText.ParseSections(form.SectionsText, errors);
        var selfCheck = LessonText.ParseSelfCheck(form.SelfCheckText, errors);
        var references = LessonText.ParseReferences(form.ReferencesText, errors);
        foreach (var error in errors) ModelState.AddModelError(string.Empty, error);
        if (errors.Count > 0) return false;

        CopyLesson(form, lesson);
        lesson.KeyTerms = keyTerms;
        lesson.Sections = sections;
        lesson.Summary = (form.Summary ?? "").Trim();
        lesson.SelfCheck = selfCheck;
        lesson.References = references;
        return true;
    }

    private static void CopyLesson(LessonEditViewModel form, Lesson lesson)
    {
        lesson.Title = form.Title.Trim();
        lesson.Description = form.Description.Trim();
        lesson.Category = form.Category.Trim();
        lesson.DifficultyLevel = form.DifficultyLevel.Trim();
        lesson.DurationMinutes = form.DurationMinutes;
        lesson.Content = form.Content.Trim();
        lesson.AccessibilityTip = (form.AccessibilityTip ?? "").Trim();
        lesson.LearningObjectives = (form.LearningObjectivesText ?? "")
            .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.Trim()).Where(x => x.Length > 0).Take(30).ToList();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteLesson(int id)
    {
        var row = await _catalog.GetRowAsync(id);
        if (row == null) return NotFound();
        if (await LessonHasAttemptsAsync(id) ||
            await _db.LearningBookmarks.Find(x => x.LessonId == id).AnyAsync())
        {
            TempData["AdminError"] = "This lesson has learning history or bookmarks; unpublish it instead of deleting.";
            return RedirectToAction(nameof(Lessons));
        }
        if (await _db.LearningResources.Find(x => x.LessonId == id).AnyAsync())
        {
            TempData["AdminError"] = "This lesson has documents or videos; move or delete them under Learning resources first.";
            return RedirectToAction(nameof(Lessons));
        }
        await _catalog.DeleteAsync(id);
        TempData["AdminMessage"] = "Lesson deleted.";
        return RedirectToAction(nameof(Lessons));
    }

    [HttpGet]
    public async Task<IActionResult> Questions(int id, [FromServices] QuestionDraftService drafts)
    {
        var lesson = await _catalog.GetAsync(id, includeUnpublished: true);
        if (lesson == null) return NotFound();
        ViewBag.HasAttempts = await LessonHasAttemptsAsync(id);
        ViewBag.Drafts = await drafts.GetPendingAsync(id);
        ViewBag.AiAvailable = drafts.IsAvailable;
        return View(lesson);
    }

    // AI Quiz Generator: creates drafts only. Nothing reaches learners until an Admin saves
    // each draft through the normal question form (same validation and locking rules).
    [HttpPost, ValidateAntiForgeryToken]
    [EnableRateLimiting(AiRateLimiting.PolicyName)]
    public async Task<IActionResult> DraftQuestions(int lessonId, int count, [FromServices] QuestionDraftService drafts)
    {
        var lesson = await _catalog.GetAsync(lessonId, includeUnpublished: true);
        if (lesson == null) return NotFound();
        if (await LessonHasAttemptsAsync(lessonId))
        {
            TempData["AdminError"] = "This lesson already has quiz attempts, so questions cannot be added. Create a new lesson version instead.";
            return RedirectToAction(nameof(Questions), new { id = lessonId });
        }
        var pending = (await drafts.GetPendingAsync(lessonId)).Count;
        var room = 50 - lesson.Questions.Count - pending;
        if (room <= 0)
        {
            TempData["AdminError"] = "This lesson already has the maximum number of questions and drafts (50).";
            return RedirectToAction(nameof(Questions), new { id = lessonId });
        }

        var uid = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        var result = await drafts.GenerateAsync(uid, lesson, Math.Min(count, room), HttpContext.RequestAborted);
        if (result.Drafts.Count == 0)
            TempData["AdminError"] = "No drafts were created. " + result.FallbackMessage;
        else
            TempData["AdminMessage"] = $"{result.Drafts.Count} AI draft question(s) created" +
                (result.Rejected > 0 ? $" ({result.Rejected} rejected by validation)" : "") +
                ". Review each draft before adding it.";
        return RedirectToAction(nameof(Questions), new { id = lessonId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectDraft(int lessonId, int draftId, [FromServices] QuestionDraftService drafts)
    {
        var uid = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        TempData[await drafts.MarkAsync(lessonId, draftId, QuestionDraftStatus.Rejected, uid) ? "AdminMessage" : "AdminError"] =
            "Draft rejected.";
        return RedirectToAction(nameof(Questions), new { id = lessonId });
    }

    [HttpGet]
    public async Task<IActionResult> QuestionForm(int lessonId, [FromServices] QuestionDraftService drafts, int index = -1, int? draftId = null)
    {
        var lesson = await _catalog.GetAsync(lessonId, includeUnpublished: true);
        if (lesson == null) return NotFound();
        ViewBag.LessonTitle = lesson.Title;
        if (index == -1 && draftId.HasValue)
        {
            var draft = await drafts.GetPendingAsync(lessonId, draftId.Value);
            if (draft == null) return NotFound();
            var d = draft.Question;
            var fb = Enumerable.Range(0, 4).Select(i => d.OptionExplanations.ElementAtOrDefault(i) ?? "").ToArray();
            ViewBag.FromDraft = true;
            return View(new QuestionEditViewModel
            {
                LessonId = lessonId, Index = -1, DraftId = draft.Id, Text = d.Text,
                OptionA = d.Options[0], OptionB = d.Options[1], OptionC = d.Options[2], OptionD = d.Options[3],
                CorrectOption = d.CorrectOption, Explanation = d.Explanation,
                FeedbackA = fb[0], FeedbackB = fb[1], FeedbackC = fb[2], FeedbackD = fb[3]
            });
        }
        if (index == -1) return View(new QuestionEditViewModel { LessonId = lessonId, Index = -1 });
        if (index < 0 || index >= lesson.Questions.Count) return NotFound();
        var q = lesson.Questions[index];
        if (q.Options.Count != 4) return BadRequest("This question needs four answer options.");
        var feedback = Enumerable.Range(0, 4).Select(i => q.OptionExplanations.ElementAtOrDefault(i) ?? "").ToArray();
        return View(new QuestionEditViewModel
        {
            LessonId = lessonId, Index = index, Text = q.Text,
            OptionA = q.Options[0], OptionB = q.Options[1], OptionC = q.Options[2], OptionD = q.Options[3],
            CorrectOption = q.CorrectOption, Explanation = q.Explanation,
            FeedbackA = feedback[0], FeedbackB = feedback[1], FeedbackC = feedback[2], FeedbackD = feedback[3]
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveQuestion(QuestionEditViewModel form, [FromServices] QuestionDraftService drafts)
    {
        var row = await _catalog.GetRowAsync(form.LessonId);
        if (row == null) return NotFound();
        var lesson = LearningCatalog.ToLesson(row);
        ViewBag.LessonTitle = lesson.Title;
        if (form.Index < -1 || form.Index >= lesson.Questions.Count)
            ModelState.AddModelError(nameof(form.Index), "Invalid question position.");
        if (form.Index == -1 && lesson.Questions.Count >= 50)
            ModelState.AddModelError("", "Maximum 50 questions per lesson.");
        var hasHistory = await LessonHasAttemptsAsync(form.LessonId);
        var options = new List<string> { form.OptionA ?? "", form.OptionB ?? "", form.OptionC ?? "", form.OptionD ?? "" };
        if (hasHistory)
        {
            if (form.Index == -1) ModelState.AddModelError("", "Create a new lesson version to add questions after students have taken the quiz.");
            else if (form.Index >= 0 && form.Index < lesson.Questions.Count)
            {
                var existing = lesson.Questions[form.Index];
                if (existing.Text != form.Text || !existing.Options.SequenceEqual(options) || existing.CorrectOption != form.CorrectOption)
                    ModelState.AddModelError("", "Quiz attempts already exist. You may update explanations only, not the questions, answer options or correct answer.");
            }
        }
        if (!ModelState.IsValid)
        {
            ViewBag.FromDraft = form.DraftId.HasValue;
            return View("QuestionForm", form);
        }
        var q = new QuizQuestion
        {
            Text = form.Text.Trim(), Options = options.Select(x => x.Trim()).ToList(),
            CorrectOption = form.CorrectOption, Explanation = form.Explanation.Trim(),
            OptionExplanations = new() { (form.FeedbackA ?? "").Trim(), (form.FeedbackB ?? "").Trim(), (form.FeedbackC ?? "").Trim(), (form.FeedbackD ?? "").Trim() }
        };
        if (form.Index == -1) lesson.Questions.Add(q);
        else lesson.Questions[form.Index] = q;
        await _catalog.SaveAsync(row, lesson);
        if (form.Index == -1 && form.DraftId.HasValue)
            await drafts.MarkAsync(form.LessonId, form.DraftId.Value, QuestionDraftStatus.Accepted, User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "");
        TempData["AdminMessage"] = form.DraftId.HasValue ? "AI draft reviewed and added to the question bank." : "Question saved.";
        return RedirectToAction(nameof(Questions), new { id = form.LessonId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteQuestion(int lessonId, int index)
    {
        var row = await _catalog.GetRowAsync(lessonId);
        if (row == null) return NotFound();
        var lesson = LearningCatalog.ToLesson(row);
        if (index < 0 || index >= lesson.Questions.Count) return NotFound();
        if (await LessonHasAttemptsAsync(lessonId))
        {
            TempData["AdminError"] = "Cannot delete questions from a lesson with saved attempts.";
            return RedirectToAction(nameof(Questions), new { id = lessonId });
        }
        lesson.Questions.RemoveAt(index);
        if (lesson.Questions.Count == 0) row.IsPublished = false;
        await _catalog.SaveAsync(row, lesson);
        TempData["AdminMessage"] = "Question removed.";
        return RedirectToAction(nameof(Questions), new { id = lessonId });
    }

    [HttpGet]
    public async Task<IActionResult> FeedbackDashboard()
    {
        var attempts = await _db.TaskAttempts.Find(x => x.TotalQuestions > 0).ToListAsync();
        var lessons = await _catalog.GetAllAsync(includeUnpublished: true);
        var names = lessons.ToDictionary(x => x.Id, x => x.Title);
        var rated = attempts.Where(x => x.EaseOfUseRating is >= 1 and <= 5).ToList();
        var model = new FeedbackSummaryViewModel
        {
            Attempts = attempts.Count,
            Responses = attempts.Count(x => x.EaseOfUseRating.HasValue || !string.IsNullOrWhiteSpace(x.StudentFeedback)),
            Ratings = rated.Count,
            AverageRating = rated.Count == 0 ? 0 : rated.Average(x => x.EaseOfUseRating!.Value),
            Distribution = Enumerable.Range(1, 5).Select(v => rated.Count(x => x.EaseOfUseRating == v)).ToArray()
        };
        foreach (var group in attempts.GroupBy(x => x.LessonId))
        {
            var gRated = group.Where(x => x.EaseOfUseRating is >= 1 and <= 5).ToList();
            model.Lessons.Add(new LessonFeedbackViewModel
            {
                Title = names.GetValueOrDefault(group.Key) ?? $"Lesson {group.Key}",
                Responses = group.Count(x => x.EaseOfUseRating.HasValue || !string.IsNullOrWhiteSpace(x.StudentFeedback)),
                Ratings = gRated.Count, AverageRating = gRated.Count == 0 ? 0 : gRated.Average(x => x.EaseOfUseRating!.Value),
                LowRatings = gRated.Count(x => x.EaseOfUseRating <= 2)
            });
        }
        var keywords = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Keyboard and navigation"] = new[] { "keyboard", "focus", "navigate", "navigation", "bàn phím" },
            ["Readability and fonts"] = new[] { "font", "text", "readability", "small", "chữ" },
            ["Contrast and colours"] = new[] { "contrast", "colour", "color", "màu" },
            ["Audio and speech"] = new[] { "audio", "speech", "voice", "âm thanh" },
            ["Quiz and time"] = new[] { "quiz", "question", "timer", "time", "câu hỏi" }
        };
        var comments = attempts.Select(x => x.StudentFeedback).Where(x => !string.IsNullOrWhiteSpace(x)).ToList();
        foreach (var group in keywords)
            model.Themes.Add(new FeedbackThemeViewModel
            {
                Name = group.Key,
                Mentions = comments.Count(comment => group.Value.Any(word => comment!.Contains(word, StringComparison.OrdinalIgnoreCase)))
            });
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Users()
    {
        var accounts = _users.Users.OrderBy(x => x.Email).ToList();
        var rows = new List<UserRoleViewModel>();
        foreach (var account in accounts)
        {
            var roles = await _users.GetRolesAsync(account);
            rows.Add(new UserRoleViewModel
            {
                Id = account.Id.ToString(), Email = account.Email ?? account.UserName ?? "",
                Roles = string.Join(", ", roles), IsAdmin = roles.Contains("Admin")
            });
        }
        return View(rows);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetAdmin(string id, bool enabled)
    {
        var account = await _users.FindByIdAsync(id);
        if (account == null) return NotFound();
        if (!enabled && id == User.FindFirstValue(ClaimTypes.NameIdentifier))
        {
            TempData["AdminError"] = "You cannot remove your own Admin role.";
            return RedirectToAction(nameof(Users));
        }
        var result = enabled ? await _users.AddToRoleAsync(account, "Admin") : await _users.RemoveFromRoleAsync(account, "Admin");
        TempData[result.Succeeded ? "AdminMessage" : "AdminError"] = result.Succeeded
            ? "Role updated." : string.Join("; ", result.Errors.Select(x => x.Description));
        return RedirectToAction(nameof(Users));
    }
}
