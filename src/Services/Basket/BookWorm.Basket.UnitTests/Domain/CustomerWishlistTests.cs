using BookWorm.Basket.Domain.AggregatesModel.WishlistAggregate;
using BookWorm.Basket.Domain.Exceptions;
using BookWorm.Basket.Domain.ValueObjects;
using BookWorm.Chassis.Exceptions;

namespace BookWorm.Basket.UnitTests.Domain;

public sealed class CustomerWishlistTests
{
    private static readonly DateTime _now = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Test]
    public void GivenValidCustomerId_WhenCreatingWishlist_ThenShouldBeEmpty()
    {
        // Arrange
        var customerId = Guid.CreateVersion7().ToString();

        // Act
        var wishlist = new CustomerWishlist(customerId);

        // Assert
        ((string)wishlist.Id).ShouldBe(customerId);
        wishlist.Items.ShouldBeEmpty();
    }

    [Test]
    public void GivenNullCustomerId_WhenCreatingWishlist_ThenShouldThrowDomainException()
    {
        // Act & Assert
        Should.Throw<BasketDomainException>(() => new CustomerWishlist(null!));
    }

    [Test]
    public void GivenNewBook_WhenAddingItem_ThenShouldAddAndReturnTrue()
    {
        // Arrange
        var wishlist = new CustomerWishlist(Guid.CreateVersion7().ToString());
        var bookId = BookId.From(Guid.CreateVersion7());

        // Act
        var added = wishlist.AddItem(bookId, _now);

        // Assert
        added.ShouldBeTrue();
        wishlist.Items.Count.ShouldBe(1);
        var item = wishlist.Items.First();
        item.Id.ShouldBe(bookId);
        item.AddedAt.ShouldBe(_now);
    }

    [Test]
    public void GivenSavedBook_WhenAddingSameBookAgain_ThenShouldNotDuplicate()
    {
        // Arrange
        var wishlist = new CustomerWishlist(Guid.CreateVersion7().ToString());
        var bookId = BookId.From(Guid.CreateVersion7());
        wishlist.AddItem(bookId, _now);

        // Act
        var added = wishlist.AddItem(bookId, _now.AddDays(1));

        // Assert
        added.ShouldBeFalse();
        wishlist.Items.Count.ShouldBe(1);
        wishlist.Items.First().AddedAt.ShouldBe(_now);
    }

    [Test]
    public void GivenEmptyBookId_WhenAddingItem_ThenShouldThrowDomainException()
    {
        // Arrange
        var wishlist = new CustomerWishlist(Guid.CreateVersion7().ToString());

        // Act & Assert
        Should.Throw<BasketDomainException>(() => wishlist.AddItem(BookId.From(Guid.Empty), _now));
    }

    [Test]
    public void GivenFullWishlist_WhenAddingItem_ThenShouldThrowDomainException()
    {
        // Arrange
        var items = Enumerable
            .Range(0, CustomerWishlist.MaxItems)
            .Select(_ => new WishlistItem(BookId.From(Guid.CreateVersion7()), _now))
            .ToList();
        var wishlist = CustomerWishlist.Rehydrate(Guid.CreateVersion7().ToString(), items);

        // Act & Assert
        var exception = Should.Throw<BasketDomainException>(() =>
            wishlist.AddItem(BookId.From(Guid.CreateVersion7()), _now)
        );
        exception.ShouldBeAssignableTo<DomainException>();
        wishlist.Items.Count.ShouldBe(CustomerWishlist.MaxItems);
    }

    [Test]
    public void GivenSavedBook_WhenRemovingItem_ThenShouldRemoveAndReturnTrue()
    {
        // Arrange
        var bookId = BookId.From(Guid.CreateVersion7());
        var wishlist = CustomerWishlist.Rehydrate(
            Guid.CreateVersion7().ToString(),
            [new(bookId, _now)]
        );

        // Act
        var removed = wishlist.RemoveItem(bookId);

        // Assert
        removed.ShouldBeTrue();
        wishlist.Items.ShouldBeEmpty();
        wishlist.Contains(bookId).ShouldBeFalse();
    }

    [Test]
    public void GivenUnknownBook_WhenRemovingItem_ThenShouldReturnFalse()
    {
        // Arrange
        var wishlist = CustomerWishlist.Rehydrate(
            Guid.CreateVersion7().ToString(),
            [new(BookId.From(Guid.CreateVersion7()), _now)]
        );

        // Act
        var removed = wishlist.RemoveItem(BookId.From(Guid.CreateVersion7()));

        // Assert
        removed.ShouldBeFalse();
        wishlist.Items.Count.ShouldBe(1);
    }

    [Test]
    public void GivenContactDetails_WhenUpdatingContact_ThenShouldUpdateNonEmptyValues()
    {
        // Arrange
        var wishlist = new CustomerWishlist(Guid.CreateVersion7().ToString());

        // Act
        wishlist.UpdateContact("Jane Doe", "jane@example.com");
        wishlist.UpdateContact(" ", null);

        // Assert
        wishlist.FullName.ShouldBe("Jane Doe");
        wishlist.Email.ShouldBe("jane@example.com");
    }
}
