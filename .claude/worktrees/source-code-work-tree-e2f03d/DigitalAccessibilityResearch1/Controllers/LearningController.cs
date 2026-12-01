
using System;
using System.Collections.Generic;
using System.Text;
using System.Linq;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.Tasks;
using DigitalAccessibilityResearch1.Models;
using DigitalAccessibilityResearch1.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DigitalAccessibilityResearch1.Controllers
{
    [Authorize]
    public class LearningController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly LearningCatalog _catalog;

        public LearningController(ApplicationDbContext context, LearningCatalog catalog)
        {
            _context = context;
            _catalog = catalog;
        }

        // Helper keeps the sample questions easy to read and edit.
        private static QuizQuestion Q(
            string text, string a, string b, string c, string d,
            int correct, string explanation) => new QuizQuestion
            {
                Text = text,
                Options = new List<string> { a, b, c, d },
                CorrectOption = correct,
                Explanation = explanation
            };

        private static readonly List<Lesson> Lessons = new()
        {
            new Lesson
            {
                Id = 1,
                Title = "Introduction to Digital Accessibility",
                Description = "Learn what digital accessibility means and why it matters.",
                Category = "Accessibility Fundamentals",
                DurationMinutes = 10,
                Content = "Digital accessibility means that websites, learning materials and online services can be used by people with different abilities. Accessible platforms support students who use assistive technologies, keyboards, captions or larger text. Good accessibility improves access to information and reduces unnecessary barriers, but its impact on learning performance should be evaluated using real evidence.",
                LearningObjectives = new()
                {
                    "Define digital accessibility",
                    "Recognise common barriers",
                    "Identify inclusive learning features"
                },
                AccessibilityTip = "Try navigating this quiz with Tab, Shift+Tab and Space.",
                Questions = new()
                {
                    Q("What is the main goal of digital accessibility?",
                      "Use more colours",
                      "Make digital content usable by different people",
                      "Remove learning tasks",
                      "Use only one device",
                      1, "Accessibility aims to make digital content usable for diverse users."),

                    Q("Who can benefit from accessible learning platforms?",
                      "Only teachers",
                      "Only students with disabilities",
                      "Only developers",
                      "A wide range of students",
                      3, "Accessible design can help many people in different situations."),

                    Q("Which feature helps students access spoken video content?",
                      "Captions", "Tiny fonts", "Hidden buttons", "Autoplay",
                      0, "Captions provide a text alternative to spoken audio."),

                    Q("Which is an accessibility barrier?",
                      "Clear headings",
                      "Keyboard-friendly buttons",
                      "Images without useful alternative text",
                      "Readable instructions",
                      2, "Meaningful images need appropriate text alternatives."),

                    Q("What does alternative text describe?",
                      "The website password",
                      "The meaning of an image",
                      "The internet speed",
                      "The screen size",
                      1, "Alt text communicates relevant image information."),

                    Q("Why should form inputs have labels?",
                      "To make forms longer",
                      "To hide questions",
                      "To change the browser",
                      "To explain what information is needed",
                      3, "Labels identify controls for everyone, including assistive technology users."),

                    Q("Which is a good practice for instructions?",
                      "Use clear, simple language",
                      "Use unexplained abbreviations",
                      "Use colour only",
                      "Remove all headings",
                      0, "Clear language makes tasks easier to understand."),

                    Q("What is a screen reader?",
                      "A printer",
                      "A keyboard",
                      "Software that presents screen content as speech or braille",
                      "A video camera",
                      2, "Screen readers help users access digital content."),

                    Q("Which choice supports inclusive assessment?",
                      "Unclear error messages",
                      "Accessible question controls",
                      "Mouse-only submission",
                      "Unlabelled inputs",
                      1, "Accessible controls make assessment easier to operate."),

                    Q("How should accessibility improvements be evaluated?",
                      "Only by appearance",
                      "Only by file size",
                      "By guessing",
                      "By testing with users and measuring outcomes",
                      3, "User testing and outcomes provide evidence of accessibility.")
                }
            },

            new Lesson
            {
                Id = 2,
                Title = "Readable Text and Colour Contrast",
                Description = "Understand how text size and contrast affect readability.",
                Category = "Visual Accessibility",
                DurationMinutes = 8,
                Content = "Readable content uses clear text, useful headings, comfortable spacing and sufficient contrast between foreground and background. Users should be able to zoom without losing content or controls. WCAG recommends a minimum contrast ratio of 4.5:1 for normal text and 3:1 for large text at Level AA, with exceptions. Do not use colour as the only way to communicate important information.",
                LearningObjectives = new()
                {
                    "Identify readable text",
                    "Explain contrast",
                    "Recognise why zoom and spacing matter"
                },
                AccessibilityTip = "Use the A+ display setting or browser zoom and check whether text remains usable.",
                Questions = new()
                {
                    Q("What improves text readability?",
                      "Tiny text", "Clear fonts and spacing",
                      "Low contrast", "Crowded paragraphs",
                      1, "Clear typography and spacing support reading."),

                    Q("What is colour contrast?",
                      "Number of images", "Text length",
                      "Difference in brightness between colours", "Browser speed",
                      2, "Contrast helps distinguish text from its background."),

                    Q("What is the WCAG AA minimum contrast ratio for normal text?",
                      "4.5:1", "1:1", "2:1", "3:1",
                      0, "WCAG AA generally requires 4.5:1 for normal text."),

                    Q("What is the WCAG AA minimum contrast ratio for large text?",
                      "1:1", "2:1", "4.5:1", "3:1",
                      3, "Large text generally requires at least 3:1."),

                    Q("Why should students be able to zoom?",
                      "To hide navigation", "To make content easier to read",
                      "To delete text", "To prevent scrolling",
                      1, "Zoom supports users who need larger content."),

                    Q("Which colour combination is likely harder to read?",
                      "Dark text on white", "Black on light yellow",
                      "Light grey text on white", "White on dark blue",
                      2, "Very similar colours often have insufficient contrast."),

                    Q("Why should information not rely on colour alone?",
                      "Some users may not distinguish colours",
                      "Colour is always wrong", "Images are forbidden",
                      "Fonts cannot change",
                      0, "Colour-only cues can exclude some users."),

                    Q("What makes a long page easier to scan?",
                      "No paragraphs", "One large block",
                      "Random font changes", "Meaningful headings",
                      3, "Headings organise content and support navigation."),

                    Q("What should happen when text is enlarged?",
                      "Buttons disappear", "Content remains usable",
                      "Text overlaps everything", "Navigation stops working",
                      1, "Responsive layouts should accommodate larger text."),

                    Q("Which is a good way to test readability?",
                      "Guess from the logo", "Disable all controls",
                      "Check zoom and contrast with users", "Use the smallest font",
                      2, "Testing reveals practical reading barriers.")
                }
            },

            new Lesson
            {
                Id = 3,
                Title = "Keyboard Navigation",
                Description = "Learn how to move through a website without a mouse.",
                Category = "Navigation Accessibility",
                DurationMinutes = 8,
                Content = "Many people use a keyboard or keyboard-like assistive device. Tab usually moves focus forward, while Shift+Tab moves backwards. Enter activates links and buttons; Space activates buttons and can select radio buttons. Interactive elements should have a visible focus indicator and follow a logical order. A user should not become trapped inside a component.",
                LearningObjectives = new()
                {
                    "Use basic navigation keys",
                    "Recognise keyboard focus",
                    "Identify keyboard barriers"
                },
                AccessibilityTip = "Complete the quiz without a mouse and watch the focus outline.",
                Questions = new()
                {
                    Q("Which key usually moves focus forward?",
                      "Tab", "Caps Lock", "Print Screen", "Pause",
                      0, "Tab moves through interactive elements."),

                    Q("Which keys usually move focus backward?",
                      "Ctrl+C", "Alt+F4", "Shift+Tab", "Ctrl+P",
                      2, "Shift+Tab moves focus to the previous control."),

                    Q("Which key usually activates a focused link?",
                      "Escape", "Enter", "F1", "Backspace",
                      1, "Enter activates a focused link."),

                    Q("Which key can activate a focused button?",
                      "Caps Lock", "Num Lock", "Insert", "Space",
                      3, "Space can activate native buttons."),

                    Q("What is a focus indicator?",
                      "A visible outline or highlight on the active control",
                      "A loading animation", "A page title", "A video caption",
                      0, "Focus indicators show where keyboard interaction will happen."),

                    Q("What is a keyboard trap?",
                      "A shortcut list", "A typing exercise",
                      "A component users cannot leave with the keyboard",
                      "A password field",
                      2, "Users must be able to move focus out of interactive components."),

                    Q("What should the focus order follow?",
                      "Random positions",
                      "A logical reading and interaction order",
                      "Only the footer", "Alphabetical button names",
                      1, "Logical order supports efficient navigation."),

                    Q("Which HTML element is usually keyboard accessible by default?",
                      "A plain div", "A span", "A paragraph", "A button",
                      3, "Native buttons have built-in keyboard behaviour."),

                    Q("Why is a skip link helpful?",
                      "It lets users bypass repeated navigation",
                      "It removes all headings", "It hides forms",
                      "It changes font colour",
                      0, "Skip links help keyboard users reach main content faster."),

                    Q("How can you test keyboard accessibility?",
                      "Use only the mouse", "Close the browser",
                      "Navigate with Tab, Shift+Tab, Enter and Space",
                      "Turn off the monitor",
                      2, "Keyboard testing reveals focus and interaction issues.")
                }
            }
        };

        public static IReadOnlyList<Lesson> SeedLessons => Lessons;

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search, string? category)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            var attempts = await _context.TaskAttempts
                .AsNoTracking()
                .Where(x => x.UserId == userId)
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
        public async Task<IActionResult> Details(int id)
        {
            var lesson = await _catalog.GetAsync(id);

            return lesson == null
                ? NotFound()
                : View(lesson);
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
            if (answers.Count != lesson.Questions.Count ||
                answers.Any(a => a < 0 || a > 3))
            {
                TempData["QuizError"] = "Please answer all questions.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = lessonId });
            }

            int correct = lesson.Questions
                .Select((q, i) => q.CorrectOption == answers[i])
                .Count(x => x);

            int score = (int)Math.Round(
                correct * 100.0 / lesson.Questions.Count);

            var attempt = new TaskAttempt
            {
                LessonId = lesson.Id,
                TaskName = lesson.Title,
                SelectedAnswer = JsonSerializer.Serialize(answers),
                CorrectCount = correct,
                TotalQuestions = lesson.Questions.Count,
                IsCorrect = correct == lesson.Questions.Count,
                Score = score,

                DurationSeconds = durationSeconds is >= 0 and <= 7200
                    ? durationSeconds : null,

                EaseOfUseRating = easeOfUseRating is >= 1 and <= 5
                    ? easeOfUseRating : null,

                StudentFeedback = string.IsNullOrWhiteSpace(studentFeedback)
                    ? null
                    : studentFeedback.Trim()
                        [..Math.Min(500, studentFeedback.Trim().Length)],

                CompletedAtUtc = DateTime.UtcNow,
                UserId = User.FindFirstValue(
                    ClaimTypes.NameIdentifier)
            };

            _context.TaskAttempts.Add(attempt);
            await _context.SaveChangesAsync();

            TempData["QuizScore"] = score;
            TempData["QuizCorrect"] = correct;
            TempData["QuizAnswers"] =
                JsonSerializer.Serialize(answers);
            TempData["QuizDuration"] = attempt.DurationSeconds;

            return RedirectToAction(
                nameof(Details),
                new { id = lessonId });
        }

        [HttpGet]
        public async Task<IActionResult> ExportCsv()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var attempts = await _context.TaskAttempts
                .AsNoTracking()
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.CompletedAtUtc)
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
            string? userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var attempts = await _context.TaskAttempts
                .AsNoTracking()
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.CompletedAtUtc)
                .ToListAsync();

            return View(attempts);
        }

        [HttpGet]
        public async Task<IActionResult> Bookmarks()
        {
            var uid = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            var bookmarks = await _context.LearningBookmarks.AsNoTracking().Where(x => x.UserId == uid).OrderByDescending(x => x.UpdatedAtUtc).ToListAsync();
            ViewBag.Lessons = await _catalog.GetAllAsync();
            return View(bookmarks);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveBookmark(int lessonId, string? notes, string? returnTo)
        {
            var lesson = await _catalog.GetAsync(lessonId);
            if (lesson == null) return NotFound();
            var uid = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(uid)) return Challenge();
            var existing = await _context.LearningBookmarks.FirstOrDefaultAsync(x => x.UserId == uid && x.LessonId == lessonId);
            if (existing == null) { existing = new LearningBookmark { UserId = uid, LessonId = lessonId }; _context.LearningBookmarks.Add(existing); }
            existing.Notes = (notes ?? "").Trim()[..Math.Min(1500, (notes ?? "").Trim().Length)];
            existing.UpdatedAtUtc = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            TempData["BookmarkMessage"] = "Lesson and notes saved.";
            return returnTo == "Bookmarks" ? RedirectToAction(nameof(Bookmarks)) : RedirectToAction(nameof(Details), new { id = lessonId });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveBookmark(int lessonId)
        {
            var uid = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var existing = await _context.LearningBookmarks.FirstOrDefaultAsync(x => x.UserId == uid && x.LessonId == lessonId);
            if (existing != null) { _context.LearningBookmarks.Remove(existing); await _context.SaveChangesAsync(); }
            return RedirectToAction(nameof(Bookmarks));
        }

        [HttpGet]
        public async Task<IActionResult> Achievements(
            [FromServices] LoginStreakService streakService)
        {
            var uid = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(uid)) return Challenge();
            var attempts = await _context.TaskAttempts.AsNoTracking()
                .Where(x => x.UserId == uid && x.TotalQuestions > 0)
                .ToListAsync();
            var lessons = await _catalog.GetAllAsync();
            var ids = lessons.Select(x => x.Id).ToHashSet();
            var attempted = attempts.Select(x => x.LessonId).Where(ids.Contains).Distinct().Count();
            var passed = attempts.Where(x => x.Score >= 70).Select(x => x.LessonId)
                .Where(ids.Contains).Distinct().Count();
            var streak = await streakService.GetSummaryAsync(uid);
            return View(new AchievementsPageViewModel
            {
                TotalAttempts = attempts.Count,
                TotalLessons = lessons.Count,
                AttemptedLessons = attempted,
                PassedLessons = passed,
                PerfectScore = attempts.Any(x => x.Score == 100),
                Streak = streak
            });
        }

        [HttpGet]
        public async Task<IActionResult> Recommendations()
        {
            var uid = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var attempts = await _context.TaskAttempts.AsNoTracking().Where(x => x.UserId == uid && x.TotalQuestions > 0).ToListAsync();
            var lessons = await _catalog.GetAllAsync();
            var items = lessons.Select(l => new { Lesson = l, Latest = attempts.Where(a => a.LessonId == l.Id).OrderByDescending(a => a.CompletedAtUtc).FirstOrDefault() })
                .OrderBy(x => x.Latest == null ? 0 : x.Latest.Score < 70 ? 1 : 2)
                .ThenBy(x => x.Latest?.Score ?? 0).ToList();
            ViewBag.RecommendationScores = items.ToDictionary(x => x.Lesson.Id, x => (int?)x.Latest?.Score);
            return View(items.Select(x => x.Lesson).ToList());
        }
        [HttpGet]
        public async Task<IActionResult> Insights()
        {
            var uid = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (uid == null) return Challenge();
            var lessons = await _catalog.GetAllAsync();
            var attempts = await _context.TaskAttempts.AsNoTracking()
                .Where(x => x.UserId == uid && x.TotalQuestions > 0)
                .ToListAsync();
            var results = new List<LessonInsightViewModel>();
            foreach (var lesson in lessons)
            {
                var history = attempts.Where(x => x.LessonId == lesson.Id).ToList();
                var row = new LessonInsightViewModel
                {
                    LessonId = lesson.Id,
                    Title = lesson.Title,
                    AttemptCount = history.Count,
                    AverageScore = history.Count == 0 ? 0 : history.Average(x => x.Score),
                    AverageSeconds = history.Where(x => x.DurationSeconds.HasValue).Select(x => (double)x.DurationSeconds!.Value).DefaultIfEmpty(0).Average()
                };
                for (int i = 0; i < lesson.Questions.Count; i++)
                {
                    var q = lesson.Questions[i];
                    var stat = new QuestionInsightViewModel { Number = i + 1, Question = q.Text };
                    foreach (var attempt in history)
                    {
                        try
                        {
                            var choices = JsonSerializer.Deserialize<List<int>>(attempt.SelectedAnswer);
                            if (choices == null || choices.Count != lesson.Questions.Count || choices.Any(x => x < 0 || x > 3)) continue;
                            stat.Answered++;
                            if (choices[i] == q.CorrectOption) stat.Correct++;
                        }
                        catch (JsonException) { /* Ignore historic malformed answer data. */ }
                    }
                    row.Questions.Add(stat);
                }
                results.Add(row);
            }
            return View(results);
        }

    }
}
