namespace BookWorm.Rating.Features.Moderation.Reject;

internal sealed class RejectFeedbackValidator : AbstractValidator<RejectFeedbackCommand>
{
    public RejectFeedbackValidator()
    {
        RuleFor(x => x.Body!.Reason)
            .MaximumLength(DataSchemaLength.Large)
            .When(x => x.Body?.Reason is not null);
    }
}
