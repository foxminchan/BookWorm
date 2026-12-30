using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate.Specifications;
using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Data.Specification.Evaluators;

namespace BookWorm.Catalog.Infrastructure.Repositories;

internal sealed class BookRepository(CatalogDbContext context) : IBookRepository
{
    private static SpecificationEvaluator Specification => SpecificationEvaluator.Instance;

    public IUnitOfWork UnitOfWork => context;

    public async Task<Book> AddAsync(Book book, CancellationToken cancellationToken = default)
    {
        var entry = await context.Books.AddAsync(book, cancellationToken);
        return entry.Entity;
    }

    public async Task<Book?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await Specification
            .GetQuery(context.Books.IgnoreAutoIncludes(), new BookFilterSpec([id], true))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Book?> GetByIdForUpdateAsync(
        Guid id,
        bool includeAuthors = false,
        CancellationToken cancellationToken = default
    )
    {
        return await Specification
            .GetQuery(
                context.Books.IgnoreAutoIncludes(),
                new BookFilterSpec(id, true, includeAuthors)
            )
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, Book>> GetByIdsForUpdateAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default
    )
    {
        if (ids.Count == 0)
        {
            return new Dictionary<Guid, Book>();
        }

        var books = await Specification
            .GetQuery(context.Books.IgnoreAutoIncludes(), new BookFilterSpec(ids, true))
            .ToListAsync(cancellationToken);

        return books.ToDictionary(b => (Guid)b.Id);
    }

    public async Task<BookSummary?> GetSummaryByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default
    )
    {
        return await Specification
            .GetQuery(context.Books.IgnoreAutoIncludes(), new BookFilterSpec([id]))
            .Select(book => new BookSummary(
                book.Id,
                book.Name,
                book.Price.OriginalPrice,
                book.Price.DiscountPrice,
                book.Status
            ))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<BookSummary>> ListSummariesAsync(
        ISpecification<Book> spec,
        CancellationToken cancellationToken = default
    )
    {
        return await Specification
            .GetQuery(context.Books.IgnoreAutoIncludes().AsNoTracking(), spec)
            .Select(book => new BookSummary(
                book.Id,
                book.Name,
                book.Price.OriginalPrice,
                book.Price.DiscountPrice,
                book.Status
            ))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Book>> ListAsync(
        ISpecification<Book> spec,
        CancellationToken cancellationToken = default
    )
    {
        return await Specification.GetQuery(context.Books, spec).ToListAsync(cancellationToken);
    }

    public async Task<long> CountAsync(
        ISpecification<Book> spec,
        CancellationToken cancellationToken = default
    )
    {
        return await Specification
            .GetQuery(context.Books.IgnoreAutoIncludes().AsNoTracking(), spec, true)
            .LongCountAsync(cancellationToken);
    }

    public async Task<bool> AnyAsync(
        ISpecification<Book> spec,
        CancellationToken cancellationToken = default
    )
    {
        return await Specification
            .GetQuery(context.Books.IgnoreAutoIncludes().AsNoTracking(), spec, true)
            .AnyAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<BookCategoryCount>> CountByCategoryAsync(
        CancellationToken cancellationToken = default
    )
    {
        return await context
            .Books.AsNoTracking()
            .GroupBy(book => book.Category == null ? "Other" : book.Category.Name ?? "Other")
            .OrderBy(group => group.Key)
            .Select(group => new BookCategoryCount(group.Key, group.LongCount()))
            .ToListAsync(cancellationToken);
    }
}
