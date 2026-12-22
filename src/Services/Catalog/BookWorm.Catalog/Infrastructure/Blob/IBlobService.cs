namespace BookWorm.Catalog.Infrastructure.Blob;

internal interface IBlobService
{
    /// <summary>
    ///     Uploads a non-empty image (<c>image/jpeg</c>, <c>image/png</c>, or <c>image/webp</c>) to blob storage.
    /// </summary>
    /// <param name="file">The uploaded image file.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The stored blob URN in the format <c>urn:{account}:{container}:{blobName}</c>.</returns>
    /// <exception cref="ArgumentException">Thrown when the file is empty or its content type is not allowed.</exception>
    Task<string> UploadFileAsync(IFormFile file, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Deletes the blob and any snapshots referenced by the given URN if it exists.
    /// </summary>
    /// <param name="urn">The blob URN in the format <c>urn:{account}:{container}:{blobName}</c>.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task representing the asynchronous delete operation.</returns>
    /// <exception cref="UrnException">Thrown when the URN format, account, container, or blob name is invalid.</exception>
    Task DeleteFileAsync(string urn, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Generates a read-only SAS URL for the blob referenced by the given URN, expiring after
    ///     <c>CatalogAppSettings.SasExpiryHours</c>. Uses a cached user delegation key when shared-key signing is unavailable.
    /// </summary>
    /// <param name="urn">The blob URN in the format <c>urn:{account}:{container}:{blobName}</c>.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A time-limited read-only SAS URL for the blob.</returns>
    /// <exception cref="UrnException">Thrown when the URN format, account, container, or blob name is invalid.</exception>
    ValueTask<string> GetFileSasUrlAsync(string urn, CancellationToken cancellationToken = default);
}
