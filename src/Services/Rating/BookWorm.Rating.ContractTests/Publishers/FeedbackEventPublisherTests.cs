using BookWorm.Contracts;
using BookWorm.Rating.Domain.Events;
using BookWorm.Rating.Infrastructure.Services;
using BookWorm.Testing.Pact;

namespace BookWorm.Rating.ContractTests.Publishers;

[Category("PactProvider")]
public sealed class FeedbackEventPublisherTests
{
    private static readonly Guid _messageId = Guid.Parse("0194e8a0-0000-7000-8000-000000000052");
    private static readonly Guid _bookId = Guid.Parse("0194e8a0-0000-7000-8000-000000000053");
    private static readonly Guid _feedbackId = Guid.Parse("0194e8a0-0000-7000-8000-000000000054");
    private static readonly DateTime _creationDate = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Test]
    public void GivenFeedbackDomainEvents_WhenMapped_ThenShouldMatchProviderContracts()
    {
        // Arrange
        var mapper = new EventMapper();

        // Act & Assert
        PactTests.Helper.VerifyProviderMessages(
            "Rating",
            new Dictionary<string, Func<object>>
            {
                [PactTestHelper.GetMessageDescription<FeedbackCreatedIntegrationEvent>()] = () =>
                    (FeedbackCreatedIntegrationEvent)
                        mapper.MapToIntegrationEvent(
                            new FeedbackCreatedEvent(_bookId, 4, _feedbackId)
                        ) with
                    {
                        Id = _messageId,
                        CreationDate = _creationDate,
                    },
                [PactTestHelper.GetMessageDescription<FeedbackDeletedIntegrationEvent>()] = () =>
                    (FeedbackDeletedIntegrationEvent)
                        mapper.MapToIntegrationEvent(
                            new FeedbackDeletedEvent(_bookId, 5, _feedbackId)
                        ) with
                    {
                        Id = _messageId,
                        CreationDate = _creationDate,
                    },
            }
        );
    }
}
