using BookWorm.Chassis.Data.Specification;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;
using BookWorm.Ordering.WebHooks.Features.Subscriptions.List;

namespace BookWorm.Ordering.WebHooks.UnitTests.Features.Subscriptions.List;

internal sealed class ListSubscriptionsQueryTests
{
    [Test]
    [WebHooksAutoDataSource]
    internal async Task GivenSubscriptions_WhenListing_ThenShouldReturnPagedDtos(
        [Frozen] Mock<IWebhookSubscriptionRepository> repositoryMock,
        ListSubscriptionsQueryHandler handler
    )
    {
        // Arrange
        var subscription = new WebhookSubscription(
            "Partner ERP",
            "https://partner.example.com/hook",
            "rawsecret1234",
            [WebhookEventTypes.OrderPlaced]
        );
        var query = new ListSubscriptionsQuery(1, 10);

        repositoryMock
            .Setup(x =>
                x.ListAsync(
                    It.IsAny<ISpecification<WebhookSubscription>>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync([subscription]);
        repositoryMock.Setup(x => x.CountAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.Count.ShouldBe(1);
        result[0].MaskedSigningSecret.ShouldBe("****1234");
        result.PageIndex.ShouldBe(1);
        result.PageSize.ShouldBe(10);
        result.TotalItems.ShouldBe(1);

        repositoryMock.Verify(
            x =>
                x.ListAsync(
                    It.IsAny<ISpecification<WebhookSubscription>>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
        repositoryMock.Verify(x => x.CountAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
