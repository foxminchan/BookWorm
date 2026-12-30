using BookWorm.Catalog.Grpc.Services;
using BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate;
using BookWorm.Ordering.Features.Orders.Create;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace BookWorm.Ordering.UnitTests.Features.Orders.Create;

public sealed class CreateOrderEndpointTests
{
    private readonly CreateOrderEndpoint _endpoint = new();
    private readonly LinkGenerator _linkGenerator = Mock.Of<LinkGenerator>();
    private readonly OrderId _orderId = OrderId.From(Guid.CreateVersion7());
    private readonly Mock<ISender> _senderMock = new();

    [Test]
    public async Task GivenValidCommand_WhenHandlingCreateOrder_ThenShouldReturnCreatedResult()
    {
        // Arrange
        _senderMock
            .Setup(x => x.Send(It.IsAny<CreateOrderCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CreateOrderResult.Success(_orderId));

        // Act
        var result = await _endpoint.HandleAsync(
            _senderMock.Object,
            _linkGenerator,
            CancellationToken.None
        );

        // Assert
        var created = result.Result.ShouldBeOfType<Created<OrderId>>();
        created.Value.ShouldBe(_orderId);

        // Verify the command was sent
        _senderMock.Verify(
            x => x.Send(It.IsAny<CreateOrderCommand>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    public async Task GivenEmptyBasketError_WhenHandlingCreateOrder_ThenShouldReturnUnprocessableEntity()
    {
        // Arrange
        _senderMock
            .Setup(x => x.Send(It.IsAny<CreateOrderCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new CreateOrderResult.EmptyBasketError(
                    "Cannot create an order from an empty basket."
                )
            );

        // Act
        var result = await _endpoint.HandleAsync(
            _senderMock.Object,
            _linkGenerator,
            CancellationToken.None
        );

        // Assert
        var unprocessable = result.Result.ShouldBeOfType<UnprocessableEntity<ProblemDetails>>();
        unprocessable.StatusCode.ShouldBe(StatusCodes.Status422UnprocessableEntity);
        unprocessable.Value?.Detail.ShouldBe("Cannot create an order from an empty basket.");
    }

    [Test]
    public async Task GivenBuyerNotFoundError_WhenHandlingCreateOrder_ThenShouldReturnNotFound()
    {
        // Arrange
        var buyerId = Guid.CreateVersion7().ToString();
        _senderMock
            .Setup(x => x.Send(It.IsAny<CreateOrderCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CreateOrderResult.BuyerNotFoundError(buyerId));

        // Act
        var result = await _endpoint.HandleAsync(
            _senderMock.Object,
            _linkGenerator,
            CancellationToken.None
        );

        // Assert
        var notFound = result.Result.ShouldBeOfType<NotFound<ProblemDetails>>();
        notFound.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
        notFound.Value.ShouldNotBeNull();
        notFound.Value.Detail.ShouldNotBeNull();
        notFound.Value.Detail.ShouldContain(buyerId);
    }

    [Test]
    public async Task GivenBookNotFoundError_WhenHandlingCreateOrder_ThenShouldReturnNotFound()
    {
        // Arrange
        var bookId = Guid.CreateVersion7().ToString();
        _senderMock
            .Setup(x => x.Send(It.IsAny<CreateOrderCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CreateOrderResult.BookNotFoundError(bookId));

        // Act
        var result = await _endpoint.HandleAsync(
            _senderMock.Object,
            _linkGenerator,
            CancellationToken.None
        );

        // Assert
        var notFound = result.Result.ShouldBeOfType<NotFound<ProblemDetails>>();
        notFound.StatusCode.ShouldBe(StatusCodes.Status404NotFound);
        notFound.Value.ShouldNotBeNull();
        notFound.Value.Detail.ShouldNotBeNull();
        notFound.Value.Detail.ShouldContain(bookId);
    }

    [Test]
    public async Task GivenBookUnavailableError_WhenHandlingCreateOrder_ThenShouldReturnConflict()
    {
        // Arrange
        var bookId = Guid.CreateVersion7().ToString();
        _senderMock
            .Setup(x => x.Send(It.IsAny<CreateOrderCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new CreateOrderResult.BookUnavailableError(bookId, BookStatus.OutOfStock)
            );

        // Act
        var result = await _endpoint.HandleAsync(
            _senderMock.Object,
            _linkGenerator,
            CancellationToken.None
        );

        // Assert
        var conflict = result.Result.ShouldBeOfType<Conflict<ProblemDetails>>();
        conflict.StatusCode.ShouldBe(StatusCodes.Status409Conflict);
        conflict.Value.ShouldNotBeNull();
        conflict.Value.Detail.ShouldNotBeNull();
        conflict.Value.Detail.ShouldContain(bookId);
    }

    [Test]
    public async Task GivenSenderThrowsException_WhenHandlingCreateOrder_ThenShouldPropagateException()
    {
        // Arrange
        var expectedException = new InvalidOperationException("Test exception");

        _senderMock
            .Setup(x => x.Send(It.IsAny<CreateOrderCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(expectedException);

        // Act
        var act = async () =>
            await _endpoint.HandleAsync(_senderMock.Object, _linkGenerator, CancellationToken.None);

        // Assert
        var exception = await act.ShouldThrowAsync<InvalidOperationException>();
        exception.Message.ShouldBe("Test exception");
    }

    [Test]
    public async Task GivenCancellationToken_WhenHandlingCreateOrder_ThenShouldPassTokenToSender()
    {
        // Arrange
        var cancellationToken = new CancellationToken(true);

        _senderMock
            .Setup(x => x.Send(It.IsAny<CreateOrderCommand>(), cancellationToken))
            .ReturnsAsync(new CreateOrderResult.Success(_orderId));

        // Act
        var result = await _endpoint.HandleAsync(
            _senderMock.Object,
            _linkGenerator,
            cancellationToken
        );

        // Assert
        var created = result.Result.ShouldBeOfType<Created<OrderId>>();
        created.Value.ShouldBe(_orderId);

        // Verify the cancellation token was passed
        _senderMock.Verify(
            x => x.Send(It.IsAny<CreateOrderCommand>(), cancellationToken),
            Times.Once
        );
    }

    [Test]
    public void GivenMappedEndpoint_WhenInspectingOpenApiMetadata_ThenShouldExposeAllUnionStatusCodes()
    {
        // Arrange
        var builder = WebApplication.CreateSlimBuilder();
        builder.Services.AddApiVersioning();
        builder.Services.AddSingleton(Mock.Of<ISender>());
        var app = builder.Build();
        var group = app.NewVersionedApi().MapGroup("/api/v{version:apiVersion}");

        // Act
        _endpoint.MapEndpoint(group);
        var endpoint = ((IEndpointRouteBuilder)app)
            .DataSources.SelectMany(ds => ds.Endpoints)
            .Single();

        var statusCodes = endpoint
            .Metadata.GetOrderedMetadata<IProducesResponseTypeMetadata>()
            .Select(m => m.StatusCode)
            .Distinct()
            .Order()
            .ToArray();

        // Assert
        statusCodes.ShouldBe([
            StatusCodes.Status201Created,
            StatusCodes.Status404NotFound,
            StatusCodes.Status409Conflict,
            StatusCodes.Status422UnprocessableEntity,
        ]);
    }
}
