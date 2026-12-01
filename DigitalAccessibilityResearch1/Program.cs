using AspNetCore.Identity.Mongo;
using DigitalAccessibilityResearch1.Data;
using DigitalAccessibilityResearch1.Data.Seeding;
using DigitalAccessibilityResearch1.Models;
using DigitalAccessibilityResearch1.Services;
using DigitalAccessibilityResearch1.Services.Ai;
using DigitalAccessibilityResearch1.Services.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using MongoDB.Bson;
using MongoDB.Driver;

var builder = WebApplication.CreateBuilder(args);

// MVC
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();
builder.Services.AddScoped<LearningCatalog>();
builder.Services.AddScoped<LoginStreakService>();
builder.Services.AddScoped<LearningProgressService>();
builder.Services.AddScoped<LearningPathService>();
builder.Services.AddMemoryCache();

// Lesson documents and videos. Uploads go to Storage:UploadPath (outside wwwroot); files committed
// to the repository folder Media are registered at startup. Files are served only by ResourcesController.
builder.Services.Configure<StorageOptions>(builder.Configuration.GetSection(StorageOptions.SectionName));
builder.Services.Configure<VideoOptions>(builder.Configuration.GetSection(VideoOptions.SectionName));
builder.Services.AddSingleton(sp => new LocalFileStore(
    sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<StorageOptions>>(),
    sp.GetRequiredService<IWebHostEnvironment>()));
builder.Services.AddSingleton<IFileStore>(sp => sp.GetRequiredService<LocalFileStore>());
builder.Services.AddScoped<ResourceService>();

// AI (Groq by default). The key comes from User Secrets or the Ai__ApiKey environment variable.
var aiSection = builder.Configuration.GetSection(AiOptions.SectionName);
var aiOptions = aiSection.Get<AiOptions>() ?? new AiOptions();
builder.Services.Configure<AiOptions>(aiSection);
builder.Services.AddHttpClient<IAiChatClient, OpenAiCompatibleChatClient>(client =>
    client.Timeout = Timeout.InfiniteTimeSpan); // the client applies Ai:TimeoutSeconds itself
builder.Services.AddSingleton<IAiResponseCache, MongoAiResponseCache>();
builder.Services.AddSingleton<IAiUsageLog, MongoAiUsageLog>();
builder.Services.AddScoped<AiFeatureRunner>();
builder.Services.AddScoped<AnswerExplanationService>();
builder.Services.AddScoped<LessonAssistantService>();
builder.Services.AddScoped<QuestionDraftService>();
builder.Services.AddScoped<AccessibilityScanService>();
builder.Services.AddRateLimiter(options => AiRateLimiting.Configure(options, aiOptions));

// MongoDB (connection string comes from User Secrets or the MongoDb__ConnectionString env var)
MongoDbContext.RegisterConventions();
var mongoSection = builder.Configuration.GetSection(MongoDbSettings.SectionName);
var mongoSettings = mongoSection.Get<MongoDbSettings>() ?? new MongoDbSettings();
mongoSettings.Validate();
builder.Services.Configure<MongoDbSettings>(mongoSection);
builder.Services.AddSingleton<IMongoClient>(_ => new MongoClient(mongoSettings.ConnectionString));
builder.Services.AddSingleton<MongoDbContext>();

// Account and password management + Roles, stored in MongoDB.
// The Identity store connects immediately (it checks its own schema version), so
// connection problems surface here first.
try
{
    builder.Services.AddIdentityMongoDbProvider<ApplicationUser, ApplicationRole, ObjectId>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;

        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = false;

        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    },
    mongo =>
    {
        mongo.ConnectionString = mongoSettings.BuildConnectionStringWithDatabase();
        mongo.UsersCollection = MongoDbContext.UsersCollectionName;
        mongo.RolesCollection = MongoDbContext.RolesCollectionName;
    });
}
catch (Exception ex) when (MongoStartupErrors.TryExplain(ex, out var hint))
{
    throw new InvalidOperationException(hint, ex);
}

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
app.UseRateLimiter();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();

// Database setup: indexes, roles, lesson content, optional admin and demo data.
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");
    if (aiOptions.IsConfigured)
        logger.LogInformation("AI explanations enabled ({Provider}, model {Model}).", aiOptions.Provider, aiOptions.Model);
    else
        logger.LogInformation("AI explanations disabled: set Ai:ApiKey (see README_MONGODB_SETUP.md, AI section).");
    try
    {
        var db = services.GetRequiredService<MongoDbContext>();
        await db.EnsureIndexesAsync();
        await IdentitySeeder.EnsureRolesAsync(services.GetRequiredService<RoleManager<ApplicationRole>>());
        await ContentSeeder.SeedLessonsAsync(db, services.GetRequiredService<LearningCatalog>(), logger);
        await MediaLibrarySeeder.SyncAsync(db, services.GetRequiredService<LocalFileStore>(), services.GetRequiredService<LearningCatalog>(),
            services.GetRequiredService<Microsoft.Extensions.Options.IOptions<StorageOptions>>().Value, logger);

        // Secure local demo setup: supply your own credentials via User Secrets.
        // Never commit an admin password or create a predictable default account.
        if (app.Environment.IsDevelopment())
        {
            await IdentitySeeder.EnsureAdminAsync(services.GetRequiredService<UserManager<ApplicationUser>>(), app.Configuration);
            await DemoDataSeeder.SeedAsync(services, app.Configuration, logger);
            await ResourceDemoSeeder.SeedAsync(db, services.GetRequiredService<UserManager<ApplicationUser>>(), app.Configuration,
                services.GetRequiredService<ResourceService>().CompletionPercent, logger);
        }
    }
    catch (Exception ex) when (MongoStartupErrors.TryExplain(ex, out var hint))
    {
        logger.LogCritical(ex, "{Hint}", hint);
        throw new InvalidOperationException(hint, ex);
    }
}

app.Run();
