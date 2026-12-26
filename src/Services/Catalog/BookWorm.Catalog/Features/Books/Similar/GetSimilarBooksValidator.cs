namespace BookWorm.Catalog.Features.Books.Similar;

internal sealed class GetSimilarBooksValidator : AbstractValidator<GetSimilarBooksQuery>
{
    public GetSimilarBooksValidator()
    {
        RuleFor(x => x.Limit).GreaterThan(0).LessThanOrEqualTo(GetSimilarBooksQuery.MaxLimit);
    }
}
