using BookWorm.Chassis.Data.Specification;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;
using BookWorm.Ordering.WebHooks.Features.Subscriptions.List;

namespace BookWorm.Ordering.WebHooks.UnitTests.Features.Subscriptions.List;

public sealed class ListSubscriptionsQueryTests
{
    private readonly ListSubscriptionsQueryHandler _handler;
    private readonly Mock<IWebhookSubscriptionRepository> _repositoryMock = new();

    public ListSubscriptionsQueryTests()
    {
        _handler = new(_repositoryMock.Object);
    }

    [Test]
    public async Task GivenSubscriptions_WhenListing_ThenShouldReturnPagedDtos()
    {
        // Arrange
        var subscription = new WebhookSubscription(
            "Partner ERP",
            "https://partner.example.com/hook",
            "rawsecret1234",
            [WebhookEventTypes.OrderPlaced]
        );
        var query = new ListSubscriptionsQuery(1, 10);

        _repositoryMock
            .Setup(x =>
                x.ListAsync(
                    It.IsAny<ISpecification<WebhookSubscription>>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync([subscription]);
        _repositoryMock.Setup(x => x.CountAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Count.ShouldBe(1);
        result[0].MaskedSigningSecret.ShouldBe("****1234");
        result.PageIndex.ShouldBe(1);
        result.PageSize.ShouldBe(10);
        result.TotalItems.ShouldBe(1);

        _repositoryMock.Verify(
            x =>
                x.ListAsync(
                    It.IsAny<ISpecification<WebhookSubscription>>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
        _repositoryMock.Verify(x => x.CountAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
