using BookWorm.Contracts;
using Microsoft.Azure.Functions.Worker;

namespace BookWorm.Finance.Activities;

public sealed class PublishReserveStockActivity(IMessageBus bus)
{
    [Function(nameof(PublishReserveStockActivity))]
    public Task RunAsync([ActivityTrigger] ReserveStockCommand command)
    {
        return bus.PublishAsync(command).AsTask();
    }
}

public sealed class PublishReleaseStockActivity(IMessageBus bus)
{
    [Function(nameof(PublishReleaseStockActivity))]
    public Task RunAsync([ActivityTrigger] ReleaseStockCommand command)
    {
        return bus.PublishAsync(command).AsTask();
    }
}

public sealed class PublishPlaceOrderActivity(IMessageBus bus)
{
    [Function(nameof(PublishPlaceOrderActivity))]
    public Task RunAsync([ActivityTrigger] PlaceOrderCommand command)
    {
        return bus.PublishAsync(command).AsTask();
    }
}

public sealed class PublishDeleteBasketCompleteActivity(IMessageBus bus)
{
    [Function(nameof(PublishDeleteBasketCompleteActivity))]
    public Task RunAsync([ActivityTrigger] DeleteBasketCompleteCommand command)
    {
        return bus.PublishAsync(command).AsTask();
    }
}

public sealed class PublishDeleteBasketFailedActivity(IMessageBus bus)
{
    [Function(nameof(PublishDeleteBasketFailedActivity))]
    public Task RunAsync([ActivityTrigger] DeleteBasketFailedCommand command)
    {
        return bus.PublishAsync(command).AsTask();
    }
}

public sealed class PublishCompleteOrderActivity(IMessageBus bus)
{
    [Function(nameof(PublishCompleteOrderActivity))]
    public Task RunAsync([ActivityTrigger] CompleteOrderCommand command)
    {
        return bus.PublishAsync(command).AsTask();
    }
}

public sealed class PublishCancelOrderActivity(IMessageBus bus)
{
    [Function(nameof(PublishCancelOrderActivity))]
    public Task RunAsync([ActivityTrigger] CancelOrderCommand command)
    {
        return bus.PublishAsync(command).AsTask();
    }
}
