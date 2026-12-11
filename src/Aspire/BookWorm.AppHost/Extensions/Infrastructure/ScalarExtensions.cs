using Aspire.Hosting.Dotnet;
using Microsoft.AspNetCore.Authentication.OAuth;
using Scalar.Aspire;

namespace BookWorm.AppHost.Extensions.Infrastructure;

internal static class ScalarExtensions
{
    extension(IDistributedApplicationBuilder builder)
    {
        /// <summary>
        ///     Adds a Scalar API reference to the distributed application builder with predefined HTTPS, certificate, and
        ///     form-naming settings.
        /// </summary>
        /// <param name="entraId">The Entra ID application resource builder to use for authentication.</param>
        /// <returns>An <see cref="IResourceBuilder{ScalarResource}" /> configured with the specified settings.</returns>
        public IResourceBuilder<ScalarResource> AddScalar(
            IResourceBuilder<EntraIdApplicationResource>? entraId = null
        )
        {
            var scalar = builder.AddScalarApiReference(options =>
                options
                    .PreferHttpsEndpoint()
                    .AllowSelfSignedCertificates()
                    .WithMultipartNaming(ScalarMultipartNaming.IndexedDot)
            );

            return entraId is null ? scalar : scalar.WithReference(entraId);
        }
    }

    extension(IResourceBuilder<ScalarResource> builder)
    {
        /// <summary>
        ///     Configures the Scalar resource builder to include API references with OAuth authorization.
        /// </summary>
        /// <param name="apis">The .NET project resource builders representing the API projects.</param>
        /// <returns>The configured Scalar resource builder with OAuth authorization.</returns>
        public IResourceBuilder<ScalarResource> WithOpenAPI(
            params IResourceBuilder<DotnetProjectResource>[] apis
        )
        {
            var entraId = builder
                .ApplicationBuilder.Resources.OfType<EntraIdApplicationResource>()
                .FirstOrDefault();

            foreach (var api in apis)
            {
                builder.WithApiReference(api, async (options, ctx) =>
                {
                    if (entraId is null)
                    {
                        return;
                    }

                    var clientId = api.Resource.Name;
                    var entraClientId = await entraId.ClientIdOutputReference.GetValueAsync(ctx);
                    var tenantId = await entraId.TenantIdOutputReference.GetValueAsync(ctx);
                    var effectiveTenantId = string.IsNullOrWhiteSpace(tenantId)
                        ? "common"
                        : tenantId;
                    var authority =
                        $"{entraId.Instance.TrimEnd('/')}/{effectiveTenantId}/oauth2/v2.0";

                    options
                        .AddPreferredSecuritySchemes(OAuthDefaults.DisplayName)
                        .AddAuthorizationCodeFlow(OAuthDefaults.DisplayName, flow =>
                        {
                            flow.WithPkce(Pkce.Sha256)
                                .WithAuthorizationUrl($"{authority}/authorize")
                                .WithTokenUrl($"{authority}/token");

                            if (!string.IsNullOrWhiteSpace(entraClientId))
                            {
                                flow.WithClientId(entraClientId);
                            }

                            flow.WithSelectedScopes(
                                $"{clientId}_{Authorization.Actions.Read}",
                                $"{clientId}_{Authorization.Actions.Write}"
                            );
                        });
                });
            }

            return builder;
        }
    }
}
