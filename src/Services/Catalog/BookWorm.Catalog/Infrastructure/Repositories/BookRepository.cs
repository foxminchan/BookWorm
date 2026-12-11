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
        var bookId = BookId.From(id);
        return await context
            .Books.IgnoreAutoIncludes()
            .AsNoTracking()
            .Include(b => b.Category)
            .Include(b => b.Publisher)
            .Include(b => b.BookAuthors)
                .ThenInclude(ba => ba.Author)
            .AsSplitQuery()
            .FirstOrDefaultAsync(b => b.Id == bookId, cancellationToken);
    }

    public async Task<Book?> GetByIdForUpdateAsync(
        Guid id,
        bool includeAuthors = false,
        CancellationToken cancellationToken = default
    )
    {
        var bookId = BookId.From(id);
        var query = context.Books.IgnoreAutoIncludes().AsTracking();

        if (includeAuthors)
        {
            query = query.Include(b => b.BookAuthors);
        }

        return await query.FirstOrDefaultAsync(b => b.Id == bookId, cancellationToken);
    }

    public async Task<BookSummary?> GetSummaryByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default
    )
    {
        var bookId = BookId.From(id);
        return await context
            .Books.IgnoreAutoIncludes()
            .AsNoTracking()
            .Where(book => book.Id == bookId)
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
