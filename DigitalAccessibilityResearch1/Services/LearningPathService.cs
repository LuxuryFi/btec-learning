using System.Text.RegularExpressions;
using DigitalAccessibilityResearch1.Data;
using DigitalAccessibilityResearch1.Models;
using MongoDB.Driver;

namespace DigitalAccessibilityResearch1.Services;

/// <summary>
/// Continue Learning and the weekly learning path (M7). Builds on the existing progress
/// rules (pass mark, latest attempt, per-question accuracy) instead of defining new metrics.
/// The decision rules are static and pure; instance methods load and save data.
/// </summary>
public sealed class LearningPathService
{
    public const int WeeklyTarget = 3;
    public const int WeakQuestionThreshold = 50;

    private static readonly Regex AnchorPattern = new(@"^lesson-(section-\d{1,3}|terms|summary|selfcheck|references|materials|quiz)$", RegexOptions.Compiled);
    private static readonly string[] DifficultyOrder = { "Beginner", "Intermediate", "Advanced" };

    private readonly MongoDbContext _db;
    private readonly LearningCatalog _catalog;
    private readonly LearningProgressService _progress;

    public LearningPathService(MongoDbContext db, LearningCatalog catalog, LearningProgressService progress)
    {
        _db = db;
        _catalog = catalog;
        _progress = progress;
    }

    // ------------------------------------------------------------------ calendar

    public static DateTime ToVietnamDate(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), LoginStreakService.VietnamZone).Date;

    /// <summary>Monday of the week containing <paramref name="date"/>.</summary>
    public static DateTime WeekStartOf(DateTime date) =>
        StreakCalculator.AsStoredDate(date.Date.AddDays(-(((int)date.DayOfWeek + 6) % 7)));

    public static bool IsValidAnchor(string? anchor) => anchor != null && AnchorPattern.IsMatch(anchor);

    // ------------------------------------------------------------------ pure rules

    private static bool IsCompleted(Lesson lesson, IReadOnlyList<TaskAttempt> attempts)
    {
        var latest = LearningProgressService.LatestAttempt(attempts, lesson.Id);
        return latest != null && LearningProgressService.IsPassed(latest.Score);
    }

    /// <summary>
    /// Lessons for a new weekly plan, in priority order: lessons to review (latest score below the
    /// pass mark, lowest first), lessons started but not yet attempted, then new lessons from
    /// easiest to hardest. Lessons already passed are skipped.
    /// </summary>
    public static List<int> ChoosePlanLessons(IReadOnlyList<Lesson> lessons, IReadOnlyList<TaskAttempt> attempts,
        IReadOnlyList<LearningResume> resumes, int target = WeeklyTarget)
    {
        var open = lessons.Where(l => !IsCompleted(l, attempts)).ToList();
        var review = open
            .Select(l => (Lesson: l, Latest: LearningProgressService.LatestAttempt(attempts, l.Id)))
            .Where(x => x.Latest != null)
            .OrderBy(x => x.Latest!.Score).Select(x => x.Lesson);
        var started = open
            .Where(l => LearningProgressService.LatestAttempt(attempts, l.Id) == null)
            .Select(l => (Lesson: l, Resume: resumes.FirstOrDefault(r => r.LessonId == l.Id)))
            .Where(x => x.Resume != null)
            .OrderByDescending(x => x.Resume!.LastVisitedUtc).Select(x => x.Lesson);
        var fresh = open
            .Where(l => LearningProgressService.LatestAttempt(attempts, l.Id) == null && resumes.All(r => r.LessonId != l.Id))
            .OrderBy(l => DifficultyRank(l.DifficultyLevel)).ThenBy(l => l.Id);

        return review.Concat(started).Concat(fresh).Select(l => l.Id).Distinct().Take(target).ToList();
    }

    /// <summary>Checklist status for each planned lesson, evaluated live against this week's activity.</summary>
    public static List<PlanItem> BuildWeeklyGoals(IReadOnlyList<int> planLessonIds, IReadOnlyList<Lesson> lessons,
        IReadOnlyList<TaskAttempt> attempts, IReadOnlyList<LearningResume> resumes, DateTime weekStart)
    {
        var items = new List<PlanItem>();
        foreach (var id in planLessonIds)
        {
            var lesson = lessons.FirstOrDefault(l => l.Id == id);
            if (lesson == null) continue; // unpublished or deleted since the plan was made

            var history = attempts.Where(a => a.LessonId == id).ToList();
            var latest = LearningProgressService.LatestAttempt(history, id);
            var thisWeek = history.Where(a => ToVietnamDate(a.CompletedAtUtc) >= weekStart.Date).ToList();
            var passedThisWeek = thisWeek.Where(a => LearningProgressService.IsPassed(a.Score)).OrderByDescending(a => a.Score).FirstOrDefault();
            var resume = resumes.FirstOrDefault(r => r.LessonId == id);
            var visitedThisWeek = resume != null && ToVietnamDate(resume.LastVisitedUtc) >= weekStart.Date;

            var status = passedThisWeek != null ? PlanItemStatus.Done
                : thisWeek.Count > 0 || visitedThisWeek ? PlanItemStatus.InProgress
                : PlanItemStatus.NotStarted;

            var reason = passedThisWeek != null ? $"Passed this week with {passedThisWeek.Score}%."
                : latest != null ? $"Latest score {latest.Score}% is below the {LearningProgressService.PassMark}% pass mark. Review and try again."
                : resume != null ? "You have started this lesson. Finish reading and take the quiz."
                : $"New lesson ({lesson.DifficultyLevel}, about {lesson.DurationMinutes} minutes).";

            items.Add(new PlanItem { Lesson = lesson, Status = status, Reason = reason, LatestScore = latest?.Score });
        }
        return items;
    }

    /// <summary>
    /// Adds up to <paramref name="max"/> published materials to each goal that is not done yet:
    /// required materials first, then optional ones, in the lesson's order.
    /// </summary>
    public static void AttachResources(IEnumerable<PlanItem> goals, IReadOnlyList<LearningResource> resources, int max = 3)
    {
        foreach (var goal in goals.Where(g => g.Status != PlanItemStatus.Done))
            goal.Resources = resources.Where(r => r.IsPublished && r.LessonId == goal.Lesson.Id)
                .OrderByDescending(r => r.IsRequired).ThenBy(r => r.Order).ThenBy(r => r.Id)
                .Take(max).ToList();
    }

    /// <summary>Questions answered correctly less than half of the time, using the existing per-question analytics.</summary>
    public static List<WeakQuestion> FindWeakQuestions(IReadOnlyList<LessonInsightViewModel> insights, int max = 5) =>
        insights.SelectMany(lesson => lesson.Questions
                .Where(q => q.Answered > 0 && q.Accuracy < WeakQuestionThreshold)
                .Select(q => new WeakQuestion
                {
                    LessonId = lesson.LessonId,
                    LessonTitle = lesson.Title,
                    Question = q.Question,
                    Answered = q.Answered,
                    Accuracy = (int)Math.Round(q.Accuracy)
                }))
            .OrderBy(q => q.Accuracy).ThenByDescending(q => q.Answered)
            .Take(max).ToList();

    /// <summary>
    /// The most recently visited lesson that is not finished. A lesson counts as finished when its
    /// latest attempt passed and was taken after the last visit.
    /// </summary>
    public static ContinueLearningItem? ChooseContinue(IReadOnlyList<LearningResume> resumes, IReadOnlyList<Lesson> lessons,
        IReadOnlyList<TaskAttempt> attempts)
    {
        foreach (var resume in resumes.OrderByDescending(r => r.LastVisitedUtc))
        {
            var lesson = lessons.FirstOrDefault(l => l.Id == resume.LessonId);
            if (lesson == null) continue;
            var latest = LearningProgressService.LatestAttempt(attempts, lesson.Id);
            var finished = latest != null && LearningProgressService.IsPassed(latest.Score) && latest.CompletedAtUtc >= resume.LastVisitedUtc;
            if (finished) continue;
            return new ContinueLearningItem
            {
                Lesson = lesson,
                Anchor = IsValidAnchor(resume.Anchor) ? resume.Anchor : "",
                AnchorLabel = resume.AnchorLabel,
                LastVisitedUtc = resume.LastVisitedUtc
            };
        }
        return null;
    }

    private static int DifficultyRank(string level)
    {
        var index = Array.FindIndex(DifficultyOrder, d => d.Equals(level, StringComparison.OrdinalIgnoreCase));
        return index < 0 ? DifficultyOrder.Length : index;
    }

    // ------------------------------------------------------------------ data

    public Task<List<LearningResume>> GetResumesAsync(string userId) =>
        _db.LearningResumes.Find(x => x.UserId == userId).ToListAsync();

    public async Task<LearningResume?> GetResumeAsync(string userId, int lessonId) =>
        await _db.LearningResumes.Find(x => x.UserId == userId && x.LessonId == lessonId).FirstOrDefaultAsync();

    /// <summary>Records that the learner opened a lesson (keeps the last reading position).</summary>
    public Task RecordVisitAsync(string userId, int lessonId) =>
        UpsertAsync(userId, lessonId, Builders<LearningResume>.Update.Set(x => x.LastVisitedUtc, DateTime.UtcNow));

    /// <summary>Saves the last lesson part the learner reached. Unknown anchors are rejected.</summary>
    public async Task<bool> SaveAnchorAsync(string userId, int lessonId, string? anchor, string? label)
    {
        if (!IsValidAnchor(anchor)) return false;
        var cleanLabel = (label ?? "").Trim();
        if (cleanLabel.Length > 150) cleanLabel = cleanLabel[..150];
        await UpsertAsync(userId, lessonId, Builders<LearningResume>.Update
            .Set(x => x.Anchor, anchor!)
            .Set(x => x.AnchorLabel, cleanLabel)
            .Set(x => x.LastVisitedUtc, DateTime.UtcNow));
        return true;
    }

    private async Task UpsertAsync(string userId, int lessonId, UpdateDefinition<LearningResume> update)
    {
        var result = await _db.LearningResumes.UpdateOneAsync(x => x.UserId == userId && x.LessonId == lessonId, update);
        if (result.MatchedCount > 0) return;
        try
        {
            await _db.LearningResumes.InsertOneAsync(new LearningResume
            {
                Id = await _db.NextIdAsync("LearningResumes"),
                UserId = userId,
                LessonId = lessonId,
                LastVisitedUtc = DateTime.UtcNow
            });
        }
        catch (MongoWriteException ex) when (MongoDbContext.IsDuplicateKey(ex))
        {
            // Created by a parallel request; fall through to apply the update.
        }
        await _db.LearningResumes.UpdateOneAsync(x => x.UserId == userId && x.LessonId == lessonId, update);
    }

    private async Task<WeeklyPlan> GetOrCreatePlanAsync(string userId, DateTime weekStart, Func<List<int>> choose)
    {
        var existing = await _db.WeeklyPlans.Find(x => x.UserId == userId && x.WeekStart == weekStart).FirstOrDefaultAsync();
        if (existing != null) return existing;
        var plan = new WeeklyPlan { Id = await _db.NextIdAsync("WeeklyPlans"), UserId = userId, WeekStart = weekStart, LessonIds = choose() };
        try
        {
            await _db.WeeklyPlans.InsertOneAsync(plan);
            return plan;
        }
        catch (MongoWriteException ex) when (MongoDbContext.IsDuplicateKey(ex))
        {
            return await _db.WeeklyPlans.Find(x => x.UserId == userId && x.WeekStart == weekStart).FirstAsync();
        }
    }

    public async Task<ContinueLearningItem?> GetContinueAsync(string userId)
    {
        var resumes = await GetResumesAsync(userId);
        if (resumes.Count == 0) return null;
        return ChooseContinue(resumes, await _catalog.GetAllAsync(), await _progress.GetQuizAttemptsAsync(userId));
    }

    public async Task<LearningPathViewModel> BuildAsync(string userId)
    {
        var lessons = await _catalog.GetAllAsync();
        var attempts = await _progress.GetQuizAttemptsAsync(userId);
        var resumes = await GetResumesAsync(userId);
        var weekStart = WeekStartOf(LoginStreakService.VietnamToday());
        var plan = await GetOrCreatePlanAsync(userId, weekStart, () => ChoosePlanLessons(lessons, attempts, resumes));
        var recommendations = LearningProgressService.BuildRecommendations(lessons, attempts);
        var goals = BuildWeeklyGoals(plan.LessonIds, lessons, attempts, resumes, weekStart);
        var goalLessonIds = goals.Select(g => (int?)g.Lesson.Id).ToList();
        AttachResources(goals, await _db.LearningResources.Find(Builders<LearningResource>.Filter.In(x => x.LessonId, goalLessonIds)
            & Builders<LearningResource>.Filter.Eq(x => x.IsPublished, true)).ToListAsync());

        return new LearningPathViewModel
        {
            WeekStart = weekStart,
            WeeklyGoals = goals,
            WeakQuestions = FindWeakQuestions(LearningProgressService.BuildInsights(lessons, attempts)),
            Continue = ChooseContinue(resumes, lessons, attempts),
            PassedLessons = lessons.Count(l => IsCompleted(l, attempts)),
            TotalLessons = lessons.Count,
            Recommendations = recommendations.Select(r => r.Lesson).ToList(),
            RecommendationScores = recommendations.ToDictionary(r => r.Lesson.Id, r => r.LatestScore)
        };
    }
}
