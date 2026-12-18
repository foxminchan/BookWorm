namespace BookWorm.Rating.Infrastructure.Summarizer;

internal interface ISummarizer
{
    Task<SummarizeResult> SummarizeAsync(
        Guid bookId,
        CancellationToken cancellationToken = default
    );
}
