namespace BookWorm.Finance.Orchestration;

internal sealed class OrderSagaCompensations(TaskOrchestrationContext context)
{
    private readonly List<(string ActivityName, object Command)> _compensations = [];

    /// <summary>
    ///     Registers a compensating activity to run if a subsequent step in the Saga fails.
    ///     Should be called before executing the corresponding forward activity.
    /// </summary>
    /// <typeparam name="T">The non-null command payload type sent to the compensating activity.</typeparam>
    /// <param name="activityName">The name of the Durable Task activity to invoke during compensation.</param>
    /// <param name="command">The command payload to publish to the compensating activity.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="activityName" /> is null, empty, or whitespace.</exception>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="command" /> is <see langword="null" />.</exception>
    internal void AddCompensation<T>(string activityName, T command)
        where T : notnull
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(activityName);
        ArgumentNullException.ThrowIfNull(command);

        _compensations.Add((activityName, command));
    }

    /// <summary>
    ///     Clears all registered compensations once the Saga reaches a normal terminal outcome.
    /// </summary>
    internal void Clear()
    {
        _compensations.Clear();
    }

    /// <summary>
    ///     Executes all registered compensating activities in LIFO order (or in parallel),
    ///     isolating individual compensation failures so remaining compensations still run.
    /// </summary>
    /// <param name="inParallel">
    ///     <see langword="true" /> to invoke all compensations concurrently; <see langword="false" /> to execute them
    ///     sequentially in reverse registration (LIFO) order.
    /// </param>
    internal async Task CompensateAsync(bool inParallel = false)
    {
        if (_compensations.Count == 0)
        {
            return;
        }

        if (inParallel)
        {
            var tasks = _compensations.Select(compensation =>
                ExecuteCompensationWithErrorHandlingAsync(
                    compensation.ActivityName,
                    compensation.Command
                )
            );
            await Task.WhenAll(tasks);
        }
        else
        {
            for (var i = _compensations.Count - 1; i >= 0; i--)
            {
                var (activityName, command) = _compensations[i];
                await ExecuteCompensationWithErrorHandlingAsync(activityName, command);
            }
        }

        _compensations.Clear();
    }

    private async Task ExecuteCompensationWithErrorHandlingAsync(
        string activityName,
        object command
    )
    {
        var logger = context.CreateReplaySafeLogger<OrderSagaCompensations>();

        try
        {
            logger.LogInformation(
                "Executing Saga compensation activity {ActivityName} for order {OrderId}",
                activityName,
                context.InstanceId
            );
            await context.PublishActivityAsync(activityName, command);
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Saga compensation activity {ActivityName} failed for order {OrderId}; continuing remaining compensations",
                activityName,
                context.InstanceId
            );
        }
    }
}
