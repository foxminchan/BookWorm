using Microsoft.AspNetCore.Authorization;
using Microsoft.Identity.Web;

namespace BookWorm.Chassis.Security.Extensions;

public static class AuthorizationExtensions
{
    extension(AuthorizationBuilder builder)
    {
        /// <summary>
        ///     Adds an authorization policy requiring an authenticated user, the specified service scope
        ///     (<c>{serviceName}_{action}</c>), and optionally one or more roles.
        /// </summary>
        /// <param name="policyName">The name of the policy.</param>
        /// <param name="serviceName">The name of the service.</param>
        /// <param name="action">The action being performed.</param>
        /// <param name="roles">Optional roles required for the policy.</param>
        /// <returns>The <see cref="AuthorizationBuilder" /> instance for chaining.</returns>
        public AuthorizationBuilder AddScopePolicy(
            string policyName,
            string serviceName,
            string action,
            params string[] roles
        )
        {
            return builder.AddPolicy(policyName, policy =>
                ConfigureScopePolicy(policy, serviceName, action, roles)
            );
        }

        /// <summary>
        ///     Sets the default authorization policy requiring an authenticated user, the specified service scope
        ///     (<c>{serviceName}_{action}</c>), and optionally one or more roles.
        /// </summary>
        /// <param name="serviceName">The name of the service.</param>
        /// <param name="action">The action being performed.</param>
        /// <param name="roles">Optional roles required for the policy.</param>
        /// <returns>The <see cref="AuthorizationBuilder" /> instance for chaining.</returns>
        public AuthorizationBuilder SetDefaultScopePolicy(
            string serviceName,
            string action,
            params string[] roles
        )
        {
            var policy = new AuthorizationPolicyBuilder();
            ConfigureScopePolicy(policy, serviceName, action, roles);
            return builder.SetDefaultPolicy(policy.Build());
        }
    }

    private static void ConfigureScopePolicy(
        AuthorizationPolicyBuilder policy,
        string serviceName,
        string action,
        string[] roles
    )
    {
        policy.RequireAuthenticatedUser();

        if (roles.Length > 0)
        {
            policy.RequireRole(roles);
        }

        policy.RequireScope($"{serviceName}_{action}");
    }
}
