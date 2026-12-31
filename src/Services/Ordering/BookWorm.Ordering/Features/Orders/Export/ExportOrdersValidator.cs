namespace BookWorm.Ordering.Features.Orders.Export;

internal sealed class ExportOrdersValidator : AbstractValidator<ExportOrdersQuery>
{
    public ExportOrdersValidator()
    {
        RuleFor(x => x.Status).IsInEnum();

        RuleFor(x => x.ToDate)
            .GreaterThan(x => x.FromDate!.Value)
            .When(x => x.FromDate.HasValue && x.ToDate.HasValue);
    }
}
