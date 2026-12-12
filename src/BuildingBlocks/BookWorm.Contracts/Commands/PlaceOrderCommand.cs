using BookWorm.Constants.Aspire;
using Dekaf.SchemaRegistry.Avro.Poco;

namespace BookWorm.Contracts;

[IntegrationMessageOwner(ServiceName = Services.Finance, TopicName = "place-order")]
[AvroRecord(Name = nameof(PlaceOrderCommand), Namespace = "bookworm.contracts")]
public sealed partial record PlaceOrderCommand : IIntegrationEvent
{
    public PlaceOrderCommand() { }

    public PlaceOrderCommand(
        Guid basketId,
        string? fullName,
        string? email,
        Guid orderId,
        decimal totalMoney
    )
    {
        BasketId = basketId;
        FullName = fullName;
        Email = email;
        OrderId = orderId;
        TotalMoney = totalMoney;
    }

    [AvroField(Order = 2, Name = "basketId")]
    public Guid BasketId { get; init; }

    [AvroField(Order = 3, Name = "fullName", DefaultJson = "null")]
    public string? FullName { get; init; }

    [AvroField(Order = 4, Name = "email", DefaultJson = "null")]
    public string? Email { get; init; }

    [AvroField(Order = 5, Name = "orderId")]
    public Guid OrderId { get; init; }

    [AvroField(Order = 6, Name = "totalMoney", Precision = 18, Scale = 2)]
    public decimal TotalMoney { get; init; }

    [AvroField(Order = 0, Name = "id")]
    public Guid Id { get; init; } = Guid.CreateVersion7();

    [AvroField(Order = 1, Name = "creationDate")]
    public DateTime CreationDate { get; init; } = DateTime.UtcNow;
}
