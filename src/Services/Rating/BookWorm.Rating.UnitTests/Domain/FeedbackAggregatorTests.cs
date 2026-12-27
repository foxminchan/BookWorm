using BookWorm.Rating.Domain.Events;
using BookWorm.Rating.Domain.Exceptions;
using BookWorm.Rating.Domain.FeedbackAggregator;
using BookWorm.SharedKernel.SeedWork;

namespace BookWorm.Rating.UnitTests.Domain;

public sealed class FeedbackAggregatorTests
{
    [Test]
    public void GivenValidParameters_WhenCreatingFeedback_ThenShouldCreateSuccessfully()
    {
        // Arrange
        var bookId = BookId.From(Guid.CreateVersion7());
        const string firstName = "John";
        const string lastName = "Doe";
        const string comment = "Great book!";
        const int rating = 5;

        // Act
        var feedback = new Feedback(bookId, firstName, lastName, comment, rating);

        // Assert
        feedback.BookId.ShouldBe(bookId);
        feedback.FirstName.ShouldBe(firstName);
        feedback.LastName.ShouldBe(lastName);
        feedback.Comment.ShouldBe(comment);
        feedback.Rating.ShouldBe(rating);
    }

    [Test]
    [Arguments(-1)]
    [Arguments(6)]
    public void GivenInvalidRating_WhenCreatingFeedback_ThenShouldThrowDomainException(
        int invalidRating
    )
    {
        // Arrange
        var bookId = BookId.From(Guid.CreateVersion7());
        const string firstName = "John";
        const string lastName = "Doe";
        const string comment = "Great book!";

        // Act
        var act = () => new Feedback(bookId, firstName, lastName, comment, invalidRating);

        // Assert
        var exception = act.ShouldThrow<RatingDomainException>();
        exception.Message.ShouldBe("Rating must be between 0 and 5.");
    }

    [Test]
    public void GivenNewFeedback_WhenCreating_ThenShouldRegisterFeedbackCreatedEvent()
    {
        // Arrange
        var bookId = BookId.From(Guid.CreateVersion7());
        const int rating = 4;

        // Act
        var feedback = new Feedback(bookId, "John", "Doe", "Good read", rating);

        // Assert
        var domainEvents = feedback.DomainEvents;
        domainEvents.Count.ShouldBe(1);

        var createdEvent = domainEvents.First() as FeedbackCreatedEvent;
        createdEvent.ShouldNotBeNull();
        createdEvent.BookId.ShouldBe((Guid)bookId);
        createdEvent.Rating.ShouldBe(rating);
        createdEvent.FeedbackId.ShouldBe((Guid)feedback.Id);
    }

    [Test]
    public void GivenExistingFeedback_WhenRemoved_ThenShouldRegisterFeedbackDeletedEvent()
    {
        // Arrange
        var bookId = BookId.From(Guid.CreateVersion7());
        const int rating = 3;
        var feedback = new Feedback(bookId, "John", "Doe", "Decent book", rating);

        // Clear the creation event for cleaner testing
        feedback.ClearDomainEvents();

        // Act
        feedback.Remove();

        // Assert
        var domainEvents = feedback.DomainEvents;
        domainEvents.Count.ShouldBe(1);

        var deletedEvent = domainEvents.First() as FeedbackDeletedEvent;
        deletedEvent.ShouldNotBeNull();
        deletedEvent.BookId.ShouldBe((Guid)bookId);
        deletedEvent.Rating.ShouldBe(rating);
        deletedEvent.FeedbackId.ShouldBe((Guid)feedback.Id);
    }

    [Test]
    public void GivenFeedbackWithNullValues_WhenCreating_ThenShouldAcceptNullValues()
    {
        // Arrange
        var bookId = BookId.From(Guid.CreateVersion7());
        const int rating = 2;

        // Act
        var feedback = new Feedback(bookId, null, null, null, rating);

        // Assert
        feedback.BookId.ShouldBe(bookId);
        feedback.FirstName.ShouldBeNull();
        feedback.LastName.ShouldBeNull();
        feedback.Comment.ShouldBeNull();
        feedback.Rating.ShouldBe(rating);
    }

    [Test]
    public void GivenExistingFeedback_WhenAccessingProperties_ThenShouldRespectImmutability()
    {
        // Arrange
        var bookId = BookId.From(Guid.CreateVersion7());
        const string firstName = "John";
        const string lastName = "Doe";
        const string comment = "Great book!";
        const int rating = 5;

        // Act
        var feedback = new Feedback(bookId, firstName, lastName, comment, rating);

        // Assert
        // Verify properties are as expected
        feedback.BookId.ShouldBe(bookId);
        feedback.Rating.ShouldBe(rating);

        // Verify these are private setters (would fail to compile if we tried to set them)
        // This is more of a compilation check than a runtime test
        feedback.ShouldBeAssignableTo<IAggregateRoot>();
    }

    [Test]
    [Arguments(0)]
    [Arguments(5)]
    public void GivenFeedbackWithBoundaryRatings_WhenCreating_ThenShouldHandleCorrectly(
        int boundaryRating
    )
    {
        // Arrange
        var bookId = BookId.From(Guid.CreateVersion7());
        const string firstName = "John";
        const string lastName = "Doe";
        const string comment = "Boundary rating test";

        // Act
        var feedback = new Feedback(bookId, firstName, lastName, comment, boundaryRating);

        // Assert
        feedback.BookId.ShouldBe(bookId);
        feedback.FirstName.ShouldBe(firstName);
        feedback.LastName.ShouldBe(lastName);
        feedback.Comment.ShouldBe(comment);
        feedback.Rating.ShouldBe(boundaryRating);

        // Verify domain event is still registered for boundary values
        var domainEvents = feedback.DomainEvents;
        domainEvents.Count.ShouldBe(1);

        var createdEvent = domainEvents.First() as FeedbackCreatedEvent;
        createdEvent.ShouldNotBeNull();
        createdEvent.BookId.ShouldBe((Guid)bookId);
        createdEvent.Rating.ShouldBe(boundaryRating);
        createdEvent.FeedbackId.ShouldBe((Guid)feedback.Id);
    }

    [Test]
    public void GivenFeedbackWithDomainEvents_WhenClearing_ThenEventsShouldBeEmpty()
    {
        // Arrange
        var bookId = BookId.From(Guid.CreateVersion7());
        const int rating = 4;
        var feedback = new Feedback(bookId, "Jane", "Smith", "Good book", rating);

        // Verify we have domain events initially
        feedback.DomainEvents.Count.ShouldBeGreaterThan(0);

        // Act
        feedback.ClearDomainEvents();

        // Assert
        feedback.DomainEvents.ShouldBeEmpty();
    }

    [Test]
    public void GivenExistingFeedback_WhenRemoving_ThenShouldReturnSameInstance()
    {
        // Arrange
        var bookId = BookId.From(Guid.CreateVersion7());
        const int rating = 3;
        var feedback = new Feedback(bookId, "John", "Doe", "Test feedback", rating);

        // Act
        var result = feedback.Remove();

        // Assert
        result.ShouldBeSameAs(feedback);
    }

    [Test]
    public void GivenExistingFeedback_WhenReverting_ThenShouldRegisterFeedbackRevertedEvent()
    {
        // Arrange
        var bookId = BookId.From(Guid.CreateVersion7());
        var feedback = new Feedback(bookId, "John", "Doe", "Test feedback", 4);
        feedback.ClearDomainEvents();

        // Act
        var result = feedback.Revert();

        // Assert
        result.ShouldBeSameAs(feedback);
        feedback.DomainEvents.Count.ShouldBe(1);
        var revertedEvent = feedback.DomainEvents.Single() as FeedbackRevertedEvent;
        revertedEvent.ShouldNotBeNull();
        revertedEvent.BookId.ShouldBe((Guid)bookId);
    }

    [Test]
    public void GivenPendingFeedback_WhenCreating_ThenShouldRegisterModerationRequestedEvent()
    {
        // Arrange
        var bookId = BookId.From(Guid.CreateVersion7());

        // Act
        var feedback = new Feedback(
            bookId,
            "John",
            "Doe",
            "Needs review",
            4,
            moderationStatus: ModerationStatus.Pending
        );

        // Assert
        feedback.ModerationStatus.ShouldBe(ModerationStatus.Pending);
        feedback.DomainEvents.OfType<FeedbackCreatedEvent>().ShouldBeEmpty();
        var moderationEvent = feedback
            .DomainEvents.OfType<FeedbackModerationRequestedEvent>()
            .Single();
        moderationEvent.BookId.ShouldBe((Guid)bookId);
        moderationEvent.FeedbackId.ShouldBe((Guid)feedback.Id);
    }

    [Test]
    public void GivenApprovedFeedback_WhenRejecting_ThenShouldRegisterDeletedAndModeratedEvents()
    {
        // Arrange
        var bookId = BookId.From(Guid.CreateVersion7());
        var feedback = new Feedback(bookId, "John", "Doe", "Test feedback", 4);
        feedback.ClearDomainEvents();

        // Act
        feedback.RejectModeration("Policy violation");

        // Assert
        feedback.ModerationStatus.ShouldBe(ModerationStatus.Rejected);
        feedback.ModerationReason.ShouldBe("Policy violation");
        feedback.DomainEvents.OfType<FeedbackDeletedEvent>().ShouldHaveSingleItem();
        feedback.DomainEvents.OfType<FeedbackModeratedEvent>().ShouldHaveSingleItem();
    }

    [Test]
    public void GivenApprovedFeedback_WhenFlagging_ThenShouldRegisterDeletedAndModeratedEvents()
    {
        // Arrange
        var bookId = BookId.From(Guid.CreateVersion7());
        var feedback = new Feedback(bookId, "John", "Doe", "Test feedback", 4);
        feedback.ClearDomainEvents();

        // Act
        feedback.FlagModeration("Reported by user");

        // Assert
        feedback.ModerationStatus.ShouldBe(ModerationStatus.Flagged);
        feedback.ModerationReason.ShouldBe("Reported by user");
        feedback.DomainEvents.OfType<FeedbackDeletedEvent>().ShouldHaveSingleItem();
        feedback.DomainEvents.OfType<FeedbackModeratedEvent>().ShouldHaveSingleItem();
    }

    [Test]
    public void GivenAlreadyFlaggedFeedback_WhenFlaggingAgain_ThenShouldBeIdempotent()
    {
        // Arrange
        var bookId = BookId.From(Guid.CreateVersion7());
        var feedback = new Feedback(
            bookId,
            "John",
            "Doe",
            "Test feedback",
            4,
            moderationStatus: ModerationStatus.Pending
        );
        feedback.FlagModeration("Initial reason");
        feedback.ClearDomainEvents();

        // Act
        feedback.FlagModeration("Second reason");

        // Assert
        feedback.ModerationStatus.ShouldBe(ModerationStatus.Flagged);
        feedback.ModerationReason.ShouldBe("Initial reason");
        feedback.DomainEvents.ShouldBeEmpty();
    }

    [Test]
    public void GivenAlreadyApprovedFeedback_WhenApprovingAgain_ThenShouldReturnSameInstanceWithoutEvents()
    {
        // Arrange
        var bookId = BookId.From(Guid.CreateVersion7());
        var feedback = new Feedback(bookId, "John", "Doe", "Test feedback", 4);
        feedback.ClearDomainEvents();

        // Act
        var result = feedback.ApproveModeration();

        // Assert
        result.ShouldBeSameAs(feedback);
        feedback.ModerationStatus.ShouldBe(ModerationStatus.Approved);
        feedback.DomainEvents.ShouldBeEmpty();
    }

    [Test]
    public void GivenAlreadyRejectedFeedback_WhenRejectingAgain_ThenShouldReturnSameInstanceWithoutEvents()
    {
        // Arrange
        var bookId = BookId.From(Guid.CreateVersion7());
        var feedback = new Feedback(
            bookId,
            "John",
            "Doe",
            "Test feedback",
            4,
            moderationStatus: ModerationStatus.Pending
        );
        feedback.RejectModeration("Initial reason");
        feedback.ClearDomainEvents();

        // Act
        var result = feedback.RejectModeration("Second reason");

        // Assert
        result.ShouldBeSameAs(feedback);
        feedback.ModerationStatus.ShouldBe(ModerationStatus.Rejected);
        feedback.ModerationReason.ShouldBe("Initial reason");
        feedback.DomainEvents.ShouldBeEmpty();
    }
}
