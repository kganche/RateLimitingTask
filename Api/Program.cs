using Api.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApiControllers()
    .AddJsonSerilization()
    .AddJwtAuthentication(builder.Configuration)
    .AddRateLimitingPolicies()
    .AddApplicationServices();

var app = builder.Build();

app.UseApiPipeline();

app.Run();
