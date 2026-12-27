namespace BookWorm.Catalog.Features.Publishers.Update;

internal sealed class UpdatePublisherEndpoint
    : IEndpoint<NoContent, UpdatePublisherCommand, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
                PublisherConstants.Route,
                async (
                    UpdatePublisherCommand command,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(command, sender, cancellationToken)
            )
            .ProducesPut()
            .WithTags(PublisherConstants.Tag)
            .WithName(nameof(UpdatePublisherEndpoint))
            .WithSummary("Update Publisher")
            .WithDescription("Update an existing publisher in the catalog")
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
