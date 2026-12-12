using BookWorm.Contracts;
using Microsoft.Azure.Functions.Worker;

namespace BookWorm.Finance.Features.Orders.BasketDeletion;

public sealed class BasketDeletedCompleteTrigger(IAvroMessageDeserializer deserializer)
{
    [Function(nameof(BasketDeletedCompleteTrigger))]
    public async Task RunAsync(
        [KafkaTrigger(
            "%BrokerList%",
            "%KafkaTopics:BasketDeletedComplete%",
            ConsumerGroup = Services.Finance
        )]
            KafkaRecord record,
        [DurableClient] DurableTaskClient client,
        CancellationToken cancellationToken
    )
    {
        var @event = await deserializer.DeserializeAsync<BasketDeletedCompleteIntegrationEvent>(
            record.Value,
            record.Topic,
            cancellationToken
        );

        await HandleAsync(@event, client, cancellationToken);
    }

    internal static Task HandleAsync(
        BasketDeletedCompleteIntegrationEvent @event,
        DurableTaskClient client,
        CancellationToken cancellationToken
    )
    {
        return client.RaiseEventAsync(
            @event.OrderId.ToString(),
            OrderOrchestrationExternalEvents.BasketDeletedComplete,
            @event,
            cancellationToken
        );
    }
}
