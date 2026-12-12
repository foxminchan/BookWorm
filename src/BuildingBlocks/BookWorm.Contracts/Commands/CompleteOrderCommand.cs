using BookWorm.Constants.Aspire;
using Dekaf.SchemaRegistry.Avro.Poco;

namespace BookWorm.Contracts;

[IntegrationMessageOwner(ServiceName = Services.Finance, TopicName = "complete-order")]
[AvroRecord(Name = nameof(CompleteOrderCommand), Namespace = "bookworm.contracts")]
public sealed partial record CompleteOrderCommand : IIntegrationEvent
{
    public CompleteOrderCommand() { }

    public CompleteOrderCommand(Guid orderId, string? fullName, string? email, decimal totalMoney)
    {
        OrderId = orderId;
        FullName = fullName;
        Email = email;
        TotalMoney = totalMoney;
    }

    [AvroField(Order = 2, Name = "orderId")]
    public Guid OrderId { get; init; }

    [AvroField(Order = 3, Name = "fullName", DefaultJson = "null")]
    public string? FullName { get; init; }

    [AvroField(Order = 4, Name = "email", DefaultJson = "null")]
    public string? Email { get; init; }

    [AvroField(Order = 5, Name = "totalMoney", Precision = 18, Scale = 2)]
    public decimal TotalMoney { get; init; }

    [AvroField(Order = 0, Name = "id")]
    public Guid Id { get; init; } = Guid.CreateVersion7();

    [AvroField(Order = 1, Name = "creationDate")]
    public DateTime CreationDate { get; init; } = DateTime.UtcNow;
}
