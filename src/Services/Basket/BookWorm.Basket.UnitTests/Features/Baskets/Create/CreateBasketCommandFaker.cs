using BookWorm.Basket.Features.Baskets;
using BookWorm.Basket.Features.Baskets.Create;

namespace BookWorm.Basket.UnitTests.Features.Baskets.Create;

internal sealed class CreateBasketCommandFaker : Faker<CreateBasketCommand>
{
    public CreateBasketCommandFaker()
    {
        CustomInstantiator(f =>
            new([
                .. f.Make(f.Random.Int(1, 10), () =>
                    new BasketItemRequest(f.Random.Guid().ToString("D"), f.Random.Int(1, 10))
                ),
            ])
        );
    }

    public CreateBasketCommand Generate()
    {
        return Generate(1)[0];
    }
}
