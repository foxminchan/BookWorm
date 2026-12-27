namespace BookWorm.Catalog.Features.Books.Delete;

internal sealed class DeleteBookEndpoint : IEndpoint<NoContent, BookId, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete(
                BookConstants.ItemRoute,
                async (
                    [Description("The unique identifier of the book to be deleted")] BookId id,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(id, sender, cancellationToken)
            )
            .ProducesDelete()
            .WithTags(BookConstants.Tag)
            .WithName(nameof(DeleteBookEndpoint))
            .WithSummary("Delete Book")
            .WithDescription("Delete a book from the catalog")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.BusinessUser)
            .RequirePerUserRateLimit();
    }

    public async Task<NoContent> HandleAsync(
        BookId id,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        await sender.Send(new DeleteBookCommand((Guid)id), cancellationToken);

        return TypedResults.NoContent();
    }
}
