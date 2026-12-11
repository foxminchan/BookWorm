using BookWorm.Finance.Domain.Exceptions;
using BookWorm.SharedKernel.SeedWork;

namespace BookWorm.Finance.Domain.AggregatesModel.OrderAggregate;

public readonly record struct Money : IValueObject
{
    public Money(decimal amount)
    {
        if (amount < 0)
        {
            throw new FinanceDomainException("Total money cannot be negative.");
        }

        Amount = amount;
    }

    public decimal Amount { get; }

    public static Money Of(decimal amount)
    {
        return new(amount);
    }
}
