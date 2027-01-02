using BookWorm.Chassis.Data.Repository;

namespace BookWorm.Rating.Domain.AggregatesModel.VerifiedPurchaseAggregate;

public interface IVerifiedPurchaseRepository : IRepository<VerifiedPurchase>
{
    /// <summary>
    ///     Checks whether a buyer has a recorded completed purchase for the specified book.
    /// </summary>
    /// <param name="bookId">The book identifier partition key.</param>
    /// <param name="userId">The buyer's user identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns><see langword="true" /> if a verified purchase record exists; otherwise, <see langword="false" />.</returns>
    Task<bool> ExistsAsync(
        BookId bookId,
        UserId userId,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Adds a verified purchase record to the repository.
    /// </summary>
    /// <param name="purchase">The verified purchase record to add.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The added <see cref="VerifiedPurchase" />.</returns>
    Task<VerifiedPurchase> AddAsync(
        VerifiedPurchase purchase,
        CancellationToken cancellationToken = default
    );
}
