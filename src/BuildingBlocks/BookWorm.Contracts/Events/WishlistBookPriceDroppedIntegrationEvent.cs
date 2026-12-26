using BookWorm.Constants.Aspire;
using Dekaf.SchemaRegistry.Avro.Poco;

namespace BookWorm.Contracts;

[IntegrationMessageOwner(ServiceName = Services.Basket, TopicName = "wishlist-price-dropped")]
[AvroRecord(
    Name = nameof(WishlistBookPriceDroppedIntegrationEvent),
    Namespace = "bookworm.contracts"
)]
public sealed partial record WishlistBookPriceDroppedIntegrationEvent() : IIntegrationEvent
{
    public WishlistBookPriceDroppedIntegrationEvent(
        Guid bookId,
        string bookName,
        decimal previousPrice,
        decimal newPrice,
        string? fullName,
        string? email
    )
        : this()
    {
        BookId = bookId;
        BookName = bookName;
        PreviousPrice = previousPrice;
        NewPrice = newPrice;
        FullName = fullName;
        Email = email;
    }

    [AvroField(Order = 2, Name = "bookId")]
    public Guid BookId { get; init; }

    [AvroField(Order = 3, Name = "bookName")]
    public string BookName { get; init; } = string.Empty;

    [AvroField(Order = 4, Name = "previousPrice", Precision = 18, Scale = 2)]
    public decimal PreviousPrice { get; init; }

    [AvroField(Order = 5, Name = "newPrice", Precision = 18, Scale = 2)]
    public decimal NewPrice { get; init; }

    [AvroField(Order = 6, Name = "fullName", DefaultJson = "null")]
    public string? FullName { get; init; }

    [AvroField(Order = 7, Name = "email", DefaultJson = "null")]
    public string? Email { get; init; }

    [AvroField(Order = 0, Name = "id")]
    public Guid Id { get; init; } = Guid.CreateVersion7();

    [AvroField(Order = 1, Name = "creationDate")]
    public DateTime CreationDate { get; init; } = DateTime.UtcNow;
}
