using System;
using System.Collections.Generic;
using System.Text;
using System.Linq;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.Tasks;
using DigitalAccessibilityResearch1.Data;
using DigitalAccessibilityResearch1.Models;
using DigitalAccessibilityResearch1.Services;
using DigitalAccessibilityResearch1.Services.Ai;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;

namespace DigitalAccessibilityResearch1.Controllers
{
    [Authorize]
    public class LearningController : Controller
    {
        private readonly MongoDbContext _db;
        private readonly LearningCatalog _catalog;
        private readonly LearningProgressService _progress;

        public LearningController(MongoDbContext db, LearningCatalog catalog, LearningProgressService progress)
        {
            _db = db;
            _catalog = catalog;
            _progress = progress;
        }

        private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search, string? category)
        {
            var userId = CurrentUserId;

            var attempts = await _db.TaskAttempts
                .Find(x => x.UserId == userId)
                .ToListAsync();

            ViewBag.Attempts = attempts;
            ViewBag.Search = search ?? "";
            ViewBag.Category = category ?? "";

            var allLessons = await _catalog.GetAllAsync();
            ViewBag.Categories = allLessons.Select(x => x.Category).Distinct().OrderBy(x => x).ToList();
            ViewBag.TotalLessons = allLessons.Count;
            var results = allLessons.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(search))
                results = results.Where(x =>
                    x.Title.Contains(search,
                        StringComparison.OrdinalIgnoreCase)
                    || x.Description.Contains(search,
                        StringComparison.OrdinalIgnoreCase));

            if (!string.IsNullOrWhiteSpace(category))
                results = results.Where(x => x.Category == category);

            return View(results.ToList());
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id, [FromServices] LearningPathService path)
        {
            var lesson = await _catalog.GetAsync(id);
            if (lesson == null) return NotFound();

            var uid = CurrentUserId;
            if (!string.IsNullOrEmpty(uid))
            {
                // Read the saved position before recording this visit, then offer it as a link.
                ViewBag.Resume = await path.GetResumeAsync(uid, id);
                await path.RecordVisitAsync(uid, id);
            }
            return View(lesson);
        }

        // Continue Learning: the browser reports the last lesson part the learner reached.
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveProgress(int lessonId, string? anchor, string? label, [FromServices] LearningPathService path)
        {
            var uid = CurrentUserId;
            if (string.IsNullOrEmpty(uid)) return Challenge();
            if (await _catalog.GetAsync(lessonId) == null) return NotFound();
            return await path.SaveAnchorAsync(uid, lessonId, anchor, label) ? NoContent() : BadRequest();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitAnswer(
            int lessonId,
            List<int> answers,
            int? durationSeconds,
            int? easeOfUseRating,
            string? studentFeedback)
        {
            var lesson = await _catalog.GetAsync(lessonId);

            if (lesson == null)
                return NotFound();

            // Do not accept missing answers or values outside A-D.
            if (!QuizScoring.AreAnswersValid(lesson, answers))
            {
                TempData["QuizError"] = "Please answer all questions.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = lessonId });
            }

            var result = QuizScoring.Grade(lesson, answers);
            var feedback = studentFeedback?.Trim();

            var attempt = new TaskAttempt
            {
                Id = await _db.NextIdAsync("TaskAttempts"),
                LessonId = lesson.Id,
                TaskName = lesson.Title,
                SelectedAnswer = JsonSerializer.Serialize(answers),
                CorrectCount = result.Correct,
                TotalQuestions = result.Total,
                IsCorrect = result.IsPerfect,
                Score = result.Score,

                DurationSeconds = durationSeconds is >= 0 and <= 7200
                    ? durationSeconds : null,

                EaseOfUseRating = easeOfUseRating is >= 1 and <= 5
                    ? easeOfUseRating : null,

                StudentFeedback = string.IsNullOrWhiteSpace(feedback)
                    ? null
                    : feedback[..Math.Min(500, feedback.Length)],

                CompletedAtUtc = DateTime.UtcNow,
                UserId = CurrentUserId
            };

            await _db.TaskAttempts.InsertOneAsync(attempt);

            TempData["QuizScore"] = result.Score;
            TempData["QuizCorrect"] = result.Correct;
            TempData["QuizAnswers"] =
                JsonSerializer.Serialize(answers);
            TempData["QuizDuration"] = attempt.DurationSeconds;
            TempData["QuizAttemptId"] = attempt.Id;

            return RedirectToAction(
                nameof(Details),
                new { id = lessonId });
        }

        [HttpGet]
        public async Task<IActionResult> ExportCsv()
        {
            var userId = CurrentUserId;

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var attempts = await _db.TaskAttempts
                .Find(x => x.UserId == userId)
                .SortByDescending(x => x.CompletedAtUtc)
                .ToListAsync();

            static string Csv(string? value) =>
                "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";

            var sb = new StringBuilder(
                "Lesson,Correct,Total,Score,Seconds,EaseOfUse,CompletedUtc\r\n");

            foreach (var a in attempts)
                sb.AppendLine(string.Join(",",
                    Csv(a.TaskName),
                    a.CorrectCount,
                    a.TotalQuestions,
                    a.Score,
                    a.DurationSeconds?.ToString() ?? "",
                    a.EaseOfUseRating?.ToString() ?? "",
                    Csv(a.CompletedAtUtc.ToString("O"))));

            return File(
                new UTF8Encoding(true).GetBytes(sb.ToString()),
                "text/csv",
                "my-learning.csv");
        }

        [HttpGet]
        public async Task<IActionResult> MyLearning()
        {
            var userId = CurrentUserId;

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var attempts = await _db.TaskAttempts
                .Find(x => x.UserId == userId)
                .SortByDescending(x => x.CompletedAtUtc)
                .ToListAsync();

            return View(attempts);
        }

        [HttpGet]
        public async Task<IActionResult> Bookmarks()
        {
            var uid = CurrentUserId ?? "";
            var bookmarks = await _db.LearningBookmarks
                .Find(x => x.UserId == uid)
                .SortByDescending(x => x.UpdatedAtUtc)
                .ToListAsync();
            ViewBag.Lessons = await _catalog.GetAllAsync();
            var momentResourceIds = bookmarks.SelectMany(b => b.Moments ?? new()).Select(m => m.ResourceId).Distinct().ToList();
            ViewBag.Resources = momentResourceIds.Count == 0 ? new List<LearningResource>()
                : await _db.LearningResources.Find(Builders<LearningResource>.Filter.In(x => x.Id, momentResourceIds)
                    & Builders<LearningResource>.Filter.Eq(x => x.IsPublished, true)).ToListAsync();
            return View(bookmarks);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveBookmark(int lessonId, string? notes, string? returnTo)
        {
            var lesson = await _catalog.GetAsync(lessonId);
            if (lesson == null) return NotFound();
            var uid = CurrentUserId;
            if (string.IsNullOrEmpty(uid)) return Challenge();

            var trimmed = (notes ?? "").Trim();
            trimmed = trimmed[..Math.Min(1500, trimmed.Length)];

            var existing = await _db.LearningBookmarks
                .Find(x => x.UserId == uid && x.LessonId == lessonId)
                .FirstOrDefaultAsync();
            if (existing == null)
            {
                await _db.LearningBookmarks.InsertOneAsync(new LearningBookmark
                {
                    Id = await _db.NextIdAsync("LearningBookmarks"),
                    UserId = uid,
                    LessonId = lessonId,
                    Notes = trimmed,
                    UpdatedAtUtc = DateTime.UtcNow
                });
            }
            else
            {
                await _db.LearningBookmarks.UpdateOneAsync(
                    x => x.Id == existing.Id,
                    Builders<LearningBookmark>.Update
                        .Set(x => x.Notes, trimmed)
                        .Set(x => x.UpdatedAtUtc, DateTime.UtcNow));
            }

            TempData["BookmarkMessage"] = "Lesson and notes saved.";
            return returnTo == "Bookmarks" ? RedirectToAction(nameof(Bookmarks)) : RedirectToAction(nameof(Details), new { id = lessonId });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveBookmark(int lessonId)
        {
            var uid = CurrentUserId;
            if (!string.IsNullOrEmpty(uid))
                await _db.LearningBookmarks.DeleteOneAsync(x => x.UserId == uid && x.LessonId == lessonId);
            return RedirectToAction(nameof(Bookmarks));
        }

        [HttpGet]
        public async Task<IActionResult> Achievements(
            [FromServices] LoginStreakService streakService)
        {
            var uid = CurrentUserId;
            if (string.IsNullOrWhiteSpace(uid)) return Challenge();
            var attempts = await _progress.GetQuizAttemptsAsync(uid);
            var lessons = await _catalog.GetAllAsync();
            var streak = await streakService.GetSummaryAsync(uid);
            return View(LearningProgressService.BuildAchievements(lessons, attempts, streak));
        }

        [HttpGet]
        public async Task<IActionResult> Recommendations([FromServices] LearningPathService path)
        {
            var uid = CurrentUserId;
            if (string.IsNullOrWhiteSpace(uid)) return Challenge();
            return View(await path.BuildAsync(uid));
        }

        [HttpGet]
        public async Task<IActionResult> Insights()
        {
            var uid = CurrentUserId;
            if (uid == null) return Challenge();
            var lessons = await _catalog.GetAllAsync();
            var attempts = await _progress.GetQuizAttemptsAsync(uid);
            return View(LearningProgressService.BuildInsights(lessons, attempts));
        }

        // Review a saved attempt. Only the owner can open it; other ids return 404.
        [HttpGet]
        public async Task<IActionResult> Attempt(int id)
        {
            var uid = CurrentUserId;
            if (string.IsNullOrEmpty(uid)) return Challenge();
            var loaded = await LoadAttemptAsync(uid, id);
            if (loaded == null) return NotFound();
            var (attempt, lesson, answers) = loaded.Value;

            return View(new AttemptReviewViewModel
            {
                Attempt = attempt,
                Passed = LearningProgressService.IsPassed(attempt.Score),
                Review = new AnswerReviewModel { Lesson = lesson, Answers = answers, AttemptId = attempt.Id }
            });
        }

        // AI explanation of one incorrect answer in a saved attempt. The question and the
        // learner's choice are read from the stored attempt, never trusted from the form.
        [HttpPost, ValidateAntiForgeryToken]
        [EnableRateLimiting(AiRateLimiting.PolicyName)]
        public async Task<IActionResult> ExplainAnswer(
            int attemptId, int questionIndex,
            [FromServices] AnswerExplanationService explainer)
        {
            var uid = CurrentUserId;
            if (string.IsNullOrEmpty(uid)) return Challenge();
            var loaded = await LoadAttemptAsync(uid, attemptId);
            if (loaded == null) return NotFound();
            var (attempt, lesson, answers) = loaded.Value;
            if (questionIndex < 0 || questionIndex >= lesson.Questions.Count) return BadRequest();
            if (answers[questionIndex] == lesson.Questions[questionIndex].CorrectOption) return BadRequest();

            var result = await explainer.ExplainAsync(uid, lesson, questionIndex, answers[questionIndex], HttpContext.RequestAborted);
            result.AttemptId = attempt.Id;
            result.RelatedLessons = (await _catalog.GetAllAsync())
                .Where(l => l.Id != lesson.Id && l.Category == lesson.Category)
                .Take(2).ToList();

            return IsFetch ? PartialView("_AiExplanation", result) : View(result);
        }

        // Plain-language version of the lesson (AI). The original lesson is never replaced.
        [HttpPost, ValidateAntiForgeryToken]
        [EnableRateLimiting(AiRateLimiting.PolicyName)]
        public async Task<IActionResult> Simplify(int id, [FromServices] LessonAssistantService assistant)
        {
            var uid = CurrentUserId;
            if (string.IsNullOrEmpty(uid)) return Challenge();
            var lesson = await _catalog.GetAsync(id);
            if (lesson == null) return NotFound();

            var result = await assistant.SimplifyAsync(uid, lesson, HttpContext.RequestAborted);
            return IsFetch ? PartialView("_SimplifiedLesson", result) : View(result);
        }

        // Lesson-scoped AI tutor. Questions are not stored; only usage metadata is logged.
        [HttpPost, ValidateAntiForgeryToken]
        [EnableRateLimiting(AiRateLimiting.PolicyName)]
        public async Task<IActionResult> AskTutor(int id, string? question, [FromServices] LessonAssistantService assistant)
        {
            var uid = CurrentUserId;
            if (string.IsNullOrEmpty(uid)) return Challenge();
            var lesson = await _catalog.GetAsync(id);
            if (lesson == null) return NotFound();
            if (!LessonAssistantService.IsValidQuestion(question))
            {
                Response.StatusCode = StatusCodes.Status400BadRequest;
                return Content($"Please enter a question of {LessonAssistantService.MinQuestionLength}–{LessonAssistantService.MaxQuestionLength} characters.");
            }

            var result = await assistant.AskAsync(uid, lesson, question!, await _catalog.GetAllAsync(), HttpContext.RequestAborted);
            return IsFetch ? PartialView("_TutorAnswer", result) : View(result);
        }

        private bool IsFetch => Request.Headers["X-Requested-With"] == "fetch";

        private async Task<(TaskAttempt Attempt, Lesson Lesson, List<int> Answers)?> LoadAttemptAsync(string userId, int attemptId)
        {
            var attempt = await _progress.GetAttemptForUserAsync(userId, attemptId);
            if (attempt == null || attempt.TotalQuestions == 0) return null;
            var lesson = await _catalog.GetAsync(attempt.LessonId, includeUnpublished: true);
            if (lesson == null || !LearningProgressService.TryReadAnswers(attempt, lesson, out var answers)) return null;
            return (attempt, lesson, answers);
        }
    }
}
