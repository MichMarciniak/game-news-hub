using GameNewsHub.Api.Options;
using Microsoft.AspNetCore.RateLimiting;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.RateLimiting;

namespace GameNewsHub.Api.Configuration;

public static class RateLimiterConfiguration
{
    private static string GetPartitionKey(HttpContext ctx)
    {
        return ctx.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? ctx.Connection.RemoteIpAddress?.ToString()
            ?? "anonymous";
    }

    private static RateLimitPartition<string> FixedWindow(HttpContext ctx, int permitLimit, TimeSpan window, int queueLimit, QueueProcessingOrder? queueProcessingOrder = null)
    {
        return RateLimitPartition.GetFixedWindowLimiter(GetPartitionKey(ctx), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = window,
            QueueProcessingOrder = queueProcessingOrder ?? QueueProcessingOrder.NewestFirst,
            QueueLimit = queueLimit
        });
    }

    private static RateLimitPartition<string> FixedWindow(HttpContext ctx, RateLimitPolicyOptions policy, int queueLimit, QueueProcessingOrder? queueProcessingOrder = null)
        => FixedWindow(ctx, policy.PermitLimit, TimeSpan.FromMinutes(policy.WindowMinutes), queueLimit, queueProcessingOrder);

    public static IServiceCollection AddRateLimiting(this IServiceCollection services, ApiRateLimitOptions apiRateLimitOptions, RateLimitingOptions rateLimitingOptions)
    {
        services.AddRateLimiter(options =>
        {
            // Global default - per user or IP, configured in RateLimiting:Default
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
                FixedWindow(ctx, rateLimitingOptions.Default, 0, QueueProcessingOrder.OldestFirst));

            // Auth strict - login, register, forgot/reset password, email confirmation
            options.AddPolicy("AuthStrict", ctx => FixedWindow(ctx, rateLimitingOptions.AuthStrict, 0));

            // Auth moderate - change password, logout
            options.AddPolicy("AuthModerate", ctx => FixedWindow(ctx, rateLimitingOptions.AuthModerate, 0));

            // Steam auth - Steam OpenID flow
            options.AddPolicy("SteamAuth", ctx => FixedWindow(ctx, rateLimitingOptions.SteamAuth, 0));

            // Steam API - configurable limit per configured window
            options.AddPolicy("SteamApi", ctx => FixedWindow(ctx, apiRateLimitOptions.Steam.PermitLimit, TimeSpan.FromDays(apiRateLimitOptions.Steam.WindowDays), 0));

            // Write moderate - follow/unfollow, wishlist, steam import
            options.AddPolicy("WriteModerate", ctx => FixedWindow(ctx, rateLimitingOptions.WriteModerate, 5));

            // Read lenient - events, games, recommendations, genres, platforms
            options.AddPolicy("ReadLenient", ctx => FixedWindow(ctx, rateLimitingOptions.ReadLenient, 20));

            // Search lenient - game search
            options.AddPolicy("SearchLenient", ctx => FixedWindow(ctx, rateLimitingOptions.SearchLenient, 20));

            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // Custom response when rate limit is exceeded
            options.OnRejected = async (context, token) =>
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                context.HttpContext.Response.ContentType = "application/json";

                var retryAfter = GetRetryAfter(context);
                if (retryAfter != "unknown")
                {
                    context.HttpContext.Response.Headers.Append("Retry-After", retryAfter);
                }

                var response = new
                {
                    error = "Rate limit exceeded",
                    message = "Too many requests. Please try again later.",
                    retryAfter = retryAfter
                };

                var json = JsonSerializer.Serialize(response);
                await context.HttpContext.Response.WriteAsync(json, token);
            };
        });

        return services;
    }

    private static string GetRetryAfter(OnRejectedContext context)
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            return Math.Max(0, Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
        }
        return "unknown";
    }
}
