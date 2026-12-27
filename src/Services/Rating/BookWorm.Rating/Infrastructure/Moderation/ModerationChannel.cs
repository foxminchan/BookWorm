using System.Threading.Channels;

namespace BookWorm.Rating.Infrastructure.Moderation;

internal sealed record FeedbackModerationRequest(Guid BookId, Guid FeedbackId);

internal sealed class ModerationChannel
{
    private readonly Channel<FeedbackModerationRequest> _channel =
        Channel.CreateBounded<FeedbackModerationRequest>(
            new BoundedChannelOptions(1024)
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = true,
                SingleWriter = false,
            }
        );

    public ChannelReader<FeedbackModerationRequest> Reader => _channel.Reader;

    public ValueTask WriteAsync(
        FeedbackModerationRequest request,
        CancellationToken cancellationToken = default
    )
    {
        return _channel.Writer.WriteAsync(request, cancellationToken);
    }
}
