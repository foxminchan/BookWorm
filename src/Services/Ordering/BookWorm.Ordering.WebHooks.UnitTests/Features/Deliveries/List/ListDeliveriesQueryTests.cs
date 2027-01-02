using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Exceptions;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.DeliveryAggregate;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;
using BookWorm.Ordering.WebHooks.Features.Deliveries.List;

namespace BookWorm.Ordering.WebHooks.UnitTests.Features.Deliveries.List;

internal sealed class ListDeliveriesQueryTests
{
    [Test]
    [WebHooksAutoDataSource]
    internal async Task GivenExistingSubscription_WhenListingDeliveries_ThenShouldReturnPagedDtos(
        [Frozen] Mock<IWebhookSubscriptionRepository> subscriptionRepositoryMock,
        [Frozen] Mock<IWebhookDeliveryRepository> deliveryRepositoryMock,
        ListDeliveriesQueryHandler handler,
        WebhookSubscription subscription
    )
    {
        // Arrange
        var delivery = new WebhookDelivery(
            subscription.Id,
            "evt_123",
            WebhookEventTypes.OrderPlaced,
            "{}"
        );
        var query = new ListDeliveriesQuery(
            (Guid)subscription.Id,
            WebhookDeliveryStatus.Pending,
            1,
            10
        );

        subscriptionRepositoryMock
            .Setup(x => x.GetByIdAsync((Guid)subscription.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(subscription);
        deliveryRepositoryMock
            .Setup(x =>
                x.ListAsync(
                    It.IsAny<ISpecification<WebhookDelivery>>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync([delivery]);
        deliveryRepositoryMock
            .Setup(x =>
                x.CountAsync(
                    subscription.Id,
                    WebhookDeliveryStatus.Pending,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(1);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.Count.ShouldBe(1);
        result[0].EventId.ShouldBe("evt_123");
        result.PageIndex.ShouldBe(1);
        result.PageSize.ShouldBe(10);
        result.TotalItems.ShouldBe(1);

        deliveryRepositoryMock.Verify(
            x =>
                x.ListAsync(
                    It.IsAny<ISpecification<WebhookDelivery>>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
        deliveryRepositoryMock.Verify(
            x =>
                x.CountAsync(
                    subscription.Id,
                    WebhookDeliveryStatus.Pending,
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Test]
    [WebHooksAutoDataSource]
    internal async Task GivenMissingSubscription_WhenListingDeliveries_ThenShouldThrowNotFoundException(
        ListDeliveriesQueryHandler handler,
        Guid subscriptionId
    )
    {
        // Arrange
        var query = new ListDeliveriesQuery(subscriptionId);

        // Act & Assert
        await Should.ThrowAsync<NotFoundException>(async () =>
            await handler.Handle(query, CancellationToken.None)
        );
    }
}
