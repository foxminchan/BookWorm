using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Exceptions;
using BookWorm.Ordering.WebHooks.Configurations;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;
using BookWorm.Ordering.WebHooks.Features.Subscriptions.RotateSecret;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Secret;
using Microsoft.Extensions.Options;

namespace BookWorm.Ordering.WebHooks.UnitTests.Features.Subscriptions.RotateSecret;

public sealed class RotateSecretCommandTests
{
    private readonly RotateSecretHandler _handler;
    private readonly Mock<IOptionsMonitor<WebHooksOptions>> _optionsMock = new();
    private readonly Mock<IWebhookSubscriptionRepository> _repositoryMock = new();
    private readonly Mock<IWebhookSecretGenerator> _secretGeneratorMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();

    public RotateSecretCommandTests()
    {
        _unitOfWorkMock
            .Setup(x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _repositoryMock.SetupGet(x => x.UnitOfWork).Returns(_unitOfWorkMock.Object);
        _optionsMock
            .Setup(x => x.CurrentValue)
            .Returns(new WebHooksOptions { DefaultRotationGracePeriodHours = 24 });

        _handler = new(
            _repositoryMock.Object,
            _secretGeneratorMock.Object,
            TimeProvider.System,
            _optionsMock.Object
        );
    }

    [Test]
    public async Task GivenMissingSubscription_WhenRotatingSecret_ThenShouldThrowNotFoundException()
    {
        // Arrange
        var command = new RotateSecretCommand(Guid.CreateVersion7(), 12);

        // Act & Assert
        await Should.ThrowAsync<NotFoundException>(async () =>
            await _handler.Handle(command, CancellationToken.None)
        );
    }

    [Test]
    public async Task GivenNullGracePeriod_WhenRotatingSecret_ThenShouldUseDefaultFromOptions()
    {
        // Arrange
        var subscription = new WebhookSubscription(
            "Partner ERP",
            "https://partner.example.com/hook",
            "whsec_oldsecret1234",
            [WebhookEventTypes.OrderPlaced]
        );
        _repositoryMock
            .Setup(x =>
                x.GetByIdForUpdateAsync((Guid)subscription.Id, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(subscription);
        _secretGeneratorMock.Setup(x => x.Generate()).Returns("whsec_newsecret5678");

        // Act
        var response = await _handler.Handle(new((Guid)subscription.Id), CancellationToken.None);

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
