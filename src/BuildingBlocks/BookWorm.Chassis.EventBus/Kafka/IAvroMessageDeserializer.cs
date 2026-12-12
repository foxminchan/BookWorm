using BookWorm.Contracts;

namespace BookWorm.Chassis.EventBus.Kafka;

public interface IAvroMessageDeserializer
{
    ValueTask<T> DeserializeAsync<T>(
        ReadOnlyMemory<byte> payload,
        string topic,
        CancellationToken cancellationToken = default
    )
        where T : class, IIntegrationEvent;
}
