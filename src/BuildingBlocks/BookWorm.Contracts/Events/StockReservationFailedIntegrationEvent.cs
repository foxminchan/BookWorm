using BookWorm.Constants.Aspire;
using Dekaf.SchemaRegistry.Avro.Poco;

namespace BookWorm.Contracts;

[IntegrationMessageOwner(ServiceName = Services.Catalog, TopicName = "stock-reservation-failed")]
[AvroRecord(
    Name = nameof(StockReservationFailedIntegrationEvent),
    Namespace = "bookworm.contracts"
)]
public sealed partial record StockReservationFailedIntegrationEvent() : IIntegrationEvent
{
    public StockReservationFailedIntegrationEvent(
        Guid orderId,
        Guid basketId,
        string? email,
        decimal totalMoney,
        string? reason = null
    )
        : this()
    {
        OrderId = orderId;
        BasketId = basketId;
        Email = email;
        TotalMoney = totalMoney;
        Reason = reason;
    }

    [AvroField(Order = 0, Name = "id")]
    public Guid Id { get; init; } = Guid.CreateVersion7();

    [AvroField(Order = 1, Name = "creationDate")]
    public DateTime CreationDate { get; init; } = DateTime.UtcNow;

    [AvroField(Order = 2, Name = "orderId")]
    public Guid OrderId { get; init; }

    [AvroField(Order = 3, Name = "basketId")]
    public Guid BasketId { get; init; }

    [AvroField(Order = 4, Name = "email", DefaultJson = "null")]
    public string? Email { get; init; }

    [AvroField(Order = 5, Name = "totalMoney", Precision = 18, Scale = 2)]
    public decimal TotalMoney { get; init; }

    [AvroField(Order = 6, Name = "reason", DefaultJson = "null")]
    public string? Reason { get; init; }
}
