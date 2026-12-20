using Microsoft.Net.Http.Headers;

namespace BookWorm.Constants.Core;

public static class Http
{
    public const string RequestIdHeader = "Request-Id";

    public static class Endpoints
    {
        public const string HealthEndpointPath = "/health";
        public const string AlivenessEndpointPath = "/alive";
    }
}

public static class HeaderNamesExtensions
{
    extension(HeaderNames)
    {
        public static string PaginationCount => "Pagination-Count";
    }
}
