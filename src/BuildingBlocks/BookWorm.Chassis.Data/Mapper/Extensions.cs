using Microsoft.Extensions.DependencyInjection;
using Scrutor;

namespace BookWorm.Chassis.Data.Mapper;

public static class Extensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Registers all non-abstract mapper implementations from the specified assembly into the dependency injection
        ///     container.
        /// </summary>
        /// <param name="type">
        ///     A type used to resolve the target assembly to scan for implementations of
        ///     <see cref="IMapper{TSource, TDestination}" /> and <see cref="IAsyncMapper{TSource, TDestination}" />.
        /// </param>
        public void AddMapper(Type type)
        {
            services.Scan(scan =>
                scan.FromAssembliesOf(type)
                    .AddClasses(
                        classes =>
                            classes.AssignableToAny(typeof(IMapper<,>), typeof(IAsyncMapper<,>)),
                        false
                    )
                    .UsingRegistrationStrategy(RegistrationStrategy.Skip)
                    .AsImplementedInterfaces(IsMapperInterface)
                    .WithScopedLifetime()
            );
        }
    }

    private static bool IsMapperInterface(Type serviceType)
    {
        return serviceType.IsGenericType
            && serviceType.GetGenericTypeDefinition() is { } genericDefinition
            && (
                genericDefinition == typeof(IMapper<,>)
                || genericDefinition == typeof(IAsyncMapper<,>)
            );
    }
}
