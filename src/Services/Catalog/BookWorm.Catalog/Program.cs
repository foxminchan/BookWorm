using BookWorm.Catalog.Extensions;
using BookWorm.Catalog.Grpc.Services;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.AddApplicationServices();

var app = builder.Build();

app.UseDefaultMiddleware();

app.MapEndpoints();

app.NewVersionedApi("Catalog gRPC").MapGrpcService<BookService>().HasApiVersion(ApiVersions.V1);

app.MapGrpcHealthChecksService().DisableRateLimiting();

app.MapDefaultEndpoints();

app.UseDefaultOpenApi();

await app.RunAsync();
