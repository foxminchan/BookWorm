namespace BookWorm.Rating.Features.Moderation.List;

internal sealed class ListModerationQueueValidator : AbstractValidator<ListModerationQueueQuery>
{
    public ListModerationQueueValidator()
    {
        RuleFor(x => x.Status).IsInEnum();

        RuleFor(x => x.PageIndex).GreaterThan(0);

        RuleFor(x => x.PageSize).GreaterThan(0).LessThanOrEqualTo(Pagination.DefaultQueryLimit);
    }
}
