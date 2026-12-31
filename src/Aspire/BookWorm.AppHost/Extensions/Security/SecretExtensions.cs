using Aspire.Hosting.Dotnet;

namespace BookWorm.AppHost.Extensions.Security;

internal static class SecretExtensions
{
    extension(IDistributedApplicationBuilder builder)
    {
        /// <summary>
        ///     Creates a generated secret parameter with minimum length 32 and no special characters.
        /// </summary>
        /// <param name="secretName">The parameter resource name.</param>
        /// <returns>The created <see cref="IResourceBuilder{ParameterResource}" />.</returns>
        public IResourceBuilder<ParameterResource> AddSecret(string secretName)
        {
            return builder
                .AddParameter(secretName, true)
                .WithGeneratedDefault(new() { MinLength = 32, Special = false });
        }
    }

    extension(IResourceBuilder<DotnetProjectResource> builder)
    {
        /// <summary>
        ///     Wires an optional <c>whsk_</c>-prefixed Ed25519 asymmetric webhook signing key parameter
        ///     into <c>WebHooks__AsymmetricSigningKeys__0</c>. In local run mode the environment variable
        ///     is attached only when <c>Parameters:webhook-signing-key</c> is configured so dev startup
        ///     never fails without a key; in publish mode the secret parameter is provisioned for Azure.
        /// </summary>
        public IResourceBuilder<DotnetProjectResource> WithWebhookSigningKey()
        {
            var applicationBuilder = builder.ApplicationBuilder;
            var configuredValue = applicationBuilder.Configuration[
                $"Parameters:{Components.Secret.WebhookSigningKey}"
            ];

            if (
                applicationBuilder.ExecutionContext.IsRunMode
                && string.IsNullOrWhiteSpace(configuredValue)
            )
            {
                return builder;
            }

            var signingKey = applicationBuilder
                .AddParameter(Components.Secret.WebhookSigningKey, secret: true)
                .AsOptional()
                .WithDescription(
                    "Active Standard Webhooks Ed25519 private signing key (whsk_<base64>). Store in user secrets locally and Key Vault in production."
                );

            builder.WithEnvironment("WebHooks__AsymmetricSigningKeys__0", signingKey);
            signingKey.WithParentRelationship(builder);

            return builder;
        }
    }

    extension(IResourceBuilder<ParameterResource> builder)
    {
        /// <summary>
        ///     Configures the resource builder to generate a default parameter value and override the initial state of the
        ///     resource.
        /// </summary>
        /// <param name="generateParameterDefault">
        ///     A delegate used to generate the default parameter value with specified constraints.
        /// </param>
        /// <returns>
        ///     The configured <see cref="IResourceBuilder{ParameterResource}" /> instance with generated default value and proper
        ///     initial state.
        /// </returns>
        public IResourceBuilder<ParameterResource> WithGeneratedDefault(
            GenerateParameterDefault generateParameterDefault
        )
        {
            var generatedParameter = ParameterResourceBuilderExtensions.CreateGeneratedParameter(
                builder.ApplicationBuilder,
                builder.Resource.Name,
                builder.Resource.Secret,
                generateParameterDefault
            );

            builder.Resource.Default = generatedParameter.Default;

            builder.WithInitialState(
                new()
                {
                    ResourceType = "Parameter",
                    IsHidden = true,
                    Properties =
                    [
                        new("parameter.secret", builder.Resource.Secret.ToString()),
                        new(
                            CustomResourceKnownProperties.Source,
                            $"Parameters:{builder.Resource.Name}"
                        ),
                    ],
                }
            );

            return builder;
        }
    }
}
