using BookWorm.Chassis.CQRS;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Secret;

namespace BookWorm.Ordering.WebHooks.Features.Subscriptions.Create;

[Transactional]
internal sealed record CreateSubscriptionCommand(
    string Name,
    string TargetUrl,
    IReadOnlyList<string> EventTypes,
    bool IsActive = true
) : ICommand<CreateWebhookSubscriptionResponse>;

internal sealed class CreateSubscriptionHandler(
    IWebhookSubscriptionRepository repository,
    IWebhookSecretGenerator secretGenerator
) : ICommandHandler<CreateSubscriptionCommand, CreateWebhookSubscriptionResponse>
{
    public async ValueTask<CreateWebhookSubscriptionResponse> Handle(
        CreateSubscriptionCommand request,
        CancellationToken cancellationToken
    )
    {
        var signingSecret = secretGenerator.Generate();
        var subscription = new WebhookSubscription(
            request.Name,
            request.TargetUrl,
            signingSecret,
            request.EventTypes,
            request.IsActive
        );

        var created = await repository.AddAsync(subscription, cancellationToken);
        await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

        return new(
            created.Id,
            created.Name,
            created.TargetUrl,
            signingSecret,
            created.IsActive,
            [.. created.EventTypes],
            created.CreatedAt
        );
    }
}
