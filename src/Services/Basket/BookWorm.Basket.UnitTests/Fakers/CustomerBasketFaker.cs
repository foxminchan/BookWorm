using BookWorm.Basket.Domain.AggregatesModel.BasketAggregate;
using BookWorm.Constants.Other;

namespace BookWorm.Basket.UnitTests.Fakers;

internal sealed class CustomerBasketFaker : Faker<CustomerBasket>
{
    public CustomerBasketFaker()
    {
        UseSeed(Seeder.DefaultSeed);
        CustomInstantiator(f =>
            new(f.Random.Uuid().ToString(), [.. new BasketItemFaker().Generate()])
        );
    }

    public CustomerBasket[] Generate()
    {
        return [.. Generate(Seeder.DefaultCount)];
    }
}
