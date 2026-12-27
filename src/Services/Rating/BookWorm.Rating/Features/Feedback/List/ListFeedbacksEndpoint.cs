using BookWorm.SharedKernel.Results;

namespace BookWorm.Rating.Features.Feedback.List;

internal sealed class ListFeedbacksEndpoint
    : IEndpoint<Ok<PagedResult<FeedbackDto>>, ListFeedbacksQuery, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
                FeedbackConstants.Route,
                async (
                    [AsParameters] ListFeedbacksQuery query,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(query, sender, cancellationToken)
            )
            .ProducesGet<PagedResult<FeedbackDto>>(true)
            .WithPaginationHeaders()
            .WithTags(FeedbackConstants.Tag)
            .WithName(nameof(ListFeedbacksEndpoint))
            .WithSummary("List Feedbacks")
            .WithDescription("List feedbacks for a book with pagination and filtering")
            .MapToApiVersion(ApiVersions.V1)
            .RequirePerUserRateLimit();
    }

    public async Task<Ok<PagedResult<FeedbackDto>>> HandleAsync(
        ListFeedbacksQuery query,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        var result = await sender.Send(query, cancellationToken);

        return TypedResults.Ok(result);
    }
}
