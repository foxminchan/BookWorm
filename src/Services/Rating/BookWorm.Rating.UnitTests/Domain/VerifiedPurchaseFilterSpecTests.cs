using BookWorm.Rating.Domain.AggregatesModel.VerifiedPurchaseAggregate.Specifications;
using BookWorm.Rating.Domain.ValueObjects;

namespace BookWorm.Rating.UnitTests.Domain;

public sealed class VerifiedPurchaseFilterSpecTests
{
    [Test]
    public void GivenUserIdAndBookId_WhenCreatingFilterSpec_ThenShouldSetAsNoTrackingAndFilterByCompositeId()
    {
        // Arrange
        var userId = UserId.From(Guid.CreateVersion7());
        var bookId = BookId.From(Guid.CreateVersion7());

        // Act
        var spec = new VerifiedPurchaseFilterSpec(userId, bookId);

        // Assert
        spec.AsNoTracking.ShouldBeTrue();
        spec.WhereExpressions.ShouldNotBeEmpty();
    }
}
