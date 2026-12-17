using Mediator;
using Microsoft.Extensions.Compliance.Classification;
using Microsoft.Extensions.Logging;

namespace BookWorm.Chassis.CQRS.Pipelines;

internal sealed class LoggingBehavior<TMessage, TResponse>(
    ILogger<LoggingBehavior<TMessage, TResponse>> logger,
    TimeProvider timeProvider
) : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
{
    private const string Behavior = nameof(LoggingBehavior<,>);
    private const int SlowRequestThresholdSeconds = 3;

    private static readonly string _messageName = typeof(TMessage).Name;
    private static readonly string _responseName = typeof(TResponse).Name;

    private static readonly (string Name, bool IsSensitive)[] _properties =
    [
        .. typeof(TMessage)
            .GetProperties()
            .Select(p => (p.Name, p.IsDefined(typeof(DataClassificationAttribute), true))),
    ];

    public async ValueTask<TResponse> Handle(
        TMessage message,
        MessageHandlerDelegate<TMessage, TResponse> next,
        CancellationToken cancellationToken
    )
    {
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(
                "[{Behavior}] Handle request={Request} and response={Response}",
                Behavior,
                _messageName,
                _responseName
            );
        }

        if (logger.IsEnabled(LogLevel.Debug))
        {
            foreach (var (propName, isSensitive) in _properties)
            {
                if (isSensitive)
                {
                    logger.LogDebug(
                        "[{Behavior}] Property {Property} : [REDACTED]",
                        Behavior,
                        propName
                    );
                    continue;
                }

                logger.LogDebug("[{Behavior}] Property {Property} captured", Behavior, propName);
            }
        }

        var start = timeProvider.GetTimestamp();

        var response = await next(message, cancellationToken);

        var timeTaken = timeProvider.GetElapsedTime(start);

        if (timeTaken.TotalSeconds >= SlowRequestThresholdSeconds)
        {
            if (logger.IsEnabled(LogLevel.Warning))
            {
                logger.LogWarning(
                    "[{Behavior}] The request {Request} took {TimeTaken} seconds.",
                    Behavior,
                    _messageName,
                    timeTaken.TotalSeconds
                );
            }
        }
        else if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(
                "[{Behavior}] The request handled {RequestName} with {Response} in {ElapsedMilliseconds} ms",
                Behavior,
                _messageName,
                _responseName,
                timeTaken.TotalMilliseconds
            );
        }

        return response;
    }
}
