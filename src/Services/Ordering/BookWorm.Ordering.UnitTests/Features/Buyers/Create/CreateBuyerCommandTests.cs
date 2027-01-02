using System.Reflection;
using System.Security.Claims;
using BookWorm.Chassis.Data.Repository;
using BookWorm.Ordering.Domain.AggregatesModel.BuyerAggregate;
using BookWorm.Ordering.Features.Buyers.Create;
using BookWorm.SharedKernel.SeedWork;
using Microsoft.Identity.Web;

namespace BookWorm.Ordering.UnitTests.Features.Buyers.Create;

public sealed class CreateBuyerCommandTests
{
    private readonly Mock<IBuyerRepository> _buyerRepositoryMock;
    private readonly Mock<ClaimsPrincipal> _claimsPrincipalMock;
    private readonly IFixture _fixture;
    private readonly CreateBuyerHandler _handler;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly string _userName;

    public CreateBuyerCommandTests()
    {
        var userId = Guid.CreateVersion7();
        _userName = "Test User";

        _buyerRepositoryMock = new();
        _claimsPrincipalMock = new();
        _fixture = BookWormFixtureFactory.Create(new OrderingCustomization());
        _unitOfWorkMock = new();

        // Setup claims principal
        _claimsPrincipalMock
            .Setup(x => x.FindFirst(ClaimTypes.NameIdentifier))
            .Returns(new Claim(ClaimTypes.NameIdentifier, userId.ToString()));
        _claimsPrincipalMock
            .Setup(x => x.FindFirst(ClaimConstants.Name))
            .Returns(new Claim(ClaimConstants.Name, _userName));

        // Setup repository
        _buyerRepositoryMock.Setup(x => x.UnitOfWork).Returns(_unitOfWorkMock.Object);

        _handler = new(_buyerRepositoryMock.Object, _claimsPrincipalMock.Object);
    }

    [Test]
    public async Task GivenValidCommand_WhenHandlingCreateBuyer_ThenShouldCreateBuyerAndReturnId()
    {
        // Arrange
        var command = _fixture.Create<CreateBuyerCommand>();
        var buyerId = Guid.CreateVersion7();
        Buyer? buyerEntity = null;

        _buyerRepositoryMock
            .Setup(x => x.AddAsync(It.IsAny<Buyer>(), It.IsAny<CancellationToken>()))
            .Callback<Buyer, CancellationToken>((buyer, _) => buyerEntity = buyer)
            .ReturnsAsync(
                (Buyer buyer, CancellationToken _) =>
                {
                    typeof(Entity<BuyerId>)
                        .GetProperty(
                            nameof(Entity<>.Id),
                            BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly
                        )!
                        .SetValue(buyer, BuyerId.From(buyerId));
                    return buyer;
                }
            );

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.ShouldBe(BuyerId.From(buyerId));
        buyerEntity.ShouldNotBeNull();
        buyerEntity.Name.ShouldBe(_userName);
        buyerEntity.Address.Street.ShouldBe(command.Street);
        buyerEntity.Address.City.ShouldBe(command.City);
        buyerEntity.Address.Province.ShouldBe(command.Province);
        _buyerRepositoryMock.Verify(
            x => x.AddAsync(It.IsAny<Buyer>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
        _unitOfWorkMock.Verify(x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task GivenInvalidUserId_WhenHandlingCreateBuyer_ThenShouldThrowArgumentException()
    {
        // Arrange
        var command = _fixture.Create<CreateBuyerCommand>();
        _claimsPrincipalMock
            .Setup(x => x.FindFirst(ClaimTypes.NameIdentifier))
            .Returns(new Claim(ClaimTypes.NameIdentifier, "invalid-guid"));

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        var exception = await act.ShouldThrowAsync<ArgumentException>();
        exception.Message.ShouldBe("Invalid Buyer ID format. (Parameter 'userId')");
        _buyerRepositoryMock.Verify(
            x => x.AddAsync(It.IsAny<Buyer>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenMissingUserId_WhenHandlingCreateBuyer_ThenThrowUnauthorizedAccessException()
    {
        // Arrange
        var command = _fixture.Create<CreateBuyerCommand>();
        _claimsPrincipalMock
            .Setup(x => x.FindFirst(ClaimTypes.NameIdentifier))
            .Returns((Claim?)null!);

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        var exception = await act.ShouldThrowAsync<UnauthorizedAccessException>();
        exception.Message.ShouldBe("User is not authenticated.");
        _buyerRepositoryMock.Verify(
            x => x.AddAsync(It.IsAny<Buyer>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenMissingName_WhenHandlingCreateBuyer_ThenShouldCreateBuyerWithAnonymousName()
    {
        // Arrange
        var command = _fixture.Create<CreateBuyerCommand>();
        _claimsPrincipalMock.Setup(x => x.FindFirst(ClaimConstants.Name)).Returns((Claim?)null!);

        Buyer? buyerEntity = null;
        _buyerRepositoryMock
            .Setup(x => x.AddAsync(It.IsAny<Buyer>(), It.IsAny<CancellationToken>()))
            .Callback<Buyer, CancellationToken>((buyer, _) => buyerEntity = buyer)
            .ReturnsAsync((Buyer buyer, CancellationToken _) => buyer);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        buyerEntity.ShouldNotBeNull();
        buyerEntity.Name.ShouldBe("anonymous");
    }

    [Test]
    public async Task GivenExistingBuyer_WhenHandlingCreateBuyer_ThenShouldThrowInvalidOperationException()
    {
        // Arrange
        var command = _fixture.Create<CreateBuyerCommand>();
        var userId = Guid.Parse(
            _claimsPrincipalMock.Object.FindFirst(ClaimTypes.NameIdentifier)!.Value
        );
        var existingBuyer = new Buyer(
            BuyerId.From(userId),
            _userName,
            command.Street,
            command.City,
            command.Province
        );

        _buyerRepositoryMock
            .Setup(x => x.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingBuyer);

        // Act
        var act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        var exception = await act.ShouldThrowAsync<InvalidOperationException>();
        exception.Message.ShouldBe($"Buyer with id {userId} already exists.");
        _buyerRepositoryMock.Verify(
            x => x.AddAsync(It.IsAny<Buyer>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
        _unitOfWorkMock.Verify(
            x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Never
        );
    }
}
