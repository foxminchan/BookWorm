using BookWorm.Chassis.EventBus.Kafka;
using BookWorm.Chassis.EventBus.Wolverine;
using BookWorm.Contracts;
using BookWorm.Finance.Orchestration;
using BookWorm.Finance.Triggers;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;
using Microsoft.DurableTask.Client;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Wolverine.Kafka;
using Wolverine.Runtime.Serialization;

namespace BookWorm.Finance.UnitTests;

public sealed class OrderEventsTriggerTests
{
    private readonly Mock<DurableTaskClient> _clientMock = new("test");
    private readonly IAvroMessageDeserializer _deserializer;
    private readonly MessagingTests.InMemorySchemaRegistryClient _schemaRegistry = new();
    private readonly AvroPocoSchemaRegistryWolverineSerializer _serializer;

    private readonly OrderStateMachineSettings _settings = new()
    {
        MaxAttempts = 3,
        MaxRetryTimeout = TimeSpan.FromMinutes(30),
    };

    public OrderEventsTriggerTests()
    {
        _serializer = new(_schemaRegistry);
        _deserializer = new AvroSchemaRegistryMessageDeserializer(_schemaRegistry);
    }

    [Test]
    public async Task GivenUserCheckedOutEvent_WhenNotYetStarted_ThenShouldScheduleOrchestrationWithOrderId()
    {
        var orderId = Guid.CreateVersion7();
        var basketId = Guid.CreateVersion7();
        var @event = new UserCheckedOutIntegrationEvent(
            orderId,
            basketId,
            "John Doe",
            "john@example.com",
            99.99m
        );

        _clientMock
            .Setup(c => c.GetInstanceAsync(orderId.ToString(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((OrchestrationMetadata?)null);

        _clientMock
            .Setup(c =>
                c.ScheduleNewOrchestrationInstanceAsync(
                    nameof(OrderOrchestrator),
                    It.IsAny<object?>(),
                    It.IsAny<StartOrchestrationOptions?>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(orderId.ToString());

        var trigger = CreateUserCheckedOutTrigger();
        await trigger.RunAsync(
            await CreateKafkaRecordAsync("bookworm.development.ordering.user-checked-out", @event),
            _clientMock.Object,
            CancellationToken.None
        );

        _clientMock.Verify(
            c =>
                c.ScheduleNewOrchestrationInstanceAsync(
                    nameof(OrderOrchestrator),
                    It.Is<OrderOrchestrationInput>(i =>
                        i.OrderId == orderId
                        && i.BasketId == basketId
                        && i.FullName == "John Doe"
                        && i.Email == "john@example.com"
                        && i.TotalMoney == 99.99m
                        && i.MaxAttempts == 3
                        && i.MaxRetryTimeout == TimeSpan.FromMinutes(30)
                    ),
                    It.Is<StartOrchestrationOptions>(o => o.InstanceId == orderId.ToString()),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Test]
    public async Task GivenDuplicateUserCheckedOutEvent_WhenInstanceExists_ThenShouldNotStartSecondOrchestration()
    {
        var orderId = Guid.CreateVersion7();
        var @event = new UserCheckedOutIntegrationEvent(
            orderId,
            Guid.CreateVersion7(),
            "John Doe",
            "john@example.com",
            99.99m
        );

        _clientMock
            .Setup(c => c.GetInstanceAsync(orderId.ToString(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OrchestrationMetadata(nameof(OrderOrchestrator), orderId.ToString()));

        var trigger = CreateUserCheckedOutTrigger();
        await trigger.RunAsync(
            await CreateKafkaRecordAsync("bookworm.development.ordering.user-checked-out", @event),
            _clientMock.Object,
            CancellationToken.None
        );

        _clientMock.Verify(
            c =>
                c.ScheduleNewOrchestrationInstanceAsync(
                    It.IsAny<TaskName>(),
                    It.IsAny<object?>(),
                    It.IsAny<StartOrchestrationOptions?>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
    }

    [Test]
    public async Task GivenStockReservedEvent_WhenTriggered_ThenShouldRaiseExternalEvent()
    {
        var orderId = Guid.CreateVersion7();
        var @event = new StockReservedIntegrationEvent(orderId, Guid.CreateVersion7(), 75.25m);

        await new StockReservedTrigger(_deserializer).RunAsync(
            await CreateKafkaRecordAsync("bookworm.development.catalog.stock-reserved", @event),
            _clientMock.Object,
            CancellationToken.None
        );

        _clientMock.Verify(
            c =>
                c.RaiseEventAsync(
                    orderId.ToString(),
                    OrderOrchestrationExternalEvents.StockReserved,
                    It.Is<StockReservedIntegrationEvent>(e =>
                        e.OrderId == orderId && e.TotalMoney == 75.25m
                    ),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Test]
    public async Task GivenStockReservationFailedEvent_WhenTriggered_ThenShouldRaiseExternalEvent()
    {
        var orderId = Guid.CreateVersion7();
        var @event = new StockReservationFailedIntegrationEvent(
            orderId,
            Guid.CreateVersion7(),
            "user@example.com",
            75.25m,
            "Insufficient stock"
        );

        await new StockReservationFailedTrigger(_deserializer).RunAsync(
            await CreateKafkaRecordAsync(
                "bookworm.development.catalog.stock-reservation-failed",
                @event
            ),
            _clientMock.Object,
            CancellationToken.None
        );

        _clientMock.Verify(
            c =>
                c.RaiseEventAsync(
                    orderId.ToString(),
                    OrderOrchestrationExternalEvents.StockReservationFailed,
                    It.Is<StockReservationFailedIntegrationEvent>(e =>
                        e.OrderId == orderId && e.Reason == "Insufficient stock"
                    ),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Test]
    public async Task GivenBasketDeletedCompleteEvent_WhenTriggered_ThenShouldRaiseExternalEvent()
    {
        var orderId = Guid.CreateVersion7();
        var @event = new BasketDeletedCompleteIntegrationEvent(
            orderId,
            Guid.CreateVersion7(),
            75.25m
        );

        await new BasketDeletedCompleteTrigger(_deserializer).RunAsync(
            await CreateKafkaRecordAsync("bookworm.development.basket.delete-complete", @event),
            _clientMock.Object,
            CancellationToken.None
        );

        _clientMock.Verify(
            c =>
                c.RaiseEventAsync(
                    orderId.ToString(),
                    OrderOrchestrationExternalEvents.BasketDeletedComplete,
                    It.Is<BasketDeletedCompleteIntegrationEvent>(e =>
                        e.OrderId == orderId && e.TotalMoney == 75.25m
                    ),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Test]
    public async Task GivenBasketDeletedFailedEvent_WhenTriggered_ThenShouldRaiseExternalEvent()
    {
        var orderId = Guid.CreateVersion7();
        var @event = new BasketDeletedFailedIntegrationEvent(
            orderId,
            Guid.CreateVersion7(),
            "user@example.com",
            120.00m
        );

        await new BasketDeletedFailedTrigger(_deserializer).RunAsync(
            await CreateKafkaRecordAsync("bookworm.development.basket.delete-failed", @event),
            _clientMock.Object,
            CancellationToken.None
        );

        _clientMock.Verify(
            c =>
                c.RaiseEventAsync(
                    orderId.ToString(),
                    OrderOrchestrationExternalEvents.BasketDeletedFailed,
                    It.Is<BasketDeletedFailedIntegrationEvent>(e => e.OrderId == orderId),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Test]
    public async Task GivenOrderCompletedEvent_WhenTriggered_ThenShouldRaiseExternalEvent()
    {
        var orderId = Guid.CreateVersion7();
        var @event = new OrderStatusChangedToCompleteIntegrationEvent(
            orderId,
            Guid.CreateVersion7(),
            "Jane Doe",
            "jane@example.com",
            210.00m
        );

        await new OrderCompletedTrigger(_deserializer).RunAsync(
            await CreateKafkaRecordAsync(
                "bookworm.development.ordering.order-status-change-to-complete",
                @event
            ),
            _clientMock.Object,
            CancellationToken.None
        );

        _clientMock.Verify(
            c =>
                c.RaiseEventAsync(
                    orderId.ToString(),
                    OrderOrchestrationExternalEvents.OrderCompleted,
                    It.Is<OrderStatusChangedToCompleteIntegrationEvent>(e => e.OrderId == orderId),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Test]
    public async Task GivenOrderCancelledEvent_WhenTriggered_ThenShouldRaiseExternalEvent()
    {
        var orderId = Guid.CreateVersion7();
        var @event = new OrderStatusChangedToCancelIntegrationEvent(
            orderId,
            Guid.CreateVersion7(),
            "Bob Doe",
            "bob@example.com",
            180.00m
        );

        await new OrderCancelledTrigger(_deserializer).RunAsync(
            await CreateKafkaRecordAsync(
                "bookworm.development.ordering.order-status-change-to-cancel",
                @event
            ),
            _clientMock.Object,
            CancellationToken.None
        );

        _clientMock.Verify(
            c =>
                c.RaiseEventAsync(
                    orderId.ToString(),
                    OrderOrchestrationExternalEvents.OrderCancelled,
                    It.Is<OrderStatusChangedToCancelIntegrationEvent>(e => e.OrderId == orderId),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    private UserCheckedOutTrigger CreateUserCheckedOutTrigger()
    {
        return new(
            _deserializer,
            Options.Create(_settings),
            NullLogger<UserCheckedOutTrigger>.Instance
        );
    }

    private async Task<KafkaRecord> CreateKafkaRecordAsync<T>(string topic, T payload)
        where T : class, IIntegrationEvent
    {
        var bytes = await ((IAsyncMessageSerializer)_serializer).WriteAsync(
            new(payload) { TopicName = topic, Destination = KafkaEndpointUri.Topic(topic) }
        );
        return new() { Topic = topic, Value = bytes };
    }
}
