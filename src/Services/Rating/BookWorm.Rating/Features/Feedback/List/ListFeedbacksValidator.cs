namespace BookWorm.Rating.Features.Feedback.List;

internal sealed class ListFeedbacksValidator : AbstractValidator<ListFeedbacksQuery>
{
    public ListFeedbacksValidator()
    {
        RuleFor(x => x.BookId).NotEmpty();

        RuleFor(x => x.PageIndex).GreaterThan(0);

        RuleFor(x => x.PageSize).GreaterThan(0).LessThanOrEqualTo(Pagination.DefaultQueryLimit);
    }
}
