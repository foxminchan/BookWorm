using System.Text.Json;
using System.Text.Json.Serialization;
using BookWorm.Rating.Features.List;

namespace BookWorm.Rating.Tools;

public sealed class ReviewTool
{
    private readonly Func<Guid, Task<string>> _getCustomerReviews;

    public ReviewTool(IServiceScopeFactory scopeFactory)
    {
        _getCustomerReviews = async bookId =>
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();

            return await GetCustomerReviewsAsync(sender, bookId);
        };
    }

    internal ReviewTool(ISender sender)
    {
        _getCustomerReviews = bookId => GetCustomerReviewsAsync(sender, bookId);
    }

    [Description(
        "Fetches all reviews and ratings for a book, returning review IDs, ratings, and comments in JSON"
    )]
    public Task<string> GetCustomerReviews(
        [Description("The ID of the book to get the review for")] Guid bookId
    )
    {
        return _getCustomerReviews(bookId);
    }

    private static async Task<string> GetCustomerReviewsAsync(ISender sender, Guid bookId)
    {
        var reviews = await sender.Send(
            new ListFeedbacksQuery(bookId, 1, Pagination.DefaultQueryLimit)
        );

        if (reviews.Count == 0)
        {
            return "No reviews found for this book";
        }

        IReadOnlyList<ReviewToolItem> sanitizedReviews =
        [
            .. reviews.Select(r => new ReviewToolItem(r.Id, r.Comment, r.Rating, r.BookId)),
        ];

        return JsonSerializer.Serialize(
            sanitizedReviews,
            FeedbackSerializationContext.Default.IReadOnlyListReviewToolItem
        );
    }

    public IEnumerable<AITool> AsAITools()
    {
        yield return AIFunctionFactory.Create(GetCustomerReviews);
    }
}

internal sealed record ReviewToolItem(Guid Id, string? Comment, int Rating, Guid BookId);

[JsonSerializable(typeof(ReviewToolItem))]
[JsonSerializable(typeof(IReadOnlyList<ReviewToolItem>))]
[JsonSourceGenerationOptions(
    PropertyNameCaseInsensitive = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase
)]
internal sealed partial class FeedbackSerializationContext : JsonSerializerContext;
