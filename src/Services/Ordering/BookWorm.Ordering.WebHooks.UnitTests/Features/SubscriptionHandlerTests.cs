using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Exceptions;
using BookWorm.Ordering.WebHooks.Configurations;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;
using BookWorm.Ordering.WebHooks.Features.Subscriptions.Create;
using BookWorm.Ordering.WebHooks.Features.Subscriptions.Delete;
using BookWorm.Ordering.WebHooks.Features.Subscriptions.Get;
using BookWorm.Ordering.WebHooks.Features.Subscriptions.RotateSecret;
using BookWorm.Ordering.WebHooks.Features.Subscriptions.Update;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Secret;
using Microsoft.Extensions.Options;

namespace BookWorm.Ordering.WebHooks.UnitTests.Features;

public sealed class SubscriptionHandlerTests
{
    [Test]
    public async Task GivenCreateSubscriptionCommand_WhenHandling_ThenShouldReturnCreatedWithSecret()
    {
        var repository = new Mock<IWebhookSubscriptionRepository>();
        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork
            .Setup(x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        repository.SetupGet(x => x.UnitOfWork).Returns(unitOfWork.Object);
        repository
            .Setup(x => x.AddAsync(It.IsAny<WebhookSubscription>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((WebhookSubscription s, CancellationToken _) => s);

        var secretGenerator = new Mock<IWebhookSecretGenerator>();
        secretGenerator.Setup(x => x.Generate()).Returns("whsec_generated1234");

        var handler = new CreateSubscriptionHandler(repository.Object, secretGenerator.Object);

        var result = await handler.Handle(
            new("Partner ERP", "https://partner.example.com/hook", [WebhookEventTypes.OrderPlaced]),
            CancellationToken.None
        );

        result.Name.ShouldBe("Partner ERP");
        result.SigningSecret.ShouldBe("whsec_generated1234");
        result.EventTypes.ShouldBe([WebhookEventTypes.OrderPlaced]);
    }

    [Test]
    public async Task GivenExistingSubscription_WhenGetting_ThenShouldMaskSigningSecret()
    {
        var subscription = new WebhookSubscription(
            "Partner ERP",
            "https://partner.example.com/hook",
            "whsec_supersecret9999",
            [WebhookEventTypes.OrderCompleted]
        );
        var repository = new Mock<IWebhookSubscriptionRepository>();
        repository
            .Setup(x => x.GetByIdAsync((Guid)subscription.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(subscription);

        var handler = new GetSubscriptionQueryHandler(repository.Object);

        var dto = await handler.Handle(new((Guid)subscription.Id), CancellationToken.None);

        dto.MaskedSigningSecret.ShouldBe("whsec_****9999");
        dto.MaskedSigningSecret.ShouldNotContain("supersecret");
    }

    [Test]
    public async Task GivenMissingSubscription_WhenGetting_ThenShouldThrowNotFoundException()
    {
        var repository = new Mock<IWebhookSubscriptionRepository>();
        var handler = new GetSubscriptionQueryHandler(repository.Object);

        await Should.ThrowAsync<NotFoundException>(async () =>
            await handler.Handle(new(Guid.CreateVersion7()), CancellationToken.None)
        );
    }

    [Test]
    public async Task GivenExistingSubscription_WhenUpdating_ThenShouldPersistChanges()
    {
        var subscription = new WebhookSubscription(
            "Partner ERP",
            "https://partner.example.com/hook",
            "whsec_secret1234",
            [WebhookEventTypes.OrderPlaced]
        );
        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork
            .Setup(x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var repository = new Mock<IWebhookSubscriptionRepository>();
        repository.SetupGet(x => x.UnitOfWork).Returns(unitOfWork.Object);
        repository
            .Setup(x =>
                x.GetByIdForUpdateAsync((Guid)subscription.Id, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(subscription);

        var handler = new UpdateSubscriptionHandler(repository.Object);

        var dto = await handler.Handle(
            new(
                (Guid)subscription.Id,
                "Updated ERP",
                "https://partner.example.com/v2/hook",
                [WebhookEventTypes.OrderCancelled],
                false
            ),
            CancellationToken.None
        );

        dto.Name.ShouldBe("Updated ERP");
        dto.IsActive.ShouldBeFalse();
        dto.EventTypes.ShouldBe([WebhookEventTypes.OrderCancelled]);
    }

    [Test]
    public async Task GivenExistingSubscription_WhenRotatingSecret_ThenShouldSetGracePeriod()
    {
        var subscription = new WebhookSubscription(
            "Partner ERP",
            "https://partner.example.com/hook",
            "whsec_oldsecret1234",
            [WebhookEventTypes.OrderPlaced]
        );
        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork
            .Setup(x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var repository = new Mock<IWebhookSubscriptionRepository>();
        repository.SetupGet(x => x.UnitOfWork).Returns(unitOfWork.Object);
        repository
            .Setup(x =>
                x.GetByIdForUpdateAsync((Guid)subscription.Id, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(subscription);

        var secretGenerator = new Mock<IWebhookSecretGenerator>();
        secretGenerator.Setup(x => x.Generate()).Returns("whsec_newsecret5678");

        var options = new Mock<IOptionsMonitor<WebHooksOptions>>();
        options
            .Setup(x => x.CurrentValue)
            .Returns(new WebHooksOptions { DefaultRotationGracePeriodHours = 24 });

        var handler = new RotateSecretHandler(
            repository.Object,
            secretGenerator.Object,
            TimeProvider.System,
            options.Object
        );

        var response = await handler.Handle(new((Guid)subscription.Id, 12), CancellationToken.None);

        response.SigningSecret.ShouldBe("whsec_newsecret5678");
        response.PreviousSecretExpiresAt.ShouldNotBeNull();
    }

    [Test]
    public async Task GivenMissingSubscription_WhenDeleting_ThenShouldThrowNotFoundException()
    {
        var repository = new Mock<IWebhookSubscriptionRepository>();
        repository
            .Setup(x => x.DeleteByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var handler = new DeleteSubscriptionHandler(repository.Object);

        await Should.ThrowAsync<NotFoundException>(async () =>
            await handler.Handle(new(Guid.CreateVersion7()), CancellationToken.None)
        );
    }
}
