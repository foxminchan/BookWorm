using BookWorm.Ordering.WebHooks.IntegrationEvents;
using Wolverine;
using Wolverine.EntityFrameworkCore;

namespace BookWorm.Ordering.WebHooks.Features.Deliveries.Replay;

internal sealed record ReplayDeliveryCommand(Guid Id) : ICommand;

internal sealed class ReplayDeliveryHandler(
    IWebhookDeliveryRepository repository,
    IMessageBus messageBus,
    IDbContextOutbox? outbox = null,
    WebHooksDbContext? dbContext = null
) : ICommandHandler<ReplayDeliveryCommand>
{
    public async ValueTask<Unit> Handle(
        ReplayDeliveryCommand request,
        CancellationToken cancellationToken
    )
    {
        var delivery = await repository.GetByIdForUpdateAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException($"Webhook delivery with id {request.Id} not found.");
        delivery.ResetForReplay();

        var command = new DeliverWebhookCommand((Guid)delivery.Id);

        if (outbox is not null && dbContext is not null)
        {
            outbox.Enroll(dbContext);
            await outbox.PublishAsync(command);
            await outbox.SaveChangesAndFlushMessagesAsync(cancellationToken);
        }
        else
        {
            await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
            await messageBus.PublishAsync(command);
        }

        return Unit.Value;
    }
}
