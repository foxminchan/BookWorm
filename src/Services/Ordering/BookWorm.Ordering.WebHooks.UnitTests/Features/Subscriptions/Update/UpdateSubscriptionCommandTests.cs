using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Exceptions;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;
using BookWorm.Ordering.WebHooks.Features.Subscriptions.Update;

namespace BookWorm.Ordering.WebHooks.UnitTests.Features.Subscriptions.Update;

public sealed class UpdateSubscriptionCommandTests
{
    private readonly UpdateSubscriptionHandler _handler;
    private readonly Mock<IWebhookSubscriptionRepository> _repositoryMock = new();

    public UpdateSubscriptionCommandTests()
    {
        _handler = new(_repositoryMock.Object);
    }

    [Test]
    public async Task GivenMissingSubscription_WhenUpdating_ThenShouldThrowNotFoundException()
    {
        // Arrange
        var command = new UpdateSubscriptionCommand(
            Guid.CreateVersion7(),
            "Updated ERP",
            "https://partner.example.com/v2/hook",
            [WebhookEventTypes.OrderPlaced],
            true
        );

        // Act & Assert
        await Should.ThrowAsync<NotFoundException>(async () =>
            await _handler.Handle(command, CancellationToken.None)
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
    public async Task GivenDisabledSubscription_WhenReEnabling_ThenShouldResetFailureCountAndClearReason()
    {
        // Arrange
        var unitOfWorkMock = new Mock<IUnitOfWork>();
        unitOfWorkMock
            .Setup(x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _repositoryMock.SetupGet(x => x.UnitOfWork).Returns(unitOfWorkMock.Object);

        var subscription = new WebhookSubscription(
            "Partner ERP",
            "https://partner.example.com/hook",
            "whsec_secret1234",
            [WebhookEventTypes.OrderPlaced]
        );
        subscription.RecordTerminalDeliveryFailure(1, "HTTP 410 Gone");

        _repositoryMock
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
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsActive.ShouldBeTrue();
        result.ConsecutiveFailureCount.ShouldBe(0);
        result.DisabledReason.ShouldBeNull();
    }
}
