using System.Collections.Concurrent;
using BookWorm.Contracts;
using Dekaf.SchemaRegistry;
using Dekaf.Serialization;

namespace BookWorm.Chassis.EventBus.Kafka;

internal sealed class AvroSchemaRegistryMessageDeserializer(ISchemaRegistryClient schemaRegistry)
    : IAvroMessageDeserializer
{
    private readonly ConcurrentDictionary<Type, object> _deserializers = new();

    private readonly ISchemaRegistryClient _schemaRegistry = schemaRegistry
        ?? throw new ArgumentNullException(nameof(schemaRegistry));

    public async ValueTask<T> DeserializeAsync<T>(
        ReadOnlyMemory<byte> payload,
        string topic,
        CancellationToken cancellationToken = default
    )
        where T : class, IIntegrationEvent
    {
        if (payload.IsEmpty)
        {
            throw new InvalidOperationException(
                $"Kafka message payload for '{typeof(T).Name}' on topic '{topic}' is empty."
            );
        }

        var deserializer =
            (IDeserializer<T>)
                _deserializers.GetOrAdd(
                    typeof(T),
                    static (_, schemaRegistry) =>
                        AvroSerdeFactory.CreateDeserializer<T>(schemaRegistry, new()),
                    _schemaRegistry
                );

        var context = new SerializationContext
        {
            Component = SerializationComponent.Value,
            Topic = topic,
        };

        T? result;
        if (deserializer is IAsyncDeserializerPreparer<T> preparer)
        {
            if (preparer.TryDeserialize(payload, context, out result))
            {
                return result
                    ?? throw new InvalidOperationException(
                        $"Failed to deserialize Avro payload as '{typeof(T).Name}'."
                    );
            }

            await preparer.PrepareAsync(payload, context, cancellationToken);
        }

        result = deserializer.Deserialize(payload, context);

        return result
            ?? throw new InvalidOperationException(
                $"Failed to deserialize Avro payload as '{typeof(T).Name}'."
            );
    }
}
