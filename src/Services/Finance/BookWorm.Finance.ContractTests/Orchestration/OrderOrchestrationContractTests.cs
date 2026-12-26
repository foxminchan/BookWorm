using BookWorm.Chassis.EventBus.Kafka;
using BookWorm.Contracts;
using BookWorm.Finance.Orchestration;
using BookWorm.Finance.Triggers;
using Microsoft.DurableTask;
using Microsoft.DurableTask.Client;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace BookWorm.Finance.ContractTests.Orchestration;

[Category("PactConsumer")]
public sealed class OrderOrchestrationContractTests
{
    private const string TestFullName = "John Doe";
    private const string TestEmail = "john.doe@example.com";
    private const decimal TestTotalMoney = 99.99m;

    private const string TestItemsJson =
        """[{"bookId":"0194e8a0-0000-7000-8000-000000000013","quantity":1}]""";

    private static readonly Guid _messageId = Guid.Parse("0194e8a0-0000-7000-8000-000000000010");
    private static readonly Guid _orderId = Guid.Parse("0194e8a0-0000-7000-8000-000000000011");
    private static readonly Guid _basketId = Guid.Parse("0194e8a0-0000-7000-8000-000000000012");
    private static readonly DateTime _creationDate = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private Mock<DurableTaskClient> _clientMock = null!;
    private UserCheckedOutTrigger _userCheckedOutTrigger = null!;

    [Before(Test)]
    public void SetUp()
    {
        var settings = new OrderStateMachineSettings
        {
            MaxAttempts = 3,
            MaxRetryTimeout = TimeSpan.FromMinutes(30),
        };
        _clientMock = new("pact-test");
        _clientMock
            .Setup(c =>
                c.ScheduleNewOrchestrationInstanceAsync(
                    It.IsAny<TaskName>(),
                    It.IsAny<object?>(),
                    It.IsAny<StartOrchestrationOptions?>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(string.Empty);

        _userCheckedOutTrigger = new(
            Mock.Of<IAvroMessageDeserializer>(),
            Options.Create(settings),
            NullLogger<UserCheckedOutTrigger>.Instance
        );
    }

    [Test]
    public async Task GivenUserCheckedOutEvent_WhenPublished_ThenTriggerShouldStartOrchestration()
    {
        var @event = new UserCheckedOutIntegrationEvent(
            _orderId,
            _basketId,
            TestFullName,
            TestEmail,
            TestTotalMoney,
            TestItemsJson
        )
        {
            Id = _messageId,
            CreationDate = _creationDate,
        };

        await PactTests.Helper.VerifyConsumerMessageAsync(
            "Finance",
            "Ordering",
            @event,
            pactEvent =>
                _userCheckedOutTrigger.HandleAsync(
                    pactEvent,
                    _clientMock.Object,
                    CancellationToken.None
                )
        );

        _clientMock.Verify(
            c =>
                c.ScheduleNewOrchestrationInstanceAsync(
                    It.IsAny<TaskName>(),
                    It.IsAny<object?>(),
                    It.IsAny<StartOrchestrationOptions?>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Test]
    public async Task GivenUserCheckedOutEventWithNullContact_WhenPublished_ThenTriggerShouldStartOrchestration()
    {
        var @event = new UserCheckedOutIntegrationEvent(
            _orderId,
            _basketId,
            null,
            null,
            TestTotalMoney,
            TestItemsJson
        )
        {
            Id = _messageId,
            CreationDate = _creationDate,
        };

        await PactTests.Helper.VerifyConsumerMessageAsync(
            "Finance",
            "Ordering",
            @event,
            pactEvent =>
                _userCheckedOutTrigger.HandleAsync(
                    pactEvent,
                    _clientMock.Object,
                    CancellationToken.None
                ),
            "customer contact is null",
            "nullable contact"
        );

        _clientMock.Verify(
            c =>
                c.ScheduleNewOrchestrationInstanceAsync(
                    It.IsAny<TaskName>(),
                    It.IsAny<object?>(),
                    It.IsAny<StartOrchestrationOptions?>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Test]
    public async Task GivenBasketDeletedCompleteEvent_WhenHandled_ThenTriggerShouldRaiseExternalEvent()
    {
        var @event = new BasketDeletedCompleteIntegrationEvent(_orderId, _basketId, TestTotalMoney)
        {
            Id = _messageId,
            CreationDate = _creationDate,
        };

        await PactTests.Helper.VerifyConsumerMessageAsync("Finance", "Basket", @event, pactEvent =>
            BasketDeletedCompleteTrigger.HandleAsync(
                pactEvent,
                _clientMock.Object,
                CancellationToken.None
            )
        );

        _clientMock.Verify(
            c =>
                c.RaiseEventAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<object?>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Test]
    public async Task GivenBasketDeletedFailedEvent_WhenHandled_ThenTriggerShouldRaiseExternalEvent()
    {
        var @event = new BasketDeletedFailedIntegrationEvent(
            _orderId,
            _basketId,
            TestEmail,
            TestTotalMoney
        )
        {
            Id = _messageId,
            CreationDate = _creationDate,
        };

        await PactTests.Helper.VerifyConsumerMessageAsync("Finance", "Basket", @event, pactEvent =>
            BasketDeletedFailedTrigger.HandleAsync(
                pactEvent,
                _clientMock.Object,
                CancellationToken.None
            )
        );

        _clientMock.Verify(
            c =>
                c.RaiseEventAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<object?>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Test]
    public async Task GivenOrderCompletedEvent_WhenHandled_ThenTriggerShouldRaiseExternalEvent()
    {
        var @event = new OrderStatusChangedToCompleteIntegrationEvent(
            _orderId,
            _basketId,
            TestFullName,
            TestEmail,
            TestTotalMoney,
            TestItemsJson
        )
        {
            Id = _messageId,
            CreationDate = _creationDate,
        };

        await PactTests.Helper.VerifyConsumerMessageAsync(
            "Finance",
            "Ordering",
            @event,
            pactEvent =>
                OrderCompletedTrigger.HandleAsync(
                    pactEvent,
                    _clientMock.Object,
                    CancellationToken.None
                )
        );

        _clientMock.Verify(
            c =>
                c.RaiseEventAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<object?>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Test]
    public async Task GivenOrderCompletedEventWithNullContact_WhenHandled_ThenTriggerShouldRaiseExternalEvent()
    {
        var @event = new OrderStatusChangedToCompleteIntegrationEvent(
            _orderId,
            _basketId,
            null,
            null,
            TestTotalMoney,
            TestItemsJson
        )
        {
            Id = _messageId,
            CreationDate = _creationDate,
        };

        await PactTests.Helper.VerifyConsumerMessageAsync(
            "Finance",
            "Ordering",
            @event,
            pactEvent =>
                OrderCompletedTrigger.HandleAsync(
                    pactEvent,
                    _clientMock.Object,
                    CancellationToken.None
                ),
            "customer contact is null",
            "nullable contact"
        );

        _clientMock.Verify(
            c =>
                c.RaiseEventAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<object?>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Test]
    public async Task GivenOrderCancelledEvent_WhenHandled_ThenTriggerShouldRaiseExternalEvent()
    {
        var @event = new OrderStatusChangedToCancelIntegrationEvent(
            _orderId,
            _basketId,
            TestFullName,
            TestEmail,
            TestTotalMoney
        )
        {
            Id = _messageId,
            CreationDate = _creationDate,
        };

        await PactTests.Helper.VerifyConsumerMessageAsync(
            "Finance",
            "Ordering",
            @event,
            pactEvent =>
                OrderCancelledTrigger.HandleAsync(
                    pactEvent,
                    _clientMock.Object,
                    CancellationToken.None
                )
        );

        _clientMock.Verify(
            c =>
                c.RaiseEventAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<object?>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Test]
    public async Task GivenOrderCancelledEventWithNullContact_WhenHandled_ThenTriggerShouldRaiseExternalEvent()
    {
        var @event = new OrderStatusChangedToCancelIntegrationEvent(
            _orderId,
            _basketId,
            null,
            null,
            TestTotalMoney
        )
        {
            Id = _messageId,
            CreationDate = _creationDate,
        };

        await PactTests.Helper.VerifyConsumerMessageAsync(
            "Finance",
            "Ordering",
            @event,
            pactEvent =>
                OrderCancelledTrigger.HandleAsync(
                    pactEvent,
                    _clientMock.Object,
                    CancellationToken.None
                ),
            "customer contact is null",
            "nullable contact"
        );

        _clientMock.Verify(
            c =>
                c.RaiseEventAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<object?>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }
}
