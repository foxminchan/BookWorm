namespace BookWorm.Catalog.Features.Publishers.List;

internal sealed class ListPublishersEndpoint : IEndpoint<Ok<IReadOnlyList<PublisherDto>>, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/publishers", async (ISender sender, CancellationToken cancellationToken) =>
                await HandleAsync(sender, cancellationToken)
            )
            .ProducesGet<IReadOnlyList<PublisherDto>>()
            .WithTags(nameof(Publisher))
            .WithName(nameof(ListPublishersEndpoint))
            .WithSummary("List Publishers")
            .WithDescription("Lists all publishers")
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
