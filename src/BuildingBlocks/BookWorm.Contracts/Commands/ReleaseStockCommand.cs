using BookWorm.Constants.Aspire;
using Dekaf.SchemaRegistry.Avro.Poco;

namespace BookWorm.Contracts;

[IntegrationMessageOwner(ServiceName = Services.Finance, TopicName = "release-stock")]
[AvroRecord(Name = nameof(ReleaseStockCommand), Namespace = "bookworm.contracts")]
public sealed partial record ReleaseStockCommand() : IIntegrationEvent
{
    public ReleaseStockCommand(Guid orderId, string? itemsJson)
        : this()
    {
        OrderId = orderId;
        ItemsJson = itemsJson;
    }

    [AvroField(Order = 2, Name = "orderId")]
    public Guid OrderId { get; init; }

    [AvroField(Order = 3, Name = "itemsJson", DefaultJson = "null")]
    public string? ItemsJson { get; init; }

    [AvroField(Order = 0, Name = "id")]
    public Guid Id { get; init; } = Guid.CreateVersion7();

    [AvroField(Order = 1, Name = "creationDate")]
    public DateTime CreationDate { get; init; } = DateTime.UtcNow;
}
