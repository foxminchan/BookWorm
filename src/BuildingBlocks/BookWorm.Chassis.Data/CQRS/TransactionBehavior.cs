using System.Data;
using System.Reflection;
using BookWorm.Chassis.CQRS;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;

namespace BookWorm.Chassis.Data.CQRS;

internal sealed class TransactionBehavior<TMessage, TResponse>(
    DbContext dbContext,
    ILogger<TransactionBehavior<TMessage, TResponse>> logger
) : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IBaseCommand
{
    private static readonly string _messageName = typeof(TMessage).Name;

    private static readonly TransactionalAttribute? _transactionalAttr =
        typeof(TMessage).GetCustomAttribute<TransactionalAttribute>();

    public ValueTask<TResponse> Handle(
        TMessage message,
        MessageHandlerDelegate<TMessage, TResponse> next,
        CancellationToken cancellationToken
    )
    {
        if (_transactionalAttr is not { } attr || dbContext.Database.CurrentTransaction is not null)
        {
            return next(message, cancellationToken);
        }

        return ExecuteInTransactionAsync(message, next, attr.IsolationLevel, cancellationToken);
    }

    private async ValueTask<TResponse> ExecuteInTransactionAsync(
        TMessage message,
        MessageHandlerDelegate<TMessage, TResponse> next,
        IsolationLevel isolationLevel,
        CancellationToken cancellationToken
    )
    {
        var strategy = dbContext.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(
            async ct =>
            {
                await using var transaction = await dbContext.Database.BeginTransactionAsync(
                    isolationLevel,
                    ct
                );

                if (logger.IsEnabled(LogLevel.Debug))
                {
                    logger.LogDebug(
                        "Begin transaction {TransactionId} for {Request}",
                        transaction.TransactionId,
                        _messageName
                    );
                }

                try
                {
                    var response = await next(message, ct);

                    await transaction.CommitAsync(ct);

                    if (logger.IsEnabled(LogLevel.Debug))
                    {
                        logger.LogDebug(
                            "Committed transaction {TransactionId} for {Request}",
                            transaction.TransactionId,
                            _messageName
                        );
                    }

                    return response;
                }
                catch (Exception ex)
                {
                    await TryRollbackAsync(transaction, ex);
                    throw;
                }
            },
            cancellationToken
        );
    }

    private async Task TryRollbackAsync(
        IDbContextTransaction transaction,
        Exception originalException
    )
    {
        try
        {
            await transaction.RollbackAsync(CancellationToken.None);

            logger.LogWarning(
                originalException,
                "Rolled back transaction {TransactionId} for {Request}",
                transaction.TransactionId,
                _messageName
            );
        }
        catch (Exception rollbackEx)
        {
            logger.LogError(
                rollbackEx,
                "Failed to roll back transaction {TransactionId} for {Request}",
                transaction.TransactionId,
                _messageName
            );
        }
    }
}
