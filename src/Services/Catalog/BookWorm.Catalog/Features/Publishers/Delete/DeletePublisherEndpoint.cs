namespace BookWorm.Catalog.Features.Publishers.Delete;

internal sealed class DeletePublisherEndpoint : IEndpoint<NoContent, PublisherId, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete(
                PublisherConstants.ItemRoute,
                async (
                    [Description("The unique identifier of the publisher to be deleted")]
                        PublisherId id,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(id, sender, cancellationToken)
            )
            .ProducesDelete()
            .WithTags(PublisherConstants.Tag)
            .WithName(nameof(DeletePublisherEndpoint))
            .WithSummary("Delete Publisher")
            .WithDescription("Delete a publisher from the catalog system")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.BusinessUser)
            .RequirePerUserRateLimit();
    }

    public async Task<NoContent> HandleAsync(
        PublisherId id,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        await sender.Send(new DeletePublisherCommand((Guid)id), cancellationToken);

        return TypedResults.NoContent();
    }
}
