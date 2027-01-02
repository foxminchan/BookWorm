using BookWorm.Basket.Domain.AggregatesModel.WishlistAggregate;
using BookWorm.Basket.Domain.ValueObjects;
using BookWorm.Basket.IntegrationEvents.EventHandlers;
using BookWorm.Contracts;
using Microsoft.Extensions.Logging;
using Wolverine;

namespace BookWorm.Basket.UnitTests.IntegrationEvents;

public sealed class BookPriceChangedIntegrationEventHandlerTests
{
    private readonly Mock<IMessageBus> _busMock = new();
    private readonly Mock<ILogger<BookPriceChangedIntegrationEventHandler>> _loggerMock = new();
    private readonly Mock<IWishlistRepository> _repositoryMock = new();

    [Test]
    public async Task GivenPriceDropWithWishlistedCustomers_WhenHandling_ThenShouldPublishAlertsForCustomersWithEmail()
    {
        var bookId = Guid.CreateVersion7();
        var withEmail = CustomerWishlist.Rehydrate(
            Guid.CreateVersion7().ToString(),
            [new(BookId.From(bookId), DateTime.UtcNow)],
            "Alice Smith",
            "alice@example.com"
        );
        var withoutEmail = CustomerWishlist.Rehydrate(
            Guid.CreateVersion7().ToString(),
            [new(BookId.From(bookId), DateTime.UtcNow)],
            "No Email User"
        );

        _repositoryMock
            .Setup(x =>
                x.GetWishlistsByBookIdAsync(bookId.ToString(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync([withEmail, withoutEmail]);

        List<WishlistBookPriceDroppedIntegrationEvent> published = [];
        _busMock
            .Setup(x =>
                x.PublishAsync(
                    It.IsAny<WishlistBookPriceDroppedIntegrationEvent>(),
                    It.IsAny<DeliveryOptions>()
                )
            )
            .Callback<WishlistBookPriceDroppedIntegrationEvent, DeliveryOptions?>(
                (evt, _) => published.Add(evt)
            )
            .Returns(ValueTask.CompletedTask);

        var handler = new BookPriceChangedIntegrationEventHandler(
            _repositoryMock.Object,
            _busMock.Object,
            _loggerMock.Object
        );

        await handler.Handle(
            new(bookId, "Clean Architecture", 40.00m, 29.99m),
            CancellationToken.None
        );

        published.Count.ShouldBe(1);
        published[0].BookId.ShouldBe(bookId);
        published[0].BookName.ShouldBe("Clean Architecture");
        published[0].PreviousPrice.ShouldBe(40.00m);
        published[0].NewPrice.ShouldBe(29.99m);
        published[0].FullName.ShouldBe("Alice Smith");
        published[0].Email.ShouldBe("alice@example.com");
    }

    [Test]
    [Arguments(40.00, 40.00)]
    [Arguments(40.00, 45.00)]
    public async Task GivenNonPriceDrop_WhenHandling_ThenShouldReturnWithoutQueryingRepository(
        double previousPrice,
        double newPrice
    )
    {
        var handler = new BookPriceChangedIntegrationEventHandler(
            _repositoryMock.Object,
            _busMock.Object,
            _loggerMock.Object
        );

        await handler.Handle(
            new(
                Guid.CreateVersion7(),
                "Clean Architecture",
                (decimal)previousPrice,
                (decimal)newPrice
            ),
            CancellationToken.None
        );

        _repositoryMock.Verify(
            x => x.GetWishlistsByBookIdAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
        _busMock.Verify(
            x =>
                x.PublishAsync(
                    It.IsAny<WishlistBookPriceDroppedIntegrationEvent>(),
                    It.IsAny<DeliveryOptions>()
                ),
            Times.Never
        );
    }
}
