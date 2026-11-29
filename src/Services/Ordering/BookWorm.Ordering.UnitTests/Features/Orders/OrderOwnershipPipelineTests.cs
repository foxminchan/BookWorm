using System.Security.Claims;
using BookWorm.Chassis.Exceptions;
using BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate;
using BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate.Specifications;
using BookWorm.Ordering.Extensions;
using BookWorm.Ordering.Features.Orders.GetHistory;
using BookWorm.Ordering.Features.Orders.GetSummary;
using BookWorm.Ordering.Infrastructure;
using Marten;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using StackExchange.Redis;
using ZiggyCreatures.Caching.Fusion;

namespace BookWorm.Ordering.UnitTests.Features.Orders;

public sealed class OrderOwnershipPipelineTests
{
    [Test]
    public async Task GivenNonOwnerCustomer_WhenSendingGetOrderHistoryThroughMediator_ThenShouldEnforcePreProcessor()
    {
        var orderId = OrderId.From(Guid.CreateVersion7());
        var buyerId = Guid.CreateVersion7();

        var orderRepositoryMock = new Mock<IOrderRepository>();
        orderRepositoryMock
            .Setup(r => r.AnyAsync(It.IsAny<OrderFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var querySessionMock = new Mock<IQuerySession>(MockBehavior.Strict);
        querySessionMock.Setup(s => s.DisposeAsync()).Returns(ValueTask.CompletedTask);
        var cacheMock = new Mock<IFusionCache>(MockBehavior.Strict);

        await using var provider = BuildServiceProvider(
            orderRepositoryMock.Object,
            querySessionMock.Object,
            cacheMock.Object,
            CreateCustomerPrincipal(buyerId)
        );

        await using var scope = provider.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        Func<Task> act = async () => await sender.Send(new GetOrderHistoryQuery(orderId));

        await act.ShouldThrowAsync<NotFoundException>();
        orderRepositoryMock.Verify(
            r => r.AnyAsync(It.IsAny<OrderFilterSpec>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    public async Task GivenNonOwnerCustomer_WhenSendingGetOrderSummaryThroughMediator_ThenShouldEnforcePreProcessor()
    {
        var orderId = OrderId.From(Guid.CreateVersion7());
        var buyerId = Guid.CreateVersion7();

        var orderRepositoryMock = new Mock<IOrderRepository>();
        orderRepositoryMock
            .Setup(r => r.AnyAsync(It.IsAny<OrderFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var querySessionMock = new Mock<IQuerySession>(MockBehavior.Strict);
        querySessionMock.Setup(s => s.DisposeAsync()).Returns(ValueTask.CompletedTask);
        var cacheMock = new Mock<IFusionCache>(MockBehavior.Strict);

        await using var provider = BuildServiceProvider(
            orderRepositoryMock.Object,
            querySessionMock.Object,
            cacheMock.Object,
            CreateCustomerPrincipal(buyerId)
        );

        await using var scope = provider.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        Func<Task> act = async () => await sender.Send(new GetOrderSummaryQuery(orderId));

        await act.ShouldThrowAsync<NotFoundException>();
        orderRepositoryMock.Verify(
            r => r.AnyAsync(It.IsAny<OrderFilterSpec>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    private static ServiceProvider BuildServiceProvider(
        IOrderRepository orderRepository,
        IQuerySession querySession,
        IFusionCache cache,
        ClaimsPrincipal principal
    )
    {
        var services = new ServiceCollection();

        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddMetrics();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped(_ => new OrderingDbContext(
            new DbContextOptionsBuilder<OrderingDbContext>().Options
        ));
        services.AddScoped(_ => orderRepository);
        services.AddScoped(_ => querySession);
        services.AddSingleton(cache);
        services.AddSingleton(new Mock<IConnectionMultiplexer>().Object);
        services.AddScoped(_ => principal);

        services.AddCqrsInfrastructure();

        return services.BuildServiceProvider();
    }

    private static ClaimsPrincipal CreateCustomerPrincipal(Guid buyerId)
    {
        return new(
            new ClaimsIdentity([new(ClaimTypes.NameIdentifier, buyerId.ToString())], "Test")
        );
    }
}
