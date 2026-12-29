namespace BookWorm.Ordering.WebHooks.Features.Subscriptions.RotateSecret;

internal sealed class RotateSecretValidator : AbstractValidator<RotateSecretCommand>
{
    public RotateSecretValidator()
    {
        RuleFor(x => x.Id).NotEmpty();

        RuleFor(x => x.GracePeriodHours)
            .InclusiveBetween(0, 168)
            .When(x => x.GracePeriodHours is not null);
    }
}
