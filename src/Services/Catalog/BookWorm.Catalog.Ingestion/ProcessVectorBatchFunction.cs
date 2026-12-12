using BookWorm.Chassis.EventBus.Kafka;
using BookWorm.Contracts;
using Microsoft.Azure.Functions.Worker;

namespace BookWorm.Catalog.Ingestion;

public sealed partial class ProcessVectorBatchFunction(
    IVectorBatchProcessor processor,
    IAvroMessageDeserializer deserializer,
    ILogger<ProcessVectorBatchFunction> logger
)
{
    private const string TopicName = $"{Services.Scheduler}.process-vector-batch";

    [Function(nameof(ProcessVectorBatch))]
    public async Task ProcessVectorBatch(
        [KafkaTrigger("%BrokerList%", TopicName, ConsumerGroup = Services.CatalogIngestion)]
            KafkaRecord record,
        CancellationToken cancellationToken
    )
    {
        var @event = await deserializer.DeserializeAsync<ProcessVectorBatchIntegrationEvent>(
            record.Value,
            record.Topic,
            cancellationToken
        );

        LogReceivedEvent(logger, @event.Id, record.Value?.Length ?? 0);

        await processor.ProcessAsync(cancellationToken);
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Received vector batch trigger event {EventId} ({Length} bytes)"
    )]
    private static partial void LogReceivedEvent(ILogger logger, Guid eventId, int length);
}
