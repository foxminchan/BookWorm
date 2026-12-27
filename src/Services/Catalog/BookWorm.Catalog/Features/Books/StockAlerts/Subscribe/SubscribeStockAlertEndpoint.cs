namespace BookWorm.Catalog.Features.Books.StockAlerts.Subscribe;

internal sealed class SubscribeStockAlertEndpoint : IEndpoint<NoContent, BookId, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
                BookConstants.StockAlertRoute,
                async (
                    [Description("The unique identifier of the out-of-stock book")] BookId id,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(id, sender, cancellationToken)
            )
            .ProducesPut()
            .WithTags(BookConstants.Tag)
            .WithName(nameof(SubscribeStockAlertEndpoint))
            .WithSummary("Subscribe to Stock Alert")
            .WithDescription(
                "Subscribe the current user to receive an email when an out-of-stock book is restocked"
            )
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
        await sender.Send(new SubscribeStockAlertCommand(id), cancellationToken);

        return TypedResults.NoContent();
    }
}
