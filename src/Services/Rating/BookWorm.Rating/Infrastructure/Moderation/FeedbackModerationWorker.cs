using BookWorm.Rating.Domain.AggregatesModel.FeedbackAggregate.Specifications;

namespace BookWorm.Rating.Infrastructure.Moderation;

internal sealed class FeedbackModerationWorker(
    ModerationChannel channel,
    IServiceScopeFactory scopeFactory,
    ILogger<FeedbackModerationWorker> logger
) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var recoveryTask = RecoverPendingReviewsAsync(stoppingToken);

        try
        {
            await foreach (var request in channel.Reader.ReadAllAsync(stoppingToken))
            {
                try
                {
                    await ProcessAsync(request, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (DbUpdateConcurrencyException ex)
                {
                    logger.LogWarning(
                        ex,
                        "Skipped moderation for feedback {FeedbackId} (book {BookId}) due to concurrent update",
                        request.FeedbackId,
                        request.BookId
                    );
                }
                catch (Exception ex)
                {
                    logger.LogError(
                        ex,
                        "Failed to moderate feedback {FeedbackId} for book {BookId}; review remains Pending",
                        request.FeedbackId,
                        request.BookId
                    );
                }
            }
        }
        finally
        {
            await recoveryTask;
        }
    }

    private async Task RecoverPendingReviewsAsync(CancellationToken cancellationToken)
    {
        var batchNumber = 0;
        var recoveredCount = 0;
        Guid? cursorId = null;
        HashSet<Guid> seenIds = [];

        try
        {
            using var scope = scopeFactory.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IFeedbackRepository>();

            while (!cancellationToken.IsCancellationRequested)
            {
                batchNumber++;
                var spec = new FeedbackFilterSpec(
                    ModerationStatus.Pending,
                    cursorId,
                    Pagination.DefaultQueryLimit
                );
                var pending = await repository.ListSummariesAsync(spec, cancellationToken);

                if (pending.Count == 0)
                {
                    break;
                }

                foreach (var item in pending)
                {
                    if (!seenIds.Add(item.Id))
                    {
                        continue;
                    }

                    await channel.WriteAsync(new(item.BookId, item.Id), cancellationToken);
                    recoveredCount++;
                }

                if (pending.Count < Pagination.DefaultQueryLimit)
                {
                    break;
                }

                cursorId = pending[^1].Id;
            }

            if (recoveredCount > 0)
            {
                logger.LogInformation(
                    "Recovered {RecoveredCount} pending reviews for moderation on startup",
                    recoveredCount
                );
            }
        }
        catch (OperationCanceledException ex) when (cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(
                ex,
                "Pending review recovery canceled on batch {BatchNumber} after enqueuing {RecoveredCount} reviews",
                batchNumber,
                recoveredCount
            );
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Pending review recovery failed on batch {BatchNumber} after enqueuing {RecoveredCount} reviews",
                batchNumber,
                recoveredCount
            );
        }
    }

    private async Task ProcessAsync(
        FeedbackModerationRequest request,
        CancellationToken cancellationToken
    )
    {
        using var logScope = logger.BeginScope(
            new Dictionary<string, object>
            {
                ["FeedbackId"] = request.FeedbackId,
                ["BookId"] = request.BookId,
            }
        );

        using var scope = scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IFeedbackRepository>();
        var moderator = scope.ServiceProvider.GetRequiredService<IReviewModerator>();

        var feedback = await repository.GetByIdAsync(
            request.FeedbackId,
            request.BookId,
            cancellationToken
        );

        if (feedback is null || feedback.ModerationStatus != ModerationStatus.Pending)
        {
            return;
        }

        var result = await moderator.ModerateAsync(
            feedback.Comment,
            feedback.Rating,
            cancellationToken
        );

        if (result.Status == ModerationStatus.Approved)
        {
            feedback.ApproveModeration();
        }
        else
        {
            feedback.FlagModeration(result.Reason ?? "Flagged by AI moderation.");
        }

        await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

        logger.LogInformation(
            "Moderated feedback {FeedbackId} for book {BookId} with status {ModerationStatus} (Reason: {ModerationReason})",
            request.FeedbackId,
            request.BookId,
            feedback.ModerationStatus,
            feedback.ModerationReason
        );
    }
}
