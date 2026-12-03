using BookWorm.Chassis.CQRS;
using BookWorm.Chassis.Data.CQRS;
using BookWorm.Chassis.OpenTelemetry;
using BookWorm.Ordering.Features.Orders;
using BookWorm.Ordering.Features.Orders.GetHistory;
using BookWorm.Ordering.Features.Orders.GetSummary;

namespace BookWorm.Ordering.Extensions;

internal static class CqrsExtensions
{
    extension(IServiceCollection services)
    {
        public void AddCqrsInfrastructure()
        {
            // Configure Mediator
            services
                .AddMediator(options => options.ServiceLifetime = ServiceLifetime.Scoped)
                .ApplyLoggingBehavior()
                .ApplyActivityBehavior()
                .ApplyValidationBehavior()
                .ApplyTransactionBehavior<OrderingDbContext>()
                .AddScoped<
                    IPipelineBehavior<GetOrderHistoryQuery, IReadOnlyList<OrderEventHistoryDto>>,
                    GetOrderHistoryPreProcessor
                >()
                .AddScoped<
                    IPipelineBehavior<GetOrderSummaryQuery, OrderSummaryDto>,
                    GetOrderSummaryPreProcessor
                >();

            // Configure FluentValidation
            services.AddValidatorsFromAssemblyContaining<OrderingApiMarker>(
                includeInternalTypes: true
            );

            services.AddActivityScope().AddCommandHandlerMetrics().AddQueryHandlerMetrics();

            services.AddEventDispatcher();
            services.AddScoped<IEventMapper, EventMapper>();
            services.AddScoped<IRequestManager, RequestManager>();
        }
    }
}
