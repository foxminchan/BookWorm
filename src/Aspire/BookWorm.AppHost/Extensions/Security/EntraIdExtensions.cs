using Aspire.Hosting.Azure.EntraId.Provisioning;
using Azure.Provisioning.Expressions;

namespace BookWorm.AppHost.Extensions.Security;

internal sealed record EntraAgentIdentities(
    IResourceBuilder<EntraIdApplicationResource> Chat,
    IResourceBuilder<EntraIdApplicationResource> Rating
);

internal static partial class EntraIdExtensions
{
    private const string TokenExchangeAudience = "api://AzureADTokenExchange";

    extension(IDistributedApplicationBuilder builder)
    {
        /// <summary>
        ///     Adds Microsoft Entra ID application registrations for Agent Identities
        ///     (blueprint, Chat agent, and Rating agent) with federated identity credentials
        ///     trusting the parent Entra ID service principal when publishing to Azure.
        /// </summary>
        /// <param name="entraId">The parent Entra ID application resource builder.</param>
        /// <returns>
        ///     An <see cref="EntraAgentIdentities" /> record containing the provisioned agent identity
        ///     resources when in publish mode; otherwise, <see langword="null" />.
        /// </returns>
        public EntraAgentIdentities? AddEntraAgentIdentities(
            IResourceBuilder<EntraIdApplicationResource> entraId
        )
        {
            if (!builder.ExecutionContext.IsPublishMode)
            {
                return null;
            }

            var parentServicePrincipalId = entraId.GetOutput("servicePrincipalId");

            builder
                .AddAgentIdentityApplication(
                    Components.Azure.AgentIdentities.Blueprint,
                    "BookWorm Agent Identity Blueprint",
                    "bookworm-parent-blueprint-fic",
                    parentServicePrincipalId
                )
                .InGroup(ResourceGroups.Security);

            var chat = builder
                .AddAgentIdentityApplication(
                    Components.Azure.AgentIdentities.Chat,
                    "BookWorm Chat Agent",
                    "bookworm-chat-agent-fic",
                    parentServicePrincipalId
                )
                .InGroup(ResourceGroups.Security);

            var rating = builder
                .AddAgentIdentityApplication(
                    Components.Azure.AgentIdentities.Rating,
                    "BookWorm Rating Agent",
                    "bookworm-rating-agent-fic",
                    parentServicePrincipalId
                )
                .InGroup(ResourceGroups.Security);

            return new(chat, rating);
        }

        private IResourceBuilder<EntraIdApplicationResource> AddAgentIdentityApplication(
            [ResourceName] string name,
            string displayName,
            string federatedCredentialName,
            BicepOutputReference parentServicePrincipalId
        )
        {
            return builder
                .AddEntraIdApplication(name)
                .ConfigureInfrastructure(infrastructure =>
                {
                    var parentSpIdParameter = parentServicePrincipalId.AsProvisioningParameter(
                        infrastructure
                    );

                    var application = infrastructure
                        .GetProvisionableResources()
                        .OfType<MicrosoftGraphApplication>()
                        .Single(r => r.BicepIdentifier == "application");

                    application.DisplayName = displayName;

                    var fic = new MicrosoftGraphFederatedIdentityCredential("parentFic")
                    {
                        Name = BicepFunction.Interpolate(
                            $"{application.UniqueName}/{federatedCredentialName}"
                        ),
                        Issuer = BicepFunction.Interpolate(
                            $"https://login.microsoftonline.com/{BicepFunction.GetTenant().TenantId}/v2.0"
                        ),
                        Subject = parentSpIdParameter,
                        Audiences = { TokenExchangeAudience },
                    };
                    fic.DependsOn.Add(application);

                    infrastructure.Add(fic);
                });
        }

        /// <summary>
        ///     Adds a Microsoft Entra ID application registration resource to the distributed application builder
        ///     with application roles, default application ID URI, ACL-based authorization, and local/publish credentials.
        /// </summary>
        /// <param name="name">The name of the Entra ID resource.</param>
        /// <returns>
        ///     An <see cref="IResourceBuilder{EntraIdApplicationResource}" /> representing the configured Entra ID resource.
        /// </returns>
        public IResourceBuilder<EntraIdApplicationResource> AddEntraId(string name)
        {
            return builder
                .AddEntraIdApplication(name)
                .WithApplicationIdUri()
                .WithAppRole(
                    new(
                        Authorization.Roles.Admin,
                        "Admin",
                        "Administrator role for managing all aspects of the application",
                        ["User", "Application"]
                    )
                )
                .WithAppRole(
                    new(
                        Authorization.Roles.BusinessUser,
                        "BusinessUser",
                        "Business user role for managing books and catalog reference data",
                        ["User", "Application"]
                    )
                )
                .WithAppRole(
                    new(
                        Authorization.Roles.Customer,
                        "Customer",
                        "Customer role for browsing and purchasing books",
                        ["User", "Application"]
                    )
                )
                .WithAllowWebApiToBeAuthorizedByACL()
                .RunWithLocalDeveloperCertificateCredential()
                .PublishWithFederatedManagedIdentityCredential();
        }
    }
}
