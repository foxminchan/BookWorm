using BookWorm.Rating.Domain.AggregatesModel.FeedbackAggregate.Specifications;
using BookWorm.SharedKernel.Results;

namespace BookWorm.Rating.Features.Moderation.List;

internal sealed record ListModerationQueueQuery(
    [property: Description("Moderation status to filter by")]
    [property: DefaultValue(ModerationStatus.Flagged)]
        ModerationStatus Status = ModerationStatus.Flagged,
    [property: Description("Page number to retrieve")]
    [property: DefaultValue(Pagination.DefaultPageIndex)]
        int PageIndex = Pagination.DefaultPageIndex,
    [property: Description("Number of items to return in a single page of results")]
    [property: DefaultValue(Pagination.DefaultPageSize)]
        int PageSize = Pagination.DefaultPageSize
) : IQuery<PagedResult<FeedbackDto>>;

internal sealed class ListModerationQueueHandler(IFeedbackRepository repository)
    : IQueryHandler<ListModerationQueueQuery, PagedResult<FeedbackDto>>
{
    public async ValueTask<PagedResult<FeedbackDto>> Handle(
        ListModerationQueueQuery request,
        CancellationToken cancellationToken
    )
    {
        var filterSpec = new FeedbackFilterSpec(
            request.Status,
            request.PageIndex,
            request.PageSize
        );
        var feedbacks = await repository.ListSummariesAsync(filterSpec, cancellationToken);

        var countSpec = new FeedbackFilterSpec(request.Status);
        var totalItems = await repository.CountAsync(countSpec, cancellationToken);

        return [with(feedbacks.ToFeedbackDtos(), request.PageIndex, request.PageSize, totalItems)];
    }
}
