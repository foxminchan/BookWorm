using BookWorm.Contracts;

namespace BookWorm.Chassis.EventBus.Kafka;

public interface IAvroMessageDeserializer
{
    /// <summary>
    ///     Deserializes a raw Avro message payload for the specified topic.
    /// </summary>
    /// <typeparam name="T">The integration event type.</typeparam>
    /// <param name="payload">The serialized Avro payload bytes.</param>
    /// <param name="topic">The Kafka topic from which the message was received.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The deserialized integration event instance.</returns>
    ValueTask<T> DeserializeAsync<T>(
        ReadOnlyMemory<byte> payload,
        string topic,
        CancellationToken cancellationToken = default
    )
        where T : class, IIntegrationEvent;
}
