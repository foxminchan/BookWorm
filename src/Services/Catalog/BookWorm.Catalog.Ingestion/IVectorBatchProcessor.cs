namespace BookWorm.Catalog.Ingestion;

public interface IVectorBatchProcessor
{
    /// <summary>
    ///     Processes the next batch of vector ingestion records.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The number of records processed in the batch.</returns>
    Task<int> ProcessAsync(CancellationToken cancellationToken);
}
