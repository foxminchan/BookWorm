using Aspire.Hosting.Dotnet;

namespace BookWorm.AppHost.Extensions.Network;

internal static class UrlExtensions
{
    extension<T>(IResourceBuilder<T> builder)
        where T : IResource
    {
        public IResourceBuilder<T> WithDisplayUrls(
            string? displayText = null,
            string? endpointName = null,
            string? path = null
        )
        {
            switch (builder)
            {
                case IResourceBuilder<ProjectResource> projectBuilder:
                    projectBuilder.WithHttpHealthCheck(Http.Endpoints.HealthEndpointPath);
                    break;
                case IResourceBuilder<DotnetProjectResource> dotnetProjectBuilder:
                    dotnetProjectBuilder.WithHttpHealthCheck(Http.Endpoints.HealthEndpointPath);
                    break;
            }

            if (builder.ApplicationBuilder.ExecutionContext.IsPublishMode)
            {
                return builder;
            }

            return builder.WithUrls(c =>
            {
                EndpointReference? TryGetExistingEndpoint(string? name)
                {
                    return name is not null && c.GetEndpoint(name) is { Exists: true } e ? e : null;
                }

                var endpoint = TryGetExistingEndpoint(endpointName)
                    ?? TryGetExistingEndpoint(Uri.UriSchemeHttps)
                    ?? TryGetExistingEndpoint(Uri.UriSchemeHttp);

                if (endpoint is null)
                {
                    return;
                }

                displayText ??= Services.ToClientName(builder.Resource.Name);

                foreach (var url in c.Urls)
                {
                    url.DisplayLocation = UrlDisplayLocation.DetailsOnly;
                }

                c.Urls.Add(
                    new()
                    {
                        Endpoint = endpoint,
                        DisplayText = displayText,
                        DisplayLocation = UrlDisplayLocation.SummaryAndDetails,
                        Url = path ?? "/",
                    }
                );
            });
        }
    }
}
