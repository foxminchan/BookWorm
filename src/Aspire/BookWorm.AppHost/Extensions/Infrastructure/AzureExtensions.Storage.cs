using Aspire.Hosting.Yarp;
using Azure.Provisioning;
using BookWorm.AppHost.Extensions.Proxy;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace BookWorm.AppHost.Extensions.Infrastructure;

internal static partial class AzureExtensions
{
    private static IReadOnlyList<string> ResolveBlobCorsOrigins(IConfiguration configuration)
    {
        var configuredOrigins = configuration
            .GetSection("Storage:Cors:AllowedOrigins")
            .Get<string[]>()
            ?? configuration.GetSection("Cors:Origins").Get<string[]>()
            ?? [];

        return
        [
            .. configuredOrigins
                .Select(NormalizeOrigin)
                .Where(static origin => origin is not null)
                .Select(static origin => origin!)
                .Distinct(StringComparer.OrdinalIgnoreCase),
        ];
    }

    private static string? NormalizeOrigin(string? rawOrigin)
    {
        if (string.IsNullOrWhiteSpace(rawOrigin))
        {
            return null;
        }

        var trimmed = rawOrigin.Trim();
        if (trimmed.Contains('*'))
        {
            return null;
        }

        if (
            !Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
        )
        {
            return null;
        }

        return uri.GetLeftPart(UriPartial.Authority);
    }

    extension(IResourceBuilder<AzureStorageResource> builder)
    {
        public IResourceBuilder<AzureStorageResource> RunAsLocalContainer()
        {
            builder.RunAsEmulator(config =>
                config
                    .WithDataVolume()
                    .WithArgs("--disableProductStyleUrl")
                    .WithLifetime(ContainerLifetime.Persistent)
            );

            return builder;
        }

        public void ProvisionAsService(
            IHostEnvironment environment,
            IResourceBuilder<YarpResource>? gateway = null
        )
        {
            var configuredOrigins = ResolveBlobCorsOrigins(
                builder.ApplicationBuilder.Configuration
            );

            if (configuredOrigins.Count == 0 && gateway is not null)
            {
                builder.Resource.Parameters["allowedOrigin"] = gateway
                    .GetBrowserEndpoint()
                    .PrimaryBrowserOrigin;
            }

            builder.ConfigureInfrastructure(infra =>
            {
                var resource = infra
                    .GetProvisionableResources()
                    .OfType<StorageAccount>()
                    .FirstOrDefault();

                if (resource is null)
                {
                    return;
                }

                resource.Sku = new()
                {
                    Name = (environment.IsDevelopment(), environment.IsStaging()) switch
                    {
                        (true, _) => StorageSkuName.StandardLrs,
                        (false, true) => StorageSkuName.StandardZrs,
                        _ => StorageSkuName.StandardGzrs,
                    },
                };

                resource.AccessTier = StorageAccountAccessTier.Hot;
                // Public network access remains enabled as a documented demo tradeoff;
                // production deployments should isolate storage behind Private Endpoints / VNet integration.
                resource.AllowBlobPublicAccess = false;
                resource.MinimumTlsVersion = StorageMinimumTlsVersion.Tls12;

                StorageCorsRule? corsRule = null;

                if (configuredOrigins.Count > 0)
                {
                    corsRule = CreateBlobCorsRule([.. configuredOrigins]);
                }
                else if (gateway is not null)
                {
                    var allowedOrigin = new ProvisioningParameter("allowedOrigin", typeof(string));
                    infra.Add(allowedOrigin);
                    corsRule = CreateBlobCorsRule([allowedOrigin]);
                }

                var existingBlobService = infra
                    .GetProvisionableResources()
                    .OfType<BlobService>()
                    .FirstOrDefault();

                if (corsRule is null)
                {
                    return;
                }

                if (existingBlobService is not null)
                {
                    existingBlobService.CorsRules = [corsRule];
                }
                else
                {
                    var blobService = new BlobService(nameof(BlobService).ToLowerInvariant())
                    {
                        Parent = resource,
                        CorsRules = [corsRule],
                    };

                    infra.Add(blobService);
                }
            });
        }
    }

    private static StorageCorsRule CreateBlobCorsRule(BicepList<string> allowedOrigins)
    {
        return new()
        {
            AllowedMethods =
            [
                CorsRuleAllowedMethod.Get,
                CorsRuleAllowedMethod.Head,
                CorsRuleAllowedMethod.Options,
            ],
            AllowedHeaders = ["*"],
            ExposedHeaders = ["*"],
            MaxAgeInSeconds = 3600,
            AllowedOrigins = allowedOrigins,
        };
    }

    extension(IResourceBuilder<AzureBlobStorageContainerResource> builder)
    {
        public IResourceBuilder<AzureBlobStorageContainerResource> WithAzureStorageExplorer()
        {
            if (!builder.ApplicationBuilder.ExecutionContext.IsRunMode)
            {
                return builder;
            }

            var explorerName = $"{builder.Resource.Parent.Name}-explorer";

            if (
                builder.ApplicationBuilder.Resources.Any(r =>
                    string.Equals(r.Name, explorerName, StringComparison.OrdinalIgnoreCase)
                )
            )
            {
                return builder;
            }

            var storageContainerResource = builder.ApplicationBuilder.CreateResourceBuilder(
                builder.Resource.Parent
            );

            storageContainerResource.WithAzureStorageExplorer();

            return builder;
        }
    }
}
