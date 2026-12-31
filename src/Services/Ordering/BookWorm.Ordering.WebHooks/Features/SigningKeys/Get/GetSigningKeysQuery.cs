using BookWorm.Ordering.WebHooks.Configurations;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Signer;

namespace BookWorm.Ordering.WebHooks.Features.SigningKeys.Get;

internal sealed record GetSigningKeysQuery : IQuery<WebhookSigningKeysDto>;

internal sealed class GetSigningKeysQueryHandler(
    IWebhookSigner signer,
    IOptionsMonitor<WebHooksOptions> optionsMonitor
) : IQueryHandler<GetSigningKeysQuery, WebhookSigningKeysDto>
{
    public ValueTask<WebhookSigningKeysDto> Handle(
        GetSigningKeysQuery request,
        CancellationToken cancellationToken
    )
    {
        var options = optionsMonitor.CurrentValue;
        var publicKeys = signer.GetPublicKeys();

        var versions = new List<string>(2);
        if (options.SigningMode is WebhookSigningMode.Symmetric or WebhookSigningMode.Dual)
        {
            versions.Add("v1");
        }

        if (
            options.SigningMode is WebhookSigningMode.Asymmetric or WebhookSigningMode.Dual
            && publicKeys.Count > 0
        )
        {
            versions.Add("v2a");
        }

        var dto = new WebhookSigningKeysDto(
            options.SigningMode,
            string.Join(' ', versions),
            publicKeys,
            options.SigningKeyId
        );

        return ValueTask.FromResult(dto);
    }
}
