namespace BookWorm.Ordering.Domain.AggregatesModel.BuyerAggregate;

public readonly record struct Address : IValueObject
{
    public Address(string? street, string? city, string? province)
    {
        Street = !string.IsNullOrWhiteSpace(street)
            ? street
            : throw new OrderingDomainException("Street is required");
        City = !string.IsNullOrWhiteSpace(city)
            ? city
            : throw new OrderingDomainException("City is required");
        Province = !string.IsNullOrWhiteSpace(province)
            ? province
            : throw new OrderingDomainException("Province is required");
    }

    public string Street { get; }
    public string City { get; }
    public string Province { get; }

    /// <inheritdoc />
    public override string ToString()
    {
        return $"{Street}, {City}, {Province}";
    }
}
