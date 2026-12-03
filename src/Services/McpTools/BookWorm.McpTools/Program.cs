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

app.MapDefaultEndpoints();

app.UseMcpCors();

app.UseAuthentication();

app.UseAuthorization();

app.UseRateLimiter();

app.MapMcp("/mcp").RequireAuthorization().RequirePerUserRateLimit();

await app.RunAsync();
