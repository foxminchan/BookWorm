namespace BookWorm.Scheduler.Jobs;

[DisallowConcurrentExecution]
internal sealed class CheckAbandonedBasketsJob(
    IMessageBus bus,
    ILogger<CheckAbandonedBasketsJob> logger
) : IJob
{
    public async ValueTask Execute(
        IJobExecutionContext context,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            if (logger.IsEnabled(LogLevel.Debug))
            {
                logger.LogDebug(
                    "Publishing {EventName} (FireInstanceId: {FireInstanceId})",
                    nameof(CheckAbandonedBasketsIntegrationEvent),
                    context.FireInstanceId
                );
            }

            await bus.PublishAsync(new CheckAbandonedBasketsIntegrationEvent());
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new JobExecutionException(
                $"Failed to publish {nameof(CheckAbandonedBasketsIntegrationEvent)}.",
                ex
            );
        }
    }
}
