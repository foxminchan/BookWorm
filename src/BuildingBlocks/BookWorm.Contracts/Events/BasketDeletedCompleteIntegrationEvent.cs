using BookWorm.Constants.Aspire;
using Dekaf.SchemaRegistry.Avro.Poco;

namespace BookWorm.Contracts;

[IntegrationMessageOwner(ServiceName = Services.Basket, TopicName = "delete-complete")]
[AvroRecord(Name = nameof(BasketDeletedCompleteIntegrationEvent), Namespace = "bookworm.contracts")]
public sealed partial record BasketDeletedCompleteIntegrationEvent : IIntegrationEvent
{
    public BasketDeletedCompleteIntegrationEvent() { }

    public BasketDeletedCompleteIntegrationEvent(Guid orderId, Guid basketId, decimal totalMoney)
    {
        OrderId = orderId;
        BasketId = basketId;
        TotalMoney = totalMoney;
    }

    [AvroField(Order = 2, Name = "orderId")]
    public Guid OrderId { get; init; }

    [AvroField(Order = 3, Name = "basketId")]
    public Guid BasketId { get; init; }

    [AvroField(Order = 4, Name = "totalMoney", Precision = 18, Scale = 2)]
    public decimal TotalMoney { get; init; }

    [AvroField(Order = 0, Name = "id")]
    public Guid Id { get; init; } = Guid.CreateVersion7();

    [AvroField(Order = 1, Name = "creationDate")]
    public DateTime CreationDate { get; init; } = DateTime.UtcNow;
}
