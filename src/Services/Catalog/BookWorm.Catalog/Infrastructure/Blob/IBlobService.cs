namespace BookWorm.Catalog.Infrastructure.Blob;

public interface IBlobService
{
    Task<string> UploadFileAsync(IFormFile file, CancellationToken cancellationToken = default);
    Task DeleteFileAsync(string urn, CancellationToken cancellationToken = default);
    ValueTask<string> GetFileSasUrlAsync(string urn, CancellationToken cancellationToken = default);
}
