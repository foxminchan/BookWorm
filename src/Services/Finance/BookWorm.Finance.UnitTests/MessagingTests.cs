using System.Buffers.Binary;
using BookWorm.Chassis.EventBus.Kafka;
using BookWorm.Chassis.EventBus.Wolverine;
using BookWorm.Contracts;
using Dekaf.SchemaRegistry;
using Microsoft.Extensions.Hosting;
using Wolverine.Runtime.Serialization;

namespace BookWorm.Finance.UnitTests;

public sealed class MessagingTests
{
    [Test]
    public async Task GivenAvroPocoContract_WhenSerializingAndDeserializing_ThenShouldPreserveConfluentWireFormatAndFields()
    {
        var schemaRegistry = new InMemorySchemaRegistryClient();
        var serializer = new AvroPocoSchemaRegistryWolverineSerializer(
            schemaRegistry,
            new()
            {
                SubjectNameStrategy = SubjectNameStrategy.TopicName,
                AutoRegisterSchemas = true,
            }
        );
        var deserializer = new AvroSchemaRegistryMessageDeserializer(schemaRegistry);

        const string topic = "bookworm.development.ordering.user-checked-out";
        var orderId = Guid.CreateVersion7();
        var basketId = Guid.CreateVersion7();
        var @event = new UserCheckedOutIntegrationEvent(
            orderId,
            basketId,
            "John Doe",
            "john@example.com",
            42.50m
        );

        var bytes = await ((IAsyncMessageSerializer)serializer).WriteAsync(
            new(@event) { TopicName = topic, Destination = new($"kafka://topic/{topic}") }
        );

        bytes.Length.ShouldBeGreaterThan(5);
        bytes[0].ShouldBe((byte)0x00);
        var schemaId = BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(1, 4));
        schemaId.ShouldBe(1);
        (await schemaRegistry.GetAllSubjectsAsync()).ShouldContain($"{topic}-value");

        var parsed = await deserializer.DeserializeAsync<UserCheckedOutIntegrationEvent>(
            bytes,
            topic
        );

        parsed.Id.ShouldBe(@event.Id);
        parsed.OrderId.ShouldBe(orderId);
        parsed.BasketId.ShouldBe(basketId);
        parsed.FullName.ShouldBe("John Doe");
        parsed.Email.ShouldBe("john@example.com");
        parsed.TotalMoney.ShouldBe(42.50m);
    }

    [Test]
    public async Task GivenNullableFields_WhenSerializingAndDeserializingAvro_ThenShouldPreserveNulls()
    {
        var schemaRegistry = new InMemorySchemaRegistryClient();
        var serializer = new AvroPocoSchemaRegistryWolverineSerializer(schemaRegistry);
        var deserializer = new AvroSchemaRegistryMessageDeserializer(schemaRegistry);

        const string topic = "bookworm.development.basket.delete-failed";
        var orderId = Guid.CreateVersion7();
        var basketId = Guid.CreateVersion7();
        var @event = new BasketDeletedFailedIntegrationEvent(orderId, basketId, null, 10.00m);

        var bytes = await ((IAsyncMessageSerializer)serializer).WriteAsync(
            new(@event) { TopicName = topic, Destination = new($"kafka://topic/{topic}") }
        );
        var parsed = await deserializer.DeserializeAsync<BasketDeletedFailedIntegrationEvent>(
            bytes,
            topic
        );

        parsed.OrderId.ShouldBe(orderId);
        parsed.BasketId.ShouldBe(basketId);
        parsed.Email.ShouldBeNull();
        parsed.TotalMoney.ShouldBe(10.00m);
    }

    [Test]
    public void GivenEnvironment_WhenResolvingTopics_ThenShouldMatchWolverineTopicConvention()
    {
        var env = new Mock<IHostEnvironment>();
        env.Setup(e => e.ApplicationName).Returns("BookWorm.Finance");
        env.Setup(e => e.EnvironmentName).Returns("Development");

        KafkaTopicRouter
            .CreateTopicName<UserCheckedOutIntegrationEvent>(env.Object)
            .ShouldBe("bookworm.development.ordering.user-checked-out");
        KafkaTopicRouter
            .CreateTopicName<BasketDeletedCompleteIntegrationEvent>(env.Object)
            .ShouldBe("bookworm.development.basket.delete-complete");
        KafkaTopicRouter
            .CreateTopicName<BasketDeletedFailedIntegrationEvent>(env.Object)
            .ShouldBe("bookworm.development.basket.delete-failed");
        KafkaTopicRouter
            .CreateTopicName<OrderStatusChangedToCompleteIntegrationEvent>(env.Object)
            .ShouldBe("bookworm.development.ordering.order-status-change-to-complete");
        KafkaTopicRouter
            .CreateTopicName<OrderStatusChangedToCancelIntegrationEvent>(env.Object)
            .ShouldBe("bookworm.development.ordering.order-status-change-to-cancel");
        KafkaTopicRouter
            .CreateTopicName<PlaceOrderCommand>(env.Object)
            .ShouldBe("bookworm.development.finance.place-order");
    }

    internal sealed class InMemorySchemaRegistryClient : ISchemaRegistryClient
    {
        private readonly Lock _lock = new();
        private readonly Dictionary<int, Schema> _schemasById = [];
        private readonly Dictionary<string, List<RegisteredSchema>> _subjects = [];
        private int _nextId;

        public Task<int> RegisterSchemaAsync(
            string subject,
            Schema schema,
            CancellationToken cancellationToken = default
        )
        {
            lock (_lock)
            {
                if (!_subjects.TryGetValue(subject, out var versions))
                {
                    versions = [];
                    _subjects[subject] = versions;
                }

                var existing = versions.FirstOrDefault(v =>
                    string.Equals(
                        v.Schema.SchemaString,
                        schema.SchemaString,
                        StringComparison.Ordinal
                    )
                );
                if (existing is not null)
                {
                    return Task.FromResult(existing.Id);
                }

                var id = ++_nextId;
                _schemasById[id] = schema;
                versions.Add(
                    new()
                    {
                        Id = id,
                        Subject = subject,
                        Version = versions.Count + 1,
                        Schema = schema,
                    }
                );
                return Task.FromResult(id);
            }
        }

        public Task<int> GetOrRegisterSchemaAsync(
            string subject,
            Schema schema,
            CancellationToken cancellationToken = default
        )
        {
            return RegisterSchemaAsync(subject, schema, cancellationToken);
        }

        public Task<Schema> GetSchemaAsync(int id, CancellationToken cancellationToken = default)
        {
            lock (_lock)
            {
                return _schemasById.TryGetValue(id, out var schema)
                    ? Task.FromResult(schema)
                    : throw new KeyNotFoundException($"Schema ID {id} not found.");
            }
        }

        public Task<Schema> GetSchemaAsync(
            int id,
            string subject,
            CancellationToken cancellationToken = default
        )
        {
            return GetSchemaAsync(id, cancellationToken);
        }

        public Task<RegisteredSchema> GetSchemaBySubjectAsync(
            string subject,
            string version = "latest",
            CancellationToken cancellationToken = default
        )
        {
            lock (_lock)
            {
                if (!_subjects.TryGetValue(subject, out var versions) || versions.Count == 0)
                {
                    throw new KeyNotFoundException($"Subject '{subject}' not found.");
                }

                if (string.Equals(version, "latest", StringComparison.OrdinalIgnoreCase))
                {
                    return Task.FromResult(versions[^1]);
                }

                var versionNumber = int.Parse(version);
                return Task.FromResult(versions.Single(v => v.Version == versionNumber));
            }
        }

        public Task<IReadOnlyList<string>> GetAllSubjectsAsync(
            CancellationToken cancellationToken = default
        )
        {
            lock (_lock)
            {
                return Task.FromResult<IReadOnlyList<string>>([.. _subjects.Keys]);
            }
        }

        public Task<IReadOnlyList<int>> GetVersionsAsync(
            string subject,
            CancellationToken cancellationToken = default
        )
        {
            lock (_lock)
            {
                return _subjects.TryGetValue(subject, out var versions)
                    ? Task.FromResult<IReadOnlyList<int>>([.. versions.Select(v => v.Version)])
                    : Task.FromResult<IReadOnlyList<int>>([]);
            }
        }

        public Task<bool> IsCompatibleAsync(
            string subject,
            Schema schema,
            string version = "latest",
            CancellationToken cancellationToken = default
        )
        {
            return Task.FromResult(true);
        }

        public Task<IReadOnlyList<int>> DeleteSubjectAsync(
            string subject,
            bool permanent = false,
            CancellationToken cancellationToken = default
        )
        {
            lock (_lock)
            {
                _subjects.Remove(subject, out var removed);
                return Task.FromResult<IReadOnlyList<int>>(
                    removed?.Select(v => v.Version).ToArray() ?? []
                );
            }
        }

        public void Dispose() { }
    }
}
