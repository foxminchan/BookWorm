namespace BookWorm.Ordering.Features.Orders.Export;

internal sealed class ExportOrdersEndpoint
    : IEndpoint<CsvStreamResult<OrderExportRow>, ExportOrdersQuery, ISender>
{
    private const string FileName = "orders.csv";

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
                OrderConstants.ExportRoute,
                async (
                    [AsParameters] ExportOrdersQuery query,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(query, sender, cancellationToken)
            )
            .ProducesStream(CsvResults.ContentType)
            .WithTags(OrderConstants.Tag)
            .WithName(nameof(ExportOrdersEndpoint))
            .WithSummary("Export Orders")
            .WithDescription("Stream filtered orders as a downloadable CSV report")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.Admin)
            .RequirePerUserRateLimit();
    }

    public Task<CsvStreamResult<OrderExportRow>> HandleAsync(
        ExportOrdersQuery query,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        var stream = sender.CreateStream(query, cancellationToken);
        return Task.FromResult(CsvResults.Stream(stream, FileName, cancellationToken));
    }
}
