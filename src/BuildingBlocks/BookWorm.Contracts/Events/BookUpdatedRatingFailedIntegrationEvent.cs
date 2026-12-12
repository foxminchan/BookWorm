using BookWorm.Constants.Aspire;
using Dekaf.SchemaRegistry.Avro.Poco;

namespace BookWorm.Contracts;

[IntegrationMessageOwner(ServiceName = Services.Catalog, TopicName = "book-update-rating-failed")]
[AvroRecord(
    Name = nameof(BookUpdatedRatingFailedIntegrationEvent),
    Namespace = "bookworm.contracts"
)]
public sealed partial record BookUpdatedRatingFailedIntegrationEvent : IIntegrationEvent
{
    public BookUpdatedRatingFailedIntegrationEvent() { }

    public BookUpdatedRatingFailedIntegrationEvent(Guid feedbackId)
    {
        FeedbackId = feedbackId;
    }

    [AvroField(Order = 2, Name = "feedbackId")]
    public Guid FeedbackId { get; init; }

    [AvroField(Order = 0, Name = "id")]
    public Guid Id { get; init; } = Guid.CreateVersion7();

    [AvroField(Order = 1, Name = "creationDate")]
    public DateTime CreationDate { get; init; } = DateTime.UtcNow;
}
