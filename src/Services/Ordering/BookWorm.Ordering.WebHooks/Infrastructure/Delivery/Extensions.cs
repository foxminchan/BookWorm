using System.Net;
using System.Net.Sockets;
using BookWorm.Ordering.WebHooks.Configurations;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Dispatcher;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Secret;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Signer;
using BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Validation;

namespace BookWorm.Ordering.WebHooks.Infrastructure.Delivery;

internal static class Extensions
{
    private static async Task<NetworkStream> ConnectValidatedSocketAsync(
        IPAddress address,
        int port,
        CancellationToken cancellationToken
    )
    {
        var socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp)
        {
            NoDelay = true,
        };

        try
        {
            await socket.ConnectAsync(address, port, cancellationToken);
            return new(socket, true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    extension(IHostApplicationBuilder builder)
    {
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
                .ConfigurePrimaryHttpMessageHandler(sp =>
                {
                    var optionsMonitor = sp.GetRequiredService<IOptionsMonitor<WebHooksOptions>>();
                    return new SocketsHttpHandler
                    {
                        AllowAutoRedirect = false,
                        ConnectCallback = async (context, cancellationToken) =>
                        {
                            var host = context.DnsEndPoint.Host;
                            var port = context.DnsEndPoint.Port;
                            var allowPrivate = optionsMonitor.CurrentValue.AllowPrivateNetworks;

                            if (IPAddress.TryParse(host, out var literalIp))
                            {
                                if (
                                    !allowPrivate && WebhookUrlValidator.IsBlockedAddress(literalIp)
                                )
                                {
                                    throw new WebhookBlockedDestinationException(
                                        "Target URL cannot target loopback, private, or link-local IP addresses."
                                    );
                                }

                                return await ConnectValidatedSocketAsync(
                                    literalIp,
                                    port,
                                    cancellationToken
                                );
                            }

                            var addresses = await Dns.GetHostAddressesAsync(
                                host,
                                cancellationToken
                            );

                            if (addresses.Length == 0)
                            {
                                throw new HttpRequestException(
                                    "Target URL resolves to an unresolvable network address."
                                );
                            }

                            if (
                                !allowPrivate && addresses.Any(WebhookUrlValidator.IsBlockedAddress)
                            )
                            {
                                throw new WebhookBlockedDestinationException(
                                    "Target URL resolves to a blocked network address."
                                );
                            }

                            return await ConnectValidatedSocketAsync(
                                addresses[0],
                                port,
                                cancellationToken
                            );
                        },
                    };
                });
        }
    }
}
