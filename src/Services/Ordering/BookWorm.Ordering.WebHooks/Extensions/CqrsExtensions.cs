using BookWorm.Chassis.CQRS;
using BookWorm.Chassis.Data.CQRS;

namespace BookWorm.Ordering.WebHooks.Extensions;

internal static class CqrsExtensions
{
    extension(IServiceCollection services)
    {
        public void AddCqrsInfrastructure()
        {
            services
                .AddMediator(options => options.ServiceLifetime = ServiceLifetime.Scoped)
                .ApplyDefaultBehaviors()
                .ApplyTransactionBehavior<WebHooksDbContext>();

            services.AddValidatorsFromAssemblyContaining<WebHooksApiMarker>(
                includeInternalTypes: true
            );
        }
    }
}
