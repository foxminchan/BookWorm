using BookWorm.Contracts;
using Microsoft.Extensions.Hosting;
using Wolverine.Configuration;
using Wolverine.Kafka;
using Wolverine.Runtime;
using Wolverine.Runtime.Routing;

namespace BookWorm.Chassis.EventBus.Wolverine;

internal sealed class KafkaIntegrationEventListenerConvention(IHostEnvironment environment)
    : IMessageRoutingConvention
{
    public void DiscoverListeners(
        IWolverineRuntime runtime,
        IReadOnlyList<Type> handledMessageTypes
    )
    {
        var topics = handledMessageTypes
            .Where(static type => type.IsAssignableTo(typeof(IIntegrationEvent)))
            .Select(type =>
                KafkaTopicRouter.CreateTopicName(
                    type,
                    environment.ApplicationName,
                    environment.EnvironmentName
                )
            )
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        switch (topics.Length)
        {
            case 0:
                return;
            case 1:
                runtime.Options.ListenToKafkaTopic(topics[0]);
                break;
            default:
                runtime.Options.ListenToKafkaTopics(topics);
                break;
        }
    }

    public IEnumerable<Endpoint> DiscoverSenders(Type messageType, IWolverineRuntime runtime)
    {
        return [];
    }

    public RoutingConventionDescriptor Describe(IWolverineRuntime runtime)
    {
        return new()
        {
            Name = nameof(KafkaIntegrationEventListenerConvention),
            Description =
                "Subscribes to Kafka topics for handled IIntegrationEvent types using IntegrationMessageOwnerAttribute.",
            TransportScheme = "kafka",
        };
    }
}
