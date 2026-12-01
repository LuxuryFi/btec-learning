using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace DigitalAccessibilityResearch1.Services.Ai;

/// <summary>Per-user fixed window for AI endpoints, protecting the shared provider quota.</summary>
public static class AiRateLimiting
{
    public const string PolicyName = "ai";

    public static void Configure(RateLimiterOptions options, AiOptions ai)
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.OnRejected = async (context, token) =>
        {
            context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
            await context.HttpContext.Response.WriteAsync(
                "Too many AI requests. Please wait a minute and try again.", token);
        };

        options.AddPolicy(PolicyName, http =>
        {
            var key = http.User.FindFirstValue(ClaimTypes.NameIdentifier)
                      ?? http.Connection.RemoteIpAddress?.ToString()
                      ?? "anonymous";
            return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = Math.Max(1, ai.RequestsPerMinutePerUser),
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            });
        });
    }
}
