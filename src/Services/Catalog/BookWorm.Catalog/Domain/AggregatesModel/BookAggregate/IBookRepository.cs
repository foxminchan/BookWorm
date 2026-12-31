using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Data.Specification;

namespace BookWorm.Catalog.Domain.AggregatesModel.BookAggregate;

public interface IBookRepository : IRepository<Book>
{
    /// <summary>
    ///     Counts books grouped by category.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A read-only list of per-category book counts.</returns>
    Task<IReadOnlyList<BookCategoryCount>> CountByCategoryAsync(
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Adds a new book to the repository.
    /// </summary>
    /// <param name="book">The book entity to add.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The added <see cref="Book" />.</returns>
    Task<Book> AddAsync(Book book, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Retrieves a book by its unique identifier.
    /// </summary>
    /// <param name="id">The book identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The <see cref="Book" /> if found; otherwise, <see langword="null" />.</returns>
    Task<Book?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Retrieves a tracked book for update by its unique identifier.
    /// </summary>
    /// <param name="id">The book identifier.</param>
    /// <param name="includeAuthors">When <see langword="true" />, includes associated author join records.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The tracked <see cref="Book" /> if found; otherwise, <see langword="null" />.</returns>
    Task<Book?> GetByIdForUpdateAsync(
        Guid id,
        bool includeAuthors = false,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Retrieves tracked books for update by their unique identifiers in a single query.
    /// </summary>
    /// <param name="ids">The book identifiers.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A read-only dictionary mapping each found book identifier to its tracked <see cref="Book" />.</returns>
    Task<IReadOnlyDictionary<Guid, Book>> GetByIdsForUpdateAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Retrieves a projected summary for the specified book identifier.
    /// </summary>
    /// <param name="id">The book identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The <see cref="BookSummary" /> if found; otherwise, <see langword="null" />.</returns>
    Task<BookSummary?> GetSummaryByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Lists projected book summaries matching the specified specification.
    /// </summary>
    /// <param name="spec">The query specification.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A read-only list of matching book summaries.</returns>
    Task<IReadOnlyList<BookSummary>> ListSummariesAsync(
        ISpecification<Book> spec,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Lists books matching the specified specification.
    /// </summary>
    /// <param name="spec">The query specification.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A read-only list of matching books.</returns>
    Task<IReadOnlyList<Book>> ListAsync(
        ISpecification<Book> spec,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Counts books matching the specified specification.
    /// </summary>
    /// <param name="spec">The query specification.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The total number of matching books.</returns>
    Task<long> CountAsync(ISpecification<Book> spec, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Streams projected book export rows matching the specified specification.
    /// </summary>
    /// <param name="spec">The query specification.</param>
    /// <param name="maxRows">The maximum number of rows to stream.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>An asynchronous sequence of matching <see cref="BookExportRow" /> records.</returns>
    IAsyncEnumerable<BookExportRow> StreamExportAsync(
        ISpecification<Book> spec,
        int maxRows = CsvResults.DefaultMaxExportRows,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Determines whether any book matches the specified specification.
    /// </summary>
    /// <param name="spec">The query specification.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns><see langword="true" /> if at least one match exists; otherwise, <see langword="false" />.</returns>
    Task<bool> AnyAsync(ISpecification<Book> spec, CancellationToken cancellationToken = default);
}
