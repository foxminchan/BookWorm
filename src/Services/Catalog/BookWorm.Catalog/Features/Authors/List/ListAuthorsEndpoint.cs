namespace BookWorm.Catalog.Features.Authors.List;

internal sealed class ListAuthorsEndpoint : IEndpoint<Ok<IReadOnlyList<AuthorDto>>, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
                AuthorConstants.Route,
                async (ISender sender, CancellationToken cancellationToken) =>
                    await HandleAsync(sender, cancellationToken)
            )
            .ProducesGet<IReadOnlyList<AuthorDto>>()
            .WithTags(AuthorConstants.Tag)
            .WithName(nameof(ListAuthorsEndpoint))
            .WithSummary("List Authors")
            .WithDescription("List all authors in the catalog")
            .MapToApiVersion(ApiVersions.V1)
            .RequirePerUserRateLimit();
    }

    public async Task<Ok<IReadOnlyList<AuthorDto>>> HandleAsync(
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        var result = await sender.Send(new ListAuthorsQuery(), cancellationToken);

        return TypedResults.Ok(result);
    }
}
