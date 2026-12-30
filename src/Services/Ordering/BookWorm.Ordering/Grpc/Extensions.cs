using BookWorm.Catalog.Grpc.Services;
using BookWorm.Chassis.Http;
using BookWorm.Chassis.Security.TokenExchange;
using BookWorm.Chassis.Utilities;
using BookWorm.Chassis.Utilities.Configurations;

namespace BookWorm.Ordering.Grpc;

internal static class Extensions
{
    extension(IHostApplicationBuilder builder)
    {
        public void AddGrpcServices()
        {
            var services = builder.Services;

            services.AddGrpcServiceReference<BookGrpcService.BookGrpcServiceClient>(
                HttpUtilities
                    .AsUrlBuilder()
                    .WithScheme(builder.GetScheme())
                    .WithHost(Constants.Aspire.Services.Catalog)
                    .Build(),
                HealthStatus.Degraded,
                BookService.BooksClientName
            );

            services
                .AddGrpcServiceReference<BookGrpcService.BookGrpcServiceClient>(
                    HttpUtilities
                        .AsUrlBuilder()
                        .WithScheme(builder.GetScheme())
                        .WithHost(Constants.Aspire.Services.Catalog)
                        .Build(),
                    HealthStatus.Degraded,
                    BookService.DashboardClientName,
                    false
                )
                .AddUserTokenExchange(Constants.Aspire.Services.Catalog);

            services.AddScoped<IBookService, BookService>();

            services
                .AddGrpcServiceReference<BasketGrpcService.BasketGrpcServiceClient>(
                    HttpUtilities
                        .AsUrlBuilder()
                        .WithScheme(builder.GetScheme())
                        .WithHost(Constants.Aspire.Services.Basket)
                        .Build(),
                    HealthStatus.Degraded
                )
                .AddUserTokenExchange(Constants.Aspire.Services.Basket);

            services.AddScoped<IBasketService, BasketService>();
        }
    }
}
