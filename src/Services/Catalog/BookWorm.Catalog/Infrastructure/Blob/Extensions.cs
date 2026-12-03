using Azure.Storage.Blobs;
using BookWorm.Constants.Aspire;

namespace BookWorm.Catalog.Infrastructure.Blob;

internal static class Extensions
{
    extension(IHostApplicationBuilder builder)
    {
        public void AddAzureBlobStorage()
        {
            var services = builder.Services;
            builder.AddAzureBlobContainerClient(
                Components.Azure.Storage.BlobContainer(Services.Catalog)
            );
            services.AddScoped<IBlobService, BlobService>();
            services.AddHostedService<BlobDelegationKeyWarmupService>();
        }
    }
}

[ExcludeFromCodeCoverage]
internal sealed class BlobDelegationKeyWarmupService(
    BlobContainerClient client,
    ILogger<BlobDelegationKeyWarmupService> logger
) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await TryWarmAsync(stoppingToken);

        using var timer = new PeriodicTimer(TimeSpan.FromHours(12));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await TryWarmAsync(stoppingToken);
        }
    }

    private async Task TryWarmAsync(CancellationToken cancellationToken)
    {
        try
        {
            await BlobService.WarmUserDelegationKeyAsync(client, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Shutdown requested
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to warm Azure Blob user delegation key.");
        }
    }
}
