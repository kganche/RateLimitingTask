using Api.Models.Enums;
using Api.Services;
using Api.Services.Contracts;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;

namespace Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApiControllers(this IServiceCollection services)
    {
        services.AddControllers();
        services.AddEndpointsApiExplorer();
        return services;
    }

    public static IServiceCollection AddJsonSerilization(this IServiceCollection services)
    {
        services.AddControllers()
            .AddJsonOptions(options =>
            {
                var jsonOptions = options.JsonSerializerOptions;

                jsonOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
                jsonOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
            });
        return services;
    }

    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = configuration["Jwt:Issuer"],
                    ValidAudience = configuration["Jwt:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(configuration["Jwt:Key"]!)
                    )
                };
            });

        services.AddAuthorization();
        return services;
    }

    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IBookService, BookService>();
        return services;
    }

    public static IServiceCollection AddRateLimitingPolicies(this IServiceCollection services)
    {
        var rateLimits = new Dictionary<PlanType, int>
        {
            { PlanType.Free, 10 },
            { PlanType.Pro, 100 },
            { PlanType.Enterprise, 1000 }
        };

        services.AddRateLimiter(options =>
        {
            options.OnRejected = async (context, token) =>
            {
                var httpContext = context.HttpContext;
                if (!httpContext.User.Identity?.IsAuthenticated ?? true)
                {
                    httpContext.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    await httpContext.Response.WriteAsync("Unauthorized", token);
                    return;
                }

                var tenantId = httpContext.User.FindFirst("tenant_id")?.Value;
                var planClaim = httpContext.User.FindFirst("plan")?.Value;
                if (tenantId is null || planClaim is null || !Enum.TryParse<PlanType>(planClaim, true, out var plan))
                {
                    httpContext.Response.StatusCode = StatusCodes.Status403Forbidden;
                    await httpContext.Response.WriteAsync("Invalid tenant or plan information.", token);
                    return;
                }

                httpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                httpContext.Response.Headers.RetryAfter = "60";
                await httpContext.Response.WriteAsync($"{{\"error\": \"Rate limit exceeded for plan {plan}\"}}", token);
            };

            options.AddPolicy("PerTenantPolicy", context =>
            {
                var tenantId = context?.User.FindFirst("tenant_id")?.Value ?? "anonymous";
                var plan = context?.User.FindFirst("plan")?.Value ?? "free";
                var planType = Enum.TryParse<PlanType>(plan, true, out var p) ? p : PlanType.Free;

                var permitLimit = rateLimits[planType];

                return RateLimitPartition.GetSlidingWindowLimiter(
                    tenantId,
                    _ => new SlidingWindowRateLimiterOptions
                    {
                        PermitLimit = permitLimit,
                        Window = TimeSpan.FromMinutes(1),
                        SegmentsPerWindow = 1,
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 0
                    });
            });
        });

        return services;
    }

}
