var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.AddApplicationServices();

var app = builder.Build();

app.UseDefaultMiddleware(static a => a.UseMcpCors());

app.MapDefaultEndpoints();

app.MapMcp("/mcp").RequireAuthorization().RequirePerUserRateLimit().DisableRequestTimeout();

await app.RunAsync();
