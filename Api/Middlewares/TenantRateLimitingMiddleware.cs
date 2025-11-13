using Api.Models;
using Api.Models.Enums;
using System.Collections.Concurrent;

namespace Api.Middlewares;

public class TenantRateLimitingMiddleware(RequestDelegate next)
{
    private static readonly ConcurrentDictionary<string, TenantRequestCounter> TenantCounters = new();

    private static readonly Dictionary<PlanType, int> RateLimits = new()
    {
        { PlanType.Free, 10 },
        { PlanType.Pro, 100 },
        { PlanType.Enterprise, 1000 }
    };

    public async Task InvokeAsync(HttpContext context)
    {
        var endpoint = context.GetEndpoint();
        var allowsAnonymous = endpoint?.Metadata.GetMetadata<Microsoft.AspNetCore.Authorization.IAllowAnonymous>() != null;

        if (allowsAnonymous)
        {
            await next(context);
            return;
        }
        
        if (!context.User.Identity?.IsAuthenticated ?? true)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("Unauthorized");
            return;
        }

        var tenantId = context.User.FindFirst("tenant_id")?.Value;
        var planClaim = context.User.FindFirst("plan")?.Value;

        if (tenantId is null || planClaim is null || !Enum.TryParse<PlanType>(planClaim, true, out var plan))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsync("Invalid tenant or plan information.");
            return;
        }

        var rateLimit = RateLimits[plan];
        var counter = TenantCounters.GetOrAdd(tenantId, _ => new TenantRequestCounter
        {
            TenantId = tenantId,
            WindowStart = DateTime.UtcNow,
            RequestCount = 0
        });

        lock (counter)
        {
            var now = DateTime.UtcNow;
            if ((now - counter.WindowStart).TotalMinutes >= 1)
            {
                counter.RequestCount = 0;
                counter.WindowStart = now;
            }

            counter.RequestCount++;
            if (counter.RequestCount > rateLimit)
            {
                context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                context.Response.Headers.RetryAfter = "60";
                context.Response.ContentType = "application/json";
                context.Response.WriteAsync($"{{\"error\": \"Rate limit exceeded for plan {plan}\"}}").Wait();
                return;
            }
        }

        await next(context);
    }
}