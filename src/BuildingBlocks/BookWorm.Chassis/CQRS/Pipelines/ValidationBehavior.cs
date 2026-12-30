using System.Collections.Concurrent;
using BookWorm.Chassis.OpenTelemetry;
using BookWorm.Chassis.OpenTelemetry.ActivityScope;
using FluentValidation;
using FluentValidation.Results;
using Mediator;
using Microsoft.Extensions.Logging;

namespace BookWorm.Chassis.CQRS.Pipelines;

internal sealed class ValidationBehavior<TMessage, TResponse>(
    IActivityScope activityScope,
    IEnumerable<IValidator<TMessage>> validators,
    ILogger<ValidationBehavior<TMessage, TResponse>> logger
) : MessagePreProcessor<TMessage, TResponse>
    where TMessage : IMessage
{
    private static readonly string _messageType = typeof(TMessage).Name;

    protected override ValueTask Handle(TMessage message, CancellationToken cancellationToken)
    {
        var resolvedValidators = validators as IValidator<TMessage>[] ?? [.. validators];

        if (resolvedValidators.Length == 0)
        {
            return ValueTask.CompletedTask;
        }

        return ValidateAsync(message, resolvedValidators, cancellationToken);
    }

    private async ValueTask ValidateAsync(
        TMessage message,
        IValidator<TMessage>[] resolvedValidators,
        CancellationToken cancellationToken
    )
    {
        if (logger.IsEnabled(LogLevel.Debug))
        {
            logger.LogDebug(
                "Validating {Request} with {ValidatorCount} validator(s)",
                _messageType,
                resolvedValidators.Length
            );
        }

        var validatorNames =
            resolvedValidators.Length == 1
                ? resolvedValidators[0].GetType().Name
                : string.Join(", ", resolvedValidators.Select(static v => v.GetType().Name));
        var activityName = $"{_messageType}-{validatorNames}";

        await activityScope.Run(
            activityName,
            async (_, ct) =>
            {
                var context = new ValidationContext<TMessage>(message);
                List<ValidationFailure>? failures = null;

                foreach (var validator in resolvedValidators)
                {
                    var result = await validator.ValidateAsync(context, ct);

                    if (!result.IsValid)
                    {
                        failures ??= [];
                        failures.AddRange(result.Errors);
                    }
                }

                if (failures is { Count: > 0 })
                {
                    throw new ValidationException(failures);
                }
            },
            ValidationActivityOptions.GetOrAdd(typeof(TMessage)),
            cancellationToken
        );
    }
}

file static class ValidationActivityOptions
{
    private static readonly ConcurrentDictionary<Type, StartActivityOptions> _cache = [];

    public static StartActivityOptions GetOrAdd(Type messageType)
    {
        return _cache.GetOrAdd(messageType, static type =>
            new() { Tags = { { TelemetryTags.Validator.Validation, type.Name } } }
        );
    }
}
