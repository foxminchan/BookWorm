using BookWorm.Rating.Domain.AggregatesModel.FeedbackAggregate.Specifications;
using BookWorm.Rating.Infrastructure.Summarizer.Workflows;

namespace BookWorm.Rating.Infrastructure.Summarizer;

internal sealed class RatingSummarizer(
    IFeedbackRepository feedbackRepository,
    IRatingSummarizerWorkflowFactory workflowFactory
) : ISummarizer
{
    public async Task<SummarizeResult> SummarizeAsync(
        Guid bookId,
        CancellationToken cancellationToken = default
    )
    {
        var stats = await feedbackRepository.GetRatingStatsAsync(
            new FeedbackFilterSpec(bookId, ModerationStatus.Approved),
            cancellationToken
        );

        if (stats.Count == 0)
        {
            return new("No feedback found for this book.");
        }

        var feedback = await feedbackRepository.ListSummariesAsync(
            new FeedbackFilterSpec(
                bookId,
                nameof(Feedback.CreatedAt),
                true,
                Pagination.DefaultPageIndex,
                Pagination.DefaultQueryLimit,
                ModerationStatus.Approved
            ),
            cancellationToken
        );

        var totalReviewCount = (int)Math.Min(stats.Count, int.MaxValue);
        var reviews = feedback
            .Select(review => new FeedbackReview(
                review.Id,
                review.Comment,
                review.Rating,
                review.BookId
            ))
            .ToArray();

        if (reviews.Length == 0)
        {
            return new("No feedback found for this book.");
        }

        var workflow = workflowFactory.Create(reviews.Length);

        await using var run = await InProcessExecution.RunAsync(
            workflow,
            new RatingWorkflowInput(reviews, stats.AverageRating, totalReviewCount),
            cancellationToken: cancellationToken
        );

        var result = run
            .OutgoingEvents.OfType<WorkflowOutputEvent>()
            .Select(output => output.Data)
            .OfType<SummarizeResult>()
            .SingleOrDefault();

        if (result is not null)
        {
            return result;
        }

        cancellationToken.ThrowIfCancellationRequested();

        var workflowError = run.OutgoingEvents.OfType<WorkflowErrorEvent>().FirstOrDefault();
        throw new InvalidOperationException(
            $"The rating summarization workflow completed without producing a result. "
                + $"Workflow events: {string.Join(", ", run.OutgoingEvents.Select(evt => evt.GetType().Name))}.",
            workflowError?.Exception
        );
    }
}
