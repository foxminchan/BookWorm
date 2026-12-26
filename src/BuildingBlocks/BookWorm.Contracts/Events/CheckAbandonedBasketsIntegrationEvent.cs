using BookWorm.Constants.Aspire;
using Dekaf.SchemaRegistry.Avro.Poco;

namespace BookWorm.Contracts;

[IntegrationMessageOwner(
    ServiceName = Services.Scheduler,
    TopicName = "check-abandoned-baskets",
    AppendPrefix = false
)]
[AvroRecord(Name = nameof(CheckAbandonedBasketsIntegrationEvent), Namespace = "bookworm.contracts")]
public sealed partial record CheckAbandonedBasketsIntegrationEvent : IIntegrationEvent
{
    [AvroField(Order = 0, Name = "id")]
    public Guid Id { get; init; } = Guid.CreateVersion7();

    [AvroField(Order = 1, Name = "creationDate")]
    public DateTime CreationDate { get; init; } = DateTime.UtcNow;
}
