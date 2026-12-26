using BookWorm.Catalog.Features.Books;

namespace BookWorm.Catalog.Extensions;

internal static class CachedBookSearchExtensions
{
    extension(CachedBook book)
    {
        public string BuildSearchText()
        {
            List<string> parts = [];

            if (!string.IsNullOrWhiteSpace(book.Name))
            {
                parts.Add(book.Name);
            }

            if (!string.IsNullOrWhiteSpace(book.Category?.Name))
            {
                parts.Add(book.Category.Name);
            }

            if (book.Authors.Count > 0)
            {
                var authors = string.Join(
                    ", ",
                    book.Authors.Select(a => a.Name).Where(n => !string.IsNullOrWhiteSpace(n))
                );
                if (!string.IsNullOrWhiteSpace(authors))
                {
                    parts.Add(authors);
                }
            }

            if (!string.IsNullOrWhiteSpace(book.Description))
            {
                parts.Add(book.Description);
            }

            return string.Join(". ", parts);
        }

        public string[] BuildKeywords()
        {
            List<string> keywords = [nameof(Book)];

            if (!string.IsNullOrWhiteSpace(book.Name))
            {
                keywords.Add(book.Name);
            }

            if (!string.IsNullOrWhiteSpace(book.Category?.Name))
            {
                keywords.Add(book.Category.Name);
            }

            keywords.AddRange(
                from author in book.Authors
                where !string.IsNullOrWhiteSpace(author.Name)
                select author.Name
            );

            return [.. keywords];
        }
    }
}
