using BookWorm.Chassis.AI.Extensions;
using BookWorm.Rating.Extensions;
using BookWorm.ServiceDefaults.Cors;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(o => o.AddServerHeader = false);

builder.AddServiceDefaults();

builder.AddApplicationServices();

var app = builder.Build();

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseDefaultDiagnostics();

app.UseExceptionHandler();

app.UseStatusCodePages();

app.UseDefaultCors();

app.UseAuthentication();

app.UseAuthorization();

app.UseRateLimiter();

var apiVersionSet = app.NewApiVersionSet()
    .HasApiVersion(ApiVersions.V1)
    .ReportApiVersions()
    .Build();

app.MapEndpoints(apiVersionSet, "feedbacks");

app.MapAgentDiscovery("/agents")
    .RequireAuthorization(Authorization.Policies.Read)
    .RequirePerUserRateLimit();

app.MapGrpcA2A().RequireAuthorization(Authorization.Policies.Read);

app.MapDefaultEndpoints();

app.UseDefaultOpenApi();

await app.RunAsync();
