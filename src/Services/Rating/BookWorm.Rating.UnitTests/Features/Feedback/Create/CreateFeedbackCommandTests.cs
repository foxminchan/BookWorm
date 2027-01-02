using System.Reflection;
using System.Security.Claims;
using BookWorm.Rating.Domain.AggregatesModel.FeedbackAggregate;
using BookWorm.Rating.Domain.AggregatesModel.VerifiedPurchaseAggregate;
using BookWorm.Rating.Domain.ValueObjects;
using BookWorm.Rating.Features.Feedback.Create;
using BookWorm.SharedKernel.SeedWork;
using FeedbackEntity = BookWorm.Rating.Domain.AggregatesModel.FeedbackAggregate.Feedback;

namespace BookWorm.Rating.UnitTests.Features.Feedback.Create;

internal sealed class CreateFeedbackCommandTests
{
    private static CreateFeedbackHandler CreateHandler(
        Mock<IFeedbackRepository> repositoryMock,
        Mock<IVerifiedPurchaseRepository> verifiedPurchaseRepositoryMock,
        Mock<ClaimsPrincipal> claimsPrincipalMock,
        UserId? userId
    )
    {
        repositoryMock
            .Setup(r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        claimsPrincipalMock
            .Setup(x => x.FindFirst(ClaimTypes.NameIdentifier))
            .Returns(
                userId is not null
                    ? new Claim(ClaimTypes.NameIdentifier, userId.Value.ToString())
                    : null
            );

        return new(
            repositoryMock.Object,
            verifiedPurchaseRepositoryMock.Object,
            claimsPrincipalMock.Object
        );
    }

    private static FeedbackEntity CreateFeedbackFromCommand(
        CreateFeedbackCommand command,
        UserId userId
    )
    {
        return new(
            BookId.From(command.BookId),
            command.FirstName,
            command.LastName,
            command.Comment,
            command.Rating,
            userId
        );
    }

    [Test]
    [RatingAutoDataSource]
    internal async Task GivenValidCommand_WhenHandlingCreateFeedback_ThenShouldAddToRepositoryAndSaveChanges(
        [Frozen] Mock<IFeedbackRepository> repositoryMock,
        [Frozen] Mock<IVerifiedPurchaseRepository> verifiedPurchaseRepositoryMock,
        Mock<ClaimsPrincipal> claimsPrincipalMock,
        CreateFeedbackCommand command,
        UserId userId,
        Guid expectedId
    )
    {
        // Arrange
        var handler = CreateHandler(
            repositoryMock,
            verifiedPurchaseRepositoryMock,
            claimsPrincipalMock,
            userId
        );
        var feedbackWithId = CreateFeedbackFromCommand(command, userId);

        typeof(Entity<FeedbackId>)
            .GetProperty(
                nameof(Entity<>.Id),
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly
            )!
            .SetValue(feedbackWithId, FeedbackId.From(expectedId));

        repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<FeedbackEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(feedbackWithId);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.ShouldBe(FeedbackId.From(expectedId));
        repositoryMock.Verify(
            r =>
                r.AddAsync(
                    It.Is<FeedbackEntity>(f =>
                        f.BookId == command.BookId
                        && f.UserId == userId
                        && f.FirstName == command.FirstName
                        && f.LastName == command.LastName
                        && f.Comment == command.Comment
                        && f.Rating == command.Rating
                    ),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
        repositoryMock.Verify(
            r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    [RatingAutoDataSource]
    internal async Task GivenValidCommand_WhenHandlingCreateFeedback_ThenShouldReturnCorrectId(
        [Frozen] Mock<IFeedbackRepository> repositoryMock,
        [Frozen] Mock<IVerifiedPurchaseRepository> verifiedPurchaseRepositoryMock,
        Mock<ClaimsPrincipal> claimsPrincipalMock,
        CreateFeedbackCommand command,
        UserId userId,
        Guid expectedId
    )
    {
        // Arrange
        var handler = CreateHandler(
            repositoryMock,
            verifiedPurchaseRepositoryMock,
            claimsPrincipalMock,
            userId
        );
        var feedback = CreateFeedbackFromCommand(command, userId);

        typeof(Entity<FeedbackId>)
            .GetProperty(
                nameof(Entity<>.Id),
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly
            )!
            .SetValue(feedback, FeedbackId.From(expectedId));

        repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<FeedbackEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(feedback);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.ShouldBe(FeedbackId.From(expectedId));

        repositoryMock.Verify(
            r => r.AddAsync(It.IsAny<FeedbackEntity>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
        repositoryMock.Verify(
            r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    [RatingAutoDataSource]
    internal async Task GivenValidCommand_WhenHandlingCreateFeedback_ThenShouldCreateCorrectFeedbackEntity(
        [Frozen] Mock<IFeedbackRepository> repositoryMock,
        [Frozen] Mock<IVerifiedPurchaseRepository> verifiedPurchaseRepositoryMock,
        Mock<ClaimsPrincipal> claimsPrincipalMock,
        CreateFeedbackCommand command,
        UserId userId
    )
    {
        // Arrange
        var handler = CreateHandler(
            repositoryMock,
            verifiedPurchaseRepositoryMock,
            claimsPrincipalMock,
            userId
        );
        FeedbackEntity? capturedFeedback = null;

        repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<FeedbackEntity>(), It.IsAny<CancellationToken>()))
            .Callback<FeedbackEntity, CancellationToken>((f, _) => capturedFeedback = f)
            .ReturnsAsync(CreateFeedbackFromCommand(command, userId));

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        capturedFeedback.ShouldNotBeNull();
        capturedFeedback.BookId.ShouldBe(BookId.From(command.BookId));
        capturedFeedback.UserId.ShouldBe(userId);
        capturedFeedback.FirstName.ShouldBe(command.FirstName);
        capturedFeedback.LastName.ShouldBe(command.LastName);
        capturedFeedback.Comment.ShouldBe(command.Comment);
        capturedFeedback.Rating.ShouldBe(command.Rating);

        repositoryMock.Verify(
            x => x.AddAsync(It.IsAny<FeedbackEntity>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
        repositoryMock.Verify(
            r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    [RatingAutoDataSource]
    internal async Task GivenUnauthenticatedUser_WhenHandlingCreateFeedback_ThenShouldThrowUnauthorizedAccessException(
        [Frozen] Mock<IFeedbackRepository> repositoryMock,
        [Frozen] Mock<IVerifiedPurchaseRepository> verifiedPurchaseRepositoryMock,
        Mock<ClaimsPrincipal> claimsPrincipalMock,
        CreateFeedbackCommand command
    )
    {
        // Arrange
        var handler = CreateHandler(
            repositoryMock,
            verifiedPurchaseRepositoryMock,
            claimsPrincipalMock,
            null
        );

        // Act
        var act = async () => await handler.Handle(command, CancellationToken.None);

        // Assert
        var exception = await act.ShouldThrowAsync<UnauthorizedAccessException>();
        exception.Message.ShouldBe("User is not authenticated.");
        repositoryMock.Verify(
            r => r.AddAsync(It.IsAny<FeedbackEntity>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    [RatingAutoDataSource]
    internal async Task GivenVerifiedPurchase_WhenHandlingCreateFeedback_ThenShouldMarkFeedbackAsVerified(
        [Frozen] Mock<IFeedbackRepository> repositoryMock,
        [Frozen] Mock<IVerifiedPurchaseRepository> verifiedPurchaseRepositoryMock,
        Mock<ClaimsPrincipal> claimsPrincipalMock,
        CreateFeedbackCommand command,
        UserId userId
    )
    {
        // Arrange
        var handler = CreateHandler(
            repositoryMock,
            verifiedPurchaseRepositoryMock,
            claimsPrincipalMock,
            userId
        );
        FeedbackEntity? capturedFeedback = null;

        verifiedPurchaseRepositoryMock
            .Setup(r =>
                r.ExistsAsync(BookId.From(command.BookId), userId, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(true);

        repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<FeedbackEntity>(), It.IsAny<CancellationToken>()))
            .Callback<FeedbackEntity, CancellationToken>((f, _) => capturedFeedback = f)
            .ReturnsAsync(CreateFeedbackFromCommand(command, userId));

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        capturedFeedback.ShouldNotBeNull();
        capturedFeedback.IsVerifiedPurchase.ShouldBeTrue();
    }

    [Test]
    [RatingAutoDataSource]
    internal async Task GivenNoVerifiedPurchase_WhenHandlingCreateFeedback_ThenShouldMarkFeedbackAsUnverified(
        [Frozen] Mock<IFeedbackRepository> repositoryMock,
        [Frozen] Mock<IVerifiedPurchaseRepository> verifiedPurchaseRepositoryMock,
        Mock<ClaimsPrincipal> claimsPrincipalMock,
        CreateFeedbackCommand command,
        UserId userId
    )
    {
        // Arrange
        var handler = CreateHandler(
            repositoryMock,
            verifiedPurchaseRepositoryMock,
            claimsPrincipalMock,
            userId
        );
        FeedbackEntity? capturedFeedback = null;

        verifiedPurchaseRepositoryMock
            .Setup(r =>
                r.ExistsAsync(BookId.From(command.BookId), userId, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(false);

        repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<FeedbackEntity>(), It.IsAny<CancellationToken>()))
            .Callback<FeedbackEntity, CancellationToken>((f, _) => capturedFeedback = f)
            .ReturnsAsync(CreateFeedbackFromCommand(command, userId));

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        capturedFeedback.ShouldNotBeNull();
        capturedFeedback.IsVerifiedPurchase.ShouldBeFalse();
    }
}
