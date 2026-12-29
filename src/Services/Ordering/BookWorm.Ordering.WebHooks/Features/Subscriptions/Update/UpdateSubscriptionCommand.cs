using BookWorm.Chassis.CQRS;

namespace BookWorm.Ordering.WebHooks.Features.Subscriptions.Update;

internal sealed record UpdateSubscriptionRequest(
    string Name,
    string TargetUrl,
    IReadOnlyList<string> EventTypes,
    bool IsActive
);

[Transactional]
internal sealed record UpdateSubscriptionCommand(
    Guid Id,
    string Name,
    string TargetUrl,
    IReadOnlyList<string> EventTypes,
    bool IsActive
) : ICommand<WebhookSubscriptionDto>;

internal sealed class UpdateSubscriptionHandler(IWebhookSubscriptionRepository repository)
    : ICommandHandler<UpdateSubscriptionCommand, WebhookSubscriptionDto>
{
    public async ValueTask<WebhookSubscriptionDto> Handle(
        UpdateSubscriptionCommand request,
        CancellationToken cancellationToken
    )
    {
        var subscription = await repository.GetByIdForUpdateAsync(request.Id, cancellationToken);

        if (subscription is null)
        {
            throw new NotFoundException($"Webhook subscription with id {request.Id} not found.");
        }

        subscription.Update(request.Name, request.TargetUrl, request.EventTypes, request.IsActive);
        await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

        return subscription.ToSubscriptionDto();
    }
}
