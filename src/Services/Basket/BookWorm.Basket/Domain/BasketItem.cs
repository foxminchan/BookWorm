using System.ComponentModel.DataAnnotations;

namespace BookWorm.Basket.Domain;

public sealed class BasketItem() : IValidatableObject
{
    public BasketItem([StringSyntax(StringSyntaxAttribute.GuidFormat)] string id, int quantity)
        : this()
    {
        Id = id;
        Quantity = quantity;
    }

    [DisallowNull]
    public string? Id { get; private set; }

    public int Quantity { get; }

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Quantity <= 0)
        {
            yield return new("Quantity must be greater than zero.", [nameof(Quantity)]);
        }
    }
}
