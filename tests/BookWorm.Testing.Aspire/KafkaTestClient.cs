using System.Reflection;
using System.Text;
using BookWorm.Chassis.EventBus.Wolverine;
using BookWorm.Contracts;
using Dekaf;
using Dekaf.Consumer;
using Dekaf.Producer;
using Dekaf.SchemaRegistry;
using Dekaf.SchemaRegistry.Avro;
using Dekaf.Serialization;
using Wolverine.Attributes;

namespace BookWorm.Testing.Aspire;

/// <summary>
///     Minimal Kafka + Schema Registry test helper for publishing and consuming
///     Avro-serialized BookWorm integration events using Wolverine headers.
/// </summary>
public static class KafkaTestClient
{
    public static async Task PublishAsync<TEvent>(
        string bootstrapServers,
        string schemaRegistryUrl,
        TEvent message,
        string applicationName = "BookWorm.Tests",
        string environmentName = "Development",
        CancellationToken cancellationToken = default
    )
        where TEvent : class, IIntegrationEvent
    {
        var topic = KafkaTopicRouter.CreateTopicName(
            typeof(TEvent),
            applicationName,
            environmentName
        );
        var messageIdentity = ResolveMessageIdentity(typeof(TEvent));

        using var schemaRegistry = new SchemaRegistryClient(
            new SchemaRegistryConfig { Url = schemaRegistryUrl }
        );
        var serializer = CreateSerializer<TEvent>(schemaRegistry);

        await using var producer = await Kafka
            .CreateProducer<string, TEvent>()
            .WithBootstrapServers(bootstrapServers)
            .WithValueSerializer(serializer)
            .BuildAsync(cancellationToken);

        var headers = new Headers
        {
            { "content-type", Encoding.UTF8.GetBytes("application/avro") },
            { "message-type", Encoding.UTF8.GetBytes(messageIdentity) },
        };

        var kafkaMessage = new ProducerMessage<string, TEvent>
        {
            Topic = topic,
            Key = message.Id.ToString(),
            Value = message,
            Headers = headers,
        };

        await producer.ProduceAsync(kafkaMessage, cancellationToken);
    }

    public static async Task<TEvent> WaitForMessageAsync<TEvent>(
        string bootstrapServers,
        string schemaRegistryUrl,
        Func<TEvent, bool> predicate,
        TimeSpan timeout,
        string applicationName = "BookWorm.Tests",
        string environmentName = "Development",
        CancellationToken cancellationToken = default
    )
        where TEvent : class, IIntegrationEvent
    {
        var topic = KafkaTopicRouter.CreateTopicName(
            typeof(TEvent),
            applicationName,
            environmentName
        );

        using var schemaRegistry = new SchemaRegistryClient(
            new SchemaRegistryConfig { Url = schemaRegistryUrl }
        );
        var deserializer = CreateDeserializer<TEvent>(schemaRegistry);

        await using var consumer = await Kafka
            .CreateConsumer<string, TEvent>()
            .WithBootstrapServers(bootstrapServers)
            .WithGroupId($"integration-tests-{Guid.NewGuid():N}")
            .WithAutoOffsetReset(AutoOffsetReset.Earliest)
            .WithValueDeserializer(deserializer)
            .SubscribeTo(topic)
            .BuildAsync(cancellationToken);

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(timeout);

        try
        {
            await foreach (var result in consumer.ConsumeAsync(timeoutCts.Token))
            {
                if (result.Value is not null && predicate(result.Value))
                {
                    return result.Value;
                }
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException(
                $"No matching '{typeof(TEvent).Name}' message received on topic '{topic}' within {timeout.TotalSeconds:F1}s."
            );
        }

        throw new TimeoutException(
            $"Consumer stream ended before matching '{typeof(TEvent).Name}' message on topic '{topic}'."
        );
    }

    private static string ResolveMessageIdentity(Type messageType)
    {
        var identity = messageType.GetCustomAttribute<MessageIdentityAttribute>();
        return identity?.Alias ?? messageType.FullName ?? messageType.Name;
    }

    private static ISerializer<TEvent> CreateSerializer<TEvent>(ISchemaRegistryClient registry)
        where TEvent : class, IIntegrationEvent
    {
        var config = new AvroSerializerConfig
        {
            SubjectNameStrategy = SubjectNameStrategy.TopicName,
            AutoRegisterSchemas = true,
        };

        var factory = typeof(TEvent).GetMethod(
            "CreateAvroSerializer",
            BindingFlags.Public | BindingFlags.Static,
            [typeof(ISchemaRegistryClient), typeof(AvroSerializerConfig), typeof(bool)]
        );

        return factory?.Invoke(null, [registry, config, false]) is ISerializer<TEvent> serializer
            ? serializer
            : throw new InvalidOperationException(
                $"Type '{typeof(TEvent).FullName}' does not expose a generated CreateAvroSerializer method."
            );
    }

    private static IDeserializer<TEvent> CreateDeserializer<TEvent>(ISchemaRegistryClient registry)
        where TEvent : class, IIntegrationEvent
    {
        var config = new AvroDeserializerConfig();

        var factory = typeof(TEvent).GetMethod(
            "CreateAvroDeserializer",
            BindingFlags.Public | BindingFlags.Static,
            [typeof(ISchemaRegistryClient), typeof(AvroDeserializerConfig), typeof(bool)]
        );

        return
            factory?.Invoke(null, [registry, config, false]) is IDeserializer<TEvent> deserializer
            ? deserializer
            : throw new InvalidOperationException(
                $"Type '{typeof(TEvent).FullName}' does not expose a generated CreateAvroDeserializer method."
            );
    }
}
