using Aspire.Hosting.Dotnet;
using Aspire.Hosting.Yarp;
using BookWorm.AppHost.Extensions.Proxy;

namespace BookWorm.AppHost.Extensions.Network;

internal static class CorsExtensions
{
    private const string CorsSection = "Cors";
    private const string AnyHeader = "*";

    private static readonly string[] _allowedMethods =
    [
        HttpMethod.Get.Method,
        HttpMethod.Query.Method,
        HttpMethod.Post.Method,
        HttpMethod.Put.Method,
        HttpMethod.Patch.Method,
        HttpMethod.Delete.Method,
        HttpMethod.Head.Method,
        HttpMethod.Options.Method,
    ];

    extension(IResourceBuilder<DotnetProjectResource> builder)
    {
        /// <summary>
        ///     Injects the <c>Cors</c> configuration section consumed by
        ///     <c>BookWorm.ServiceDefaults.Cors.CorsExtensions.AddDefaultCors</c> in non-development environments,
        ///     allowing the browser-facing origin of the API gateway.
        /// </summary>
        /// <param name="gateway">The YARP gateway that serves the frontends and proxies API requests.</param>
        /// <returns>The resource builder for method chaining.</returns>
        /// <remarks>
        ///     Uses the Aspire <c>PrimaryBrowserOrigin</c> deferred value, which resolves to the origin the browser
        ///     actually uses: <c>*.dev.localhost</c> or Codespaces URLs during local runs, and the public deployed
        ///     origin when publishing to Azure Container Apps. This removes the need to hard-code allowed origins.
        /// </remarks>
        public IResourceBuilder<DotnetProjectResource> WithGatewayCors(
            IResourceBuilder<YarpResource> gateway
        )
        {
            builder
                .WithEnvironment(
                    $"{CorsSection}__Origins__0",
                    gateway.GetBrowserEndpoint().PrimaryBrowserOrigin
                )
                .WithEnvironment($"{CorsSection}__Headers__0", AnyHeader)
                .WithEnvironment($"{CorsSection}__AllowCredentials", bool.TrueString);

            for (var i = 0; i < _allowedMethods.Length; i++)
            {
                builder.WithEnvironment($"{CorsSection}__Methods__{i}", _allowedMethods[i]);
            }

            return builder;
        }

        /// <summary>
        ///     Injects the <c>Cors:Origins</c> configuration consumed by
        ///     <c>BookWorm.McpTools</c> in non-development environments,
        ///     allowing the browser-facing origin of the API gateway.
        /// </summary>
        /// <param name="gateway">The YARP gateway that serves the frontends and proxies API requests.</param>
        /// <returns>The resource builder for method chaining.</returns>
        public IResourceBuilder<DotnetProjectResource> WithMcpCors(
            IResourceBuilder<YarpResource> gateway
        )
        {
            return builder.WithEnvironment(
                $"{CorsSection}__Origins__0",
                gateway.GetBrowserEndpoint().PrimaryBrowserOrigin
            );
        }
    }
}
