namespace BookWorm.Chassis.Utilities;

public static class ServiceDiscoveryUtilities
{
    /// <summary>
    ///     Retrieves the endpoint URI configured for the specified service and endpoint name.
    /// </summary>
    /// <param name="serviceName">The Aspire service name.</param>
    /// <param name="endpointName">The endpoint scheme or name (for example, <c>https</c> or <c>http</c>).</param>
    /// <param name="index">The zero-based endpoint index.</param>
    /// <returns>The endpoint URI string if found; otherwise, <see langword="null" />.</returns>
    public static string? GetServiceEndpoint(string serviceName, string endpointName, int index = 0)
    {
        return Environment.GetEnvironmentVariable(
            $"services__{serviceName}__{endpointName}__{index}"
        );
    }

    /// <summary>
    ///     Retrieves the HTTPS endpoint URI for the specified service, falling back to HTTP if unavailable.
    /// </summary>
    /// <param name="serviceName">The Aspire service name.</param>
    /// <param name="index">The zero-based endpoint index.</param>
    /// <returns>The endpoint URI string if found; otherwise, <see langword="null" />.</returns>
    public static string? GetServiceEndpoint(string serviceName, int index = 0)
    {
        return GetServiceEndpoint(serviceName, Uri.UriSchemeHttps, index)
            ?? GetServiceEndpoint(serviceName, Uri.UriSchemeHttp, index);
    }

    /// <summary>
    ///     Retrieves the endpoint URI for the specified service or throws if it is not configured.
    /// </summary>
    /// <param name="serviceName">The Aspire service name.</param>
    /// <param name="index">The zero-based endpoint index.</param>
    /// <returns>The resolved endpoint URI string.</returns>
    /// <exception cref="InvalidOperationException">Thrown when no matching endpoint environment variable is set.</exception>
    public static string GetRequiredServiceEndpoint(string serviceName, int index = 0)
    {
        var endpoint = GetServiceEndpoint(serviceName, index);
        return string.IsNullOrEmpty(endpoint)
            ? throw new InvalidOperationException(
                $"Service endpoint for '{serviceName}' not found in environment variables."
            )
            : endpoint;
    }
}
