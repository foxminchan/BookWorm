using BookWorm.Constants.Aspire;
using Dekaf.SchemaRegistry.Avro.Poco;

namespace BookWorm.Contracts;

[IntegrationMessageOwner(ServiceName = Services.Basket, TopicName = "abandoned")]
[AvroRecord(Name = nameof(BasketAbandonedIntegrationEvent), Namespace = "bookworm.contracts")]
public sealed partial record BasketAbandonedIntegrationEvent() : IIntegrationEvent
{
    public BasketAbandonedIntegrationEvent(
        Guid basketId,
        string? fullName,
        string? email,
        int itemCount,
        int totalQuantity,
        DateTime lastActivityAtUtc
    )
        : this()
    {
        BasketId = basketId;
        FullName = fullName;
        Email = email;
        ItemCount = itemCount;
        TotalQuantity = totalQuantity;
        LastActivityAtUtc = lastActivityAtUtc;
    }

    [AvroField(Order = 2, Name = "basketId")]
    public Guid BasketId { get; init; }

    [AvroField(Order = 3, Name = "fullName", DefaultJson = "null")]
    public string? FullName { get; init; }

    [AvroField(Order = 4, Name = "email", DefaultJson = "null")]
    public string? Email { get; init; }

    [AvroField(Order = 5, Name = "itemCount")]
    public int ItemCount { get; init; }

    [AvroField(Order = 6, Name = "totalQuantity")]
    public int TotalQuantity { get; init; }

    [AvroField(Order = 7, Name = "lastActivityAtUtc")]
    public DateTime LastActivityAtUtc { get; init; }

    [AvroField(Order = 0, Name = "id")]
    public Guid Id { get; init; } = Guid.CreateVersion7();

    [AvroField(Order = 1, Name = "creationDate")]
    public DateTime CreationDate { get; init; } = DateTime.UtcNow;
}
