namespace BookWorm.Ordering.WebHooks.Features.SigningKeys.Get;

internal sealed class GetSigningKeysEndpoint : IEndpoint<Ok<WebhookSigningKeysDto>, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
                SigningKeysConstants.Route,
                async (ISender sender, CancellationToken cancellationToken) =>
                    await HandleAsync(sender, cancellationToken)
            )
            .ProducesGet<WebhookSigningKeysDto>()
            .WithTags(SigningKeysConstants.Tag)
            .WithName(nameof(GetSigningKeysEndpoint))
            .WithSummary("Get Webhook Public Signing Keys")
            .WithDescription(
                """
                Returns the active whpk_-prefixed Ed25519 public keys 
                (ordered newest first) used to verify v2a webhook signatures. 
                Private whsk_ keys are never exposed.
                """
            )
            .MapToApiVersion(ApiVersions.V1)
            .AllowAnonymous();
    }

    public async Task<Ok<WebhookSigningKeysDto>> HandleAsync(
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        var result = await sender.Send(new GetSigningKeysQuery(), cancellationToken);
        return TypedResults.Ok(result);
    }
}
