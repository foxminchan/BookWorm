using BookWorm.Contracts;
using Microsoft.Azure.Functions.Worker;

namespace BookWorm.Finance.Features.Orders.OrderCancellation;

public sealed class OrderCancelledTrigger(IAvroMessageDeserializer deserializer)
{
    [Function(nameof(OrderCancelledTrigger))]
    public async Task RunAsync(
        [KafkaTrigger(
            "%BrokerList%",
            "%KafkaTopics:OrderStatusChangedToCancel%",
            ConsumerGroup = Services.Finance
        )]
            KafkaRecord record,
        [DurableClient] DurableTaskClient client,
        CancellationToken cancellationToken
    )
    {
        var @event =
            await deserializer.DeserializeAsync<OrderStatusChangedToCancelIntegrationEvent>(
                record.Value,
                record.Topic,
                cancellationToken
            );

        await HandleAsync(@event, client, cancellationToken);
    }

    internal static Task HandleAsync(
        OrderStatusChangedToCancelIntegrationEvent @event,
        DurableTaskClient client,
        CancellationToken cancellationToken
    )
    {
        return client.RaiseEventAsync(
            @event.OrderId.ToString(),
            OrderOrchestrationExternalEvents.OrderCancelled,
            @event,
            cancellationToken
        );
    }
}
