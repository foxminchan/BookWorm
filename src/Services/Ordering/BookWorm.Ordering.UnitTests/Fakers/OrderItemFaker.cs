using BookWorm.Constants.Other;
using BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate;

namespace BookWorm.Ordering.UnitTests.Fakers;

internal sealed class OrderItemFaker : Faker<OrderItem>
{
    public OrderItemFaker()
    {
        UseSeed(Seeder.DefaultSeed);
        CustomInstantiator(f =>
                new(BookId.From(f.Random.Guid()), f.Random.Int(1, 10), f.Random.Decimal(0, 100))
            )
            .RuleFor(orderItem => orderItem.Id, _ => Guid.CreateVersion7());
    }

    public OrderItem[] Generate()
    {
        return [.. Generate(Seeder.DefaultCount)];
    }
}
