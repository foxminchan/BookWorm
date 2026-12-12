using BookWorm.Constants.Aspire;
using Dekaf.SchemaRegistry.Avro.Poco;

namespace BookWorm.Contracts;

[IntegrationMessageOwner(ServiceName = Services.Finance, TopicName = "delete-basket-complete")]
[AvroRecord(Name = nameof(DeleteBasketCompleteCommand), Namespace = "bookworm.contracts")]
public sealed partial record DeleteBasketCompleteCommand : IIntegrationEvent
{
    public DeleteBasketCompleteCommand() { }

    public DeleteBasketCompleteCommand(Guid orderId, decimal totalMoney)
    {
        OrderId = orderId;
        TotalMoney = totalMoney;
    }

    [AvroField(Order = 2, Name = "orderId")]
    public Guid OrderId { get; init; }

    [AvroField(Order = 3, Name = "totalMoney", Precision = 18, Scale = 2)]
    public decimal TotalMoney { get; init; }

    [AvroField(Order = 0, Name = "id")]
    public Guid Id { get; init; } = Guid.CreateVersion7();

    [AvroField(Order = 1, Name = "creationDate")]
    public DateTime CreationDate { get; init; } = DateTime.UtcNow;
}
