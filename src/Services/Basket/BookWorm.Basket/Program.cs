using BookWorm.Basket.Grpc.Services.Basket;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.AddApplicationServices();

var app = builder.Build();

app.UseDefaultMiddleware();

var apiVersionSet = app.NewApiVersionSet()
    .HasApiVersion(ApiVersions.V1)
    .ReportApiVersions()
    .Build();

app.MapEndpoints(apiVersionSet, "baskets");

app.NewVersionedApi("Basket gRPC").MapGrpcService<BasketService>().HasApiVersion(ApiVersions.V1);

app.MapGrpcHealthChecksService().DisableRateLimiting();

app.MapDefaultEndpoints();

app.UseDefaultOpenApi();

await app.RunAsync();
