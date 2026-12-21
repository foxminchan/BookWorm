using System.Reflection;
using BookWorm.Contracts;
using Wolverine.Attributes;

namespace BookWorm.Chassis.EventBus.Reflection;

internal static class IntegrationTypeExtensions
{
    private static readonly HashSet<string> _conventionMethodNames =
    [
        "Handle",
        "HandleAsync",
        "Consume",
        "ConsumeAsync",
    ];

    extension(IEnumerable<Assembly> assemblies)
    {
        internal IEnumerable<Type> GetHandledIntegrationEventTypes()
        {
            return assemblies
                .SelectMany(assembly => assembly.GetTypes())
                .Where(type => type is { IsClass: true, IsAbstract: false })
                .SelectMany(type =>
                {
                    var isConventionHandlerClass = type.Name.EndsWith(
                        "Handler",
                        StringComparison.Ordinal
                    );

                    return type.GetMethods(
                            BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static
                        )
                        .Where(method => method.IsMessageHandlerMethod(isConventionHandlerClass));
                })
                .Select(method => method.GetParameters()[0].ParameterType)
                .Where(type => type.IsAssignableTo(typeof(IIntegrationEvent)))
                .Distinct();
        }
    }

    extension(MethodInfo method)
    {
        private bool IsMessageHandlerMethod(bool isConventionHandlerClass)
        {
            if (method.GetParameters().Length == 0)
            {
                return false;
            }

            return method.GetCustomAttribute<WolverineHandlerAttribute>() is not null
                || (isConventionHandlerClass && _conventionMethodNames.Contains(method.Name));
        }
    }
}
