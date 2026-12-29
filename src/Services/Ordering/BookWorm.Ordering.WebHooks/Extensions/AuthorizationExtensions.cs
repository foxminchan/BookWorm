namespace BookWorm.Ordering.WebHooks.Extensions;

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
                    Services.OrderingWebHooks,
                    Authorization.Actions.Read,
                    Authorization.Roles.Admin
                )
                .AddScopePolicy(
                    Authorization.Policies.Write,
                    Services.OrderingWebHooks,
                    Authorization.Actions.Write
                )
                .SetDefaultScopePolicy(
                    Services.OrderingWebHooks,
                    Authorization.Actions.Read,
                    Authorization.Roles.Admin
                );

            services.AddClaimsPrincipal();
        }
    }
}
