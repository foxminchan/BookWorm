using BookWorm.Basket.Domain.AggregatesModel.BasketAggregate;
using BookWorm.Basket.Domain.ValueObjects;
using BookWorm.Basket.Features.Baskets;
using BookWorm.Basket.Features.Baskets.Create;
using BookWorm.Basket.Features.Baskets.Update;

namespace BookWorm.Basket.UnitTests;

internal sealed class BasketCustomization : ICustomization
{
    public void Customize(IFixture fixture)
    {
        fixture.Register(() =>
            new BasketItem(BookId.From(Guid.CreateVersion7()), Random.Shared.Next(1, 10))
        );

        fixture.Register(() =>
            new CustomerBasket(
                Guid.CreateVersion7().ToString(),
                [.. fixture.CreateMany<BasketItem>(3)]
            )
        );

        fixture.Register(() =>
            new BasketItemRequest(Guid.CreateVersion7().ToString("D"), Random.Shared.Next(1, 10))
        );

        fixture.Register(() =>
            new CreateBasketCommand([.. fixture.CreateMany<BasketItemRequest>(2)])
        );

        fixture.Register(() =>
            new UpdateBasketCommand([.. fixture.CreateMany<BasketItemRequest>(2)])
        );
    }
}
