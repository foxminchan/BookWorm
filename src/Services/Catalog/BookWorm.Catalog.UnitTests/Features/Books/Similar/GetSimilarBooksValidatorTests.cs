using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate;
using BookWorm.Catalog.Features.Books.Similar;
using FluentValidation.TestHelper;

namespace BookWorm.Catalog.UnitTests.Features.Books.Similar;

public sealed class GetSimilarBooksValidatorTests
{
    private readonly GetSimilarBooksValidator _validator = new();
    private readonly BookId _bookId = BookId.From(Guid.CreateVersion7());

    [Test]
    [Arguments(1)]
    [Arguments(4)]
    [Arguments(20)]
    public void GivenValidLimit_WhenValidating_ThenShouldNotHaveError(int limit)
    {
        var result = _validator.TestValidate(new GetSimilarBooksQuery(_bookId, limit));
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Test]
    [Arguments(0)]
    [Arguments(-1)]
    [Arguments(21)]
    public void GivenInvalidLimit_WhenValidating_ThenShouldHaveValidationError(int limit)
    {
        var result = _validator.TestValidate(new GetSimilarBooksQuery(_bookId, limit));
        result.ShouldHaveValidationErrorFor(x => x.Limit);
    }
}
