using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Data.Specification;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.DeliveryAggregate;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Dispatcher;
using BookWorm.Ordering.WebHooks.IntegrationEvents;
using BookWorm.Ordering.WebHooks.IntegrationEvents.EventHandlers;
using Wolverine;

namespace BookWorm.Ordering.WebHooks.UnitTests.IntegrationEvents;

public sealed class IntegrationEventHandlerTests
{
    [Test]
    public async Task GivenUserCheckedOutEvent_WhenHandling_ThenShouldPersistDeliveryAndPublishCommand()
    {
        var subscription = new WebhookSubscription(
            "Partner ERP",
            "https://partner.example.com/hook",
            "whsec_secret1234",
            [WebhookEventTypes.OrderPlaced]
        );

        var subscriptionRepo = new Mock<IWebhookSubscriptionRepository>();
        subscriptionRepo
            .Setup(x =>
                x.ListAsync(
                    It.IsAny<ISpecification<WebhookSubscription>>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync([subscription]);

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork
            .Setup(x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var deliveryRepo = new Mock<IWebhookDeliveryRepository>();
        deliveryRepo.SetupGet(x => x.UnitOfWork).Returns(unitOfWork.Object);
        deliveryRepo
            .Setup(x =>
                x.GetExistingSubscriptionIdsAsync(
                    It.IsAny<IReadOnlyCollection<WebhookSubscriptionId>>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync([]);
        deliveryRepo
            .Setup(x => x.AddAsync(It.IsAny<WebhookDelivery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((WebhookDelivery d, CancellationToken _) => d);

        var messageContext = new Mock<IMessageContext>();
        var handler = new UserCheckedOutIntegrationEventHandler(
            subscriptionRepo.Object,
            deliveryRepo.Object
        );

        await handler.Handle(
            new(
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                "Jane Doe",
                "jane@example.com",
                42.50m
            ),
            messageContext.Object,
            CancellationToken.None
        );

        deliveryRepo.Verify(
            x => x.AddAsync(It.IsAny<WebhookDelivery>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
        messageContext.Verify(
            x => x.PublishAsync(It.IsAny<DeliverWebhookCommand>(), It.IsAny<DeliveryOptions?>()),
            Times.Once
        );
    }

    [Test]
    public async Task GivenDuplicateOrderCompletedEvent_WhenHandling_ThenShouldSkipDeliveryCreation()
    {
        var subscription = new WebhookSubscription(
            "Partner ERP",
            "https://partner.example.com/hook",
            "whsec_secret1234",
            [WebhookEventTypes.OrderCompleted]
        );

        var subscriptionRepo = new Mock<IWebhookSubscriptionRepository>();
        subscriptionRepo
            .Setup(x =>
                x.ListAsync(
                    It.IsAny<ISpecification<WebhookSubscription>>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync([subscription]);

        var deliveryRepo = new Mock<IWebhookDeliveryRepository>();
        deliveryRepo
            .Setup(x =>
                x.GetExistingSubscriptionIdsAsync(
                    It.IsAny<IReadOnlyCollection<WebhookSubscriptionId>>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync([subscription.Id]);

        var messageContext = new Mock<IMessageContext>();
        var handler = new OrderStatusChangedToCompleteIntegrationEventHandler(
            subscriptionRepo.Object,
            deliveryRepo.Object
        );

        await handler.Handle(
            new(
                Guid.CreateVersion7(),
                Guid.CreateVersion7(),
                "Jane Doe",
                "jane@example.com",
                42.50m
            ),
            messageContext.Object,
            CancellationToken.None
        );

        deliveryRepo.Verify(
            x => x.AddAsync(It.IsAny<WebhookDelivery>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
        messageContext.Verify(
            x => x.PublishAsync(It.IsAny<DeliverWebhookCommand>(), It.IsAny<DeliveryOptions?>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenFailingPartnerEndpoint_WhenDelivering_ThenShouldMarkFailedAndThrowForRetry()
    {
        var subscription = new WebhookSubscription(
            "Partner ERP",
            "https://partner.example.com/hook",
            "whsec_secret1234",
            [WebhookEventTypes.OrderCancelled]
        );
        var delivery = new WebhookDelivery(
            subscription.Id,
            "evt_999",
            WebhookEventTypes.OrderCancelled,
            "{}"
        );

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork
            .Setup(x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var deliveryRepo = new Mock<IWebhookDeliveryRepository>();
        deliveryRepo.SetupGet(x => x.UnitOfWork).Returns(unitOfWork.Object);
        deliveryRepo
            .Setup(x => x.GetByIdForUpdateAsync((Guid)delivery.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(delivery);

        var subscriptionRepo = new Mock<IWebhookSubscriptionRepository>();
        subscriptionRepo
            .Setup(x => x.GetByIdAsync((Guid)subscription.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(subscription);

        var dispatcher = new Mock<IWebhookDispatcher>();
        dispatcher
            .Setup(x => x.DispatchAsync(subscription, delivery, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new WebhookDispatchResult(false, 502, "Bad Gateway"));

        var handler = new DeliverWebhookCommandHandler(
            deliveryRepo.Object,
            subscriptionRepo.Object,
            dispatcher.Object,
            TimeProvider.System
        );

        await Should.ThrowAsync<WebhookDeliveryException>(async () =>
            await handler.Handle(new((Guid)delivery.Id), cancellationToken: CancellationToken.None)
        );

        delivery.Status.ShouldBe(WebhookDeliveryStatus.Failed);
        delivery.AttemptCount.ShouldBe(1);
        delivery.LastResponseStatusCode.ShouldBe(502);
    }
}
