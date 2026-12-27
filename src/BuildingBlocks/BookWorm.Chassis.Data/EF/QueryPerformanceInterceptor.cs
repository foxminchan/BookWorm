using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;

namespace BookWorm.Chassis.Data.EF;

internal sealed class QueryPerformanceInterceptor(ILogger<QueryPerformanceInterceptor> logger)
    : DbCommandInterceptor
{
    private const long QueryThreshold = 100;

    public override DbDataReader ReaderExecuted(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result
    )
    {
        LogIfSlow(command, eventData.Duration.TotalMilliseconds);
        return base.ReaderExecuted(command, eventData, result);
    }

    public override ValueTask<DbDataReader> ReaderExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result,
        CancellationToken cancellationToken = default
    )
    {
        LogIfSlow(command, eventData.Duration.TotalMilliseconds);
        return base.ReaderExecutedAsync(command, eventData, result, cancellationToken);
    }

    public override int NonQueryExecuted(
        DbCommand command,
        CommandExecutedEventData eventData,
        int result
    )
    {
        LogIfSlow(command, eventData.Duration.TotalMilliseconds);
        return base.NonQueryExecuted(command, eventData, result);
    }

    public override ValueTask<int> NonQueryExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        int result,
        CancellationToken cancellationToken = default
    )
    {
        LogIfSlow(command, eventData.Duration.TotalMilliseconds);
        return base.NonQueryExecutedAsync(command, eventData, result, cancellationToken);
    }

    public override object? ScalarExecuted(
        DbCommand command,
        CommandExecutedEventData eventData,
        object? result
    )
    {
        LogIfSlow(command, eventData.Duration.TotalMilliseconds);
        return base.ScalarExecuted(command, eventData, result);
    }

    public override ValueTask<object?> ScalarExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        object? result,
        CancellationToken cancellationToken = default
    )
    {
        LogIfSlow(command, eventData.Duration.TotalMilliseconds);
        return base.ScalarExecutedAsync(command, eventData, result, cancellationToken);
    }

    private void LogIfSlow(DbCommand command, double elapsedMilliseconds)
    {
        if (elapsedMilliseconds <= QueryThreshold)
        {
            return;
        }

        var commandText = command.CommandText;

        if (command.Parameters.Count > 0)
        {
            var paramNames = command.Parameters.Cast<DbParameter>().Select(p => p.ParameterName);
            commandText += " | Parameters: " + string.Join(", ", paramNames);
        }

        logger.LogWarning(
            "Slow query detected: {CommandText} | Elapsed time: {ElapsedMilliseconds} ms",
            commandText,
            elapsedMilliseconds
        );
    }
}
