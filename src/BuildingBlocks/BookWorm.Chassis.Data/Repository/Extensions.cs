using Microsoft.Extensions.DependencyInjection;
using Scrutor;

namespace BookWorm.Chassis.Data.Repository;

public static class Extensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Registers all concrete repository implementations from the assembly that contains the specified type
        ///     against their matching interface (for example, <c>BookRepository</c> as <c>IBookRepository</c>).
        /// </summary>
        /// <param name="type">A type used to locate the target assembly for repository scanning.</param>
        public void AddRepositories(Type type)
        {
            services.Scan(scan =>
                scan.FromAssembliesOf(type)
                    .AddClasses(classes => classes.AssignableTo(typeof(IRepository<>)), false)
                    .UsingRegistrationStrategy(RegistrationStrategy.Skip)
                    .AsMatchingInterface()
                    .WithScopedLifetime()
            );
        }
    }
}
