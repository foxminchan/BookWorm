using BookWorm.Chassis.CQRS.Pipelines;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BookWorm.Chassis.CQRS;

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
            services.AddScoped<DbContext>(sp => sp.GetRequiredService<TDbContext>());
            services.AddScoped(typeof(IPipelineBehavior<,>), typeof(TransactionBehavior<,>));
            return services;
        }
    }
}
