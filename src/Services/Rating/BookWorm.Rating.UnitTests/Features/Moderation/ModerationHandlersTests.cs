using BookWorm.Chassis.Exceptions;
using BookWorm.Rating.Domain.FeedbackAggregator;
using BookWorm.Rating.Domain.FeedbackAggregator.Specifications;
using BookWorm.Rating.Features.Moderation.Approve;
using BookWorm.Rating.Features.Moderation.List;
using BookWorm.Rating.Features.Moderation.Reject;
using FeedbackEntity = BookWorm.Rating.Domain.FeedbackAggregator.Feedback;

namespace BookWorm.Rating.UnitTests.Features.Moderation;

public sealed class ModerationHandlersTests
{
    private readonly Mock<IFeedbackRepository> _repositoryMock;

    public ModerationHandlersTests()
    {
        _repositoryMock = new();
        _repositoryMock
            .Setup(r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
    }

    [Test]
    public async Task GivenFlaggedFeedback_WhenApproving_ThenShouldSetApprovedAndSave()
    {
        // Arrange
        var feedback = new FeedbackEntity(
            BookId.From(Guid.CreateVersion7()),
            "Jane",
            "Doe",
            "Fairly critical but valid.",
            2,
            moderationStatus: ModerationStatus.Pending
        );
        feedback.FlagModeration("False positive");
        feedback.ClearDomainEvents();

        _repositoryMock
            .Setup(r => r.GetByIdAsync((Guid)feedback.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(feedback);

        var handler = new ApproveFeedbackHandler(_repositoryMock.Object);

        // Act
        await handler.Handle(new(feedback.Id), CancellationToken.None);

        // Assert
        feedback.ModerationStatus.ShouldBe(ModerationStatus.Approved);
        feedback.ModerationReason.ShouldBeNull();
        _repositoryMock.Verify(
            r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    public async Task GivenMissingFeedback_WhenApproving_ThenShouldThrowNotFound()
    {
        // Arrange
        var id = FeedbackId.From(Guid.CreateVersion7());
        _repositoryMock
            .Setup(r => r.GetByIdAsync((Guid)id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((FeedbackEntity?)null);

        var handler = new ApproveFeedbackHandler(_repositoryMock.Object);

        // Act & Assert
        await Should.ThrowAsync<NotFoundException>(async () =>
            await handler.Handle(new(id), CancellationToken.None)
        );
    }

    [Test]
    public async Task GivenFlaggedFeedback_WhenRejecting_ThenShouldSetRejectedWithReason()
    {
        // Arrange
        var feedback = new FeedbackEntity(
            BookId.From(Guid.CreateVersion7()),
            "Bad",
            "Actor",
            "Spam link",
            1,
            moderationStatus: ModerationStatus.Pending
        );
        feedback.FlagModeration("AI flagged as spam");
        feedback.ClearDomainEvents();

        _repositoryMock
            .Setup(r => r.GetByIdAsync((Guid)feedback.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(feedback);

        var handler = new RejectFeedbackHandler(_repositoryMock.Object);

        // Act
        await handler.Handle(new(feedback.Id, Body: new("Confirmed spam")), CancellationToken.None);

        // Assert
        feedback.ModerationStatus.ShouldBe(ModerationStatus.Rejected);
        feedback.ModerationReason.ShouldBe("Confirmed spam");
        _repositoryMock.Verify(
            r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    public async Task GivenFlaggedReviews_WhenListingModerationQueue_ThenShouldReturnPagedDtos()
    {
        // Arrange
        var bookId = Guid.CreateVersion7();
        var summary = new FeedbackSummary(
            Guid.CreateVersion7(),
            "Jane",
            "Doe",
            "Flagged comment",
            1,
            bookId,
            false,
            ModerationStatus.Flagged,
            "Off-topic"
        );

        _repositoryMock
            .Setup(r =>
                r.ListSummariesAsync(It.IsAny<FeedbackFilterSpec>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync([summary]);
        _repositoryMock
            .Setup(r => r.CountAsync(It.IsAny<FeedbackFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var handler = new ListModerationQueueHandler(_repositoryMock.Object);

        // Act
        var result = await handler.Handle(
            new(ModerationStatus.Flagged, 1, 10),
            CancellationToken.None
        );

        // Assert
        result.Count.ShouldBe(1);
        result.TotalItems.ShouldBe(1);
        result[0].ModerationStatus.ShouldBe(ModerationStatus.Flagged);
        result[0].ModerationReason.ShouldBe("Off-topic");
    }
}
