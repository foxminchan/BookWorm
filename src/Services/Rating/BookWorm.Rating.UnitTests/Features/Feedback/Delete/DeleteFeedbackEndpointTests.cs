using BookWorm.Rating.Domain.AggregatesModel.FeedbackAggregate;
using BookWorm.Rating.Features.Feedback.Delete;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookWorm.Rating.UnitTests.Features.Feedback.Delete;

public sealed class DeleteFeedbackEndpointTests
{
    private readonly DeleteFeedbackEndpoint _endpoint = new();
    private readonly FeedbackId _feedbackId = FeedbackId.From(Guid.CreateVersion7());
    private readonly Mock<ISender> _senderMock = new();

    [Test]
    public async Task GivenValidId_WhenHandlingEndpointRequest_ThenShouldCallSenderWithCommand()
    {
        // Arrange
        _senderMock
            .Setup(s => s.Send(It.IsAny<DeleteFeedbackCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Unit.Value);

        // Act
        await _endpoint.HandleAsync(new(_feedbackId), _senderMock.Object);

        // Assert
        _senderMock.Verify(
            s =>
                s.Send(
                    It.Is<DeleteFeedbackCommand>(c => c.Id == _feedbackId && c.BookId == null),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Test]
    public async Task GivenValidIdAndBookId_WhenHandlingEndpointRequest_ThenShouldPassBookIdToCommand()
    {
        // Arrange
        var bookId = Guid.CreateVersion7();
        _senderMock
            .Setup(s => s.Send(It.IsAny<DeleteFeedbackCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Unit.Value);

        // Act
        await _endpoint.HandleAsync(new(_feedbackId, bookId), _senderMock.Object);

        // Assert
        _senderMock.Verify(
            s =>
                s.Send(
                    It.Is<DeleteFeedbackCommand>(c => c.Id == _feedbackId && c.BookId == bookId),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Test]
    public async Task GivenValidRequest_WhenHandlingEndpoint_ThenShouldReturnNoContent()
    {
        // Arrange
        _senderMock
            .Setup(s => s.Send(It.IsAny<DeleteFeedbackCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Unit.Value);

        // Act
        var result = await _endpoint.HandleAsync(new(_feedbackId), _senderMock.Object);

        // Assert
        result.ShouldBeOfType<NoContent>();
    }
}
