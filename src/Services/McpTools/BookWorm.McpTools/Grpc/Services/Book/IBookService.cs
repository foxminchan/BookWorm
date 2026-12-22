namespace BookWorm.McpTools.Grpc.Services.Book;

public interface IBookService
{
    /// <summary>
    ///     Lists catalog books optionally filtered by a search description.
    /// </summary>
    /// <param name="search">An optional search query describing the books to match.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A read-only list of matching books.</returns>
    Task<IReadOnlyList<Models.Book>> ListBooksAsync(
        string? search = null,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Retrieves a single catalog book by its unique identifier.
    /// </summary>
    /// <param name="id">The book identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The <see cref="Models.Book" /> if found; otherwise, <see langword="null" />.</returns>
    Task<Models.Book?> GetBookByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Lists all book categories from the Catalog service.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A read-only list of categories.</returns>
    Task<IReadOnlyList<Category>> ListCategoriesAsync(
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Lists all book authors from the Catalog service.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A read-only list of authors.</returns>
    Task<IReadOnlyList<Author>> ListAuthorsAsync(CancellationToken cancellationToken = default);
}
