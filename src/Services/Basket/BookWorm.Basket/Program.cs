using BookWorm.Basket.Grpc.Services.Basket;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.AddApplicationServices();

var app = builder.Build();

app.UseDefaultMiddleware();

app.MapEndpoints("baskets");

app.NewVersionedApi("Basket gRPC").MapGrpcService<BasketService>().HasApiVersion(ApiVersions.V1);

app.MapGrpcHealthChecksService().DisableRateLimiting();

app.MapDefaultEndpoints();

app.UseDefaultOpenApi();

await app.RunAsync();
