using Asp.Versioning;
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
                app.MapOpenApi().WithDocumentPerVersion();
                app.MapGet("/", [ShortCircuit] () => TypedResults.Redirect("openapi/v1.json"))
                    .ExcludeFromDescription();
            }
        }
    }

    extension(IApiVersioningBuilder builder)
    {
        /// <summary>
        ///     Registers the default versioned OpenAPI configuration for the service.
        /// </summary>
        /// <param name="configure">
        ///     Optional callback to customize <see cref="OpenApiOptions" /> after the default transformers are applied.
        /// </param>
        /// <remarks>
        ///     Adds authorization metadata and security scheme definitions to keep API documentation consistent across services.
        ///     Because this helper wraps <c>Asp.Versioning.OpenApi</c>'s <c>AddOpenApi</c>, the library's
        ///     <c>Assembly.GetCallingAssembly()</c> lookup resolves to <c>BookWorm.Chassis.Endpoints</c> rather than the
        ///     calling service assembly for XML comment discovery. Services that need XML comments discovered from their own
        ///     assembly should call <c>.AddOpenApi(options =&gt; options.Document.AddDefaultOpenApiTransformers(...))</c>
        ///     directly.
        /// </remarks>
        public IApiVersioningBuilder AddDefaultOpenApi(Action<OpenApiOptions>? configure = null)
        {
            return builder.AddOpenApi(options =>
                options.Document.AddDefaultOpenApiTransformers(configure)
            );
        }
    }

    extension(OpenApiOptions options)
    {
        /// <summary>
        ///     Applies the default BookWorm OpenAPI document and operation transformers.
        /// </summary>
        /// <param name="configure">
        ///     Optional callback to customize <see cref="OpenApiOptions" /> after the default transformers are applied.
        /// </param>
        /// <returns>The configured <see cref="OpenApiOptions" /> instance.</returns>
        public OpenApiOptions AddDefaultOpenApiTransformers(
            Action<OpenApiOptions>? configure = null
        )
        {
            ArgumentNullException.ThrowIfNull(options);

            options.AddOperationTransformer<AuthorizationChecksTransformer>();
            options.AddOperationTransformer<ETagOperationTransformer>();
            options.AddDocumentTransformer<SecuritySchemeDefinitionsTransformer>();
            configure?.Invoke(options);
            return options;
        }
    }
}
