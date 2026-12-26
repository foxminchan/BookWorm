using Asp.Versioning.ApiExplorer;
using BookWorm.Chassis.Utilities.Configurations;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;

namespace BookWorm.Chassis.Endpoints.OpenApi.Transformers;

internal sealed class OpenApiInfoDefinitionsTransformer<T>(T appSettings)
    : IOpenApiDocumentTransformer
    where T : AppSettings, new()
{
    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken
    )
    {
        if (appSettings.OpenApi is null)
        {
            return Task.CompletedTask;
        }

        document.Info = appSettings.OpenApi;

        var versionedDescriptionProvider =
            context.ApplicationServices.GetService<IApiVersionDescriptionProvider>();
        var apiDescription = versionedDescriptionProvider?.ApiVersionDescriptions.SingleOrDefault(
            description => description.GroupName == context.DocumentName
        );

        if (apiDescription is null)
        {
            return Task.CompletedTask;
        }

        document.Info.Version = apiDescription.ApiVersion.ToString();

        return Task.CompletedTask;
    }
}

public static class OpenApiInfoDefinitionsTransformerExtensions
{
    extension(OpenApiOptions options)
    {
        /// <summary>
        ///     Adds a document transformer that populates OpenAPI document info from <typeparamref name="T" /> and the API
        ///     version.
        /// </summary>
        /// <typeparam name="T">The application settings type providing <see cref="AppSettings.OpenApi" /> metadata.</typeparam>
        /// <returns>The <see cref="OpenApiOptions" /> for chaining.</returns>
        public OpenApiOptions ApplyOpenApiInfoDefinitions<T>()
            where T : AppSettings, new()
        {
            options.AddDocumentTransformer<OpenApiInfoDefinitionsTransformer<T>>();
            return options;
        }
    }
}
