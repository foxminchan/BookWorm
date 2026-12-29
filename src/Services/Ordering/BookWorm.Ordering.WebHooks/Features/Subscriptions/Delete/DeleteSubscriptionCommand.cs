using BookWorm.Chassis.CQRS;

namespace BookWorm.Ordering.WebHooks.Features.Subscriptions.Delete;

[Transactional]
internal sealed record DeleteSubscriptionCommand(Guid Id) : ICommand;

internal sealed class DeleteSubscriptionHandler(IWebhookSubscriptionRepository repository)
    : ICommandHandler<DeleteSubscriptionCommand>
{
    public async ValueTask<Unit> Handle(
        DeleteSubscriptionCommand request,
        CancellationToken cancellationToken
    )
    {
        var deleted = await repository.DeleteByIdAsync(request.Id, cancellationToken);

        return !deleted
            ? throw new NotFoundException($"Webhook subscription with id {request.Id} not found.")
            : Unit.Value;
    }
}
