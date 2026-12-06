namespace BookWorm.AppHost.Extensions.Security;

internal static partial class EntraIdExtensions
{
    extension<TResource>(IResourceBuilder<TResource> builder)
        where TResource : IDotnetProgramResource, IResourceWithEnvironment
    {
        /// <summary>
        ///     Exposes read/write scopes for the .NET resource on the Microsoft Entra ID application registration
        ///     and injects its <c>AzureAd</c> configuration.
        /// </summary>
        /// <param name="entraId">The Entra ID application resource builder.</param>
        /// <returns>The resource builder for method chaining.</returns>
        public IResourceBuilder<TResource> WithEntraId(
            IResourceBuilder<EntraIdApplicationResource> entraId
        )
        {
            var clientId = builder.Resource.Name;
            var clientName = Services.ToClientName(clientId, "API");

            return builder.WithReference(
                entraId
                    .WithScope(
                        $"{clientId}_{Authorization.Actions.Read}",
                        $"{nameof(Authorization.Actions.Read)} for {clientName}"
                    )
                    .WithScope(
                        $"{clientId}_{Authorization.Actions.Write}",
                        $"{nameof(Authorization.Actions.Write)} for {clientName}"
                    )
            );
        }

        /// <summary>
        ///     Injects <c>AgentIdentities</c> configuration outputs from the provisioned
        ///     Entra Agent Identity resources into the .NET resource.
        /// </summary>
        /// <param name="defaultAgentIdentity">
        ///     The default agent identity resource builder for <c>AgentIdentities:DefaultAgentId</c>,
        ///     or <see langword="null" /> in run mode.
        /// </param>
        /// <param name="agentOverrides">Optional per-service agent identity overrides.</param>
        /// <returns>The resource builder for method chaining.</returns>
        public IResourceBuilder<TResource> WithEntraAgentIdentity(
            IResourceBuilder<EntraIdApplicationResource>? defaultAgentIdentity,
            params (
                string ServiceKey,
                IResourceBuilder<EntraIdApplicationResource>? AgentIdentity
            )[] agentOverrides
        )
        {
            if (defaultAgentIdentity is null)
            {
                return builder;
            }

            builder.WithEnvironment(
                "AgentIdentities__DefaultAgentId",
                defaultAgentIdentity.Resource.ClientIdOutputReference
            );

            foreach (var (serviceKey, agentIdentity) in agentOverrides)
            {
                if (agentIdentity is not null)
                {
                    builder.WithEnvironment(
                        $"AgentIdentities__Agents__{serviceKey}",
                        agentIdentity.Resource.ClientIdOutputReference
                    );
                }
            }

            return builder;
        }
    }
}
