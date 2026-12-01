using System.Security.Claims;
using DigitalAccessibilityResearch1.Models;
using DigitalAccessibilityResearch1.Services;
using DigitalAccessibilityResearch1.Services.Resources;
using Microsoft.AspNetCore.Mvc;

namespace DigitalAccessibilityResearch1.ViewComponents;

/// <summary>
/// "Continue where you left off" for signed-in learners (Home, My Learning, Learning path):
/// the last unfinished lesson, the last unfinished video and recently opened materials.
/// </summary>
public sealed class ContinueLearningViewComponent : ViewComponent
{
    private readonly LearningPathService _path;
    private readonly ResourceService _resources;

    public ContinueLearningViewComponent(LearningPathService path, ResourceService resources)
    {
        _path = path;
        _resources = resources;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Content(string.Empty);
        var recent = await _resources.GetRecentAsync(userId, 4);
        var video = ResourceService.ChooseContinueWatching(recent);
        var model = new ContinueLearningCardModel
        {
            Lesson = await _path.GetContinueAsync(userId),
            Video = video,
            Recent = recent.Where(r => r != video).Take(3).ToList()
        };
        return model.IsEmpty ? Content(string.Empty) : View(model);
    }
}
