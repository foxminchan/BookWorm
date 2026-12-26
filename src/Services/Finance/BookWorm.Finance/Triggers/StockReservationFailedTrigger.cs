using BookWorm.Contracts;
using Microsoft.Azure.Functions.Worker;

namespace BookWorm.Finance.Triggers;

public sealed class StockReservationFailedTrigger(IAvroMessageDeserializer deserializer)
{
    [Function(nameof(StockReservationFailedTrigger))]
    public async Task RunAsync(
        [KafkaTrigger(
            "%BrokerList%",
            "%KafkaTopics:StockReservationFailed%",
            ConsumerGroup = Services.Finance
        )]
            KafkaRecord record,
        [DurableClient] DurableTaskClient client,
        CancellationToken cancellationToken
    )
    {
        var @event = await deserializer.DeserializeAsync<StockReservationFailedIntegrationEvent>(
            record.Value,
            record.Topic,
            cancellationToken
        );

        await HandleAsync(@event, client, cancellationToken);
    }

    private static Task HandleAsync(
        StockReservationFailedIntegrationEvent @event,
        DurableTaskClient client,
        CancellationToken cancellationToken
    )
    {
        return client.RaiseEventAsync(
            @event.OrderId.ToString(),
            OrderOrchestrationExternalEvents.StockReservationFailed,
            @event,
            cancellationToken
        );
    }
}
