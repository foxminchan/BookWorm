using BookWorm.Rating.Domain.Events;
using BookWorm.Rating.Infrastructure.Moderation;

namespace BookWorm.Rating.Domain.EventHandlers;

internal sealed class FeedbackModerationRequestedEventHandler(ModerationChannel moderationChannel)
    : INotificationHandler<FeedbackModerationRequestedEvent>
{
    public async ValueTask Handle(
        FeedbackModerationRequestedEvent notification,
        CancellationToken cancellationToken
    )
    {
        await moderationChannel.WriteAsync(
            new(notification.BookId, notification.FeedbackId),
            cancellationToken
        );
    }
}
