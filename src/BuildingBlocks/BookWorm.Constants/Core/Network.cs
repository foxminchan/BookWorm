namespace BookWorm.Constants.Core;

public static class Network
{
    public const string Localhost = "localhost";

    /// <summary>
    ///     Determines whether the specified origin uses HTTP or HTTPS and targets <c>localhost</c> or a subdomain of it.
    /// </summary>
    /// <param name="origin">The origin URI string to inspect.</param>
    /// <returns><see langword="true" /> if the origin is an HTTP/HTTPS localhost origin; otherwise, <see langword="false" />.</returns>
    public static bool IsLocalhostOrigin(string origin)
    {
        if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri))
        {
            return false;
        }

        if (
            !uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
            && !uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
        )
        {
            return false;
        }

        return uri.Host.Equals(Localhost, StringComparison.OrdinalIgnoreCase)
            || uri.Host.EndsWith($".{Localhost}", StringComparison.OrdinalIgnoreCase);
    }
}
