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
    where TResponse : notnull
{
    private const string Behavior = nameof(ValidationBehavior<,>);
    private static readonly string _messageType = typeof(TMessage).Name;
    private static readonly string _responseType = typeof(TResponse).Name;

    protected override async ValueTask Handle(TMessage message, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "[{Behavior}] handle request={RequestData} and response={ResponseData}",
            Behavior,
            _messageType,
            _responseType
        );

        var resolvedValidators = validators as IValidator<TMessage>[] ?? [.. validators];

        if (resolvedValidators.Length == 0)
        {
            return;
        }

        var validatorNames = string.Join(
            ", ",
            resolvedValidators.Select(static v => v.GetType().Name)
        );
        var activityName = $"{_messageType}-{validatorNames}";

        await activityScope.Run(
            activityName,
            async (_, ct) =>
            {
                var context = new ValidationContext<TMessage>(message);

                ValidationResult[] validationResults =
                    resolvedValidators.Length == 1
                        ? [await resolvedValidators[0].ValidateAsync(context, ct)]
                        : await Task.WhenAll(
                            resolvedValidators.Select(v => v.ValidateAsync(context, ct))
                        );

                if (Array.Exists(validationResults, static result => !result.IsValid))
                {
                    var errors = validationResults
                        .Where(static result => !result.IsValid)
                        .SelectMany(static result => result.Errors)
                        .ToList();

                    throw new ValidationException(errors);
                }
            },
            new() { Tags = { { TelemetryTags.Validator.Validation, _messageType } } },
            cancellationToken
        );
    }
}
