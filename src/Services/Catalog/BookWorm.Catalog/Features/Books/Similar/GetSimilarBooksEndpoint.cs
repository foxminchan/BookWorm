namespace BookWorm.Catalog.Features.Books.Similar;

internal sealed class GetSimilarBooksEndpoint
    : IEndpoint<Ok<IReadOnlyList<BookDto>>, BookId, int?, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
                BookConstants.SimilarRoute,
                async (
                    [Description("The unique identifier of the book to find similar books for")]
                        BookId id,
                    [Description("Maximum number of similar books to return (1-20)")]
                    [DefaultValue(GetSimilarBooksQuery.DefaultLimit)]
                        int? limit,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(id, limit, sender, cancellationToken)
            )
            .ProducesGet<IReadOnlyList<BookDto>>(hasNotFound: true)
            .WithTags(BookConstants.Tag)
            .WithName(nameof(GetSimilarBooksEndpoint))
            .WithSummary("Get Similar Books")
            .WithDescription("Get books semantically similar to the specified book")
            .MapToApiVersion(ApiVersions.V1)
            .RequirePerUserRateLimit();
    }

    public async Task<Ok<IReadOnlyList<BookDto>>> HandleAsync(
        BookId id,
        int? limit,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        var result = await sender.Send(
            new GetSimilarBooksQuery(id, limit ?? GetSimilarBooksQuery.DefaultLimit),
            cancellationToken
        );

        return TypedResults.Ok(result);
    }
}
