using BookWorm.Ordering.WebHooks.Infrastructure.Delivery;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Validation;

namespace BookWorm.Ordering.WebHooks.Features.Subscriptions.Update;

internal sealed class UpdateSubscriptionValidator : AbstractValidator<UpdateSubscriptionCommand>
{
    public UpdateSubscriptionValidator(IWebhookUrlValidator urlValidator)
    {
        RuleFor(x => x.Id).NotEmpty();

        RuleFor(x => x.Name).NotEmpty().MaximumLength(DataSchemaLength.Large);

        RuleFor(x => x.TargetUrl)
            .NotEmpty()
            .MaximumLength(DataSchemaLength.SuperLarge)
            .CustomAsync(
                async (url, context, ct) =>
                {
                    var result = await urlValidator.ValidateAsync(url, ct);
                    if (!result.IsValid)
                    {
                        context.AddFailure(
                            nameof(UpdateSubscriptionCommand.TargetUrl),
                            result.Error ?? "Target URL is invalid."
                        );
                    }
                }
            );

        RuleFor(x => x.EventTypes)
            .NotEmpty()
            .Must(events => events.All(WebhookEventTypes.IsSupported))
            .WithMessage(
                $"EventTypes must contain only supported values: {string.Join(", ", WebhookEventTypes.All)}."
            );
    }
}
