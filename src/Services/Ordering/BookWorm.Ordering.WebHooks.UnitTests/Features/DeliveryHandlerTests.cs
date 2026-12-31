using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Exceptions;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.DeliveryAggregate;
using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;
using BookWorm.Ordering.WebHooks.Features.Deliveries.Replay;
using BookWorm.Ordering.WebHooks.Infrastructure;
using BookWorm.Ordering.WebHooks.IntegrationEvents;
using Microsoft.EntityFrameworkCore;
using Wolverine;
using Wolverine.EntityFrameworkCore;

namespace BookWorm.Ordering.WebHooks.UnitTests.Features;

public sealed class DeliveryHandlerTests
{
    [Test]
    public async Task GivenFailedDelivery_WhenReplaying_ThenShouldResetToPendingAndPublishCommand()
    {
        var delivery = new WebhookDelivery(
            WebhookSubscriptionId.From(Guid.CreateVersion7()),
            "evt_1",
            WebhookEventTypes.OrderPlaced,
            "{}"
        );
        delivery.MarkDeadLettered(500, "Error");

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork
            .Setup(x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var repository = new Mock<IWebhookDeliveryRepository>();
        repository.SetupGet(x => x.UnitOfWork).Returns(unitOfWork.Object);
        repository
            .Setup(x => x.GetByIdForUpdateAsync((Guid)delivery.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(delivery);

        var messageBus = new Mock<IMessageBus>();

        var handler = new ReplayDeliveryHandler(repository.Object, messageBus.Object);

        await handler.Handle(new((Guid)delivery.Id), CancellationToken.None);

        delivery.Status.ShouldBe(WebhookDeliveryStatus.Pending);
        messageBus.Verify(
            x =>
                x.PublishAsync(
                    It.Is<DeliverWebhookCommand>(c => c.DeliveryId == (Guid)delivery.Id),
                    It.IsAny<DeliveryOptions?>()
                ),
            Times.Once
        );
    }

    [Test]
    public async Task GivenMissingDelivery_WhenReplaying_ThenShouldThrowNotFoundException()
    {
        var repository = new Mock<IWebhookDeliveryRepository>();
        var messageBus = new Mock<IMessageBus>();
        var handler = new ReplayDeliveryHandler(repository.Object, messageBus.Object);

        await Should.ThrowAsync<NotFoundException>(async () =>
            await handler.Handle(new(Guid.CreateVersion7()), CancellationToken.None)
        );
    }

    [Test]
    public async Task GivenOutboxAndDbContext_WhenReplaying_ThenShouldEnrollPublishAndFlushViaOutbox()
    {
        var delivery = new WebhookDelivery(
            WebhookSubscriptionId.From(Guid.CreateVersion7()),
            "evt_2",
            WebhookEventTypes.OrderPlaced,
            "{}"
        );
        delivery.MarkDeadLettered(500, "Error");

        var repository = new Mock<IWebhookDeliveryRepository>();
        repository
            .Setup(x => x.GetByIdForUpdateAsync((Guid)delivery.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(delivery);

        var messageBus = new Mock<IMessageBus>();
        var outbox = new Mock<IDbContextOutbox>();
        outbox
            .Setup(x =>
                x.PublishAsync(It.IsAny<DeliverWebhookCommand>(), It.IsAny<DeliveryOptions?>())
            )
            .Returns(ValueTask.CompletedTask);
        outbox
            .Setup(x => x.SaveChangesAndFlushMessagesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var dbContext = new WebHooksDbContext(
            new DbContextOptionsBuilder<WebHooksDbContext>().Options
        );

        try
        {
            var handler = new ReplayDeliveryHandler(
                repository.Object,
                messageBus.Object,
                outbox.Object,
                dbContext
            );

            await handler.Handle(new((Guid)delivery.Id), CancellationToken.None);

            delivery.Status.ShouldBe(WebhookDeliveryStatus.Pending);
            outbox.Verify(x => x.Enroll(dbContext), Times.Once);
            outbox.Verify(
                x =>
                    x.PublishAsync(
                        It.Is<DeliverWebhookCommand>(c => c.DeliveryId == (Guid)delivery.Id),
                        It.IsAny<DeliveryOptions?>()
                    ),
                Times.Once
            );
            outbox.Verify(
                x => x.SaveChangesAndFlushMessagesAsync(It.IsAny<CancellationToken>()),
                Times.Once
            );
            messageBus.Verify(
                x =>
                    x.PublishAsync(It.IsAny<DeliverWebhookCommand>(), It.IsAny<DeliveryOptions?>()),
                Times.Never
            );
        }
        finally
        {
            await dbContext.DisposeAsync();
        }
    }
}
