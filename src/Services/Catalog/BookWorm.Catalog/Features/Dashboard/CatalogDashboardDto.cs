namespace BookWorm.Catalog.Features.Dashboard;

internal sealed record CatalogDashboardDto(
    long TotalBooks,
    IReadOnlyList<CategoryCountDto> Categories
);

internal sealed record CategoryCountDto(string Name, long Value);
