using System.Diagnostics.CodeAnalysis;
using BookWorm.Chassis.AI.Ingestion;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.VectorData;
using Npgsql;

namespace BookWorm.Catalog.Ingestion;

[ExcludeFromCodeCoverage]
internal sealed class VectorBatchProcessor(
    NpgsqlDataSource dataSource,
    IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator,
    VectorStoreCollection<Guid, TextSnippet> collection,
    ILogger<VectorBatchProcessor> logger
) : IVectorBatchProcessor, IIngestionSource<VectorUpdateBatch>
{
    private const int BatchSize = 200;
    private const int MaxBatchesPerRun = 10;
    private const long LockId = 740031001;

    public async Task IngestDataAsync(
        VectorUpdateBatch batch,
        CancellationToken cancellationToken = default
    )
    {
        await collection.EnsureCollectionExistsAsync(cancellationToken);
        var active = batch.Updates.Where(item => item.Content is not null).ToArray();
        var embeddings =
            active.Length == 0
                ? null
                : await embeddingGenerator.GenerateAsync(
                    active.Select(item => item.Content!),
                    cancellationToken: cancellationToken
                );

        if (embeddings is not null && embeddings.Count != active.Length)
        {
            throw new InvalidOperationException(
                "The embedding service returned an incomplete batch."
            );
        }

        var index = 0;
        List<Guid> idsToDelete = [];
        List<TextSnippet> snippetsToUpsert = [];
        foreach (var item in batch.Updates)
        {
            if (item.Content is null)
            {
                idsToDelete.Add(item.BookId);
            }
            else
            {
                snippetsToUpsert.Add(
                    new()
                    {
                        Id = item.BookId,
                        Content = item.Content,
                        Vector = embeddings![index++].Vector,
                    }
                );
            }
        }

        if (idsToDelete.Count > 0)
        {
            await collection.DeleteAsync(idsToDelete, cancellationToken);
        }

        if (snippetsToUpsert.Count > 0)
        {
            await collection.UpsertAsync(snippetsToUpsert, cancellationToken);
        }
    }

    public async Task<int> ProcessAsync(CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var acquireLock = new NpgsqlCommand(
            "SELECT pg_try_advisory_lock($1)",
            connection
        );

        acquireLock.Parameters.AddWithValue(LockId);
        var lockAcquired = await acquireLock.ExecuteScalarAsync(cancellationToken) is true;
        if (!lockAcquired)
        {
            if (logger.IsEnabled(LogLevel.Debug))
            {
                logger.LogDebug(
                    "Skipping vector batch run; advisory lock {LockId} is held by another worker",
                    LockId
                );
            }

            return 0;
        }

        try
        {
            var totalProcessed = 0;

            for (var iteration = 0; iteration < MaxBatchesPerRun; iteration++)
            {
                var pending = await ReadBatchAsync(connection, cancellationToken);
                if (pending.Count == 0)
                {
                    break;
                }

                var batch = new VectorUpdateBatch(pending);
                await IngestDataAsync(batch, cancellationToken);

                // Concurrent edits change revision and must survive this acknowledgement.
                await using var acknowledge = new NpgsqlCommand(
                    "DELETE FROM pending_vector_updates AS p USING unnest($1::uuid[], $2::uuid[]) AS u(book_id, revision) WHERE p.book_id = u.book_id AND p.revision = u.revision",
                    connection
                );
                acknowledge.Parameters.AddWithValue(pending.Select(item => item.BookId).ToArray());
                acknowledge.Parameters.AddWithValue(
                    pending.Select(item => item.Revision).ToArray()
                );
                await acknowledge.ExecuteNonQueryAsync(cancellationToken);

                totalProcessed += pending.Count;
                logger.LogInformation("Processed {Count} pending vector updates", pending.Count);

                if (pending.Count < BatchSize)
                {
                    break;
                }
            }

            return totalProcessed;
        }
        finally
        {
            try
            {
                await using var releaseLock = new NpgsqlCommand(
                    "SELECT pg_advisory_unlock($1)",
                    connection
                );
                releaseLock.Parameters.AddWithValue(LockId);
                await releaseLock.ExecuteScalarAsync(CancellationToken.None);
            }
            catch (Exception ex)
            {
                logger.LogWarning(
                    ex,
                    "Failed to release PostgreSQL advisory lock {LockId}",
                    LockId
                );
            }
        }
    }

    private static async Task<List<PendingVectorUpdate>> ReadBatchAsync(
        NpgsqlConnection connection,
        CancellationToken cancellationToken
    )
    {
        await using var command = new NpgsqlCommand(
            """
            SELECT pending.book_id, pending.revision,
                CASE WHEN book.id IS NULL OR book.is_deleted THEN NULL ELSE
                    concat('Title: ', book.name, E'\nDescription: ', book.description,
                        E'\nAuthors: ', (
                            SELECT string_agg(author.name, ', ' ORDER BY author.name, author.id)
                            FROM book_authors link JOIN authors author ON author.id = link.author_id
                            WHERE link.book_id = book.id
                        ), E'\nCategory: ', category.name, E'\nPublisher: ', publisher.name)
                END AS content
            FROM pending_vector_updates pending
            LEFT JOIN books book ON book.id = pending.book_id
            LEFT JOIN categories category ON category.id = book.category_id
            LEFT JOIN publishers publisher ON publisher.id = book.publisher_id
            ORDER BY pending.updated_at, pending.book_id
            LIMIT $1
            """,
            connection
        );

        command.Parameters.AddWithValue(BatchSize);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        List<PendingVectorUpdate> pending = [];

        while (await reader.ReadAsync(cancellationToken))
        {
            pending.Add(
                new(
                    reader.GetGuid(0),
                    reader.GetGuid(1),
                    reader.IsDBNull(2) ? null : reader.GetString(2)
                )
            );
        }

        return pending;
    }
}

[ExcludeFromCodeCoverage]
internal sealed record VectorUpdateBatch(IReadOnlyList<PendingVectorUpdate> Updates);

[ExcludeFromCodeCoverage]
internal sealed record PendingVectorUpdate(Guid BookId, Guid Revision, string? Content);
