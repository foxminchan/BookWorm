namespace BookWorm.Ordering.WebHooks.Features.Subscriptions.Get;

internal sealed record GetSubscriptionQuery(Guid Id) : IQuery<WebhookSubscriptionDto>;

internal sealed class GetSubscriptionQueryHandler(IWebhookSubscriptionRepository repository)
    : IQueryHandler<GetSubscriptionQuery, WebhookSubscriptionDto>
{
    public async ValueTask<WebhookSubscriptionDto> Handle(
        GetSubscriptionQuery request,
        CancellationToken cancellationToken
    )
    {
        var subscription = await repository.GetByIdAsync(request.Id, cancellationToken);

        return subscription is null
            ? throw new NotFoundException($"Webhook subscription with id {request.Id} not found.")
            : subscription.ToSubscriptionDto();
    }
}
