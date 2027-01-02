using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Exceptions;
using BookWorm.Ordering.WebHooks.Configurations;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;
using BookWorm.Ordering.WebHooks.Features.Subscriptions.RotateSecret;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Secret;
using Microsoft.Extensions.Options;

namespace BookWorm.Ordering.WebHooks.UnitTests.Features.Subscriptions.RotateSecret;

internal sealed class RotateSecretCommandTests
{
    [Test]
    [WebHooksAutoDataSource]
    internal async Task GivenMissingSubscription_WhenRotatingSecret_ThenShouldThrowNotFoundException(
        [Frozen] Mock<IWebhookSubscriptionRepository> repositoryMock,
        [Frozen] Mock<IOptionsMonitor<WebHooksOptions>> optionsMock,
        RotateSecretHandler handler,
        Guid subscriptionId
    )
    {
        // Arrange
        optionsMock
            .Setup(x => x.CurrentValue)
            .Returns(new WebHooksOptions { DefaultRotationGracePeriodHours = 24 });
        var command = new RotateSecretCommand(subscriptionId, 12);

        // Act & Assert
        await Should.ThrowAsync<NotFoundException>(async () =>
            await handler.Handle(command, CancellationToken.None)
        );
    }

    [Test]
    [WebHooksAutoDataSource]
    internal async Task GivenNullGracePeriod_WhenRotatingSecret_ThenShouldUseDefaultFromOptions(
        [Frozen] Mock<IWebhookSubscriptionRepository> repositoryMock,
        [Frozen] Mock<IWebhookSecretGenerator> secretGeneratorMock,
        [Frozen] Mock<IOptionsMonitor<WebHooksOptions>> optionsMock,
        [Frozen] Mock<IUnitOfWork> unitOfWorkMock,
        WebhookSubscription subscription
    )
    {
        // Arrange
        unitOfWorkMock
            .Setup(x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        repositoryMock.SetupGet(x => x.UnitOfWork).Returns(unitOfWorkMock.Object);
        optionsMock
            .Setup(x => x.CurrentValue)
            .Returns(new WebHooksOptions { DefaultRotationGracePeriodHours = 24 });
        repositoryMock
            .Setup(x =>
                x.GetByIdForUpdateAsync((Guid)subscription.Id, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(subscription);
        secretGeneratorMock.Setup(x => x.Generate()).Returns("whsec_newsecret5678");

        var handler = new RotateSecretHandler(
            repositoryMock.Object,
            secretGeneratorMock.Object,
            TimeProvider.System,
            optionsMock.Object
        );

        // Act
        var response = await handler.Handle(new((Guid)subscription.Id), CancellationToken.None);

        // Assert
        response.SigningSecret.ShouldBe("whsec_newsecret5678");
        response.PreviousSecretExpiresAt.ShouldNotBeNull();
    }

    [Test]
    public void GivenRotateSecretRequest_WhenCreated_ThenShouldExposeGracePeriodHours()
    {
        var defaultRequest = new RotateSecretRequest();
        var customRequest = new RotateSecretRequest(48);

        defaultRequest.GracePeriodHours.ShouldBeNull();
        customRequest.GracePeriodHours.ShouldBe(48);
    }
}
