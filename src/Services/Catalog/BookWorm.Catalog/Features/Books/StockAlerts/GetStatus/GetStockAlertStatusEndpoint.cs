namespace BookWorm.Catalog.Features.Books.StockAlerts.GetStatus;

internal sealed class GetStockAlertStatusEndpoint
    : IEndpoint<Ok<StockAlertStatusDto>, BookId, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
                BookConstants.StockAlertRoute,
                async (
                    [Description("The unique identifier of the book")] BookId id,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(id, sender, cancellationToken)
            )
            .ProducesGet<StockAlertStatusDto>()
            .WithTags(BookConstants.Tag)
            .WithName(nameof(GetStockAlertStatusEndpoint))
            .WithSummary("Get Stock Alert Status")
            .WithDescription(
                "Check whether the current user has an active back-in-stock alert for the given book"
            )
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization()
            .RequirePerUserRateLimit();
    }

    public async Task<Ok<StockAlertStatusDto>> HandleAsync(
        BookId id,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        var result = await sender.Send(new GetStockAlertStatusQuery(id), cancellationToken);

        return TypedResults.Ok(result);
    }
}
