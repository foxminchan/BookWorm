namespace BookWorm.Chassis.AI.Ingestion;

public interface IIngestionSource<in T>
    where T : class
{
    /// <summary>
    ///     Ingests the specified data item asynchronously.
    /// </summary>
    /// <param name="data">The item to ingest.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task representing the asynchronous ingestion operation.</returns>
    Task IngestDataAsync(T data, CancellationToken cancellationToken = default);
}
