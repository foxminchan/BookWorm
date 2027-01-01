using BookWorm.Basket.Domain;

namespace BookWorm.Basket.UnitTests.Domain;

public sealed class BasketItemTests
{
    [Test]
    public void GivenIdAndQuantity_WhenCreatingBasketItem_ThenPropertiesShouldBeSet()
    {
        // Arrange
        const string id = "book-123";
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
        basketItem.Id.ShouldBeNull();
        basketItem.Quantity.ShouldBe(0);
    }

    [Test]
    [Arguments(0)]
    [Arguments(-5)]
    public void GivenInvalidQuantity_WhenCreatingBasketItem_ThenShouldThrowBasketDomainException(
        int invalidQuantity
    )
    {
        // Act & Assert
        Should
            .Throw<BasketDomainException>(() => new BasketItem("book-1", invalidQuantity))
            .Message.ShouldBe("Quantity must be greater than zero.");
    }
}
