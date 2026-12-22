using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Azure;
using Aspire.Hosting.Dotnet;
using BookWorm.Constants.Aspire;

namespace BookWorm.Testing.Aspire;

/// <summary>
///     Extensions for adding ephemeral (non-persistent, volume-free) infrastructure
///     resources to per-service Aspire integration test topologies.
/// </summary>
public static class AspireResourceExtensions
{
    extension(IDistributedApplicationBuilder builder)
    {
        /// <summary>
        ///     Adds an ephemeral Dekaf Kafka broker and Schema Registry pair with no data volumes.
        /// </summary>
        public (
            IResourceBuilder<IResourceWithConnectionString> Broker,
            IResourceBuilder<IResourceWithConnectionString> SchemaRegistry
        ) AddEphemeralMessaging(
            string brokerName = Components.Broker,
            string schemaRegistryName = Components.SchemaRegistry
        )
        {
            var broker = builder.AddDekafKafka(brokerName);
            var schemaRegistry = builder.AddDekafSchemaRegistry(schemaRegistryName, broker);

            return (broker, schemaRegistry);
        }

        /// <summary>
        ///     Adds an ephemeral Azure Managed Redis resource running as a local container.
        /// </summary>
        public IResourceBuilder<AzureManagedRedisResource> AddEphemeralRedis(
            string name = Components.Redis
        )
        {
            return builder.AddAzureManagedRedis(name).RunAsContainer();
        }

        /// <summary>
        ///     Adds an ephemeral Azure Postgres Flexible Server running as a local container.
        /// </summary>
        public IResourceBuilder<AzurePostgresFlexibleServerResource> AddEphemeralPostgres(
            string name = Components.Postgres
        )
        {
            return builder.AddAzurePostgresFlexibleServer(name).RunAsContainer();
        }

        /// <summary>
        ///     Adds an ephemeral MailPit SMTP + HTTP API container.
        /// </summary>
        public IResourceBuilder<MailPitContainerResource> AddEphemeralMailPit(
            string name = Components.MailPit
        )
        {
            return builder.AddMailPit(name, smtpPort: 587);
        }

        /// <summary>
        ///     Adds a BookWorm .NET service project by name configured for the Development environment.
        /// </summary>
        public IResourceBuilder<DotnetProjectResource> AddServiceUnderTest(
            string serviceName,
            string projectRelativePath
        )
        {
            var projectPath = RepositoryPaths.GetPath(projectRelativePath);

            return builder
                .AddDotnetProject(serviceName, projectPath)
                .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
                .WithEnvironment("DOTNET_ENVIRONMENT", "Development");
        }
    }
}
