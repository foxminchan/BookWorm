using BookWorm.Chassis.CQRS;
using BookWorm.Ordering.WebHooks.IntegrationEvents;
using Wolverine;

namespace BookWorm.Ordering.WebHooks.Features.Deliveries.Replay;

[Transactional]
internal sealed record ReplayDeliveryCommand(Guid Id) : ICommand;

internal sealed class ReplayDeliveryHandler(
    IWebhookDeliveryRepository repository,
    IMessageBus messageBus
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
        await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

        await messageBus.PublishAsync(new DeliverWebhookCommand((Guid)delivery.Id));

        return Unit.Value;
    }
}
