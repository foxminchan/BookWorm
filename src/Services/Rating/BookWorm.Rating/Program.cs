using BookWorm.Chassis.AI.Extensions;
using BookWorm.Rating.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.AddApplicationServices();

var app = builder.Build();

app.UseDefaultMiddleware();

app.MapEndpoints("feedbacks");

app.MapAgentDiscovery("/agents")
    .RequireAuthorization(Authorization.Policies.Read)
    .RequirePerUserRateLimit();

app.MapGrpcA2A().RequireAuthorization(Authorization.Policies.Read).RequirePerUserRateLimit();

app.MapDefaultEndpoints();

app.UseDefaultOpenApi();

await app.RunAsync();
