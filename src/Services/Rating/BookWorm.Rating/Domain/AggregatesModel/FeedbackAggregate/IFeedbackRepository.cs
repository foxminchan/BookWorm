using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Data.Specification;

namespace BookWorm.Rating.Domain.AggregatesModel.FeedbackAggregate;

public readonly record struct FeedbackRatingStats(long Count, double AverageRating);

public interface IFeedbackRepository : IRepository<Feedback>
{
    /// <summary>
    ///     Adds a new feedback entry to the repository.
    /// </summary>
    /// <param name="feedback">The feedback entity to add.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The added <see cref="Feedback" />.</returns>
    Task<Feedback> AddAsync(Feedback feedback, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Retrieves a feedback entry by its unique identifier.
    /// </summary>
    /// <param name="id">The feedback identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The <see cref="Feedback" /> if found; otherwise, <see langword="null" />.</returns>
    Task<Feedback?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Retrieves a feedback entry by its unique identifier within a book partition.
    /// </summary>
    /// <param name="id">The feedback identifier.</param>
    /// <param name="bookId">The book identifier partition key.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The <see cref="Feedback" /> if found; otherwise, <see langword="null" />.</returns>
    Task<Feedback?> GetByIdAsync(
        Guid id,
        Guid bookId,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Lists projected feedback summaries matching the specified specification.
    /// </summary>
    /// <param name="spec">The query specification.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A read-only list of matching feedback summaries.</returns>
    Task<IReadOnlyList<FeedbackSummary>> ListSummariesAsync(
        ISpecification<Feedback> spec,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Counts feedback entries matching the specified specification.
    /// </summary>
    /// <param name="spec">The query specification.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The total number of matching feedback entries.</returns>
    Task<long> CountAsync(
        ISpecification<Feedback> spec,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Computes the total count and average rating for feedback entries matching the specified specification.
    /// </summary>
    /// <param name="spec">The query specification.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The total count and average rating of matching feedback entries.</returns>
    Task<FeedbackRatingStats> GetRatingStatsAsync(
        ISpecification<Feedback> spec,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    ///     Marks the specified feedback entry for deletion.
    /// </summary>
    /// <param name="feedback">The feedback entity to delete.</param>
    void Delete(Feedback feedback);
}
