namespace BookWorm.Catalog.Features.Categories;

internal static class CategoryConstants
{
    public const string Tag = nameof(Category);
    public const string Route = "/categories";
    public const string ItemRoute = "/categories/{id}";
}

internal sealed record CategoryDto(CategoryId Id, string? Name);
