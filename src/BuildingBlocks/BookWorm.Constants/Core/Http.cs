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
