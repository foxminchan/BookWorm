using BookWorm.Contracts;
using Microsoft.Azure.Functions.Worker;

namespace BookWorm.Finance.Features.Orders.OrderCompletion;

public sealed class OrderCompletedTrigger(IAvroMessageDeserializer deserializer)
{
    [Function(nameof(OrderCompletedTrigger))]
    public async Task RunAsync(
        [KafkaTrigger(
            "%BrokerList%",
            "%KafkaTopics:OrderStatusChangedToComplete%",
            ConsumerGroup = Services.Finance
        )]
            KafkaRecord record,
        [DurableClient] DurableTaskClient client,
        CancellationToken cancellationToken
    )
    {
        var @event =
            await deserializer.DeserializeAsync<OrderStatusChangedToCompleteIntegrationEvent>(
                record.Value,
                record.Topic,
                cancellationToken
            );

        await HandleAsync(@event, client, cancellationToken);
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
