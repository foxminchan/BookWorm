using System.Reflection;
using Avro.Specific;
using Dekaf.SchemaRegistry;
using Dekaf.SchemaRegistry.Avro;
using Dekaf.Serialization;

namespace BookWorm.Chassis.EventBus.Kafka;

internal static class AvroSerdeFactory
{
    public static ISerializer<T> CreateSerializer<T>(
        ISchemaRegistryClient schemaRegistry,
        AvroSerializerConfig config
    )
    {
        return CreateGeneratedFactory<T, ISerializer<T>, AvroSerializerConfig>(
            "CreateAvroSerializer",
            schemaRegistry,
            config
        )
            ?? (
                typeof(ISpecificRecord).IsAssignableFrom(typeof(T))
                    ? new AvroSchemaRegistrySerializer<T>(schemaRegistry, config, false)
                    : throw CreateUnsupportedTypeException(typeof(T))
            );
    }

    public static IDeserializer<T> CreateDeserializer<T>(
        ISchemaRegistryClient schemaRegistry,
        AvroDeserializerConfig config
    )
    {
        return CreateGeneratedFactory<T, IDeserializer<T>, AvroDeserializerConfig>(
            "CreateAvroDeserializer",
            schemaRegistry,
            config
        )
            ?? (
                typeof(ISpecificRecord).IsAssignableFrom(typeof(T))
                    ? new AvroSchemaRegistryDeserializer<T>(schemaRegistry, config, false)
                    : throw CreateUnsupportedTypeException(typeof(T))
            );
    }

    private static TResult? CreateGeneratedFactory<T, TResult, TConfig>(
        string methodName,
        ISchemaRegistryClient schemaRegistry,
        TConfig config
    )
        where TResult : class
    {
        var factory = typeof(T).GetMethod(
            methodName,
            BindingFlags.Public | BindingFlags.Static,
            [typeof(ISchemaRegistryClient), typeof(TConfig), typeof(bool)]
        );

        return (TResult?)factory?.Invoke(null, [schemaRegistry, config, false]);
    }

    private static InvalidOperationException CreateUnsupportedTypeException(Type type)
    {
        return new(
            $"Type '{type.FullName}' must be decorated with [AvroRecord] or implement ISpecificRecord."
        );
    }
}
