using BookWorm.Chassis.CQRS.Command;
using BookWorm.Chassis.CQRS.Pipelines;
using BookWorm.Chassis.CQRS.Query;
using BookWorm.Chassis.OpenTelemetry.ActivityScope;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BookWorm.Chassis.CQRS;

public static class Extensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds the command handler metrics collector to the service collection.
        /// </summary>
        /// <returns>
        ///     The current service collection.
        /// </returns>
        public IServiceCollection AddCommandHandlerMetrics()
        {
            services.TryAddSingleton(TimeProvider.System);
            services.TryAddSingleton<CommandHandlerMetrics>();
            return services;
        }

        /// <summary>
        ///     Adds the query handler metrics collector to the service collection.
        /// </summary>
        /// <returns>
        ///     The current service collection.
        /// </returns>
        public IServiceCollection AddQueryHandlerMetrics()
        {
            services.TryAddSingleton(TimeProvider.System);
            services.TryAddSingleton<QueryHandlerMetrics>();
            return services;
        }

        /// <summary>
        ///     Registers the activity pipeline behavior.
        /// </summary>
        /// <returns>
        ///     The current service collection.
        /// </returns>
        public IServiceCollection ApplyActivityBehavior()
        {
            services.TryAddSingleton(TimeProvider.System);
            services.TryAddSingleton<IActivityScope, ActivityScope>();
            services.TryAddSingleton<CommandHandlerMetrics>();
            services.TryAddSingleton<QueryHandlerMetrics>();
            services.TryAddEnumerable(
                ServiceDescriptor.Scoped(typeof(IPipelineBehavior<,>), typeof(ActivityBehavior<,>))
            );
            return services;
        }

        /// <summary>
        ///     Registers the logging pipeline behavior.
        /// </summary>
        /// <returns>
        ///     The current service collection.
        /// </returns>
        public IServiceCollection ApplyLoggingBehavior()
        {
            services.TryAddSingleton(TimeProvider.System);
            services.TryAddEnumerable(
                ServiceDescriptor.Scoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>))
            );
            return services;
        }

        /// <summary>
        ///     Registers the default CQRS pipeline behaviors (logging, activity/metrics, and validation).
        /// </summary>
        /// <returns>
        ///     The current service collection.
        /// </returns>
        public IServiceCollection ApplyDefaultBehaviors()
        {
            return services
                .ApplyLoggingBehavior()
                .ApplyActivityBehavior()
                .ApplyValidationBehavior();
        }

        /// <summary>
        ///     Registers the validation pipeline behavior.
        /// </summary>
        /// <returns>
        ///     The current service collection.
        /// </returns>
        public IServiceCollection ApplyValidationBehavior()
        {
            services.TryAddSingleton<IActivityScope, ActivityScope>();
            services.TryAddEnumerable(
                ServiceDescriptor.Scoped(
                    typeof(IPipelineBehavior<,>),
                    typeof(ValidationBehavior<,>)
                )
            );
            return services;
        }
    }
}
