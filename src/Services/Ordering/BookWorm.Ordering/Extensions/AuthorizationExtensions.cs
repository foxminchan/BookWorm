using Microsoft.Identity.Web;

namespace BookWorm.Ordering.Extensions;

internal static class AuthorizationExtensions
{
    public const string CatalogReadPolicy = "CatalogRead";

    extension(IHostApplicationBuilder builder)
    {
        public void AddSecurityServices()
        {
            var services = builder.Services;

            builder.AddDefaultAuthentication();

            services
                .AddAuthorizationBuilder()
                .AddScopePolicy(
                    Authorization.Policies.Admin,
                    Services.Ordering,
                    Authorization.Actions.Read,
                    Authorization.Roles.Admin
                )
                .AddPolicy(CatalogReadPolicy, policy =>
                    policy.RequireScope($"{Services.Catalog}_{Authorization.Actions.Read}")
                )
                .AddScopePolicy(
                    Authorization.Policies.Customer,
                    Services.Ordering,
                    Authorization.Actions.Read,
                    Authorization.Roles.Customer
                )
                .AddScopePolicy(
                    Authorization.Policies.Write,
                    Services.Ordering,
                    Authorization.Actions.Write
                )
                .SetDefaultScopePolicy(
                    Services.Ordering,
                    Authorization.Actions.Read,
                    Authorization.Roles.Customer,
                    Authorization.Roles.Admin
                );

            // Configure ClaimsPrincipal
            services.AddClaimsPrincipal();
        }
    }
}
