using System.Net;
using System.Net.Sockets;
using BookWorm.Ordering.WebHooks.Configurations;

namespace BookWorm.Ordering.WebHooks.Infrastructure.Delivery.Validation;

internal sealed class WebhookUrlValidator(
    IOptionsMonitor<WebHooksOptions> optionsMonitor,
    Func<string, CancellationToken, Task<IPAddress[]>>? dnsResolver = null
) : IWebhookUrlValidator
{
    private readonly Func<string, CancellationToken, Task<IPAddress[]>> _dnsResolver = dnsResolver
        ?? Dns.GetHostAddressesAsync;

    public async Task<WebhookUrlValidationResult> ValidateAsync(
        string url,
        CancellationToken cancellationToken = default
    )
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return WebhookUrlValidationResult.Failure("Target URL is required.");
        }

        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri))
        {
            return WebhookUrlValidationResult.Failure("Target URL must be a valid absolute URI.");
        }

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            return WebhookUrlValidationResult.Failure(
                "Target URL must not contain embedded credentials."
            );
        }

        var options = optionsMonitor.CurrentValue;

        if (!IsAllowedScheme(uri, options))
        {
            return WebhookUrlValidationResult.Failure("Target URL must use the HTTPS scheme.");
        }

        if (options.AllowPrivateNetworks)
        {
            return WebhookUrlValidationResult.Success();
        }

        return await ValidateHostAsync(uri.DnsSafeHost, cancellationToken);
    }

    private static bool IsAllowedScheme(Uri uri, WebHooksOptions options)
    {
        if (string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return options.AllowInsecureHttp
            && string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsDisallowedHost(string host)
    {
        var normalized = host.TrimEnd('.');
        return string.Equals(normalized, "localhost", StringComparison.OrdinalIgnoreCase)
            || normalized.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase)
            || normalized.EndsWith(".local", StringComparison.OrdinalIgnoreCase)
            || normalized.EndsWith(".internal", StringComparison.OrdinalIgnoreCase);
    }

    private async Task<WebhookUrlValidationResult> ValidateHostAsync(
        string host,
        CancellationToken cancellationToken
    )
    {
        if (string.IsNullOrWhiteSpace(host))
        {
            return WebhookUrlValidationResult.Failure("Target URL must include a valid host.");
        }

        if (IsDisallowedHost(host))
        {
            return WebhookUrlValidationResult.Failure(
                "Target URL cannot target localhost or internal hostnames."
            );
        }

        if (IPAddress.TryParse(host, out var literalIp))
        {
            return IsBlockedAddress(literalIp)
                ? WebhookUrlValidationResult.Failure(
                    "Target URL cannot target loopback, private, or link-local IP addresses."
                )
                : WebhookUrlValidationResult.Success();
        }

        try
        {
            var addresses = await _dnsResolver(host, cancellationToken);
            if (addresses.Length == 0 || addresses.Any(IsBlockedAddress))
            {
                return WebhookUrlValidationResult.Failure(
                    "Target URL resolves to a blocked or unresolvable network address."
                );
            }
        }
        catch (SocketException)
        {
            return WebhookUrlValidationResult.Failure("Target URL host could not be resolved.");
        }

        return WebhookUrlValidationResult.Success();
    }

    internal static bool IsBlockedAddress(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (IPAddress.IsLoopback(address))
        {
            return true;
        }

        switch (address.AddressFamily)
        {
            case AddressFamily.InterNetwork:
            {
                var bytes = address.GetAddressBytes();
                var b0 = bytes[0];
                var b1 = bytes[1];

                switch (b0)
                {
                    // 0.0.0.0/8 (unspecified / current network)
                    case 0:
                    // 10.0.0.0/8 (RFC 1918)
                    case 10:
                    // 100.64.0.0/10 (CGNAT RFC 6598)
                    case 100 when b1 is >= 64 and <= 127:
                    // 127.0.0.0/8 (loopback)
                    case 127:
                    // 169.254.0.0/16 (link-local & cloud metadata 169.254.169.254)
                    case 169 when b1 == 254:
                    // 172.16.0.0/12 (RFC 1918)
                    case 172 when b1 is >= 16 and <= 31:
                    // 192.168.0.0/16 (RFC 1918)
                    case 192 when b1 == 168:
                    // 224.0.0.0/4 (multicast) & 240.0.0.0/4 (reserved/broadcast)
                    case >= 224:
                        return true;
                    default:
                        return false;
                }
            }
            case AddressFamily.InterNetworkV6:
            {
                if (
                    address.Equals(IPAddress.IPv6None)
                    || address.Equals(IPAddress.IPv6Any)
                    || address.IsIPv6LinkLocal
                    || address.IsIPv6Multicast
                    || address.IsIPv6SiteLocal
                    || address.IsIPv6UniqueLocal
                )
                {
                    return true;
                }

                var bytes = address.GetAddressBytes();
                // 6to4 (2002::/16)
                if (bytes[0] == 0x20 && bytes[1] == 0x02)
                {
                    return true;
                }

                // NAT64 well-known prefix (64:ff9b::/96)
                if (
                    bytes[0] == 0x00
                    && bytes[1] == 0x64
                    && bytes[2] == 0xff
                    && bytes[3] == 0x9b
                    && bytes[4] == 0x00
                    && bytes[5] == 0x00
                    && bytes[6] == 0x00
                    && bytes[7] == 0x00
                    && bytes[8] == 0x00
                    && bytes[9] == 0x00
                    && bytes[10] == 0x00
                    && bytes[11] == 0x00
                )
                {
                    return true;
                }

                // NAT64 local-use prefix (64:ff9b:1::/48)
                return bytes[0] == 0x00
                    && bytes[1] == 0x64
                    && bytes[2] == 0xff
                    && bytes[3] == 0x9b
                    && bytes[4] == 0x00
                    && bytes[5] == 0x01;
            }
            default:
                return false;
        }
    }
}
