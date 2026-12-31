using BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate.Specifications;

namespace BookWorm.Ordering.Features.Orders.Export;

internal sealed record ExportOrdersQuery(
    [property: Description("Status to filter results by")]
    [property: DefaultValue(null)]
        Status? Status = null,
    [property: Description("Buyer ID to filter results by")]
    [property: DefaultValue(null)]
        Guid? BuyerId = null,
    [property: Description("Inclusive UTC start timestamp to filter orders by")]
    [property: DefaultValue(null)]
        DateTime? FromDate = null,
    [property: Description("Exclusive UTC end timestamp to filter orders by")]
    [property: DefaultValue(null)]
        DateTime? ToDate = null
) : IStreamQuery<OrderExportRow>;

internal sealed class ExportOrdersHandler(IOrderRepository repository)
    : IStreamQueryHandler<ExportOrdersQuery, OrderExportRow>
{
    public IAsyncEnumerable<OrderExportRow> Handle(
        ExportOrdersQuery request,
        CancellationToken cancellationToken
    )
    {
        var spec = new OrderFilterSpec(
            request.Status,
            request.BuyerId,
            request.FromDate,
            request.ToDate
        );

        return repository.StreamExportAsync(
            spec,
            CsvResults.DefaultMaxExportRows,
            cancellationToken
        );
    }
}
