using BookWorm.Chassis.AI.Extensions;
using BookWorm.Rating.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.AddApplicationServices();

var app = builder.Build();

app.UseDefaultMiddleware();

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
