using Microsoft.AspNetCore.Authorization;
using Microsoft.Identity.Web;

namespace BookWorm.Ordering.Extensions;

internal static class AuthorizationExtensions
{
    extension(IHostApplicationBuilder builder)
    {
        public void AddSecurityServices()
        {
            var services = builder.Services;

            builder.AddDefaultAuthentication();

            services.AddAuthorizationPolicies();

            // Configure ClaimsPrincipal
            services.AddTransient(s =>
                s.GetRequiredService<IHttpContextAccessor>().HttpContext?.User
                ?? new ClaimsPrincipal()
            );
        }
    }

    extension(IServiceCollection services)
    {
        internal void AddAuthorizationPolicies()
        {
            services
                .AddAuthorizationBuilder()
                .AddPolicy(Authorization.Policies.AdminRead, policy =>
                {
                    policy
                        .RequireAuthenticatedUser()
                        .RequireRole(Authorization.Roles.Admin)
                        .RequireScope($"{Services.Ordering}_{Authorization.Actions.Read}");
                })
                .AddPolicy(Authorization.Policies.AdminWrite, policy =>
                {
                    policy
                        .RequireAuthenticatedUser()
                        .RequireRole(Authorization.Roles.Admin)
                        .RequireScope($"{Services.Ordering}_{Authorization.Actions.Write}");
                })
                .AddPolicy(Authorization.Policies.CustomerRead, policy =>
                {
                    policy
                        .RequireAuthenticatedUser()
                        .RequireRole(Authorization.Roles.Customer)
                        .RequireScope($"{Services.Ordering}_{Authorization.Actions.Read}");
                })
                .AddPolicy(Authorization.Policies.CustomerWrite, policy =>
                {
                    policy
                        .RequireAuthenticatedUser()
                        .RequireRole(Authorization.Roles.Customer)
                        .RequireScope($"{Services.Ordering}_{Authorization.Actions.Write}");
                })
                .AddPolicy(Authorization.Policies.Read, policy =>
                {
                    policy
                        .RequireAuthenticatedUser()
                        .RequireRole(Authorization.Roles.Customer, Authorization.Roles.Admin)
                        .RequireScope($"{Services.Ordering}_{Authorization.Actions.Read}");
                })
                .AddPolicy(Authorization.Policies.Write, policy =>
                {
                    policy
                        .RequireAuthenticatedUser()
                        .RequireRole(Authorization.Roles.Customer, Authorization.Roles.Admin)
                        .RequireScope($"{Services.Ordering}_{Authorization.Actions.Write}");
                })
                .SetDefaultPolicy(
                    new AuthorizationPolicyBuilder()
                        .RequireAuthenticatedUser()
                        .RequireRole(Authorization.Roles.Customer, Authorization.Roles.Admin)
                        .RequireScope($"{Services.Ordering}_{Authorization.Actions.Write}")
                        .Build()
                );
        }
    }
}
