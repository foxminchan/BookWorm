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
            await bus.PublishAsync(new CheckAbandonedBasketsIntegrationEvent());
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(
                ex,
                "Failed to publish {EventName}",
                nameof(CheckAbandonedBasketsIntegrationEvent)
            );
            throw new JobExecutionException(ex);
        }
    }
}
