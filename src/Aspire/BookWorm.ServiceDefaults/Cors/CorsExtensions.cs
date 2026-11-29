using BookWorm.Chassis.Utilities.Configurations;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Net.Http.Headers;

namespace BookWorm.ServiceDefaults.Cors;

public static class CorsExtensions
{
    private static readonly string[] _defaultExposedHeaders =
    [
        HeaderNames.ETag,
        "Pagination-Count",
        HeaderNames.Link,
        HeaderNames.RetryAfter,
    ];

    extension(IHostApplicationBuilder builder)
    {
        /// <summary>
        ///     Registers the CORS policy appropriate for the current environment.
        ///     In development, allows any request from localhost.
        ///     In non-development environments, applies the strongly-typed <see cref="CorsSettings" /> configuration.
        /// </summary>
        public IHostApplicationBuilder AddDefaultCors()
        {
            return builder.Environment.IsDevelopment()
                ? builder.AddDevelopmentCors()
                : builder.AddSpecificCors();
        }

        private IHostApplicationBuilder AddDevelopmentCors()
        {
            builder.Services.AddCors(options =>
            {
                options.AddPolicy(CorsConstants.AllowAllCorsPolicy, policyBuilder =>
                {
                    policyBuilder
                        .SetIsOriginAllowed(Network.IsLocalhostOrigin)
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .WithExposedHeaders(_defaultExposedHeaders);
                });
            });

            return builder;
        }

        private IHostApplicationBuilder AddSpecificCors()
        {
            builder.Configure<CorsSettings>(CorsSettings.ConfigurationSection);

            var corsSettings = builder
                .Configuration.GetRequiredSection(CorsSettings.ConfigurationSection)
                .Get<CorsSettings>()
                ?? throw new InvalidOperationException(
                    $"Failed to bind CORS settings from configuration section: {CorsSettings.ConfigurationSection}"
                );

            if (
                corsSettings.AllowCredentials
                && corsSettings.Origins.Contains("*", StringComparer.Ordinal)
            )
            {
                throw new InvalidOperationException(
                    "CORS configuration cannot combine wildcard origin '*' with AllowCredentials=true."
                );
            }

            builder.Services.AddCors(options =>
            {
                options.AddPolicy(CorsConstants.AllowSpecificCorsPolicy, policyBuilder =>
                    ConfigureSpecificCorsPolicy(policyBuilder, corsSettings)
                );
            });

            return builder;
        }
    }

    private static void ConfigureSpecificCorsPolicy(
        CorsPolicyBuilder policyBuilder,
        CorsSettings corsSettings
    )
    {
        policyBuilder
            .WithOrigins([.. corsSettings.Origins])
            .WithHeaders([.. corsSettings.Headers])
            .WithMethods([.. corsSettings.Methods])
            .WithExposedHeaders(
                corsSettings.ExposedHeaders.Count > 0
                    ? [.. corsSettings.ExposedHeaders]
                    : _defaultExposedHeaders
            );

        if (corsSettings.MaxAge is not null)
        {
            policyBuilder.SetPreflightMaxAge(TimeSpan.FromSeconds(corsSettings.MaxAge.Value));
        }

        if (corsSettings.AllowCredentials)
        {
            policyBuilder.AllowCredentials();
        }
    }

    extension(WebApplication app)
    {
        /// <summary>
        ///     Applies the CORS middleware using the policy registered by <see cref="CorsExtensions" />.
        ///     Selects <c>AllowAll</c> in development and <c>AllowSpecific</c> in all other environments.
        /// </summary>
        public void UseDefaultCors()
        {
            app.UseCors(
                app.Environment.IsDevelopment()
                    ? CorsConstants.AllowAllCorsPolicy
                    : CorsConstants.AllowSpecificCorsPolicy
            );
        }
    }
}
