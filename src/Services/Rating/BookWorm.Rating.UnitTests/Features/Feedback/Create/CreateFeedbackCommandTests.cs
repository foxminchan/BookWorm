using System.Reflection;
using System.Security.Claims;
using BookWorm.Rating.Domain.AggregatesModel.FeedbackAggregate;
using BookWorm.Rating.Domain.AggregatesModel.VerifiedPurchaseAggregate;
using BookWorm.Rating.Domain.ValueObjects;
using BookWorm.Rating.Features.Feedback.Create;
using BookWorm.SharedKernel.SeedWork;
using FeedbackEntity = BookWorm.Rating.Domain.AggregatesModel.FeedbackAggregate.Feedback;

namespace BookWorm.Rating.UnitTests.Features.Feedback.Create;

public sealed class CreateFeedbackCommandTests
{
    private readonly Mock<ClaimsPrincipal> _claimsPrincipalMock;
    private readonly CreateFeedbackCommandFaker _faker;
    private readonly CreateFeedbackHandler _handler;
    private readonly Mock<IFeedbackRepository> _repositoryMock;
    private readonly UserId _userId;
    private readonly Mock<IVerifiedPurchaseRepository> _verifiedPurchaseRepositoryMock;

    public CreateFeedbackCommandTests()
    {
        _userId = UserId.From(Guid.CreateVersion7());
        _repositoryMock = new();
        _verifiedPurchaseRepositoryMock = new();
        _claimsPrincipalMock = new();
        _claimsPrincipalMock
            .Setup(x => x.FindFirst(ClaimTypes.NameIdentifier))
            .Returns(new Claim(ClaimTypes.NameIdentifier, _userId.ToString()));

        _handler = new(
            _repositoryMock.Object,
            _verifiedPurchaseRepositoryMock.Object,
            _claimsPrincipalMock.Object
        );
        _faker = new();

        _repositoryMock
            .Setup(r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
    }

    private FeedbackEntity CreateFeedbackFromCommand(CreateFeedbackCommand command)
    {
        return new(
            BookId.From(command.BookId),
            command.FirstName,
            command.LastName,
            command.Comment,
            command.Rating,
            _userId
        );
    }

    [Test]
    public async Task GivenValidCommand_WhenHandlingCreateFeedback_ThenShouldAddToRepositoryAndSaveChanges()
    {
        // Arrange
        var command = _faker.Generate();

        var feedbackWithId = CreateFeedbackFromCommand(command);

        // Set a known ID for verification
        var expectedId = Guid.CreateVersion7();

        // Use reflection to set the ID since it's likely not directly settable
        typeof(Entity<FeedbackId>)
            .GetProperty(
                nameof(Entity<>.Id),
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly
            )!
            .SetValue(feedbackWithId, FeedbackId.From(expectedId));

        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<FeedbackEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(feedbackWithId);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.ShouldBe(FeedbackId.From(expectedId));
        _repositoryMock.Verify(
            r =>
                r.AddAsync(
                    It.Is<FeedbackEntity>(f =>
                        f.BookId == command.BookId
                        && f.UserId == _userId
                        && f.FirstName == command.FirstName
                        && f.LastName == command.LastName
                        && f.Comment == command.Comment
                        && f.Rating == command.Rating
                    ),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
        _repositoryMock.Verify(
            r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    public async Task GivenValidCommand_WhenHandlingCreateFeedback_ThenShouldReturnCorrectId()
    {
        // Arrange
        var command = _faker.Generate();
        var expectedId = Guid.CreateVersion7();
        var feedback = CreateFeedbackFromCommand(command);

        // Use reflection to set the ID since it's likely not directly settable
        typeof(Entity<FeedbackId>)
            .GetProperty(
                nameof(Entity<>.Id),
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly
            )!
            .SetValue(feedback, FeedbackId.From(expectedId));

        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<FeedbackEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(feedback);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.ShouldBe(FeedbackId.From(expectedId));

        _repositoryMock.Verify(
            r => r.AddAsync(It.IsAny<FeedbackEntity>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
        _repositoryMock.Verify(
            r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    public async Task GivenValidCommand_WhenHandlingCreateFeedback_ThenShouldCreateCorrectFeedbackEntity()
    {
        // Arrange
        var command = _faker.Generate();
        FeedbackEntity? capturedFeedback = null;

        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<FeedbackEntity>(), It.IsAny<CancellationToken>()))
            .Callback<FeedbackEntity, CancellationToken>((f, _) => capturedFeedback = f)
            .ReturnsAsync(CreateFeedbackFromCommand(command));

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        capturedFeedback.ShouldNotBeNull();
        capturedFeedback.BookId.ShouldBe(BookId.From(command.BookId));
        capturedFeedback.UserId.ShouldBe(_userId);
        capturedFeedback.FirstName.ShouldBe(command.FirstName);
        capturedFeedback.LastName.ShouldBe(command.LastName);
        capturedFeedback.Comment.ShouldBe(command.Comment);
        capturedFeedback.Rating.ShouldBe(command.Rating);

        _repositoryMock.Verify(
            x => x.AddAsync(It.IsAny<FeedbackEntity>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
        _repositoryMock.Verify(
            r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    public async Task GivenUnauthenticatedUser_WhenHandlingCreateFeedback_ThenShouldThrowUnauthorizedAccessException()
    {
        // Arrange
        _claimsPrincipalMock
            .Setup(x => x.FindFirst(ClaimTypes.NameIdentifier))
            .Returns((Claim?)null!);
        var command = _faker.Generate();

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        var exception = await act.ShouldThrowAsync<UnauthorizedAccessException>();
        exception.Message.ShouldBe("User is not authenticated.");
        _repositoryMock.Verify(
            r => r.AddAsync(It.IsAny<FeedbackEntity>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenVerifiedPurchase_WhenHandlingCreateFeedback_ThenShouldMarkFeedbackAsVerified()
    {
        // Arrange
        var command = _faker.Generate();
        FeedbackEntity? capturedFeedback = null;

        _verifiedPurchaseRepositoryMock
            .Setup(r =>
                r.ExistsAsync(BookId.From(command.BookId), _userId, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(true);

        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<FeedbackEntity>(), It.IsAny<CancellationToken>()))
            .Callback<FeedbackEntity, CancellationToken>((f, _) => capturedFeedback = f)
            .ReturnsAsync(CreateFeedbackFromCommand(command));

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        capturedFeedback.ShouldNotBeNull();
        capturedFeedback.IsVerifiedPurchase.ShouldBeTrue();
    }

    [Test]
    public async Task GivenNoVerifiedPurchase_WhenHandlingCreateFeedback_ThenShouldMarkFeedbackAsUnverified()
    {
        // Arrange
        var command = _faker.Generate();
        FeedbackEntity? capturedFeedback = null;

        _verifiedPurchaseRepositoryMock
            .Setup(r =>
                r.ExistsAsync(BookId.From(command.BookId), _userId, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(false);

        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<FeedbackEntity>(), It.IsAny<CancellationToken>()))
            .Callback<FeedbackEntity, CancellationToken>((f, _) => capturedFeedback = f)
            .ReturnsAsync(CreateFeedbackFromCommand(command));

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        capturedFeedback.ShouldNotBeNull();
        capturedFeedback.IsVerifiedPurchase.ShouldBeFalse();
    }
}
