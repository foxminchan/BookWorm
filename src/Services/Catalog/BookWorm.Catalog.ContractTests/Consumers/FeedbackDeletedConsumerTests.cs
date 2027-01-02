using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate;
using BookWorm.Catalog.IntegrationEvents.EventHandlers;
using BookWorm.Catalog.UnitTests;
using BookWorm.Chassis.Data.Repository;
using BookWorm.Contracts;

namespace BookWorm.Catalog.ContractTests.Consumers;

[Category("PactConsumer")]
public sealed class FeedbackDeletedConsumerTests
{
    private const int Rating = 4;
    private static readonly Guid _messageId = Guid.Parse("0194e8a0-0000-7000-8000-000000000042");
    private static readonly Guid _feedbackId = Guid.Parse("0194e8a0-0000-7000-8000-000000000043");
    private static readonly DateTime _creationDate = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private Book _book = null!;
    private Mock<IBookRepository> _repositoryMock = null!;
    private Mock<IUnitOfWork> _unitOfWorkMock = null!;

    [Before(Test)]
    public void SetUp()
    {
        _book = BookWormFixtureFactory.Create(new CatalogCustomization()).Create<Book>();

        _unitOfWorkMock = new();
        _unitOfWorkMock
            .Setup(x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _repositoryMock = new();
        _repositoryMock.Setup(x => x.UnitOfWork).Returns(_unitOfWorkMock.Object);
    }

    [Test]
    public async Task GivenFeedbackDeletedEvent_WhenPublished_ThenConsumerShouldConsumeItAndRemoveBookRating()
    {
        // Arrange
        _repositoryMock
            .Setup(x =>
                x.GetByIdForUpdateAsync((Guid)_book.Id, false, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(_book);

        var @event = new FeedbackDeletedIntegrationEvent((Guid)_book.Id, Rating, _feedbackId)
        {
            Id = _messageId,
            CreationDate = _creationDate,
        };
        var handler = new FeedbackDeletedIntegrationEventHandler(_repositoryMock.Object);

        // Act
        await PactTests.Helper.VerifyConsumerMessageAsync(
            "Catalog",
            "Rating",
            @event,
            async pactEvent => await handler.Handle(pactEvent, CancellationToken.None)
        );

        // Assert
        _repositoryMock.Verify(
            x => x.GetByIdForUpdateAsync((Guid)_book.Id, false, It.IsAny<CancellationToken>()),
            Times.Once
        );
        _unitOfWorkMock.Verify(x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
