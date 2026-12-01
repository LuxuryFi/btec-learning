using DigitalAccessibilityResearch1.Models;
using Microsoft.AspNetCore.Identity;

namespace DigitalAccessibilityResearch1.Data.Seeding;

public static class IdentitySeeder
{
    public static readonly string[] Roles = { "User", "Admin" };

    public static async Task EnsureRolesAsync(RoleManager<ApplicationRole> roleManager)
    {
        foreach (var role in Roles)
        {
            if (await roleManager.RoleExistsAsync(role)) continue;
            var result = await roleManager.CreateAsync(new ApplicationRole(role));
            if (!result.Succeeded)
                throw new InvalidOperationException("Could not create role " + role + ": " +
                    string.Join("; ", result.Errors.Select(e => e.Description)));
        }
    }

    /// <summary>
    /// Development-only admin bootstrap. Credentials come from User Secrets
    /// (AdminSeed:Email / AdminSeed:Password); nothing predictable is hard-coded.
    /// If only an email is configured, an existing account with that email is promoted.
    /// </summary>
    public static async Task EnsureAdminAsync(UserManager<ApplicationUser> userManager, IConfiguration configuration)
    {
        var email = configuration["AdminSeed:Email"]?.Trim();
        var password = configuration["AdminSeed:Password"];
        if (string.IsNullOrWhiteSpace(email)) return;

        var account = await userManager.FindByEmailAsync(email);
        if (account == null && !string.IsNullOrWhiteSpace(password))
        {
            account = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true };
            var created = await userManager.CreateAsync(account, password);
            if (!created.Succeeded)
                throw new InvalidOperationException("Admin seed failed: " +
                    string.Join("; ", created.Errors.Select(e => e.Description)));
            await userManager.AddToRoleAsync(account, "User");
            await userManager.AddClaimAsync(account, new System.Security.Claims.Claim("FullName", "Administrator"));
        }

        if (account != null && !await userManager.IsInRoleAsync(account, "Admin"))
        {
            var result = await userManager.AddToRoleAsync(account, "Admin");
            if (!result.Succeeded)
                throw new InvalidOperationException("Admin role assignment failed: " +
                    string.Join("; ", result.Errors.Select(e => e.Description)));
        }
    }
}
