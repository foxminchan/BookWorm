using BookWorm.Chassis.Exceptions;
using BookWorm.Rating.Domain.AggregatesModel.FeedbackAggregate;
using BookWorm.Rating.Features.Feedback.Delete;
using BookWorm.Rating.UnitTests.Fakers;
using Mediator;
using FeedbackEntity = BookWorm.Rating.Domain.AggregatesModel.FeedbackAggregate.Feedback;

namespace BookWorm.Rating.UnitTests.Features.Feedback.Delete;

public sealed class DeleteFeedbackCommandTests
{
    private readonly FeedbackEntity _feedback;
    private readonly DeleteFeedbackHandler _handler;
    private readonly Mock<IFeedbackRepository> _repositoryMock;

    public DeleteFeedbackCommandTests()
    {
        _feedback = new FeedbackFaker().Generate()[0];
        _repositoryMock = new();
        _handler = new(_repositoryMock.Object);
    }

    [Test]
    public async Task GivenExistingFeedback_WhenHandlingDeleteCommand_ThenShouldDeleteAndSaveChanges()
    {
        // Arrange
        var command = new DeleteFeedbackCommand(_feedback.Id);
        _repositoryMock
            .Setup(x => x.GetByIdAsync((Guid)_feedback.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_feedback);
        _repositoryMock
            .Setup(x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.ShouldBe(Unit.Value);
        _repositoryMock.Verify(x => x.Delete(_feedback), Times.Once);
        _repositoryMock.Verify(
            x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    public async Task GivenNonExistingFeedback_WhenHandlingDeleteCommand_ThenShouldThrowNotFoundException()
    {
        // Arrange
        var feedbackId = Guid.CreateVersion7();
        var command = new DeleteFeedbackCommand(FeedbackId.From(feedbackId));
        _repositoryMock
            .Setup(x => x.GetByIdAsync(feedbackId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((FeedbackEntity?)null);

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        var exception = await act.ShouldThrowAsync<NotFoundException>();
        exception.Message.ShouldBe($"Feedback with id {feedbackId} not found.");
        _repositoryMock.Verify(x => x.Delete(It.IsAny<FeedbackEntity>()), Times.Never);
        _repositoryMock.Verify(
            x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenBookId_WhenHandlingDeleteCommand_ThenShouldUsePartitionKeyLookup()
    {
        // Arrange
        var bookId = (Guid)_feedback.BookId;
        var command = new DeleteFeedbackCommand(_feedback.Id, bookId);
        _repositoryMock
            .Setup(x => x.GetByIdAsync((Guid)_feedback.Id, bookId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_feedback);
        _repositoryMock
            .Setup(x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.ShouldBe(Unit.Value);
        _repositoryMock.Verify(
            x => x.GetByIdAsync((Guid)_feedback.Id, bookId, It.IsAny<CancellationToken>()),
            Times.Once
        );
        _repositoryMock.Verify(
            x => x.GetByIdAsync((Guid)_feedback.Id, It.IsAny<CancellationToken>()),
            Times.Never
        );
        _repositoryMock.Verify(x => x.Delete(_feedback), Times.Once);
    }
}
