using BookWorm.Chassis.EventBus.Idempotency;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ZiggyCreatures.Caching.Fusion;

namespace BookWorm.Basket.UnitTests.IntegrationEvents;

public sealed class IntegrationEventIdempotencyGuardTests
{
    [Test]
    public async Task GivenConcurrentCallsForSameEvent_WhenTryAcquireAsyncCalled_ThenOnlyOneCallerAcquires()
    {
        // Arrange
        await using var provider = CreateServiceProvider();
        var guard = provider.GetRequiredService<IIntegrationEventIdempotencyGuard>();
        var eventId = Guid.CreateVersion7();
        const string consumerName = "test-consumer";
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var tasks = Enumerable
            .Range(0, 16)
            .Select(async _ =>
            {
                await gate.Task;
                return await guard.TryAcquireAsync(eventId, consumerName);
            })
            .ToArray();

        // Act
        gate.SetResult();
        var results = await Task.WhenAll(tasks);

        // Assert
        results.Count(static acquired => acquired).ShouldBe(1);
        results.Count(static acquired => !acquired).ShouldBe(15);
    }

    [Test]
    public async Task GivenReleasedEvent_WhenTryAcquireAsyncCalledAgain_ThenReacquiresSuccessfully()
    {
        // Arrange
        await using var provider = CreateServiceProvider();
        var guard = provider.GetRequiredService<IIntegrationEventIdempotencyGuard>();
        var eventId = Guid.CreateVersion7();
        const string consumerName = "test-consumer";

        // Act
        var firstAcquire = await guard.TryAcquireAsync(eventId, consumerName);
        var duplicateAcquire = await guard.TryAcquireAsync(eventId, consumerName);
        await guard.ReleaseAsync(eventId, consumerName);
        var reacquire = await guard.TryAcquireAsync(eventId, consumerName);

        // Assert
        firstAcquire.ShouldBeTrue();
        duplicateAcquire.ShouldBeFalse();
        reacquire.ShouldBeTrue();
    }

    [Test]
    public async Task GivenDistinctEvents_WhenTryAcquireAsyncCalledConcurrently_ThenAllAcquire()
    {
        // Arrange
        await using var provider = CreateServiceProvider();
        var guard = provider.GetRequiredService<IIntegrationEventIdempotencyGuard>();
        const string consumerName = "test-consumer";

        // Act
        var results = await Task.WhenAll(
            Enumerable
                .Range(0, 8)
                .Select(_ => guard.TryAcquireAsync(Guid.CreateVersion7(), consumerName))
        );

        // Assert
        results.ShouldAllBe(static acquired => acquired);
    }

    [Test]
    public async Task GivenDistinctServicesSharingCache_WhenTryAcquireAsyncCalledForSameEvent_ThenBothAcquire()
    {
        // Arrange
        await using var sharedCacheProvider = new ServiceCollection()
            .AddFusionCache()
            .Services.BuildServiceProvider();
        var sharedCache = sharedCacheProvider.GetRequiredService<IFusionCache>();

        await using var basketProvider = CreateServiceProvider("BookWorm.Basket", sharedCache);
        await using var notificationProvider = CreateServiceProvider(
            "BookWorm.Notification",
            sharedCache
        );

        var basketGuard = basketProvider.GetRequiredService<IIntegrationEventIdempotencyGuard>();
        var notificationGuard =
            notificationProvider.GetRequiredService<IIntegrationEventIdempotencyGuard>();
        var eventId = Guid.CreateVersion7();
        const string consumerName = "PlaceOrderCommandHandler";

        // Act
        var basketAcquired = await basketGuard.TryAcquireAsync(eventId, consumerName);
        var notificationAcquired = await notificationGuard.TryAcquireAsync(eventId, consumerName);

        // Assert
        basketAcquired.ShouldBeTrue();
        notificationAcquired.ShouldBeTrue();
    }

    private static ServiceProvider CreateServiceProvider(
        string? applicationName = null,
        IFusionCache? sharedCache = null
    )
    {
        var services = new ServiceCollection();
        if (sharedCache is not null)
        {
            services.AddSingleton(sharedCache);
        }
        else
        {
            services.AddFusionCache();
        }

        if (applicationName is not null)
        {
            var envMock = new Mock<IHostEnvironment>();
            envMock.Setup(x => x.ApplicationName).Returns(applicationName);
            services.AddSingleton(envMock.Object);
        }

        services.AddIntegrationEventIdempotency();
        return services.BuildServiceProvider();
    }
}
