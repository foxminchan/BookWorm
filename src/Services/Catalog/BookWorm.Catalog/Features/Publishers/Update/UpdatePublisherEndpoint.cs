namespace BookWorm.Catalog.Features.Publishers.Update;

internal sealed class UpdatePublisherEndpoint
    : IEndpoint<NoContent, UpdatePublisherCommand, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
                "/publishers",
                async (
                    UpdatePublisherCommand command,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(command, sender, cancellationToken)
            )
            .ProducesPut()
            .WithTags(nameof(Publisher))
            .WithName(nameof(UpdatePublisherEndpoint))
            .WithSummary("Update Publisher")
            .WithDescription("Updates publisher if it exists")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.BusinessUser)
            .RequirePerUserRateLimit();
    }

    public async Task<NoContent> HandleAsync(
        UpdatePublisherCommand command,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        await sender.Send(command, cancellationToken);

        return TypedResults.NoContent();
    }
}
