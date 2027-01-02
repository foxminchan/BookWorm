using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Exceptions;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;
using BookWorm.Ordering.WebHooks.Features.Subscriptions.Update;

namespace BookWorm.Ordering.WebHooks.UnitTests.Features.Subscriptions.Update;

internal sealed class UpdateSubscriptionCommandTests
{
    [Test]
    [WebHooksAutoDataSource]
    internal async Task GivenMissingSubscription_WhenUpdating_ThenShouldThrowNotFoundException(
        UpdateSubscriptionHandler handler,
        Guid subscriptionId
    )
    {
        // Arrange
        var command = new UpdateSubscriptionCommand(
            subscriptionId,
            "Updated ERP",
            "https://partner.example.com/v2/hook",
            [WebhookEventTypes.OrderPlaced],
            true
        );

        // Act & Assert
        await Should.ThrowAsync<NotFoundException>(async () =>
            await handler.Handle(command, CancellationToken.None)
        );
    }

    [Test]
    public void GivenUpdateSubscriptionRequest_WhenCreated_ThenShouldExposeProperties()
    {
        var request = new UpdateSubscriptionRequest(
            "Updated ERP",
            "https://partner.example.com/v2/hook",
            [WebhookEventTypes.OrderPlaced],
            true
        );

        request.Name.ShouldBe("Updated ERP");
        request.TargetUrl.ShouldBe("https://partner.example.com/v2/hook");
        request.EventTypes.ShouldBe([WebhookEventTypes.OrderPlaced]);
        request.IsActive.ShouldBeTrue();
    }

    [Test]
    [WebHooksAutoDataSource]
    internal async Task GivenDisabledSubscription_WhenReEnabling_ThenShouldResetFailureCountAndClearReason(
        [Frozen] Mock<IWebhookSubscriptionRepository> repositoryMock,
        [Frozen] Mock<IUnitOfWork> unitOfWorkMock,
        UpdateSubscriptionHandler handler,
        WebhookSubscription subscription
    )
    {
        // Arrange
        unitOfWorkMock
            .Setup(x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        repositoryMock.SetupGet(x => x.UnitOfWork).Returns(unitOfWorkMock.Object);

        subscription.RecordTerminalDeliveryFailure(1, "HTTP 410 Gone");

        repositoryMock
            .Setup(x =>
                x.GetByIdForUpdateAsync((Guid)subscription.Id, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(subscription);

        var command = new UpdateSubscriptionCommand(
            (Guid)subscription.Id,
            "Partner ERP",
            "https://partner.example.com/hook",
            [WebhookEventTypes.OrderPlaced],
            true
        );

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsActive.ShouldBeTrue();
        result.ConsecutiveFailureCount.ShouldBe(0);
        result.DisabledReason.ShouldBeNull();
    }
}
