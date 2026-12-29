using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Exceptions;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.DeliveryAggregate;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;
using BookWorm.Ordering.WebHooks.Features.Deliveries.List;

namespace BookWorm.Ordering.WebHooks.UnitTests.Features.Deliveries.List;

public sealed class ListDeliveriesQueryTests
{
    private readonly Mock<IWebhookDeliveryRepository> _deliveryRepositoryMock = new();
    private readonly ListDeliveriesQueryHandler _handler;
    private readonly Mock<IWebhookSubscriptionRepository> _subscriptionRepositoryMock = new();

    public ListDeliveriesQueryTests()
    {
        _handler = new(_subscriptionRepositoryMock.Object, _deliveryRepositoryMock.Object);
    }

    [Test]
    public async Task GivenExistingSubscription_WhenListingDeliveries_ThenShouldReturnPagedDtos()
    {
        // Arrange
        var subscription = new WebhookSubscription(
            "Partner ERP",
            "https://partner.example.com/hook",
            "whsec_secret1234",
            [WebhookEventTypes.OrderPlaced]
        );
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

        _subscriptionRepositoryMock
            .Setup(x => x.GetByIdAsync((Guid)subscription.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(subscription);
        _deliveryRepositoryMock
            .Setup(x =>
                x.ListAsync(
                    It.IsAny<ISpecification<WebhookDelivery>>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync([delivery]);
        _deliveryRepositoryMock
            .Setup(x =>
                x.CountAsync(
                    subscription.Id,
                    WebhookDeliveryStatus.Pending,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Count.ShouldBe(1);
        result[0].EventId.ShouldBe("evt_123");
        result.PageIndex.ShouldBe(1);
        result.PageSize.ShouldBe(10);
        result.TotalItems.ShouldBe(1);

        _deliveryRepositoryMock.Verify(
            x =>
                x.ListAsync(
                    It.IsAny<ISpecification<WebhookDelivery>>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
        _deliveryRepositoryMock.Verify(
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
    public async Task GivenMissingSubscription_WhenListingDeliveries_ThenShouldThrowNotFoundException()
    {
        // Arrange
        var query = new ListDeliveriesQuery(Guid.CreateVersion7());

        // Act & Assert
        await Should.ThrowAsync<NotFoundException>(async () =>
            await _handler.Handle(query, CancellationToken.None)
        );
    }
}
