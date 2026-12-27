namespace BookWorm.Catalog.Features.Books.StockAlerts.Unsubscribe;

internal sealed class UnsubscribeStockAlertEndpoint : IEndpoint<NoContent, BookId, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete(
                BookConstants.StockAlertRoute,
                async (
                    [Description("The unique identifier of the book")] BookId id,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(id, sender, cancellationToken)
            )
            .ProducesDelete()
            .WithTags(BookConstants.Tag)
            .WithName(nameof(UnsubscribeStockAlertEndpoint))
            .WithSummary("Unsubscribe from Stock Alert")
            .WithDescription("Remove the current user's back-in-stock alert for the given book")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization()
            .RequirePerUserRateLimit();
    }

    public async Task<NoContent> HandleAsync(
        BookId id,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        await sender.Send(new UnsubscribeStockAlertCommand(id), cancellationToken);

        return TypedResults.NoContent();
    }
}
