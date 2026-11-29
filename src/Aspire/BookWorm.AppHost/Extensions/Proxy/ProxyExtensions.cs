using Aspire.Hosting.Yarp;
using Aspire.Hosting.Yarp.Transforms;

namespace BookWorm.AppHost.Extensions.Proxy;

internal static class ProxyExtensions
{
    private static readonly (string Pattern, string[] Methods)[] _entraProxyRoutes =
    [
        ("/entra/{tenantId:guid}/v2.0/.well-known/openid-configuration", [HttpMethod.Get.Method]),
        ("/entra/{tenantId:guid}/oauth2/v2.0/token", [HttpMethod.Post.Method]),
        ("/entra/{tenantId:guid}/discovery/v2.0/keys", [HttpMethod.Get.Method]),
    ];

    extension(IResourceBuilder<YarpResource> builder)
    {
        public EndpointReference GetBrowserEndpoint()
        {
            var scheme = builder.ApplicationBuilder.ExecutionContext.IsRunMode
                ? Uri.UriSchemeHttps
                : Uri.UriSchemeHttp;

            return builder.GetEndpoint(scheme);
        }
    }

    extension(IDistributedApplicationBuilder builder)
    {
        public ApiGatewayProxyBuilder AddApiGatewayProxy()
        {
            return new(builder);
        }

        internal static IResourceBuilder<YarpResource> ConfigureApiGatewayProxy(
            IResourceBuilder<YarpResource> yarp,
            IReadOnlyList<Service> services,
            IResourceBuilder<ExternalServiceResource>? entraExternal,
            IReadOnlyList<FrontendRoute> frontends
        )
        {
            return yarp.WithConfiguration(yarpBuilder =>
            {
                for (var routeIndex = 0; routeIndex < services.Count; routeIndex++)
                {
                    var service = services[routeIndex];
                    var routeBuilder = yarpBuilder.AddRoute(
                        $"/{service.Name}/{{**remainder}}",
                        service.Resource
                    );

                    routeBuilder
                        .WithOrder(service.Order ?? routeIndex)
                        .WithMaxRequestBodySize(service.MaxRequestBodySize)
                        .WithTransformPathPrefix("/")
                        .WithTransformUseOriginalHostHeader()
                        .WithTransformPathRemovePrefix($"/{service.Name}")
                        .WithTransformXForwarded();

                    ApplySecurityHeaders(routeBuilder);
                }

                var nextOrder = services.Count;

                if (entraExternal is not null)
                {
                    foreach (var (pattern, methods) in _entraProxyRoutes)
                    {
                        var entraRoute = yarpBuilder
                            .AddRoute(pattern, entraExternal)
                            .WithMatchMethods(methods)
                            .WithOrder(nextOrder++)
                            .WithTransformPathRemovePrefix("/entra")
                            .WithTransformUseOriginalHostHeader(false);

                        ApplySecurityHeaders(entraRoute);
                    }
                }

                var serviceNames = services
                    .Select(s => s.Name)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                foreach (var frontend in frontends)
                {
                    var pattern = ResolveFrontendPattern(frontend);
                    var order = ResolveFrontendOrder(
                        frontend,
                        pattern,
                        serviceNames,
                        ref nextOrder
                    );

                    var routeBuilder = yarpBuilder
                        .AddRoute(pattern, frontend.Resource.GetEndpoint(Uri.UriSchemeHttp))
                        .WithOrder(order)
                        .WithTransformUseOriginalHostHeader()
                        .WithTransformXForwarded();

                    ApplySecurityHeaders(routeBuilder);

                    if (!string.IsNullOrWhiteSpace(frontend.ZoneName))
                    {
                        routeBuilder.WithTransformResponseHeader("X-Mfe-Zone", frontend.ZoneName);
                    }
                }
            });
        }
    }

    internal static string ResolveFrontendPattern(FrontendRoute frontend)
    {
        if (!string.IsNullOrEmpty(frontend.Pattern))
        {
            return frontend.Pattern;
        }

        if (string.IsNullOrEmpty(frontend.PathPrefix))
        {
            return "/{**remainder}";
        }

        var trimmedPrefix = frontend.PathPrefix.TrimEnd('/');

        if (frontend.IsExact)
        {
            return string.IsNullOrEmpty(trimmedPrefix) ? "/" : trimmedPrefix;
        }

        return $"{trimmedPrefix}/{{**remainder}}";
    }

    internal static int ResolveFrontendOrder(
        FrontendRoute frontend,
        string pattern,
        IReadOnlySet<string> serviceNames,
        ref int nextOrder
    )
    {
        if (frontend.Order is not null)
        {
            return frontend.Order.Value;
        }

        if (pattern == "/{**remainder}")
        {
            return int.MaxValue;
        }

        if (
            frontend.IsExact
            && MicrofrontendsConfigLoader.CollidesWithService(pattern, serviceNames)
        )
        {
            return -1;
        }

        return nextOrder++;
    }

    internal static void ApplySecurityHeaders(YarpRoute routeBuilder)
    {
        routeBuilder
            .WithTransformResponseHeaderRemove("X-Powered-By")
            .WithTransformResponseHeaderRemove("Server")
            .WithTransformResponseHeader("X-Content-Type-Options", "nosniff", false)
            .WithTransformResponseHeader(
                "Referrer-Policy",
                "strict-origin-when-cross-origin",
                false
            )
            .WithTransformResponseHeader("X-Frame-Options", "DENY", false)
            .WithTransformResponseHeader(
                "Strict-Transport-Security",
                "max-age=63072000; includeSubDomains; preload",
                false
            );
    }
}
