using BookWorm.Constants.Aspire;
using Dekaf.SchemaRegistry.Avro.Poco;

namespace BookWorm.Contracts;

[IntegrationMessageOwner(ServiceName = Services.Catalog, TopicName = "book-restocked")]
[AvroRecord(Name = nameof(BookRestockedIntegrationEvent), Namespace = "bookworm.contracts")]
public sealed partial record BookRestockedIntegrationEvent() : IIntegrationEvent
{
    public BookRestockedIntegrationEvent(
        Guid bookId,
        string bookName,
        int stockQuantity,
        string? fullName,
        string? email
    )
        : this()
    {
        BookId = bookId;
        BookName = bookName;
        StockQuantity = stockQuantity;
        FullName = fullName;
        Email = email;
    }

    [AvroField(Order = 2, Name = "bookId")]
    public Guid BookId { get; init; }

    [AvroField(Order = 3, Name = "bookName")]
    public string BookName { get; init; } = string.Empty;

    [AvroField(Order = 4, Name = "stockQuantity")]
    public int StockQuantity { get; init; }

    [AvroField(Order = 5, Name = "fullName", DefaultJson = "null")]
    public string? FullName { get; init; }

    [AvroField(Order = 6, Name = "email", DefaultJson = "null")]
    public string? Email { get; init; }

    [AvroField(Order = 0, Name = "id")]
    public Guid Id { get; init; } = Guid.CreateVersion7();

    [AvroField(Order = 1, Name = "creationDate")]
    public DateTime CreationDate { get; init; } = DateTime.UtcNow;
}
