using BookWorm.SharedKernel.Results;

namespace BookWorm.Rating.Features.Moderation.List;

internal sealed class ListModerationQueueEndpoint
    : IEndpoint<Ok<PagedResult<FeedbackDto>>, ListModerationQueueQuery, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
                FeedbackConstants.ModerationRoute,
                async (
                    [AsParameters] ListModerationQueueQuery query,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(query, sender, cancellationToken)
            )
            .ProducesGet<PagedResult<FeedbackDto>>(true)
            .WithPaginationHeaders()
            .WithTags(FeedbackConstants.Tag)
            .WithName(nameof(ListModerationQueueEndpoint))
            .WithSummary("List Moderation Queue")
            .WithDescription("List customer reviews awaiting moderation across all books")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.Admin)
            .RequirePerUserRateLimit();
    }

    public async Task<Ok<PagedResult<FeedbackDto>>> HandleAsync(
        ListModerationQueueQuery query,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        var result = await sender.Send(query, cancellationToken);

        return TypedResults.Ok(result);
    }
}
