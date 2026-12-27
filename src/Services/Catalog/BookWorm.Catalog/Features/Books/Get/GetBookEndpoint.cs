namespace BookWorm.Catalog.Features.Books.Get;

internal sealed class GetBookEndpoint : IEndpoint<Ok<BookDto>, BookId, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
                BookConstants.ItemRoute,
                async (
                    [Description("The unique identifier of the book to be retrieved")] BookId id,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(id, sender, cancellationToken)
            )
            .ProducesGet<BookDto>(hasNotFound: true)
            .WithETag()
            .WithTags(BookConstants.Tag)
            .WithName(nameof(GetBookEndpoint))
            .WithSummary("Get Book")
            .WithDescription("Get a book by its unique identifier with ETag support")
            .MapToApiVersion(ApiVersions.V1)
            .RequirePerUserRateLimit();
    }

    public async Task<Ok<BookDto>> HandleAsync(
        BookId id,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        var result = await sender.Send(new GetBookQuery(id), cancellationToken);

        return TypedResults.Ok(result);
    }
}
