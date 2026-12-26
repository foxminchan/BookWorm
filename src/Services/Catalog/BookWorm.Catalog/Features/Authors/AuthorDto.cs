namespace BookWorm.Catalog.Features.Authors;

internal static class AuthorConstants
{
    public const string Tag = nameof(Author);
    public const string Route = "/authors";
    public const string ItemRoute = "/authors/{id}";
}

internal sealed record AuthorDto(AuthorId Id, string? Name);
