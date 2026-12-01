using System.Security.Claims;
using DigitalAccessibilityResearch1.Models;
using DigitalAccessibilityResearch1.Services.Resources;
using Microsoft.AspNetCore.Mvc;

namespace DigitalAccessibilityResearch1.ViewComponents;

/// <summary>The "Learning materials" list of one lesson, with the learner's progress (lesson page, attempt review).</summary>
public sealed class LessonResourcesViewComponent : ViewComponent
{
    private readonly ResourceService _resources;

    public LessonResourcesViewComponent(ResourceService resources) => _resources = resources;

    public async Task<IViewComponentResult> InvokeAsync(int lessonId, bool compact = false, string headingId = "lesson-materials")
    {
        var resources = await _resources.GetForLessonAsync(lessonId);
        if (resources.Count == 0) return Content(string.Empty);
        var userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
        return View(new LessonResourcesViewModel
        {
            LessonId = lessonId,
            Items = await _resources.ToItemsAsync(userId, resources),
            Compact = compact,
            HeadingId = headingId
        });
    }
}
