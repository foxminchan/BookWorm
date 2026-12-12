using BookWorm.Constants.Aspire;
using Dekaf.SchemaRegistry.Avro.Poco;

namespace BookWorm.Contracts;

[IntegrationMessageOwner(ServiceName = Services.Rating, TopicName = "feedback-create")]
[AvroRecord(Name = nameof(FeedbackCreatedIntegrationEvent), Namespace = "bookworm.contracts")]
public sealed partial record FeedbackCreatedIntegrationEvent : IIntegrationEvent
{
    public FeedbackCreatedIntegrationEvent() { }

    public FeedbackCreatedIntegrationEvent(Guid bookId, int rating, Guid feedbackId)
    {
        BookId = bookId;
        Rating = rating;
        FeedbackId = feedbackId;
    }

    [AvroField(Order = 2, Name = "bookId")]
    public Guid BookId { get; init; }

    [AvroField(Order = 3, Name = "rating")]
    public int Rating { get; init; }

    [AvroField(Order = 4, Name = "feedbackId")]
    public Guid FeedbackId { get; init; }

    [AvroField(Order = 0, Name = "id")]
    public Guid Id { get; init; } = Guid.CreateVersion7();

    [AvroField(Order = 1, Name = "creationDate")]
    public DateTime CreationDate { get; init; } = DateTime.UtcNow;
}
