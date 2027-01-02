using BookWorm.Chassis.Exceptions;
using BookWorm.Rating.Domain.AggregatesModel.FeedbackAggregate;
using BookWorm.Rating.Features.Feedback.Delete;
using Mediator;
using FeedbackEntity = BookWorm.Rating.Domain.AggregatesModel.FeedbackAggregate.Feedback;

namespace BookWorm.Rating.UnitTests.Features.Feedback.Delete;

internal sealed class DeleteFeedbackCommandTests
{
    [Test]
    [RatingAutoDataSource]
    internal async Task GivenExistingFeedback_WhenHandlingDeleteCommand_ThenShouldDeleteAndSaveChanges(
        [Frozen] Mock<IFeedbackRepository> repositoryMock,
        DeleteFeedbackHandler handler,
        FeedbackEntity feedback
    )
    {
        // Arrange
        var command = new DeleteFeedbackCommand(feedback.Id);
        repositoryMock
            .Setup(x => x.GetByIdAsync((Guid)feedback.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(feedback);
        repositoryMock
            .Setup(x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.ShouldBe(Unit.Value);
        repositoryMock.Verify(x => x.Delete(feedback), Times.Once);
        repositoryMock.Verify(
            x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    [RatingAutoDataSource]
    internal async Task GivenNonExistingFeedback_WhenHandlingDeleteCommand_ThenShouldThrowNotFoundException(
        [Frozen] Mock<IFeedbackRepository> repositoryMock,
        DeleteFeedbackHandler handler,
        Guid feedbackId
    )
    {
        // Arrange
        var command = new DeleteFeedbackCommand(FeedbackId.From(feedbackId));
        repositoryMock
            .Setup(x => x.GetByIdAsync(feedbackId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((FeedbackEntity?)null);

        // Act
        var act = async () => await handler.Handle(command, CancellationToken.None);

        // Assert
        var exception = await act.ShouldThrowAsync<NotFoundException>();
        exception.Message.ShouldBe($"Feedback with id {feedbackId} not found.");
        repositoryMock.Verify(x => x.Delete(It.IsAny<FeedbackEntity>()), Times.Never);
        repositoryMock.Verify(
            x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    [RatingAutoDataSource]
    internal async Task GivenBookId_WhenHandlingDeleteCommand_ThenShouldUsePartitionKeyLookup(
        [Frozen] Mock<IFeedbackRepository> repositoryMock,
        DeleteFeedbackHandler handler,
        FeedbackEntity feedback
    )
    {
        // Arrange
        var bookId = (Guid)feedback.BookId;
        var command = new DeleteFeedbackCommand(feedback.Id, bookId);
        repositoryMock
            .Setup(x => x.GetByIdAsync((Guid)feedback.Id, bookId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(feedback);
        repositoryMock
            .Setup(x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.ShouldBe(Unit.Value);
        repositoryMock.Verify(
            x => x.GetByIdAsync((Guid)feedback.Id, bookId, It.IsAny<CancellationToken>()),
            Times.Once
        );
        repositoryMock.Verify(
            x => x.GetByIdAsync((Guid)feedback.Id, It.IsAny<CancellationToken>()),
            Times.Never
        );
        repositoryMock.Verify(x => x.Delete(feedback), Times.Once);
    }
}
