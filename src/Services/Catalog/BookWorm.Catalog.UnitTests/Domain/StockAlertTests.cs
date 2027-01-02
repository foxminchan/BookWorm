using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.StockAlertAggregate;
using BookWorm.Catalog.Domain.Exceptions;

namespace BookWorm.Catalog.UnitTests.Domain;

public sealed class StockAlertTests
{
    private static readonly BookId _bookId = BookId.From(Guid.CreateVersion7());
    private static readonly DateTime _now = new(2026, 12, 27, 10, 0, 0, DateTimeKind.Utc);

    [Test]
    public void GivenValidInputs_WhenCreatingStockAlert_ThenShouldBePending()
    {
        var alert = new StockAlert(_bookId, "user-1", "Alice Smith", "alice@example.com", _now);

        alert.BookId.ShouldBe(_bookId);
        alert.UserId.ShouldBe("user-1");
        alert.FullName.ShouldBe("Alice Smith");
        alert.Email.ShouldBe("alice@example.com");
        alert.CreatedAt.ShouldBe(_now);
        alert.NotifiedAt.ShouldBeNull();
        alert.IsPending.ShouldBeTrue();
    }

    [Test]
    [Arguments("")]
    [Arguments("   ")]
    public void GivenEmptyUserId_WhenCreatingStockAlert_ThenShouldThrow(string userId)
    {
        Should.Throw<CatalogDomainException>(() =>
            new StockAlert(_bookId, userId, "Alice Smith", "alice@example.com", _now)
        );
    }

    [Test]
    [Arguments("")]
    [Arguments("   ")]
    public void GivenEmptyEmail_WhenCreatingStockAlert_ThenShouldThrow(string email)
    {
        Should.Throw<CatalogDomainException>(() =>
            new StockAlert(_bookId, "user-1", "Alice Smith", email, _now)
        );
    }

    [Test]
    public void GivenPendingAlert_WhenMarkingNotified_ThenShouldNoLongerBePending()
    {
        var alert = new StockAlert(_bookId, "user-1", "Alice Smith", "alice@example.com", _now);
        var notifiedAt = _now.AddHours(2);

        alert.MarkNotified(notifiedAt);

        alert.NotifiedAt.ShouldBe(notifiedAt);
        alert.IsPending.ShouldBeFalse();
    }

    [Test]
    public void GivenNotifiedAlert_WhenReactivating_ThenShouldClearNotifiedAtAndUpdateContact()
    {
        var alert = new StockAlert(_bookId, "user-1", "Alice Smith", "alice@example.com", _now);
        alert.MarkNotified(_now.AddHours(2));
        var reactivatedAt = _now.AddDays(1);

        alert.Reactivate("Alice Jones", "alice.jones@example.com", reactivatedAt);

        alert.FullName.ShouldBe("Alice Jones");
        alert.Email.ShouldBe("alice.jones@example.com");
        alert.CreatedAt.ShouldBe(reactivatedAt);
        alert.NotifiedAt.ShouldBeNull();
        alert.IsPending.ShouldBeTrue();
    }

    [Test]
    [Arguments("")]
    [Arguments("   ")]
    public void GivenEmptyEmail_WhenReactivating_ThenShouldThrow(string email)
    {
        var alert = new StockAlert(_bookId, "user-1", "Alice Smith", "alice@example.com", _now);
        alert.MarkNotified(_now.AddHours(2));

        Should.Throw<CatalogDomainException>(() =>
            alert.Reactivate("Alice Jones", email, _now.AddDays(1))
        );
    }
}
