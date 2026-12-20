using BookWorm.Chassis.Utilities.Configurations;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Net.Http.Headers;

namespace BookWorm.ServiceDefaults.Cors;

public static class CorsExtensions
{
    private static readonly string[] _defaultExposedHeaders =
    [
        HeaderNames.ETag,
        HeaderNames.Link,
        HeaderNames.RetryAfter,
        HeaderNames.PaginationCount,
    ];

    extension<TBuilder>(TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        /// <summary>
        ///     Registers the CORS policy appropriate for the current environment.
        ///     In development, allows any request from localhost.
        ///     In non-development environments, applies the strongly-typed <see cref="CorsSettings" /> configuration.
        /// </summary>
        /// <returns>The <typeparamref name="TBuilder" /> for fluent chaining.</returns>
        public TBuilder AddDefaultCors()
        {
            ArgumentNullException.ThrowIfNull(builder);

            var services = builder.Services;

            if (builder.Environment.IsDevelopment())
            {
                services.AddCors(options =>
                {
                    options.AddPolicy(CorsConstants.AllowAllCorsPolicy, policyBuilder =>
                    {
                        policyBuilder
                            .SetIsOriginAllowed(Network.IsLocalhostOrigin)
                            .AllowAnyHeader()
                            .AllowAnyMethod()
                            .WithExposedHeaders(_defaultExposedHeaders)
                            .AllowCredentials();
                    });
                });
            }
            else
            {
                builder.Configure<CorsSettings>(CorsSettings.ConfigurationSection);

                services.AddCors();

                services
                    .AddOptions<CorsOptions>()
                    .Configure<IOptions<CorsSettings>>(
                        (options, corsOptions) =>
                        {
                            var corsSettings = corsOptions.Value;

                            options.AddPolicy(
                                CorsConstants.AllowSpecificCorsPolicy,
                                policyBuilder =>
                                {
                                    policyBuilder
                                        .WithOrigins(corsSettings.Origins)
                                        .WithHeaders(corsSettings.Headers)
                                        .WithMethods(corsSettings.Methods)
                                        .WithExposedHeaders(
                                            corsSettings.ExposedHeaders.Length > 0
                                                ? corsSettings.ExposedHeaders
                                                : _defaultExposedHeaders
                                        );

                                    if (corsSettings.MaxAge is { } maxAge)
                                    {
                                        policyBuilder.SetPreflightMaxAge(
                                            TimeSpan.FromSeconds(maxAge)
                                        );
                                    }

                                    if (corsSettings.AllowCredentials)
                                    {
                                        policyBuilder.AllowCredentials();
                                    }
                                }
                            );
                        }
                    );
            }

            return builder;
        }
    }

    extension(WebApplication app)
    {
        /// <summary>
        ///     Applies the CORS middleware using the policy registered by <see cref="CorsExtensions" />.
        ///     Selects <c>AllowAll</c> in development and <c>AllowSpecific</c> in all other environments.
        /// </summary>
        /// <returns>The <see cref="WebApplication" /> for fluent chaining.</returns>
        public WebApplication UseDefaultCors()
        {
            ArgumentNullException.ThrowIfNull(app);

            app.UseCors(
                app.Environment.IsDevelopment()
                    ? CorsConstants.AllowAllCorsPolicy
                    : CorsConstants.AllowSpecificCorsPolicy
            );

            return app;
        }
    }
}
