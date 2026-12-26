using BookWorm.Contracts;
using Microsoft.Azure.Functions.Worker;

namespace BookWorm.Finance.Triggers;

public sealed class StockReservedTrigger(IAvroMessageDeserializer deserializer)
{
    [Function(nameof(StockReservedTrigger))]
    public async Task RunAsync(
        [KafkaTrigger(
            "%BrokerList%",
            "%KafkaTopics:StockReserved%",
            ConsumerGroup = Services.Finance
        )]
            KafkaRecord record,
        [DurableClient] DurableTaskClient client,
        CancellationToken cancellationToken
    )
    {
        var @event = await deserializer.DeserializeAsync<StockReservedIntegrationEvent>(
            record.Value,
            record.Topic,
            cancellationToken
        );

        await HandleAsync(@event, client, cancellationToken);
    }

    private static Task HandleAsync(
        StockReservedIntegrationEvent @event,
        DurableTaskClient client,
        CancellationToken cancellationToken
    )
    {
        return client.RaiseEventAsync(
            @event.OrderId.ToString(),
            OrderOrchestrationExternalEvents.StockReserved,
            @event,
            cancellationToken
        );
    }
}
