using System.Reflection;
using BookWorm.Chassis.CQRS;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BookWorm.Chassis.Data.CQRS;

internal sealed class TransactionBehavior<TMessage, TResponse>(
    DbContext dbContext,
    ILogger<TransactionBehavior<TMessage, TResponse>> logger
) : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
{
    private const string Behavior = nameof(TransactionBehavior<,>);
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

                if (logger.IsEnabled(LogLevel.Information))
                {
                    logger.LogInformation(
                        "[{Behavior}] Begin transaction {TransactionId} for {Request}",
                        Behavior,
                        transaction.TransactionId,
                        _messageName
                    );
                }

                try
                {
                    var response = await next(message, ct);

                    await transaction.CommitAsync(ct);

                    if (logger.IsEnabled(LogLevel.Information))
                    {
                        logger.LogInformation(
                            "[{Behavior}] Committed transaction {TransactionId} for {Request}",
                            Behavior,
                            transaction.TransactionId,
                            _messageName
                        );
                    }

                    return response;
                }
                catch
                {
                    try
                    {
                        await transaction.RollbackAsync(CancellationToken.None);

                        if (logger.IsEnabled(LogLevel.Warning))
                        {
                            logger.LogWarning(
                                "[{Behavior}] Rolled back transaction {TransactionId} for {Request}",
                                Behavior,
                                transaction.TransactionId,
                                _messageName
                            );
                        }
                    }
                    catch (Exception rollbackEx)
                    {
                        logger.LogWarning(
                            rollbackEx,
                            "[{Behavior}] Failed to roll back transaction {TransactionId} for {Request}",
                            Behavior,
                            transaction.TransactionId,
                            _messageName
                        );
                    }

                    throw;
                }
            },
            cancellationToken
        );
    }
}
