using MailKit.Security;

namespace BookWorm.Notification.Infrastructure.Senders.MailKit;

internal sealed class MailKitClientFactory(MailKitSettings settings, IHostEnvironment environment)
{
    private const int ImplicitTlsPort = 465;

    /// <summary>
    ///     Creates a new connected SMTP client.
    ///     The caller is responsible for disposing the client after use.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A connected <see cref="ISmtpClient" /> instance.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the SMTP endpoint is not configured.</exception>
    public async Task<SmtpClient> CreateClientAsync(CancellationToken cancellationToken = default)
    {
        if (settings.Endpoint is null)
        {
            throw new InvalidOperationException("SMTP endpoint is not configured.");
        }

        var secureSocketOptions = ResolveSecureSocketOptions(
            settings.Endpoint,
            environment.IsDevelopment()
        );
        var port = settings.Endpoint.Port > 0 ? settings.Endpoint.Port : 0;

        var client = new SmtpClient { Timeout = 10_000 };

        try
        {
            await client.ConnectAsync(
                settings.Endpoint.Host,
                port,
                secureSocketOptions,
                cancellationToken
            );

            if (settings is { Username: { } username, Password: { } password })
            {
                await client.AuthenticateAsync(username, password, cancellationToken);
            }

            return client;
        }
        catch
        {
            await client.DisposeAsync();
            throw;
        }
    }

    internal static SecureSocketOptions ResolveSecureSocketOptions(Uri endpoint, bool isDevelopment)
    {
        ArgumentNullException.ThrowIfNull(endpoint);

        if (
            endpoint.Scheme.Equals("smtps", StringComparison.OrdinalIgnoreCase)
            || endpoint.Port == ImplicitTlsPort
        )
        {
            return SecureSocketOptions.SslOnConnect;
        }

        return isDevelopment ? SecureSocketOptions.Auto : SecureSocketOptions.StartTls;
    }
}
