using System.Text.Json;
using System.Text.Json.Serialization;
using BookWorm.Rating.Features.Feedback.List;

namespace BookWorm.Rating.Tools;

internal sealed class ReviewTool
{
    private readonly Func<Guid, CancellationToken, Task<string>> _getCustomerReviews;

    public ReviewTool(IServiceScopeFactory scopeFactory)
    {
        _getCustomerReviews = async (bookId, cancellationToken) =>
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();

            return await GetCustomerReviewsAsync(sender, bookId, cancellationToken);
        };
    }

    internal ReviewTool(ISender sender)
    {
        _getCustomerReviews = (bookId, cancellationToken) =>
            GetCustomerReviewsAsync(sender, bookId, cancellationToken);
    }

    [Description(
        "Fetches all reviews and ratings for a book, returning review IDs, ratings, and comments in JSON"
    )]
    public Task<string> GetCustomerReviews(
        [Description("The ID of the book to get the review for")] Guid bookId,
        CancellationToken cancellationToken = default
    )
    {
        return _getCustomerReviews(bookId, cancellationToken);
    }

    private static async Task<string> GetCustomerReviewsAsync(
        ISender sender,
        Guid bookId,
        CancellationToken cancellationToken
    )
    {
        var reviews = await sender.Send(
            new ListFeedbacksQuery(bookId, 1, Pagination.DefaultQueryLimit),
            cancellationToken
        );

        if (reviews.Count == 0)
        {
            return "No reviews found for this book";
        }

        IReadOnlyList<AnonymizedReview> anonymized =
        [
            .. reviews.Select(static r => new AnonymizedReview(
                r.Id,
                r.Comment,
                r.Rating,
                r.BookId,
                r.IsVerifiedPurchase
            )),
        ];

        return JsonSerializer.Serialize(
            anonymized,
            FeedbackSerializationContext.Default.IReadOnlyListAnonymizedReview
        );
    }

    public IEnumerable<AITool> AsAITools()
    {
        yield return AIFunctionFactory.Create(GetCustomerReviews);
    }
}

internal sealed record AnonymizedReview(
    Guid Id,
    string? Comment,
    int Rating,
    Guid BookId,
    bool IsVerifiedPurchase
);

[JsonSerializable(typeof(AnonymizedReview))]
[JsonSerializable(typeof(IReadOnlyList<AnonymizedReview>))]
[JsonSourceGenerationOptions(
    PropertyNameCaseInsensitive = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase
)]
internal sealed partial class FeedbackSerializationContext : JsonSerializerContext;
