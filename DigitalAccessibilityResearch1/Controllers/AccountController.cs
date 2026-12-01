
using DigitalAccessibilityResearch1.Models.ViewModels;
using DigitalAccessibilityResearch1.Models;
using DigitalAccessibilityResearch1.Services;
using System.Security.Claims;
using DigitalAccessibilityResearch1.Data;
using MongoDB.Driver;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace DigitalAccessibilityResearch1.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly LoginStreakService _streak;
        private readonly MongoDbContext _db;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            LoginStreakService streak,
            MongoDbContext db)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _streak = streak;
            _db = db;
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult AccessDenied() => View();

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = new ApplicationUser
            {
                UserName = model.Email.Trim(),
                Email = model.Email.Trim(),
                EmailConfirmed = false
            };

            var result = await _userManager.CreateAsync(user, model.Password);

            if (result.Succeeded)
            {
                // New accounts get regular User permissions only.
                var roleResult = await _userManager.AddToRoleAsync(user, "User");
                if (!roleResult.Succeeded)
                {
                    foreach (var error in roleResult.Errors)
                        ModelState.AddModelError(string.Empty, error.Description);
                    await _userManager.DeleteAsync(user);
                    return View(model);
                }

                // Store the display name as an Identity claim.
                await _userManager.AddClaimAsync(
                    user,
                    new System.Security.Claims.Claim("FullName", model.FullName.Trim()));

                await _signInManager.SignInAsync(user, isPersistent: false);
                await _streak.MarkActivityAsync(user.Id.ToString());

                return RedirectToAction("Index", "Home");
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View(model);
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            LoginViewModel model,
            string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
                return View(model);

            var result = await _signInManager.PasswordSignInAsync(
                model.Email.Trim(),
                model.Password,
                model.RememberMe,
                lockoutOnFailure: true);

            if (result.Succeeded)
            {
                var user = await _userManager.FindByNameAsync(model.Email.Trim());
                if (user != null) await _streak.MarkActivityAsync(user.Id.ToString());
                if (!string.IsNullOrWhiteSpace(returnUrl) &&
                    Url.IsLocalUrl(returnUrl))
                {
                    return LocalRedirect(returnUrl);
                }

                return RedirectToAction("Index", "Home");
            }

            if (result.IsLockedOut)
            {
                ModelState.AddModelError(string.Empty,
                    "Your account is temporarily locked. Please try again later.");
            }
            else
            {
                ModelState.AddModelError(string.Empty,
                    "Invalid email address or password.");
            }

            return View(model);
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Profile([FromServices] LearningProgressService progress)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var userId = user.Id.ToString();
            var attempts = await progress.GetQuizAttemptsAsync(userId);
            var bookmarked = (int)await _db.LearningBookmarks.CountDocumentsAsync(x => x.UserId == userId);
            var roles = await _userManager.GetRolesAsync(user);
            var model = new ProfileViewModel
            {
                Name = User.FindFirst("FullName")?.Value ?? user.Email?.Split('@')[0] ?? "Student",
                Email = user.Email ?? "",
                Role = roles.Contains("Admin") ? "Admin" : "User",
                QuizAttempts = attempts.Count,
                AverageScore = attempts.Count > 0 ? attempts.Average(x => x.Score) : 0,
                SavedLessons = bookmarked,
                Streak = await _streak.GetSummaryAsync(userId)
            };
            return View(model);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }
    }
}
