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
    where TMessage : IMessage
{
    private static readonly string _messageName = typeof(TMessage).Name;

    private static readonly TransactionalAttribute? _transactionalAttr =
        typeof(TMessage).GetCustomAttribute<TransactionalAttribute>();

    public async ValueTask<TResponse> Handle(
        TMessage message,
        MessageHandlerDelegate<TMessage, TResponse> next,
        CancellationToken cancellationToken
    )
    {
        if (_transactionalAttr is not { } attr || dbContext.Database.CurrentTransaction is not null)
        {
            return await next(message, cancellationToken);
        }

        var strategy = dbContext.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(
            async ct =>
            {
                await using var transaction = await dbContext.Database.BeginTransactionAsync(
                    attr.IsolationLevel,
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
