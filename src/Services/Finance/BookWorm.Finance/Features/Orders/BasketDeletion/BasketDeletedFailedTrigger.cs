using BookWorm.Contracts;
using Microsoft.Azure.Functions.Worker;

namespace BookWorm.Finance.Features.Orders.BasketDeletion;

public sealed class BasketDeletedFailedTrigger(IAvroMessageDeserializer deserializer)
{
    [Function(nameof(BasketDeletedFailedTrigger))]
    public async Task RunAsync(
        [KafkaTrigger(
            "%BrokerList%",
            "%KafkaTopics:BasketDeletedFailed%",
            ConsumerGroup = Services.Finance
        )]
            KafkaRecord record,
        [DurableClient] DurableTaskClient client,
        CancellationToken cancellationToken
    )
    {
        var @event = await deserializer.DeserializeAsync<BasketDeletedFailedIntegrationEvent>(
            record.Value,
            record.Topic,
            cancellationToken
        );

        await HandleAsync(@event, client, cancellationToken);
    }

    internal static Task HandleAsync(
        BasketDeletedFailedIntegrationEvent @event,
        DurableTaskClient client,
        CancellationToken cancellationToken
    )
    {
        return client.RaiseEventAsync(
            @event.OrderId.ToString(),
            OrderOrchestrationExternalEvents.BasketDeletedFailed,
            @event,
            cancellationToken
        );
    }
}
