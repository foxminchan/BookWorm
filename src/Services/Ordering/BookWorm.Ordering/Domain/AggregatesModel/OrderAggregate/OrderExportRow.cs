using CsvHelper;

namespace BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate;

[CsvRecord]
public sealed partial record OrderExportRow(Guid Id, DateTime Date, string Status, decimal Total);
