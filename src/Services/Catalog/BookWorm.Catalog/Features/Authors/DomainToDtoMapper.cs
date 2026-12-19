namespace BookWorm.Catalog.Features.Authors;

internal static class DomainToDtoMapper
{
    extension(Author author)
    {
        internal AuthorDto ToAuthorDto()
        {
            return new(author.Id, author.Name);
        }
    }

    extension(IEnumerable<Author> authors)
    {
        internal IReadOnlyList<AuthorDto> ToAuthorDtos()
        {
            return [.. authors.Select(ToAuthorDto)];
        }
    }
}
