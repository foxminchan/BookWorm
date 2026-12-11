using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate;
using BookWorm.Catalog.IntegrationEvents.EventHandlers;
using BookWorm.Chassis.Data.Repository;
using BookWorm.Contracts;
using BookWorm.Testing.Pact;

namespace BookWorm.Catalog.ContractTests.Publishers;

[Category("PactProvider")]
public sealed class BookUpdatedRatingFailedEventPublisherTests
{
    private const int Rating = 4;
    private static readonly Guid _messageId = Guid.Parse("0194e8a0-0000-7000-8000-000000000045");
    private static readonly Guid _bookId = Guid.Parse("0194e8a0-0000-7000-8000-000000000046");
    private static readonly Guid _feedbackId = Guid.Parse("0194e8a0-0000-7000-8000-000000000047");
    private static readonly DateTime _creationDate = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private Mock<IBookRepository> _repositoryMock = null!;
    private Mock<IUnitOfWork> _unitOfWorkMock = null!;

    [Before(Test)]
    public void SetUp()
    {
        _unitOfWorkMock = new();
        _unitOfWorkMock
            .Setup(x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _repositoryMock = new();
        _repositoryMock.Setup(x => x.UnitOfWork).Returns(_unitOfWorkMock.Object);
    }

    [Test]
    public async Task GivenNonExistingBook_WhenHandlingFeedbackCreated_ThenShouldPublishFailedEvent()
    {
        // Arrange
        _repositoryMock
            .Setup(x => x.GetByIdForUpdateAsync(_bookId, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Book?)null);

        var @event = new FeedbackCreatedIntegrationEvent(_bookId, Rating, _feedbackId)
        {
            Id = _messageId,
            CreationDate = _creationDate,
        };
        var handler = new FeedbackCreatedIntegrationEventHandler(_repositoryMock.Object);

        // Act
        var publishedEvent = (
            await handler.Handle(@event, CancellationToken.None)
            ?? throw new InvalidOperationException("Expected rating failure integration event.")
        ) with
        {
            Id = _messageId,
            CreationDate = _creationDate,
        };

        // Assert
        PactTests.Helper.VerifyProviderMessages(
            "Catalog",
            new Dictionary<string, Func<object>>
            {
                [PactTestHelper.GetMessageDescription<BookUpdatedRatingFailedIntegrationEvent>()] =
                    () => publishedEvent,
            }
        );
        _repositoryMock.Verify(
            x => x.GetByIdForUpdateAsync(_bookId, false, It.IsAny<CancellationToken>()),
            Times.Once
        );
        _unitOfWorkMock.Verify(
            x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Never
        );
    }
}
