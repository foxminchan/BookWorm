using System.Collections.Concurrent;
using System.Reflection;
using BookWorm.Chassis.CQRS.Command;
using BookWorm.Chassis.CQRS.Query;
using BookWorm.Chassis.OpenTelemetry;
using BookWorm.Chassis.OpenTelemetry.ActivityScope;
using Mediator;
using Microsoft.Extensions.Logging;

namespace BookWorm.Chassis.CQRS.Pipelines;

internal sealed class ActivityBehavior<TMessage, TResponse>(
    IActivityScope activityScope,
    CommandHandlerMetrics commandMetrics,
    QueryHandlerMetrics queryMetrics,
    ILogger<ActivityBehavior<TMessage, TResponse>> logger
) : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
{
    private const string Behavior = nameof(ActivityBehavior<,>);

    public async ValueTask<TResponse> Handle(
        TMessage message,
        MessageHandlerDelegate<TMessage, TResponse> next,
        CancellationToken cancellationToken
    )
    {
        var metadata = ActivityBehaviorMetadata.GetOrAdd(typeof(TMessage));

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(
                "[{Behavior}] Handling request={RequestData} and response={ResponseData}",
                Behavior,
                metadata.MessageType,
                typeof(TResponse).Name
            );
        }

        if (metadata.IgnoreOTel)
        {
            return await next(message, cancellationToken);
        }

        var startingTimestamp = metadata.IsCommand
            ? commandMetrics.CommandHandlingStart(metadata.HandlerName)
            : queryMetrics.QueryHandlingStart(metadata.HandlerName);

        try
        {
            return await activityScope.Run(
                metadata.ActivityName,
                async (_, ct) => await next(message, ct),
                metadata.ActivityOptions,
                cancellationToken
            );
        }
        finally
        {
            if (metadata.IsCommand)
            {
                commandMetrics.CommandHandlingEnd(metadata.HandlerName, startingTimestamp);
            }
            else
            {
                queryMetrics.QueryHandlingEnd(metadata.HandlerName, startingTimestamp);
            }
        }
    }
}

file static class ActivityBehaviorMetadata
{
    private static readonly ConcurrentDictionary<Type, MessageMetadata> _cache = [];

    public static MessageMetadata GetOrAdd(Type messageType)
    {
        return _cache.GetOrAdd(messageType, static type =>
        {
            var typeName = type.Name;
            var handlerName = $"{typeName}Handler";
            var isCommand =
                typeof(IBaseCommand).IsAssignableFrom(type)
                || typeName.EndsWith("Command", StringComparison.OrdinalIgnoreCase);
            var tagName = isCommand ? TelemetryTags.Commands.Command : TelemetryTags.Queries.Query;

            return new(
                typeName,
                handlerName,
                $"{handlerName}/{typeName}",
                type.GetCustomAttribute<IgnoreOTelOnHandlerAttribute>() is not null,
                isCommand,
                new() { Tags = { { tagName, typeName } } }
            );
        });
    }
}

file readonly record struct MessageMetadata(
    string MessageType,
    string HandlerName,
    string ActivityName,
    bool IgnoreOTel,
    bool IsCommand,
    StartActivityOptions ActivityOptions
);
