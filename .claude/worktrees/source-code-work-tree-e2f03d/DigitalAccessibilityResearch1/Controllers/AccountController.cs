
using DigitalAccessibilityResearch1.Models.ViewModels;
using DigitalAccessibilityResearch1.Models;
using DigitalAccessibilityResearch1.Services;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace DigitalAccessibilityResearch1.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly LoginStreakService _streak;
        private readonly ApplicationDbContext _db;

        public AccountController(
            UserManager<IdentityUser> userManager,
            SignInManager<IdentityUser> signInManager,
            LoginStreakService streak,
            ApplicationDbContext db)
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

            var user = new IdentityUser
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
                await _streak.MarkActivityAsync(user.Id);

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
                if (user != null) await _streak.MarkActivityAsync(user.Id);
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
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var attempts = await _db.TaskAttempts.AsNoTracking()
                .Where(x => x.UserId == user.Id && x.TotalQuestions > 0)
                .ToListAsync();
            var bookmarked = await _db.LearningBookmarks.CountAsync(x => x.UserId == user.Id);
            var roles = await _userManager.GetRolesAsync(user);
            var model = new ProfileViewModel
            {
                Name = User.FindFirst("FullName")?.Value ?? user.Email?.Split('@')[0] ?? "Student",
                Email = user.Email ?? "",
                Role = roles.Contains("Admin") ? "Admin" : "User",
                QuizAttempts = attempts.Count,
                AverageScore = attempts.Count > 0 ? attempts.Average(x => x.Score) : 0,
                SavedLessons = bookmarked,
                Streak = await _streak.GetSummaryAsync(user.Id)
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
