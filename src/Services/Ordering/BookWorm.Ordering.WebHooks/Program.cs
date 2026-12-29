using BookWorm.Ordering.WebHooks.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.AddApplicationServices();

var app = builder.Build();

app.UseDefaultMiddleware();

app.MapEndpoints();

app.MapDefaultEndpoints();

app.UseDefaultOpenApi();

await app.RunAsync();
