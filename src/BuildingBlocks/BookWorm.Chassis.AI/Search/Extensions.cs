using Microsoft.Extensions.DependencyInjection;

namespace BookWorm.Chassis.AI.Search;

public static class Extensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Registers the hybrid search service (<see cref="ISearch" />) in the dependency injection container.
        /// </summary>
        public void AddHybridSearch()
        {
            services.AddScoped<ISearch, HybridSearch>();
        }
    }
}
