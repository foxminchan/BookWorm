using BookWorm.Basket.Domain.AggregatesModel.BasketAggregate;
using BookWorm.Basket.Domain.Exceptions;
using BookWorm.Basket.Domain.ValueObjects;

namespace BookWorm.Basket.UnitTests.Domain;

public sealed class CustomerBasketTests
{
    private static readonly BookId _book1 = BookId.From(Guid.CreateVersion7());
    private static readonly BookId _book2 = BookId.From(Guid.CreateVersion7());
    private static readonly BookId _book3 = BookId.From(Guid.CreateVersion7());
    private static readonly BookId _book4 = BookId.From(Guid.CreateVersion7());

    [Test]
    public void GivenIdAndItems_WhenCreatingCustomerBasket_ThenPropertiesShouldBeSet()
    {
        // Arrange
        const string id = "B";
        List<BasketItem> items = [new(_book1, 2), new(_book2, 1)];

        // Act
        var basket = new CustomerBasket(id, items);

        // Assert
        basket.Id.ShouldBe(CustomerId.From(id));
        basket.Items.Count.ShouldBe(2);
        basket.Items.ShouldContain(i => i.Id == _book1 && i.Quantity == 2);
        basket.Items.ShouldContain(i => i.Id == _book2 && i.Quantity == 1);
    }

    [Test]
    public void GivenDefaultConstructor_WhenCreatingCustomerBasket_ThenShouldHaveEmptyItems()
    {
        // Act
        var basket = new CustomerBasket();

        // Assert
        basket.Id.IsInitialized().ShouldBeFalse();
        basket.Items.ShouldBeEmpty();
    }

    [Test]
    public void GivenNewItems_WhenUpdatingBasket_ThenItemsShouldBeReplaced()
    {
        // Arrange
        var basket = new CustomerBasket(Guid.CreateVersion7().ToString(), [new(_book1, 2)]);

        List<BasketItem> newItems = [new(_book3, 1), new(_book4, 3)];

        // Act
        basket.Update(newItems);

        // Assert
        basket.Items.Count.ShouldBe(2);
        basket.Items.ShouldContain(i => i.Id == _book3 && i.Quantity == 1);
        basket.Items.ShouldContain(i => i.Id == _book4 && i.Quantity == 3);
        basket.Items.ShouldNotContain(i => i.Id == _book1);
    }

    [Test]
    public void GivenEmptyList_WhenUpdatingBasket_ThenItemsShouldBeEmpty()
    {
        // Arrange
        var basket = new CustomerBasket(
            Guid.CreateVersion7().ToString(),
            [new(_book1, 2), new(_book2, 1)]
        );

        // Act
        basket.Update([]);

        // Assert
        basket.Items.ShouldBeEmpty();
    }

    [Test]
    public void GivenItems_WhenUpdatingBasket_ThenShouldReturnSameInstance()
    {
        // Arrange
        var basket = new CustomerBasket(Guid.CreateVersion7().ToString(), [new(_book1, 2)]);

        List<BasketItem> newItems = [new(_book3, 1)];

        // Act
        var result = basket.Update(newItems);

        // Assert
        result.ShouldBeSameAs(basket); // Verifies it's the same object instance
    }

    [Test]
    public void GivenNullId_WhenCreatingCustomerBasket_ThenShouldThrowException()
    {
        // Arrange
        const string? id = null;
        List<BasketItem> items = [new(_book1, 2), new(_book2, 1)];

        // Act & Assert
        Should
            .Throw<BasketDomainException>(() => new CustomerBasket(id!, items))
            .Message.ShouldBe("Customer ID cannot be null.");
    }

    [Test]
    public void GivenEmptyItems_WhenCreatingCustomerBasket_ThenShouldThrowException()
    {
        // Arrange
        const string id = "customer-123";

        // Act & Assert
        Should
            .Throw<BasketDomainException>(() => new CustomerBasket(id, []))
            .Message.ShouldBe("Basket must contain at least one item.");
    }

    [Test]
    public void GivenIdAndItems_WhenRehydratingCustomerBasket_ThenPropertiesShouldBeSet()
    {
        // Arrange
        var id = Guid.CreateVersion7().ToString();
        List<BasketItem> items = [new(_book1, 2), new(_book2, 1)];

        // Act
        var basket = CustomerBasket.Rehydrate(id, items);

        // Assert
        basket.Id.ShouldBe(CustomerId.From(id));
        basket.Items.Count.ShouldBe(2);
        basket.Items.ShouldContain(i => i.Id == _book1 && i.Quantity == 2);
        basket.Items.ShouldContain(i => i.Id == _book2 && i.Quantity == 1);
    }

    [Test]
    public void GivenEmptyItems_WhenRehydratingCustomerBasket_ThenShouldCreateEmptyBasketWithoutThrowing()
    {
        // Arrange
        var id = Guid.CreateVersion7().ToString();

        // Act
        var basket = CustomerBasket.Rehydrate(id, []);

        // Assert
        basket.Id.ShouldBe(CustomerId.From(id));
        basket.Items.ShouldBeEmpty();
    }

    [Test]
    public void GivenCustomerDetails_WhenUpdatingBasket_ThenShouldUpdateFullNameAndEmailAndResetRemindedAt()
    {
        // Arrange
        var id = Guid.CreateVersion7().ToString();
        var basket = CustomerBasket.Rehydrate(
            id,
            [new(_book1, 1)],
            "Old Name",
            "old@example.com",
            DateTime.UtcNow.AddDays(-2),
            DateTime.UtcNow.AddDays(-1)
        );

        // Act
        basket.Update([new(_book2, 2)], "Jane Doe", "jane@example.com");

        // Assert
        basket.FullName.ShouldBe("Jane Doe");
        basket.Email.ShouldBe("jane@example.com");
        basket.RemindedAtUtc.ShouldBeNull();
        basket.LastActivityAtUtc.ShouldNotBeNull();
    }

    [Test]
    public void GivenTimestamp_WhenMarkingReminderSent_ThenShouldSetRemindedAtUtc()
    {
        // Arrange
        var basket = new CustomerBasket(Guid.CreateVersion7().ToString(), [new(_book1, 1)]);
        var remindedAt = DateTime.UtcNow;

        // Act
        basket.MarkReminderSent(remindedAt);

        // Assert
        basket.RemindedAtUtc.ShouldBe(remindedAt);
    }
}
