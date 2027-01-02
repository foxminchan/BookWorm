using BookWorm.Basket.Domain.ValueObjects;
using BookWorm.Basket.Features.Baskets;
using BookWorm.Basket.Features.Baskets.Get;
using BookWorm.Basket.Grpc.Services.Book;
using BookWorm.Catalog.Grpc.Services;

namespace BookWorm.Basket.UnitTests.Features.Baskets.Get;

public sealed class GetBasketPostProcessorTests
{
    private CustomerBasketDto _basketDto = null!;
    private List<string> _bookIds = null!;
    private List<GetBookResponse> _bookResponses = null!;
    private Mock<IBookService> _bookServiceMock = null!;
    private GetBasketPostProcessor _handler = null!;

    [Before(Test)]
    public void Setup()
    {
        _bookIds = [Guid.CreateVersion7().ToString(), Guid.CreateVersion7().ToString()];

        _basketDto = new(
            CustomerId.From(Guid.CreateVersion7().ToString()),
            [new(_bookIds[0], 2), new(_bookIds[1], 1)]
        );

        _bookResponses =
        [
            new()
            {
                Id = _bookIds[0],
                Name = "Book 1",
                Price = 19.99m,
                PriceSale = 15.99m,
            },
            new()
            {
                Id = _bookIds[1],
                Name = "Book 2",
                Price = 29.99m,
                PriceSale = 0,
            },
        ];

        _bookServiceMock = new();
        _handler = new(_bookServiceMock.Object);
    }

    [Test]
    public async Task GivenValidBasketWithItems_WhenProcessing_ThenShouldEnrichItemsWithBookDetails()
    {
        // Arrange
        var query = new GetBasketQuery();
        var booksResponse = new GetBooksResponse { Books = { _bookResponses } };
        _bookServiceMock
            .Setup(x => x.GetBooksByIdsAsync(_bookIds, It.IsAny<CancellationToken>()))
            .ReturnsAsync(booksResponse);

        // Act
        var result = await _handler.Handle(
            query,
            (_, _) => new(_basketDto),
            CancellationToken.None
        );

        // Assert
        _bookServiceMock.Verify(
            x => x.GetBooksByIdsAsync(_bookIds, It.IsAny<CancellationToken>()),
            Times.Once
        );
        result.Items[0].Name.ShouldBe("Book 1");
        result.Items[0].Price.ShouldBe(19.99m);
        result.Items[0].PriceSale.ShouldBe(15.99m);
        result.Items[1].Name.ShouldBe("Book 2");
        result.Items[1].Price.ShouldBe(29.99m);
        result.Items[1].PriceSale.ShouldBe(0);
        result.Items[0].Quantity.ShouldBe(2);
        result.Items[1].Quantity.ShouldBe(1);
    }

    [Test]
    public async Task GivenValidBasketWithItems_WhenProcessing_ThenShouldUpdateItemsProperty()
    {
        // Arrange
        var query = new GetBasketQuery();
        var originalBasketDto = new CustomerBasketDto(
            CustomerId.From(Guid.CreateVersion7().ToString()),
            [new(_bookIds[0], 3), new(_bookIds[1], 5)]
        );
        var booksResponse = new GetBooksResponse { Books = { _bookResponses } };
        _bookServiceMock
            .Setup(x => x.GetBooksByIdsAsync(_bookIds, It.IsAny<CancellationToken>()))
            .ReturnsAsync(booksResponse);

        // Act
        var result = await _handler.Handle(
            query,
            (_, _) => new(originalBasketDto),
            CancellationToken.None
        );

        // Assert
        var updatedItems = result.Items;
        updatedItems.ShouldNotBeNull();
        updatedItems.Count.ShouldBe(2);
        updatedItems[0].Name.ShouldBe("Book 1");
        updatedItems[1].Name.ShouldBe("Book 2");
        updatedItems[0].Quantity.ShouldBe(3);
        updatedItems[1].Quantity.ShouldBe(5);
    }

    [Test]
    public async Task GivenBasketWithNoMatchingBooks_WhenProcessing_ThenShouldNotUpdateItems()
    {
        // Arrange
        var query = new GetBasketQuery();
        var booksResponse = new GetBooksResponse();
        _bookServiceMock
            .Setup(x => x.GetBooksByIdsAsync(_bookIds, It.IsAny<CancellationToken>()))
            .ReturnsAsync(booksResponse);

        // Act
        var result = await _handler.Handle(
            query,
            (_, _) => new(_basketDto),
            CancellationToken.None
        );

        // Assert
        result.Items[0].Name.ShouldBeNull();
        result.Items[1].Name.ShouldBeNull();
    }

    [Test]
    public async Task GivenEmptyBasket_WhenProcessing_ThenShouldNotCallBookService()
    {
        // Arrange
        var query = new GetBasketQuery();
        var emptyBasket = new CustomerBasketDto(
            CustomerId.From(Guid.CreateVersion7().ToString()),
            []
        );

        // Act
        var result = await _handler.Handle(
            query,
            (_, _) => new(emptyBasket),
            CancellationToken.None
        );

        // Assert
        result.ShouldBe(emptyBasket);
        _bookServiceMock.Verify(
            x => x.GetBooksByIdsAsync(It.IsAny<List<string>>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }
}
