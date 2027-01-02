using BookWorm.Basket.Features.Baskets;
using BookWorm.Basket.Features.Baskets.Update;

namespace BookWorm.Basket.UnitTests.Features.Baskets.Update;

internal sealed class UpdateBasketCommandFaker : Faker<UpdateBasketCommand>
{
    public UpdateBasketCommandFaker()
    {
        CustomInstantiator(f =>
            new([
                .. f.Make(f.Random.Int(1, 10), () =>
                    new BasketItemRequest(f.Random.Guid().ToString("D"), f.Random.Int(1, 10))
                ),
            ])
        );
    }

    public UpdateBasketCommand Generate()
    {
        return Generate(1)[0];
    }
}
