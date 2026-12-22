using Microsoft.AspNetCore.Http;

namespace BookWorm.Chassis.Utilities;

public static class HttpUtilities
{
    /// <summary>
    ///     Creates a new fluent <see cref="UrlBuilder" /> instance.
    /// </summary>
    /// <returns>A new <see cref="UrlBuilder" />.</returns>
    public static UrlBuilder AsUrlBuilder()
    {
        return new();
    }
}

public sealed class UrlBuilder
{
    private readonly List<string> _pathSegments = [];
    private string? _baseUrl;
    private HostString _host;
    private string? _scheme;

    internal UrlBuilder() { }

    /// <summary>
    ///     Sets the absolute base URL.
    /// </summary>
    /// <param name="baseUrl">An absolute URL string.</param>
    /// <returns>The current <see cref="UrlBuilder" /> for chaining.</returns>
    public UrlBuilder WithBase(string baseUrl)
    {
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out _))
        {
            throw new ArgumentException("Invalid base URL.", nameof(baseUrl));
        }

        _baseUrl = baseUrl.TrimEnd('/');
        return this;
    }

    /// <summary>
    ///     Sets the URI scheme (for example, <c>http</c> or <c>https</c>).
    /// </summary>
    /// <param name="scheme">The URI scheme.</param>
    /// <returns>The current <see cref="UrlBuilder" /> for chaining.</returns>
    public UrlBuilder WithScheme(string scheme)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scheme);
        _scheme = scheme;
        return this;
    }

    /// <summary>
    ///     Sets the host (and optional port) from a string.
    /// </summary>
    /// <param name="host">The host value.</param>
    /// <returns>The current <see cref="UrlBuilder" /> for chaining.</returns>
    public UrlBuilder WithHost(string host)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(host);
        return WithHost(new HostString(host.Trim()));
    }

    /// <summary>
    ///     Sets the host (and optional port) from a <see cref="HostString" />.
    /// </summary>
    /// <param name="host">The host value.</param>
    /// <returns>The current <see cref="UrlBuilder" /> for chaining.</returns>
    public UrlBuilder WithHost(HostString host)
    {
        if (!host.HasValue)
        {
            throw new ArgumentException("Host cannot be empty.", nameof(host));
        }

        _host = host;
        return this;
    }

    /// <summary>
    ///     Appends one or more slash-separated path segments.
    /// </summary>
    /// <param name="path">The path segments to append.</param>
    /// <returns>The current <see cref="UrlBuilder" /> for chaining.</returns>
    public UrlBuilder WithPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return this;
        }

        _pathSegments.AddRange(path.Split('/', StringSplitOptions.RemoveEmptyEntries));

        return this;
    }

    /// <summary>
    ///     Builds and returns the formatted URL string.
    /// </summary>
    /// <returns>The constructed URL string.</returns>
    public string Build()
    {
        var inner = CreateUriBuilder();

        if (_pathSegments.Count > 0)
        {
            var basePath = inner.Path.TrimEnd('/');
            inner.Path = $"{basePath}/{string.Join('/', _pathSegments)}";
        }

        var url = inner.ToString();

        // UriBuilder always appends "/" for root path; strip for scheme+host-only URLs
        if (inner.Path is "/" && _pathSegments.Count == 0)
        {
            url = url.TrimEnd('/');
        }

        return url;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return Build();
    }

    private UriBuilder CreateUriBuilder()
    {
        if (!string.IsNullOrWhiteSpace(_baseUrl))
        {
            var builder = new UriBuilder(_baseUrl);

            if (IsDefaultPort(builder.Scheme, builder.Port))
            {
                builder.Port = -1;
            }

            return builder;
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(_scheme);

        if (!_host.HasValue)
        {
            throw new ArgumentException("Host is required.");
        }

        var inner = new UriBuilder { Scheme = _scheme, Host = _host.Host };

        if (_host.Port is { } port && !IsDefaultPort(_scheme, port))
        {
            inner.Port = port;
        }

        return inner;
    }

    private static bool IsDefaultPort(string scheme, int port)
    {
        return (scheme == Uri.UriSchemeHttps && port == 443)
            || (scheme == Uri.UriSchemeHttp && port == 80);
    }
}
