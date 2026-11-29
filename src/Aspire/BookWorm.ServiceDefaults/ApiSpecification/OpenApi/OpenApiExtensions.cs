using BookWorm.ServiceDefaults.ApiSpecification.OpenApi.Transformers;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.Routing;

namespace BookWorm.ServiceDefaults.ApiSpecification.OpenApi;

public static class OpenApiExtensions
{
    extension(WebApplication app)
    {
        /// <summary>
        ///     Maps the default OpenAPI endpoints for local development.
        /// </summary>
        /// <remarks>
        ///     This is intentionally enabled only in development to avoid exposing
        ///     API specification endpoints in non-development environments.
        /// </remarks>
        public void UseDefaultOpenApi()
        {
            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
                app.MapGet("/", [ShortCircuit] () => TypedResults.Redirect("openapi/v1.json"))
                    .ExcludeFromDescription();
            }
        }
    }

    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Registers the default OpenAPI configuration for the service.
        /// </summary>
        /// <param name="configure">
        ///     Optional callback to customize <see cref="OpenApiOptions" /> after the default transformers are applied.
        /// </param>
        /// <remarks>
        ///     Adds authorization metadata and security scheme definitions to keep API documentation consistent across services.
        /// </remarks>
        public void AddDefaultOpenApi(Action<OpenApiOptions>? configure = null)
        {
            services.AddOpenApi(options =>
            {
                options.AddOperationTransformer<AuthorizationChecksTransformer>();
                options.AddOperationTransformer<ETagOperationTransformer>();
                options.AddDocumentTransformer<SecuritySchemeDefinitionsTransformer>();
                configure?.Invoke(options);
            });
        }
    }

    extension(IEndpointConventionBuilder builder)
    {
        /// <summary>
        ///     Adds an <see cref="IOpenApiOperationTransformer" /> of type <typeparamref name="TTransformer" /> to the endpoint.
        /// </summary>
        /// <typeparam name="TTransformer">The <see cref="IOpenApiOperationTransformer" /> type to apply.</typeparam>
        /// <returns>The <see cref="IEndpointConventionBuilder" /> for chaining.</returns>
        public IEndpointConventionBuilder AddOpenApiOperationTransformer<TTransformer>()
            where TTransformer : class, IOpenApiOperationTransformer
        {
            builder.AddOpenApiOperationTransformer(
                (operation, context, cancellationToken) =>
                {
                    var transformer = ActivatorUtilities.GetServiceOrCreateInstance<TTransformer>(
                        context.ApplicationServices
                    );
                    return transformer.TransformAsync(operation, context, cancellationToken);
                }
            );
            return builder;
        }
    }
}
