using BookWorm.Chassis.CQRS;
using BookWorm.Chassis.Data.CQRS;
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
                .AddMediator(options =>
                {
                    options.ServiceLifetime = ServiceLifetime.Scoped;
                    options.Assemblies = [typeof(OrderingApiMarker)];
                    options.GenerateTypesAsInternal = true;
                })
                .ApplyDefaultBehaviors()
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

            services.AddEventDispatcher();
            services.AddScoped<EventUserContext>();
            services.AddScoped<IEventMapper, EventMapper>();
            services.AddScoped<IRequestManager, RequestManager>();
        }
    }
}
