using BookWorm.Basket.Domain.AggregatesModel.BasketAggregate;
using BookWorm.Basket.Domain.Exceptions;
using BookWorm.Basket.Domain.ValueObjects;

namespace BookWorm.Basket.UnitTests.Domain;

public sealed class BasketItemTests
{
    [Test]
    public void GivenIdAndQuantity_WhenCreatingBasketItem_ThenPropertiesShouldBeSet()
    {
        // Arrange
        var id = BookId.From(Guid.CreateVersion7());
        const int quantity = 5;

        // Act
        var basketItem = new BasketItem(id, quantity);

        // Assert
        basketItem.Id.ShouldBe(id);
        basketItem.Quantity.ShouldBe(quantity);
    }

    [Test]
    public void GivenDefaultConstructor_WhenCreatingBasketItem_ThenPropertiesShouldBeDefault()
    {
        // Act
        var basketItem = new BasketItem();

        // Assert
        basketItem.Id.IsInitialized().ShouldBeFalse();
        basketItem.Quantity.ShouldBe(0);
    }

    [Test]
    [Arguments(0)]
    [Arguments(-5)]
    public void GivenInvalidQuantity_WhenCreatingBasketItem_ThenShouldThrowBasketDomainException(
        int invalidQuantity
    )
    {
        // Arrange
        var id = BookId.From(Guid.CreateVersion7());

        // Act & Assert
        Should
            .Throw<BasketDomainException>(() => new BasketItem(id, invalidQuantity))
            .Message.ShouldBe("Quantity must be greater than zero.");
    }
}
