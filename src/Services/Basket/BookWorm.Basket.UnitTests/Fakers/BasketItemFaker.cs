using BookWorm.Basket.Domain.AggregatesModel.BasketAggregate;
using BookWorm.Basket.Domain.ValueObjects;
using BookWorm.Constants.Other;

namespace BookWorm.Basket.UnitTests.Fakers;

internal sealed class BasketItemFaker : Faker<BasketItem>
{
    public BasketItemFaker()
    {
        UseSeed(Seeder.DefaultSeed);
        CustomInstantiator(f => new(BookId.From(f.Random.Guid()), f.Random.Int(1, 10)));
    }

    public BasketItem[] Generate()
    {
        return [.. Generate(Seeder.DefaultCount)];
    }
}
