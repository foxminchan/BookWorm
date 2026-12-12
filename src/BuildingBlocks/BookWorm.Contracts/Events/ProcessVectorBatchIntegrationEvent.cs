using BookWorm.Constants.Aspire;
using Dekaf.SchemaRegistry.Avro.Poco;

namespace BookWorm.Contracts;

[IntegrationMessageOwner(
    ServiceName = Services.Scheduler,
    TopicName = "process-vector-batch",
    AppendPrefix = false
)]
[AvroRecord(Name = nameof(ProcessVectorBatchIntegrationEvent), Namespace = "bookworm.contracts")]
public sealed partial record ProcessVectorBatchIntegrationEvent : IIntegrationEvent
{
    [AvroField(Order = 0, Name = "id")]
    public Guid Id { get; init; } = Guid.CreateVersion7();

    [AvroField(Order = 1, Name = "creationDate")]
    public DateTime CreationDate { get; init; } = DateTime.UtcNow;
}
