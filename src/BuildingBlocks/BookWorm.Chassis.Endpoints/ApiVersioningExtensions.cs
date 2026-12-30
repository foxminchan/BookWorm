using Asp.Versioning;
using BookWorm.Constants.Core;
using Microsoft.Extensions.DependencyInjection;

namespace BookWorm.Chassis.Endpoints;

public static class ApiVersioningExtensions
{
    private const string ApiVersionHeaderName = "api-version";

    extension(IServiceCollection service)
    {
        /// <summary>
        ///     Configures API versioning and API explorer metadata for endpoint discovery.
        /// </summary>
        /// <param name="configure">
        ///     Optional callback to customize <see cref="ApiVersioningOptions" /> (for example, deprecation or sunset policies).
        /// </param>
        /// <remarks>
        ///     Sets the default API version to <c>v1</c>, reads REST versions from URL segments
        ///     and headers, and enables version substitution in route templates for grouped API documentation.
        /// </remarks>
        public IApiVersioningBuilder AddVersioning(Action<ApiVersioningOptions>? configure = null)
        {
            return service
                .AddApiVersioning(options =>
                {
                    options.DefaultApiVersion = ApiVersions.V1;
                    options.AssumeDefaultVersionWhenUnspecified = true;
                    options.ApiVersionReader = ApiVersionReader.Combine(
                        new UrlSegmentApiVersionReader(),
                        new HeaderApiVersionReader(ApiVersionHeaderName)
                    );
                    options.ReportApiVersions = true;
                    configure?.Invoke(options);
                })
                .AddApiExplorer(options =>
                {
                    options.GroupNameFormat = "'v'VVV";
                    options.SubstituteApiVersionInUrl = true;
                    options.DefaultApiVersionParameterDescription =
                        "The API version, in the format 'vX' where X is the version number (e.g. v1)";
                });
        }
    }
}
