using BookWorm.Rating.Domain.EventHandlers;
using BookWorm.Rating.Domain.Events;
using BookWorm.Rating.Infrastructure.Moderation;

namespace BookWorm.Rating.UnitTests.Domain.EventHandlers;

public sealed class FeedbackModerationRequestedEventHandlerTests
{
    [Test]
    public async Task GivenFeedbackModerationRequestedEvent_WhenHandling_ThenShouldWriteToChannel()
    {
        // Arrange
        var channel = new ModerationChannel();
        var handler = new FeedbackModerationRequestedEventHandler(channel);
        var bookId = Guid.CreateVersion7();
        var feedbackId = Guid.CreateVersion7();
        var notification = new FeedbackModerationRequestedEvent(bookId, feedbackId);

        // Act
        await handler.Handle(notification, CancellationToken.None);

        // Assert
        channel.Reader.TryRead(out var request).ShouldBeTrue();
        request.ShouldNotBeNull();
        request.BookId.ShouldBe(bookId);
        request.FeedbackId.ShouldBe(feedbackId);
    }
}
