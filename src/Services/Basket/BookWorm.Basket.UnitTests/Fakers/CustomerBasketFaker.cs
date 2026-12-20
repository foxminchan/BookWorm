using BookWorm.Basket.Domain;
using BookWorm.Constants.Other;

namespace BookWorm.Basket.UnitTests.Fakers;

internal sealed class CustomerBasketFaker : Faker<CustomerBasket>
{
    public CustomerBasketFaker()
    {
        Randomizer.Seed = new(Seeder.DefaultSeed);
        CustomInstantiator(f =>
            new(f.Random.Uuid().ToString(), [.. new BasketItemFaker().Generate()])
        );
    }

    public CustomerBasket[] Generate()
    {
        return [.. Generate(Seeder.DefaultCount)];
    }
}
