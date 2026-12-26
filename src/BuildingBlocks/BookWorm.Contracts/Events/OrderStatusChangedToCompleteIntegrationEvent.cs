using BookWorm.Constants.Aspire;
using Dekaf.SchemaRegistry.Avro.Poco;

namespace BookWorm.Contracts;

[IntegrationMessageOwner(
    ServiceName = Services.Ordering,
    TopicName = "order-status-change-to-complete"
)]
[AvroRecord(
    Name = nameof(OrderStatusChangedToCompleteIntegrationEvent),
    Namespace = "bookworm.contracts"
)]
public sealed partial record OrderStatusChangedToCompleteIntegrationEvent() : IIntegrationEvent
{
    public OrderStatusChangedToCompleteIntegrationEvent(
        Guid orderId,
        Guid basketId,
        string? fullName,
        string? email,
        decimal totalMoney,
        string? itemsJson = null
    )
        : this()
    {
        OrderId = orderId;
        BasketId = basketId;
        FullName = fullName;
        Email = email;
        TotalMoney = totalMoney;
        ItemsJson = itemsJson;
    }

    [AvroField(Order = 2, Name = "orderId")]
    public Guid OrderId { get; init; }

    [AvroField(Order = 3, Name = "basketId")]
    public Guid BasketId { get; init; }

    [AvroField(Order = 4, Name = "fullName", DefaultJson = "null")]
    public string? FullName { get; init; }

    [AvroField(Order = 5, Name = "email", DefaultJson = "null")]
    public string? Email { get; init; }

    [AvroField(Order = 6, Name = "totalMoney", Precision = 18, Scale = 2)]
    public decimal TotalMoney { get; init; }

    [AvroField(Order = 7, Name = "itemsJson", DefaultJson = "null")]
    public string? ItemsJson { get; init; }

    [AvroField(Order = 0, Name = "id")]
    public Guid Id { get; init; } = Guid.CreateVersion7();

    [AvroField(Order = 1, Name = "creationDate")]
    public DateTime CreationDate { get; init; } = DateTime.UtcNow;
}
