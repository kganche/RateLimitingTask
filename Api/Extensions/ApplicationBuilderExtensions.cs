using Api.Middlewares;

namespace Api.Extensions;

public static class ApplicationBuilderExtensions
{
    public static IApplicationBuilder UseApiPipeline(this WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
        }

        app.UseHttpsRedirection();

        app.UseAuthentication();

        app.UseMiddleware<TenantValidationMiddleware>();
        // Option 1: Custom middleware
        app.UseMiddleware<TenantRateLimitingMiddleware>();

        // Option 2: Built-in ASP.NET rate limiter
        //app.UseRateLimiter();

        app.UseAuthorization();

        app.MapControllers().RequireRateLimiting("PerTenantPolicy");

        return app;
    }
}
