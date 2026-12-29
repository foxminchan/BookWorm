using BookWorm.Chassis.CQRS;
using BookWorm.Ordering.WebHooks.Configurations;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Secret;

namespace BookWorm.Ordering.WebHooks.Features.Subscriptions.RotateSecret;

internal sealed record RotateSecretRequest(int? GracePeriodHours = null);

[Transactional]
internal sealed record RotateSecretCommand(Guid Id, int? GracePeriodHours = null)
    : ICommand<RotateWebhookSecretResponse>;

internal sealed class RotateSecretHandler(
    IWebhookSubscriptionRepository repository,
    IWebhookSecretGenerator secretGenerator,
    TimeProvider timeProvider,
    IOptionsMonitor<WebHooksOptions> optionsMonitor
) : ICommandHandler<RotateSecretCommand, RotateWebhookSecretResponse>
{
    public async ValueTask<RotateWebhookSecretResponse> Handle(
        RotateSecretCommand request,
        CancellationToken cancellationToken
    )
    {
        var subscription = await repository.GetByIdForUpdateAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException($"Webhook subscription with id {request.Id} not found.");
        var graceHours = request.GracePeriodHours
            ?? optionsMonitor.CurrentValue.DefaultRotationGracePeriodHours;
        var newSecret = secretGenerator.Generate();
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;

        subscription.RotateSecret(newSecret, TimeSpan.FromHours(graceHours), utcNow);
        await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

        return new(subscription.Id, newSecret, subscription.PreviousSecretExpiresAt);
    }
}
