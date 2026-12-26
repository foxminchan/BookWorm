namespace BookWorm.Catalog.Features.Publishers;

internal static class PublisherConstants
{
    public const string Tag = nameof(Publisher);
    public const string Route = "/publishers";
    public const string ItemRoute = "/publishers/{id}";
}

internal sealed record PublisherDto(PublisherId Id, string? Name);
