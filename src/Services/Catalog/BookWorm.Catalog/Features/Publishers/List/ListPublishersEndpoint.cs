namespace BookWorm.Catalog.Features.Publishers.List;

internal sealed class ListPublishersEndpoint : IEndpoint<Ok<IReadOnlyList<PublisherDto>>, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
                PublisherConstants.Route,
                async (ISender sender, CancellationToken cancellationToken) =>
                    await HandleAsync(sender, cancellationToken)
            )
            .ProducesGet<IReadOnlyList<PublisherDto>>()
            .WithTags(PublisherConstants.Tag)
            .WithName(nameof(ListPublishersEndpoint))
            .WithSummary("List Publishers")
            .WithDescription("List all publishers in the catalog")
            .MapToApiVersion(ApiVersions.V1)
            .RequirePerUserRateLimit();
    }

    public async Task<Ok<IReadOnlyList<PublisherDto>>> HandleAsync(
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        var result = await sender.Send(new ListPublishersQuery(), cancellationToken);

        return TypedResults.Ok(result);
    }
}
