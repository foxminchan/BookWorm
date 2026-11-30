using System.Diagnostics;
using Mediator;
using Microsoft.Extensions.Compliance.Classification;
using Microsoft.Extensions.Logging;

namespace BookWorm.Chassis.CQRS.Pipelines;

internal sealed class LoggingBehavior<TMessage, TResponse>(
    ILogger<LoggingBehavior<TMessage, TResponse>> logger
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

            foreach (var (propName, isSensitive) in _properties)
            {
                if (isSensitive)
                {
                    logger.LogInformation(
                        "[{Behavior}] Property {Property} : [REDACTED]",
                        Behavior,
                        propName
                    );
                    continue;
                }

                logger.LogInformation(
                    "[{Behavior}] Property {Property} captured",
                    Behavior,
                    propName
                );
            }
        }

        var start = Stopwatch.GetTimestamp();

        var response = await next(message, cancellationToken);

        var timeTaken = Stopwatch.GetElapsedTime(start);

        if (timeTaken.TotalSeconds >= SlowRequestThresholdSeconds)
        {
            logger.LogWarning(
                "[{Behavior}] The request {Request} took {TimeTaken} seconds.",
                Behavior,
                _messageName,
                timeTaken.TotalSeconds
            );
        }
        else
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
