using BookWorm.Chassis.EventBus.Dispatcher;
using BookWorm.Chassis.EventBus.Kafka;
using BookWorm.Chassis.EventBus.Wolverine;
using BookWorm.Constants.Aspire;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Wolverine;

namespace BookWorm.Chassis.EventBus;

public static class Extensions
{
    extension(IHostApplicationBuilder builder)
    {
        /// <summary>
        ///     Registers and configures the event bus infrastructure, including handler
        ///     discovery and integration event Kafka topics for <typeparamref name="TAssemblyMarker" />'s assembly.
        /// </summary>
        /// <typeparam name="TAssemblyMarker">Marker type in the assembly containing handlers and events.</typeparam>
        /// <param name="configure">
        ///     Optional callback for additional <see cref="WolverineOptions" /> customization.
        /// </param>
        public void AddEventBus<TAssemblyMarker>(Action<WolverineOptions>? configure = null)
        {
            var assembly = typeof(TAssemblyMarker).Assembly;

            builder.UseEventFramework(opts =>
            {
                opts.Discovery.IncludeAssembly(assembly);
                opts.ConfigureIntegrationEventTopicsIn(builder.Environment, assembly);
                configure?.Invoke(opts);
            });
        }

        /// <summary>
        ///     Registers the Dekaf Schema Registry client and <see cref="IAvroMessageDeserializer" />
        ///     when the schema registry connection string is configured.
        /// </summary>
        public void AddAvroSchemaRegistry()
        {
            if (
                string.IsNullOrWhiteSpace(
                    builder.Configuration.GetConnectionString(Components.SchemaRegistry)
                )
            )
            {
                return;
            }

            builder.AddDekafSchemaRegistryClient(Components.SchemaRegistry);
            builder.Services.TryAddSingleton<
                IAvroMessageDeserializer,
                AvroSchemaRegistryMessageDeserializer
            >();
        }
    }

    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Registers the event dispatcher service in the dependency injection container.
        /// </summary>
        /// <remarks>
        ///     The dispatcher is registered with a scoped lifetime so a single instance is used per request scope.
        /// </remarks>
        public void AddEventDispatcher()
        {
            services.AddScoped<IEventDispatcher, EventDispatcher>();
        }
    }
}
