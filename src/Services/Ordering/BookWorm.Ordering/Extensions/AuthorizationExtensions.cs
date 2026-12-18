using BookWorm.Chassis.Security.Extensions;

namespace BookWorm.Ordering.Extensions;

internal static class AuthorizationExtensions
{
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
