using System.Buffers.Binary;
using System.Security.Claims;
using BookWorm.Chassis.EventBus;
using BookWorm.Chassis.EventBus.Dispatcher;
using BookWorm.Chassis.EventBus.Kafka;
using BookWorm.Chassis.EventBus.Wolverine;
using BookWorm.Contracts;
using BookWorm.SharedKernel.SeedWork;
using Dekaf.SchemaRegistry;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Wolverine;
using Wolverine.Kafka;
using Wolverine.Kafka.Internals;
using Wolverine.Runtime;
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
            new(@event) { TopicName = topic, Destination = KafkaEndpointUri.Topic(topic) }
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
            new(@event) { TopicName = topic, Destination = KafkaEndpointUri.Topic(topic) }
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
        KafkaTopicRouter
            .CreateTopicName<ReserveStockCommand>(env.Object)
            .ShouldBe("bookworm.development.finance.reserve-stock");
        KafkaTopicRouter
            .CreateTopicName<ReleaseStockCommand>(env.Object)
            .ShouldBe("bookworm.development.finance.release-stock");
        KafkaTopicRouter
            .CreateTopicName<StockReservedIntegrationEvent>(env.Object)
            .ShouldBe("bookworm.development.catalog.stock-reserved");
        KafkaTopicRouter
            .CreateTopicName<StockReservationFailedIntegrationEvent>(env.Object)
            .ShouldBe("bookworm.development.catalog.stock-reservation-failed");
    }

    [Test]
    public void GivenHttpContextUser_WhenModifyingEnvelope_ThenShouldStampUserIdHeaders()
    {
        var httpContext = new DefaultHttpContext
        {
            User = new(
                new ClaimsIdentity([new(ClaimTypes.NameIdentifier, "user-123")], "TestAuth")
            ),
        };
        var accessor = new HttpContextAccessor { HttpContext = httpContext };
        var middleware = new UserIdEnvelopeMiddleware(accessor);
        var envelope = new Envelope();

        middleware.Modify(envelope);

        envelope.Headers[EventBusHeaders.UserId].ShouldBe("user-123");
        envelope.Headers.ContainsKey("userid").ShouldBeFalse();
    }

    [Test]
    public void GivenOriginatorHeaderAndNoHttpContext_WhenApplyingCorrelation_ThenShouldFallbackToOriginatorUserId()
    {
        var accessor = new HttpContextAccessor { HttpContext = null };
        var middleware = new UserIdEnvelopeMiddleware(accessor);

        var incomingEnvelope = new Envelope
        {
            Headers = { [EventBusHeaders.UserId] = "origin-user" },
        };
        var originator = new Mock<IMessageContext>();
        originator.Setup(x => x.Envelope).Returns(incomingEnvelope);

        var outgoing = new Envelope();

        middleware.ApplyCorrelation(originator.Object, outgoing);

        outgoing.Headers[EventBusHeaders.UserId].ShouldBe("origin-user");
        outgoing.Headers.ContainsKey("userid").ShouldBeFalse();
    }

    [Test]
    public void GivenBothHttpContextAndOriginatorHeader_WhenApplyingCorrelation_ThenShouldPreferHttpContextUserId()
    {
        var httpContext = new DefaultHttpContext
        {
            User = new(
                new ClaimsIdentity([new(ClaimTypes.NameIdentifier, "http-user")], "TestAuth")
            ),
        };
        var accessor = new HttpContextAccessor { HttpContext = httpContext };
        var middleware = new UserIdEnvelopeMiddleware(accessor);

        var incomingEnvelope = new Envelope
        {
            Headers = { [EventBusHeaders.UserId] = "origin-user" },
        };
        var originator = new Mock<IMessageContext>();
        originator.Setup(x => x.Envelope).Returns(incomingEnvelope);

        var outgoing = new Envelope();

        middleware.ApplyCorrelation(originator.Object, outgoing);

        outgoing.Headers[EventBusHeaders.UserId].ShouldBe("http-user");
        outgoing.Headers.ContainsKey("userid").ShouldBeFalse();
    }

    [Test]
    public async Task GivenDomainEventWithUserId_WhenDispatching_ThenShouldPublishWithUserIdHeaders()
    {
        var domainEvent = new TestDomainEvent();
        var integrationEvent = new ProcessVectorBatchIntegrationEvent();
        var busMock = new Mock<IMessageBus>();
        var mapperMock = new Mock<IEventMapper>();
        mapperMock.Setup(x => x.MapToIntegrationEvent(domainEvent)).Returns(integrationEvent);

        DeliveryOptions? capturedOptions = null;
        busMock
            .Setup(x => x.PublishAsync<object>(integrationEvent, It.IsAny<DeliveryOptions>()))
            .Callback<object, DeliveryOptions?>((_, opts) => capturedOptions = opts)
            .Returns(ValueTask.CompletedTask);

        var dispatcher = new EventDispatcher(busMock.Object, mapperMock.Object);

        await dispatcher.DispatchAsync(domainEvent, "user-456");

        capturedOptions.ShouldNotBeNull();
        capturedOptions.Headers[EventBusHeaders.UserId].ShouldBe("user-456");
        capturedOptions.Headers.ContainsKey("userid").ShouldBeFalse();
    }

    [Test]
    public async Task GivenDomainEventWithoutUserId_WhenDispatching_ThenShouldPublishWithoutDeliveryOptions()
    {
        var domainEvent = new TestDomainEvent();
        var integrationEvent = new ProcessVectorBatchIntegrationEvent();
        var busMock = new Mock<IMessageBus>();
        var mapperMock = new Mock<IEventMapper>();
        mapperMock.Setup(x => x.MapToIntegrationEvent(domainEvent)).Returns(integrationEvent);

        busMock
            .Setup(x => x.PublishAsync<object>(integrationEvent, null))
            .Returns(ValueTask.CompletedTask);

        var dispatcher = new EventDispatcher(busMock.Object, mapperMock.Object);

        await dispatcher.DispatchAsync(domainEvent);

        busMock.Verify(x => x.PublishAsync<object>(integrationEvent, null), Times.Once);
    }

    [Test]
    public void GivenNoIntegrationEvents_WhenDiscoveringListeners_ThenShouldRegisterNoKafkaListeners()
    {
        var env = CreateHostEnvironment();
        var convention = new KafkaIntegrationEventListenerConvention(env);
        var options = new WolverineOptions();
        var runtimeMock = new Mock<IWolverineRuntime>();
        runtimeMock.Setup(x => x.Options).Returns(options);

        convention.DiscoverListeners(runtimeMock.Object, [typeof(TestDomainEvent)]);

        var transport = options.Transports.GetOrCreate<KafkaTransport>();
        transport.Endpoints().ShouldBeEmpty();
        convention
            .DiscoverSenders(typeof(UserCheckedOutIntegrationEvent), runtimeMock.Object)
            .ShouldBeEmpty();
    }

    [Test]
    public void GivenSingleIntegrationEvent_WhenDiscoveringListeners_ThenShouldRegisterSingleKafkaTopicListener()
    {
        var env = CreateHostEnvironment();
        var convention = new KafkaIntegrationEventListenerConvention(env);
        var options = new WolverineOptions();
        var runtimeMock = new Mock<IWolverineRuntime>();
        runtimeMock.Setup(x => x.Options).Returns(options);

        convention.DiscoverListeners(
            runtimeMock.Object,
            [typeof(UserCheckedOutIntegrationEvent), typeof(UserCheckedOutIntegrationEvent)]
        );

        var transport = options.Transports.GetOrCreate<KafkaTransport>();
        var endpoints = transport.Endpoints().ToArray();
        endpoints.Length.ShouldBe(1);
        endpoints[0].ShouldBeOfType<KafkaTopic>();
        var topic = (KafkaTopic)endpoints[0];
        topic.IsListener.ShouldBeTrue();
        topic.TopicName.ShouldBe("bookworm.development.ordering.user-checked-out");
    }

    [Test]
    public void GivenMultipleIntegrationEvents_WhenDiscoveringListeners_ThenShouldRegisterKafkaTopicGroupListener()
    {
        var env = CreateHostEnvironment();
        var convention = new KafkaIntegrationEventListenerConvention(env);
        var options = new WolverineOptions();
        var runtimeMock = new Mock<IWolverineRuntime>();
        runtimeMock.Setup(x => x.Options).Returns(options);

        convention.DiscoverListeners(
            runtimeMock.Object,
            [
                typeof(UserCheckedOutIntegrationEvent),
                typeof(BasketDeletedCompleteIntegrationEvent),
                typeof(BasketDeletedFailedIntegrationEvent),
            ]
        );

        var transport = options.Transports.GetOrCreate<KafkaTransport>();
        var groups = transport.Endpoints().OfType<KafkaTopicGroup>().ToArray();
        groups.Length.ShouldBe(1);
        groups[0].IsListener.ShouldBeTrue();
        groups[0]
            .TopicNames.ShouldBe([
                "bookworm.development.ordering.user-checked-out",
                "bookworm.development.basket.delete-complete",
                "bookworm.development.basket.delete-failed",
            ]);
    }

    private static IHostEnvironment CreateHostEnvironment()
    {
        var env = new Mock<IHostEnvironment>();
        env.Setup(e => e.ApplicationName).Returns("BookWorm.Finance");
        env.Setup(e => e.EnvironmentName).Returns("Development");
        return env.Object;
    }

    [Test]
    public void GivenWolverineHostExtensions_WhenCheckingSchemaAndRegistry_ThenShouldConfigureExpectedDefaults()
    {
        WolverineHostExtensions.SchemaName.ShouldBe("wolverine");

        var builderWithRegistry = Host.CreateApplicationBuilder();
        builderWithRegistry.Configuration.AddInMemoryCollection([
            new("ConnectionStrings:schema-registry", "http://localhost:8081"),
        ]);
        builderWithRegistry.AddAvroSchemaRegistry();
        builderWithRegistry
            .Services.Any(s => s.ServiceType == typeof(IAvroMessageDeserializer))
            .ShouldBeTrue();

        var builderWithoutRegistry = Host.CreateApplicationBuilder();
        builderWithoutRegistry.AddAvroSchemaRegistry();
        builderWithoutRegistry
            .Services.Any(s => s.ServiceType == typeof(IAvroMessageDeserializer))
            .ShouldBeFalse();
    }

    private sealed class TestDomainEvent : DomainEvent;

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

        public void Dispose()
        {
            lock (_lock)
            {
                _schemasById.Clear();
                _subjects.Clear();
            }
        }
    }
}
