using Mediator;
using Microsoft.Extensions.Logging;

namespace BookWorm.Chassis.CQRS.Pipelines;

internal sealed class LoggingBehavior<TMessage, TResponse>(
    ILogger<LoggingBehavior<TMessage, TResponse>> logger,
    TimeProvider timeProvider
) : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
{
    private const int SlowRequestThresholdSeconds = 3;

    private static readonly string _messageName = typeof(TMessage).Name;
    private static readonly string _responseName = typeof(TResponse).Name;

    public async ValueTask<TResponse> Handle(
        TMessage message,
        MessageHandlerDelegate<TMessage, TResponse> next,
        CancellationToken cancellationToken
    )
    {
        if (logger.IsEnabled(LogLevel.Debug))
        {
            logger.LogDebug("Handling {Request} -> {Response}", _messageName, _responseName);
        }

        var start = timeProvider.GetTimestamp();

        var response = await next(message, cancellationToken);

        var timeTaken = timeProvider.GetElapsedTime(start);

        if (timeTaken.TotalSeconds >= SlowRequestThresholdSeconds)
        {
            if (logger.IsEnabled(LogLevel.Warning))
            {
                logger.LogWarning(
                    "Slow request {Request} completed in {ElapsedSeconds:F2} s",
                    _messageName,
                    timeTaken.TotalSeconds
                );
            }
        }
        else if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(
                "Handled {Request} in {ElapsedMilliseconds:F1} ms",
                _messageName,
                timeTaken.TotalMilliseconds
            );
        }

        return response;
    }
}
