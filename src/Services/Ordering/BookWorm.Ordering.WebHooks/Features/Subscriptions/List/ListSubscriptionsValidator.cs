namespace BookWorm.Ordering.WebHooks.Features.Subscriptions.List;

internal sealed class ListSubscriptionsValidator : AbstractValidator<ListSubscriptionsQuery>
{
    public ListSubscriptionsValidator()
    {
        RuleFor(x => x.PageIndex).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, Pagination.DefaultQueryLimit);
    }
}
