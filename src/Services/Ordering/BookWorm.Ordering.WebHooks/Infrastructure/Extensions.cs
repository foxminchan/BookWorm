using BookWorm.Chassis.Data.EF;
using BookWorm.Chassis.Data.Repository;
using BookWorm.Ordering.WebHooks.Configurations;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Dispatcher;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Secret;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Sign;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Validation;

namespace BookWorm.Ordering.WebHooks.Infrastructure;

internal static class Extensions
{
    extension(IHostApplicationBuilder builder)
    {
        public void AddPersistenceServices()
        {
            var services = builder.Services;

            builder.AddAzurePostgresDbContext<WebHooksDbContext>(Components.Database.WebHooks, _ =>
            {
                services.AddMigration<WebHooksDbContext>();
                services.AddRepositories(typeof(WebHooksApiMarker));
            });
        }

        public void AddWebhookDeliveryServices()
        {
            var services = builder.Services;

            services.AddSingleton(TimeProvider.System);

            services
                .AddOptionsWithValidateOnStart<WebHooksOptions>()
                .BindConfiguration(WebHooksOptions.SectionName)
                .ValidateDataAnnotations();

            services.AddSingleton<IWebhookSecretGenerator, WebhookSecretGenerator>();
            services.AddSingleton<IWebhookSigner, StandardWebhookSigner>();
            services.AddSingleton<IWebhookUrlValidator, WebhookUrlValidator>();
            services.AddScoped<IWebhookDispatcher, WebhookDispatcher>();

            services
                .AddHttpClient(WebhookDispatcher.HttpClientName, (sp, client) =>
                {
                    var options = sp.GetRequiredService<
                        IOptionsMonitor<WebHooksOptions>
                    >().CurrentValue;
                    client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
                })
                .ConfigurePrimaryHttpMessageHandler(() =>
                    new SocketsHttpHandler { AllowAutoRedirect = false }
                );
        }
    }
}
