using BookWorm.Chassis.Endpoints.OpenApi.Transformers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace BookWorm.Chassis.Endpoints.OpenApi;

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
}
