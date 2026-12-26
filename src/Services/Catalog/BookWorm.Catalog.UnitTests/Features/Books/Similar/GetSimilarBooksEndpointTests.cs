using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate;
using BookWorm.Catalog.Features.Books;
using BookWorm.Catalog.Features.Books.Similar;
using BookWorm.Chassis.Exceptions;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookWorm.Catalog.UnitTests.Features.Books.Similar;

public sealed class GetSimilarBooksEndpointTests
{
    private readonly BookId _bookId = BookId.From(Guid.CreateVersion7());
    private readonly GetSimilarBooksEndpoint _endpoint = new();
    private readonly Mock<ISender> _senderMock = new();

    [Test]
    public async Task GivenValidBookIdAndNullLimit_WhenHandling_ThenShouldUseDefaultLimit()
    {
        // Arrange
        IReadOnlyList<BookDto> books =
        [
            new(
                BookId.From(Guid.CreateVersion7()),
                "Similar Book",
                "Description",
                "https://example.com/image.jpg",
                19.99m,
                null,
                Status.InStock,
                null,
                null,
                [],
                4.2,
                5
            ),
        ];

        _senderMock
            .Setup(x =>
                x.Send(
                    It.Is<GetSimilarBooksQuery>(q =>
                        q.Id == _bookId && q.Limit == GetSimilarBooksQuery.DefaultLimit
                    ),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(books);

        // Act
        var result = await _endpoint.HandleAsync(_bookId, null, _senderMock.Object);

        // Assert
        result.ShouldBeOfType<Ok<IReadOnlyList<BookDto>>>();
        result.Value.ShouldBe(books);
    }

    [Test]
    public async Task GivenCustomLimit_WhenHandling_ThenShouldForwardLimitToQuery()
    {
        // Arrange
        _senderMock
            .Setup(x =>
                x.Send(
                    It.Is<GetSimilarBooksQuery>(q => q.Id == _bookId && q.Limit == 8),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync([]);

        // Act
        var result = await _endpoint.HandleAsync(_bookId, 8, _senderMock.Object);

        // Assert
        result.Value.ShouldBeEmpty();
        _senderMock.Verify(
            x =>
                x.Send(
                    It.Is<GetSimilarBooksQuery>(q => q.Id == _bookId && q.Limit == 8),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Test]
    public async Task GivenNonExistentBookId_WhenHandling_ThenShouldPropagateNotFoundException()
    {
        // Arrange
        _senderMock
            .Setup(x => x.Send(It.IsAny<GetSimilarBooksQuery>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NotFoundException($"Book with id {_bookId} not found."));

        // Act
        var act = async () => await _endpoint.HandleAsync(_bookId, 4, _senderMock.Object);

        // Assert
        await act.ShouldThrowAsync<NotFoundException>();
    }
}
