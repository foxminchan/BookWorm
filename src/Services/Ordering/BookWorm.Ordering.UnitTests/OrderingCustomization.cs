using BookWorm.Ordering.Domain.AggregatesModel.BuyerAggregate;
using BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate;
using BookWorm.Ordering.Features.Buyers.Create;

namespace BookWorm.Ordering.UnitTests;

internal sealed class OrderingCustomization : ICustomization
{
    public void Customize(IFixture fixture)
    {
        fixture.Register(() =>
            new OrderItem(
                BookId.From(Guid.CreateVersion7()),
                Random.Shared.Next(1, 10),
                10m + Random.Shared.Next(1, 90)
            )
            {
                Id = Guid.CreateVersion7(),
            }
        );

        fixture.Register(() =>
            new Order(
                BuyerId.From(Guid.CreateVersion7()),
                $"Note {Guid.CreateVersion7():N}"[..30],
                [.. fixture.CreateMany<OrderItem>(3)]
            )
            {
                Id = OrderId.From(Guid.CreateVersion7()),
            }
        );

        fixture.Register(() =>
            new Buyer(
                BuyerId.From(Guid.CreateVersion7()),
                $"Buyer {Guid.CreateVersion7():N}"[..24],
                $"Street {Guid.CreateVersion7():N}"[..24],
                $"City {Guid.CreateVersion7():N}"[..20],
                $"Province {Guid.CreateVersion7():N}"[..20]
            )
        );

        fixture.Register(() =>
            new CreateBuyerCommand(
                $"Street {Guid.CreateVersion7():N}"[..24],
                $"City {Guid.CreateVersion7():N}"[..20],
                $"Province {Guid.CreateVersion7():N}"[..20]
            )
        );
    }
}
