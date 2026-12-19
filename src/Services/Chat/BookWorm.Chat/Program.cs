using BookWorm.Chat.Extensions;
using BookWorm.Chat.Orchestration;
using BookWorm.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.AddApplicationServices();

var app = builder.Build();

app.UseDefaultMiddleware();

app.MapAgentsDiscovery();

app.MapDefaultEndpoints();

await app.RunAsync();
