using BookWorm.Contracts;
using Microsoft.Azure.Functions.Worker;

namespace BookWorm.Finance.Features.Orders.OrderCompletion;

public sealed class OrderCompletedTrigger
{
    [Function(nameof(OrderCompletedTrigger))]
    public Task RunAsync(
        [KafkaTrigger(
            "%BrokerList%",
            "%KafkaTopics:OrderStatusChangedToComplete%",
            ConsumerGroup = Services.Finance
        )]
            string message,
        [DurableClient] DurableTaskClient client,
        CancellationToken cancellationToken
    )
    {
        var @event = CloudEventsMessageParser.Deserialize(
            message,
            FinanceEventSerializationContext.Default.OrderStatusChangedToCompleteIntegrationEvent
        );

        return HandleAsync(@event, client, cancellationToken);
    }

    internal static Task HandleAsync(
        OrderStatusChangedToCompleteIntegrationEvent @event,
        DurableTaskClient client,
        CancellationToken cancellationToken
    )
    {
        return client.RaiseEventAsync(
            @event.OrderId.ToString(),
            OrderOrchestrationExternalEvents.OrderCompleted,
            @event,
            cancellationToken
        );
    }
}
