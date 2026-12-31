using BookWorm.Catalog.Features.Authors;
using BookWorm.Catalog.Features.Categories;
using BookWorm.Catalog.Features.Publishers;

namespace BookWorm.Catalog.Features.Books;

internal static class BookConstants
{
    public const string Tag = nameof(Book);
    public const string Route = "/books";
    public const string ExportRoute = "/books/export";
    public const string ItemRoute = "/books/{id}";
    public const string SimilarRoute = "/books/{id}/similar";
    public const string StockAlertRoute = "/books/{id}/stock-alert";
}

internal sealed record BookDto(
    BookId Id,
    string? Name,
    string? Description,
    string? ImageUrl,
    decimal Price,
    decimal? PriceSale,
    Status Status,
    CategoryDto? Category,
    PublisherDto? Publisher,
    IReadOnlyList<AuthorDto> Authors,
    double AverageRating,
    int TotalReviews,
    long Version = 0,
    int StockQuantity = Book.DefaultStockQuantity
) : IHasVersion;
