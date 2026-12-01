using System.Security.Claims;
using DigitalAccessibilityResearch1.Models;
using DigitalAccessibilityResearch1.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DigitalAccessibilityResearch1.Controllers;

/// <summary>Accessibility Scanner for Admins: runs axe-core on this site's pages and keeps a history.</summary>
[Authorize(Roles = "Admin")]
public class ScannerController : Controller
{
    private readonly AccessibilityScanService _scans;
    private readonly LearningCatalog _catalog;

    public ScannerController(AccessibilityScanService scans, LearningCatalog catalog)
    {
        _scans = scans;
        _catalog = catalog;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        ViewBag.Pages = await _scans.GetScannablePagesAsync();
        return View(await _scans.GetHistoryAsync());
    }

    // Receives axe-core results from the Admin's browser. The antiforgery token is sent in the
    // RequestVerificationToken header; only known pages of this site are stored.
    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(8_000_000)]
    public async Task<IActionResult> Save([FromBody] ScanSubmission submission)
    {
        if (submission?.Pages == null || submission.Pages.Count == 0)
            return BadRequest(new { error = "No scan results were received." });

        var allowed = (await _scans.GetScannablePagesAsync()).Select(p => p.Url).ToHashSet(StringComparer.Ordinal);
        var scan = AccessibilityScanService.BuildScan(submission, User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "", allowed, DateTime.UtcNow);
        if (scan.PageCount == 0)
            return BadRequest(new { error = "None of the scanned pages belong to this site's page list." });

        var id = await _scans.SaveAsync(scan);
        return Json(new { id, url = Url.Action(nameof(Details), new { id }) });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var scan = await _scans.GetAsync(id);
        if (scan == null) return NotFound();
        var previous = await _scans.GetPreviousAsync(id);
        ViewBag.Comparison = AccessibilityScanService.Compare(scan, previous);
        ViewBag.PreviousId = previous?.Id;
        ViewBag.Lessons = await _catalog.GetAllAsync();
        return View(scan);
    }
}
