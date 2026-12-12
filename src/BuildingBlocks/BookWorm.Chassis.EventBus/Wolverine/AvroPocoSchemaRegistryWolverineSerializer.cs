using BookWorm.Chassis.EventBus.Kafka;
using Dekaf.SchemaRegistry;
using Dekaf.SchemaRegistry.Avro;
using Dekaf.Serialization;
using Wolverine.Kafka.Serialization;

namespace BookWorm.Chassis.EventBus.Wolverine;

internal sealed class AvroPocoSchemaRegistryWolverineSerializer(
    ISchemaRegistryClient schemaRegistry,
    AvroSerializerConfig? serializerConfig = null,
    AvroDeserializerConfig? deserializerConfig = null
) : SchemaRegistrySerializer
{
    private readonly AvroDeserializerConfig _deserializerConfig = deserializerConfig
        ?? new AvroDeserializerConfig();

    private readonly ISchemaRegistryClient _schemaRegistry = schemaRegistry
        ?? throw new ArgumentNullException(nameof(schemaRegistry));

    private readonly AvroSerializerConfig _serializerConfig = serializerConfig
        ?? new AvroSerializerConfig();

    public override string ContentType => "application/avro";

    protected override ISerializer<T> CreateTypedSerializer<T>()
    {
        return AvroSerdeFactory.CreateSerializer<T>(_schemaRegistry, _serializerConfig);
    }

    protected override IDeserializer<T> CreateTypedDeserializer<T>()
    {
        return AvroSerdeFactory.CreateDeserializer<T>(_schemaRegistry, _deserializerConfig);
    }
}
