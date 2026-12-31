using CsvHelper;

namespace BookWorm.Catalog.Domain.AggregatesModel.BookAggregate;

[CsvRecord]
public sealed partial record BookExportRow(
    Guid Id,
    string? Name,
    string Status,
    decimal Price,
    decimal? PriceSale,
    string? Category,
    string? Publisher,
    string Authors,
    double AverageRating,
    int TotalReviews
);
