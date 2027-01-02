using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;

namespace BookWorm.Ordering.WebHooks.UnitTests;

internal sealed class WebHooksCustomization : ICustomization
{
    public void Customize(IFixture fixture)
    {
        fixture.Register(() =>
            WebhookUrl.From($"https://partner.example.com/hook/{Guid.CreateVersion7():N}")
        );
        fixture.Register(() => SigningSecret.From($"whsec_{Guid.CreateVersion7():N}"));
        fixture.Register(() =>
            new WebhookSubscription(
                $"Partner {Guid.CreateVersion7():N}"[..24],
                $"https://partner.example.com/hook/{Guid.CreateVersion7():N}",
                $"whsec_{Guid.CreateVersion7():N}",
                [WebhookEventTypes.OrderPlaced]
            )
        );
    }
}
