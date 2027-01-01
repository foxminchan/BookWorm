namespace BookWorm.Basket.Domain;

public sealed class BasketItem()
{
    public BasketItem([StringSyntax(StringSyntaxAttribute.GuidFormat)] string id, int quantity)
        : this()
    {
        Id = id;
        Quantity =
            quantity > 0
                ? quantity
                : throw new BasketDomainException("Quantity must be greater than zero.");
    }

    [DisallowNull]
    public string? Id { get; private set; }

    public int Quantity { get; }
}
