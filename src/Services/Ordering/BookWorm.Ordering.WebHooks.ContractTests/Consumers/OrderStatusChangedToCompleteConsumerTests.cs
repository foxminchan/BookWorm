using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Data.Specification;
using BookWorm.Contracts;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.DeliveryAggregate;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;
using BookWorm.Ordering.WebHooks.IntegrationEvents;
using BookWorm.Ordering.WebHooks.IntegrationEvents.EventHandlers;
using Wolverine;

namespace BookWorm.Ordering.WebHooks.ContractTests.Consumers;

[Category("PactConsumer")]
public sealed class OrderStatusChangedToCompleteConsumerTests
{
    private const decimal TotalMoney = 149.99m;
    private const string FullName = "John Doe";
    private const string ValidEmail = "john.doe@example.com";

    private const string ItemsJson =
        "[{\"bookId\":\"0194e8a0-0000-7000-8000-000000000027\",\"quantity\":1}]";

    private static readonly Guid _messageId = Guid.Parse("0194e8a0-0000-7000-8000-000000000025");
    private static readonly Guid _basketId = Guid.Parse("0194e8a0-0000-7000-8000-000000000026");
    private static readonly Guid _orderId = Guid.Parse("0194e8a0-0000-7000-8000-000000000028");
    private static readonly DateTime _creationDate = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private Mock<IWebhookDeliveryRepository> _deliveryRepoMock = null!;
    private Mock<IMessageContext> _messageContextMock = null!;
    private Mock<IWebhookSubscriptionRepository> _subscriptionRepoMock = null!;

    [Before(Test)]
    public void SetUp()
    {
        var subscription = new WebhookSubscription(
            "Partner ERP",
            "https://partner.example.com/hook",
            "whsec_secret1234",
            [WebhookEventTypes.OrderCompleted]
        );

        _subscriptionRepoMock = new();
        _subscriptionRepoMock
            .Setup(x =>
                x.ListAsync(
                    It.IsAny<ISpecification<WebhookSubscription>>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync([subscription]);

        var unitOfWorkMock = new Mock<IUnitOfWork>();
        unitOfWorkMock
            .Setup(x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _deliveryRepoMock = new();
        _deliveryRepoMock.SetupGet(x => x.UnitOfWork).Returns(unitOfWorkMock.Object);
        _deliveryRepoMock
            .Setup(x =>
                x.GetExistingSubscriptionIdsAsync(
                    It.IsAny<IReadOnlyCollection<WebhookSubscriptionId>>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync([]);
        _deliveryRepoMock
            .Setup(x => x.AddAsync(It.IsAny<WebhookDelivery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((WebhookDelivery d, CancellationToken _) => d);

        _messageContextMock = new();
    }

    [Test]
    public async Task GivenValidOrderCompletedEvent_WhenHandling_ThenShouldCreateDeliveryAndPublishCommand()
    {
        // Arrange
        var @event = new OrderStatusChangedToCompleteIntegrationEvent(
            _orderId,
            _basketId,
            FullName,
            ValidEmail,
            TotalMoney,
            ItemsJson
        )
        {
            Id = _messageId,
            CreationDate = _creationDate,
        };
        var handler = new OrderStatusChangedToCompleteIntegrationEventHandler(
            _subscriptionRepoMock.Object,
            _deliveryRepoMock.Object
        );

        // Act
        await PactTests.Helper.VerifyConsumerMessageAsync(
            "OrderWebHooks",
            "Ordering",
            @event,
            async pactEvent =>
                await handler.Handle(pactEvent, _messageContextMock.Object, CancellationToken.None)
        );

        // Assert
        _deliveryRepoMock.Verify(
            x => x.AddAsync(It.IsAny<WebhookDelivery>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
        _messageContextMock.Verify(
            x => x.PublishAsync(It.IsAny<DeliverWebhookCommand>(), It.IsAny<DeliveryOptions?>()),
            Times.Once
        );
    }

    [Test]
    public async Task GivenOrderCompletedEventWithNullContact_WhenHandling_ThenShouldStillFanOutDelivery()
    {
        // Arrange
        var @event = new OrderStatusChangedToCompleteIntegrationEvent(
            _orderId,
            _basketId,
            null,
            null,
            TotalMoney,
            ItemsJson
        )
        {
            Id = _messageId,
            CreationDate = _creationDate,
        };
        var handler = new OrderStatusChangedToCompleteIntegrationEventHandler(
            _subscriptionRepoMock.Object,
            _deliveryRepoMock.Object
        );

        // Act
        await PactTests.Helper.VerifyConsumerMessageAsync(
            "OrderWebHooks",
            "Ordering",
            @event,
            async pactEvent =>
                await handler.Handle(pactEvent, _messageContextMock.Object, CancellationToken.None),
            "customer contact is null",
            "nullable contact"
        );

        // Assert
        _deliveryRepoMock.Verify(
            x => x.AddAsync(It.IsAny<WebhookDelivery>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }
}
