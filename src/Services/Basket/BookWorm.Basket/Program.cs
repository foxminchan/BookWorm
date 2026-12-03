using BookWorm.Basket.Grpc.Services.Basket;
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

app.MapEndpoints(apiVersionSet, "baskets");

app.NewVersionedApi("Basket gRPC").MapGrpcService<BasketService>().HasApiVersion(ApiVersions.V1);

app.MapGrpcHealthChecksService();

app.MapDefaultEndpoints();

app.UseDefaultOpenApi();

await app.RunAsync();
