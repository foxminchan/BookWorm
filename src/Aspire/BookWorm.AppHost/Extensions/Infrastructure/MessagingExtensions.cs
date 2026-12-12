namespace BookWorm.AppHost.Extensions.Infrastructure;

internal static class MessagingExtensions
{
    extension(IDistributedApplicationBuilder builder)
    {
        /// <summary>
        ///     Adds the Kafka broker and Schema Registry resources, running them as persistent local containers
        ///     in run mode or as connection strings in publish mode.
        /// </summary>
        /// <param name="brokerName">The resource name for the Kafka broker.</param>
        /// <param name="schemaRegistryName">The resource name for the Schema Registry.</param>
        /// <returns>A tuple containing the configured broker and Schema Registry resource builders.</returns>
        public (
            IResourceBuilder<IResourceWithConnectionString> Broker,
            IResourceBuilder<IResourceWithConnectionString> SchemaRegistry
        ) AddMessaging(string brokerName, string schemaRegistryName)
        {
            if (!builder.ExecutionContext.IsRunMode)
            {
                return (
                    builder.AddConnectionString(brokerName).InGroup(ResourceGroups.Messaging),
                    builder
                        .AddConnectionString(schemaRegistryName)
                        .InGroup(ResourceGroups.Messaging)
                );
            }

            var broker = builder
                .AddDekafKafka(brokerName)
                .WithDataVolume()
                .WithKafkaUI()
                .WithLifetime(ContainerLifetime.Persistent)
                .InGroup(ResourceGroups.Messaging);

            var schemaRegistry = builder
                .AddDekafSchemaRegistry(schemaRegistryName, broker)
                .WithLifetime(ContainerLifetime.Persistent)
                .InGroup(ResourceGroups.Messaging);

            return (broker, schemaRegistry);
        }
    }
}
