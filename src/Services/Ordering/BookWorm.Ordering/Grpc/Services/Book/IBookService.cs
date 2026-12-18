using BookWorm.Catalog.Grpc.Services;

namespace BookWorm.Ordering.Grpc.Services.Book;

internal interface IBookService
{
    Task<GetDashboardResponse> GetDashboardAsync(CancellationToken cancellationToken = default);

    Task<GetBookResponse?> GetBookByIdAsync(
        [StringSyntax(StringSyntaxAttribute.GuidFormat)] string id,
        CancellationToken cancellationToken = default
    );

    Task<GetBooksResponse?> GetBooksByIdsAsync(
        IEnumerable<string> ids,
        CancellationToken cancellationToken = default
    );
}
