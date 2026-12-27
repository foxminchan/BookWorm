using System.Diagnostics;
using BookWorm.Chassis.Logging;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BookWorm.Chassis.Exceptions;

internal sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        var traceId =
            Activity.Current is { TraceId: var currentTraceId } && currentTraceId != default
                ? currentTraceId.ToString()
                : httpContext.TraceIdentifier;

        var (statusCode, title) = MapException(exception);
        var method = LogSanitizer.Sanitize(httpContext.Request.Method);
        var path = LogSanitizer.Sanitize(httpContext.Request.Path.Value);

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(
                exception,
                "Unhandled exception for {Method} {Path} responded {StatusCode}",
                method,
                path,
                statusCode
            );
        }
        else
        {
            logger.LogWarning(
                exception,
                "Request {Method} {Path} failed with {StatusCode}",
                method,
                path,
                statusCode
            );
        }

        await TypedResults
            .Problem(
                title: title,
                statusCode: statusCode,
                extensions: [new(nameof(traceId), traceId)]
            )
            .ExecuteAsync(httpContext);

        return true;
    }

    private static (int StatusCode, string Title) MapException(Exception exception)
    {
        return exception switch
        {
            ArgumentOutOfRangeException or ArgumentNullException or ArgumentException => (
                StatusCodes.Status400BadRequest,
                "The request contains invalid or missing parameters."
            ),
            UnauthorizedAccessException => (
                StatusCodes.Status401Unauthorized,
                "Authentication is required to access this resource."
            ),
            InvalidOperationException or NotSupportedException => (
                StatusCodes.Status409Conflict,
                "The request conflicts with the current state of the resource."
            ),
            _ => (StatusCodes.Status500InternalServerError, "We made a mistake but we are on it!"),
        };
    }
}

public static class GlobalExceptionHandlerExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Registers the global exception handler implementation used to map unhandled exceptions to standardized problem
        ///     responses.
        /// </summary>
        public void AddGlobalExceptionHandler()
        {
            services.AddExceptionHandler<GlobalExceptionHandler>();
        }

        /// <summary>
        ///     Registers the default exception handling pipeline (validation, not-found, domain, optional custom handlers,
        ///     global fallback, and problem details).
        /// </summary>
        /// <param name="configure">Optional configuration action to register additional exception handlers.</param>
        /// <returns>The service collection for chaining.</returns>
        public IServiceCollection AddDefaultExceptionHandlers(
            Action<IServiceCollection>? configure = null
        )
        {
            services.AddValidationExceptionHandler();
            services.AddNotFoundExceptionHandler();
            services.AddDomainExceptionHandler();
            configure?.Invoke(services);
            services.AddGlobalExceptionHandler();
            services.AddProblemDetails();
            return services;
        }
    }
}
