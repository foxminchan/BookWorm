using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BookWorm.Chassis.Data.CQRS;

public static class TransactionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Registers the transaction pipeline behavior for the specified database context.
        /// </summary>
        /// <typeparam name="TDbContext">
        ///     The database context type used to resolve the transactional scope.
        /// </typeparam>
        /// <returns>
        ///     The current service collection.
        /// </returns>
        public IServiceCollection ApplyTransactionBehavior<TDbContext>()
            where TDbContext : DbContext
        {
            services.TryAddScoped<DbContext>(sp => sp.GetRequiredService<TDbContext>());
            services.TryAddEnumerable(
                ServiceDescriptor.Scoped(
                    typeof(IPipelineBehavior<,>),
                    typeof(TransactionBehavior<,>)
                )
            );
            return services;
        }
    }
}
