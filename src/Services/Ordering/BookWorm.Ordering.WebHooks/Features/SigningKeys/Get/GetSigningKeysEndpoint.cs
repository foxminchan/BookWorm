using BookWorm.Ordering.WebHooks.Configurations;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Sign;
using Microsoft.AspNetCore.Mvc;

namespace BookWorm.Ordering.WebHooks.Features.SigningKeys.Get;

internal sealed class GetSigningKeysEndpoint
    : IEndpoint<Ok<WebhookSigningKeysDto>, IWebhookSigner, IOptionsMonitor<WebHooksOptions>>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
                SigningKeysConstants.Route,
                async (
                    [FromServices] IWebhookSigner signer,
                    [FromServices] IOptionsMonitor<WebHooksOptions> optionsMonitor,
                    CancellationToken cancellationToken
                ) => await HandleAsync(signer, optionsMonitor, cancellationToken)
            )
            .ProducesGet<WebhookSigningKeysDto>()
            .WithTags(SigningKeysConstants.Tag)
            .WithName(nameof(GetSigningKeysEndpoint))
            .WithSummary("Get Webhook Public Signing Keys")
            .WithDescription(
                "Returns the active whpk_-prefixed Ed25519 public keys (ordered newest first) used to verify v2a webhook signatures. Private whsk_ keys are never exposed."
            )
            .MapToApiVersion(ApiVersions.V1)
            .AllowAnonymous();
    }

    public Task<Ok<WebhookSigningKeysDto>> HandleAsync(
        IWebhookSigner signer,
        IOptionsMonitor<WebHooksOptions> optionsMonitor,
        CancellationToken cancellationToken = default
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

        return Task.FromResult(TypedResults.Ok(dto));
    }
}
