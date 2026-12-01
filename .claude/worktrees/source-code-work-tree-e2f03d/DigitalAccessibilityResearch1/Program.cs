
using DigitalAccessibilityResearch1.Models;
using DigitalAccessibilityResearch1.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// MVC
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();
builder.Services.AddScoped<LearningCatalog>();
builder.Services.AddScoped<LoginStreakService>();

// SQLite database
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// Account and password management + Roles
builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;

    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = false;

    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>();

// Keep login and access-denied redirects inside the MVC account pages.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

// Authorization
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();

// Counts a day when a signed-in student revisits with "Remember me" too.
// This is after authentication and before MVC endpoints.
app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true)
    {
        var userId = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (!string.IsNullOrEmpty(userId))
        {
            var service = context.RequestServices.GetRequiredService<LoginStreakService>();
            await service.MarkActivityAsync(userId);
        }
    }
    await next(context);
});

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();


// Apply pending EF Core migrations on startup (including bookmarks and quiz columns).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.MigrateAsync();
    await LearningCatalog.SeedAsync(db);
}

// Create roles before users sign up. Roles are enforced by [Authorize].
using (var scope = app.Services.CreateScope())
{
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    foreach (var role in new[] { "User", "Admin" })
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            var result = await roleManager.CreateAsync(new IdentityRole(role));
            if (!result.Succeeded)
                throw new InvalidOperationException("Could not create role " + role + ": " +
                    string.Join("; ", result.Errors.Select(e => e.Description)));
        }
    }

    // Secure local demo setup: supply your own credentials via User Secrets.
    // Never commit an admin password or create a predictable default account.
    if (app.Environment.IsDevelopment())
    {
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var email = app.Configuration["AdminSeed:Email"];
        var password = app.Configuration["AdminSeed:Password"];
        if (!string.IsNullOrWhiteSpace(email))
        {
            var account = await userManager.FindByEmailAsync(email);
            if (account == null && !string.IsNullOrWhiteSpace(password))
            {
                account = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
                var created = await userManager.CreateAsync(account, password);
                if (!created.Succeeded)
                    throw new InvalidOperationException("Admin seed failed: " +
                        string.Join("; ", created.Errors.Select(e => e.Description)));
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
}


app.Run();
