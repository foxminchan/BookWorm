namespace BookWorm.Rating.Infrastructure.Summarizer;

internal interface ISummarizer
{
    /// <summary>
    ///     Generates a consolidated summary of customer reviews for the specified book.
    /// </summary>
    /// <param name="bookId">The book identifier whose reviews should be summarized.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The generated <see cref="SummarizeResult" />.</returns>
    Task<SummarizeResult> SummarizeAsync(
        Guid bookId,
        CancellationToken cancellationToken = default
    );
}
