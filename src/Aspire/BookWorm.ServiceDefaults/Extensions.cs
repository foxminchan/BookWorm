using System.Diagnostics;
using Azure.Monitor.OpenTelemetry.AspNetCore;
using BookWorm.Chassis.Logging;
using BookWorm.Chassis.OpenTelemetry;
using BookWorm.Chassis.OpenTelemetry.ActivityScope;
using BookWorm.ServiceDefaults.Cors;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace BookWorm.ServiceDefaults;

// Adds common Aspire services: service discovery, resilience, health checks, and OpenTelemetry.
// This project should be referenced by each service project in your solution.
// To learn more about using this project, see https://aka.ms/dotnet/aspire/service-defaults
public static class Extensions
{
    extension(WebApplication app)
    {
        /// <summary>
        ///     Maps health check endpoints for readiness and liveness probing.
        /// </summary>
        /// <returns>The <see cref="WebApplication" /> for fluent chaining.</returns>
        /// <remarks>
        ///     The readiness endpoint requires all checks to pass, while the liveness endpoint
        ///     evaluates only checks tagged with <c>live</c>.
        /// </remarks>
        public WebApplication MapDefaultEndpoints()
        {
            ArgumentNullException.ThrowIfNull(app);

            // All health checks must pass for app to be considered ready to accept traffic after starting.
            app.MapHealthChecks(Http.Endpoints.HealthEndpointPath)
                .ShortCircuit()
                .DisableRateLimiting();

            // Only health checks tagged with the "live" tag must pass for app to be considered alive.
            app.MapHealthChecks(
                    Http.Endpoints.AlivenessEndpointPath,
                    new() { Predicate = r => r.Tags.Contains("live") }
                )
                .ShortCircuit()
                .DisableRateLimiting();

            return app;
        }

        /// <summary>
        ///     Configures the default HTTP request diagnostics middleware pipeline, including
        ///     request checkpoints, HTTP logging, and request latency telemetry.
        /// </summary>
        /// <returns>The <see cref="WebApplication" /> for fluent chaining.</returns>
        public WebApplication UseDefaultDiagnostics()
        {
            ArgumentNullException.ThrowIfNull(app);

            app.UseRequestCheckpoint();
            app.UseHttpLogging();
            app.UseRequestLatencyTelemetry();

            return app;
        }

        /// <summary>
        ///     Configures the default HTTP middleware pipeline (forwarded headers, HSTS in non-development,
        ///     request diagnostics, exception handling, status code pages, CORS, and rate limiting).
        /// </summary>
        /// <param name="configureCors">
        ///     Optional custom CORS middleware registration. When <see langword="null" />,
        ///     <see cref="CorsExtensions.UseDefaultCors" /> is used.
        /// </param>
        /// <returns>The <see cref="WebApplication" /> for fluent chaining.</returns>
        public WebApplication UseDefaultMiddleware(Action<WebApplication>? configureCors = null)
        {
            ArgumentNullException.ThrowIfNull(app);

            app.UseForwardedHeaders();

            if (!app.Environment.IsDevelopment())
            {
                app.UseHsts();
            }

            app.UseDefaultDiagnostics();

            app.UseExceptionHandler();

            app.UseStatusCodePages();

            if (configureCors is not null)
            {
                configureCors(app);
            }
            else
            {
                app.UseDefaultCors();
            }

            app.UseRateLimiter();

            return app;
        }
    }

    extension<TBuilder>(TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        /// <summary>
        ///     Configures the default platform capabilities for a service host.
        /// </summary>
        /// <returns>The <typeparamref name="TBuilder" /> for fluent chaining.</returns>
        /// <remarks>
        ///     This enables OpenTelemetry, baseline health checks, service discovery, and
        ///     default HTTP client resilience/service discovery behavior.
        /// </remarks>
        public TBuilder AddServiceDefaults()
        {
            ArgumentNullException.ThrowIfNull(builder);

            builder.ConfigureOpenTelemetry();

            builder.AddDefaultHealthChecks();

            builder.Services.AddServiceDiscovery();

            builder.Services.ConfigureHttpClientDefaults(http =>
            {
                http.RemoveAllResilienceHandlers();

                // Turn on resilience by default with a sliding-window retry budget
                http.AddStandardResilienceHandler().UseBudgetedRetries();

                // Turn on service discovery by default
                http.AddServiceDiscovery();
            });

            builder.Services.Configure<KestrelServerOptions>(options =>
            {
                options.AddServerHeader = false;
                options.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(10);
                options.Limits.Http2.MaxStreamsPerConnection = 250;
                options.Limits.Http2.InitialConnectionWindowSize = 1024 * 1024;
                options.Limits.Http2.InitialStreamWindowSize = 768 * 1024;
                options.Limits.Http2.KeepAlivePingDelay = TimeSpan.FromSeconds(30);
                options.Limits.Http2.KeepAlivePingTimeout = TimeSpan.FromSeconds(10);
            });

            return builder;
        }

        private void AddDefaultHealthChecks()
        {
            builder
                .Services.AddHealthChecks()
                // Add a default liveness check to ensure app is responsive
                .AddCheck("self", () => HealthCheckResult.Healthy(), ["live"]);
        }

        private void AddLogging()
        {
            var logger = builder.Logging;
            var services = builder.Services;

            logger.EnableEnrichment();
            builder.AddApplicationEnricher();

            services.AddHttpLogging();
            services.AddRequestCheckpoint();
            services.AddRequestLatencyTelemetry();
            services.AddHttpServerLatencyTelemetry();

            logger.AddOpenTelemetry(logging =>
            {
                logging.IncludeFormattedMessage = true;
                logging.IncludeScopes = true;
            });

            logger.AddTraceBasedSampler();
        }

        private void AddDefaultOpenTelemetry()
        {
            Activity.DefaultIdFormat = ActivityIdFormat.W3C;

            builder
                .AddOpenTelemetry()
                .WithMetrics(metrics =>
                {
                    metrics
                        .AddAspNetCoreInstrumentation()
                        .AddHttpClientInstrumentation()
                        .AddRuntimeInstrumentation()
                        .AddMeter(ActivitySourceProvider.DefaultSourceName);
                })
                .WithTracing(tracing =>
                {
                    if (builder.Environment.IsDevelopment())
                    {
                        tracing.SetSampler(new AlwaysOnSampler());
                    }

                    tracing
                        .AddSource(builder.Environment.ApplicationName)
                        .AddAspNetCoreInstrumentation(options =>
                        {
                            // Don't trace requests to the health endpoint to avoid filling the dashboard with noise
                            options.Filter = httpContext =>
                                !(
                                    httpContext.Request.Path.StartsWithSegments(
                                        Http.Endpoints.HealthEndpointPath
                                    )
                                    || httpContext.Request.Path.StartsWithSegments(
                                        Http.Endpoints.AlivenessEndpointPath
                                    )
                                );
                            options.RecordException = true;
                        })
                        .AddGrpcClientInstrumentation()
                        .AddHttpClientInstrumentation(options => options.RecordException = true)
                        .AddFixHttpRouteProcessor()
                        .AddSource(ActivitySourceProvider.DefaultSourceName);
                });
        }

        private void ConfigureOpenTelemetry()
        {
            var services = builder.Services;

            services.AddHttpContextAccessor();

            builder.AddLogging();

            builder.AddDefaultOpenTelemetry();

            builder.AddOpenTelemetryExporters();
        }

        private void AddOpenTelemetryExporters()
        {
            var useOtlpExporter = !string.IsNullOrWhiteSpace(
                builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]
            );

            if (useOtlpExporter)
            {
                builder.Services.AddOpenTelemetry().UseOtlpExporter();
            }

            if (
                !string.IsNullOrWhiteSpace(
                    builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"]
                )
            )
            {
                builder.Services.AddOpenTelemetry().UseAzureMonitor();
            }
        }
    }
}
