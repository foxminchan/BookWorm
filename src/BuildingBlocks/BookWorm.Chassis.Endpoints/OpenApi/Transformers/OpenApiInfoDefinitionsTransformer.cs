using BookWorm.Chassis.Utilities.Configurations;
using Microsoft.AspNetCore.OpenApi;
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

        document.Info.Title = appSettings.OpenApi.Title;
        document.Info.Summary = appSettings.OpenApi.Summary;
        document.Info.Contact = appSettings.OpenApi.Contact;
        document.Info.License = appSettings.OpenApi.License;
        document.Info.TermsOfService = appSettings.OpenApi.TermsOfService;

        if (!string.IsNullOrWhiteSpace(appSettings.OpenApi.Description))
        {
            document.Info.Description = string.IsNullOrWhiteSpace(document.Info.Description)
                ? appSettings.OpenApi.Description
                : $"{appSettings.OpenApi.Description}\n\n{document.Info.Description}";
        }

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
