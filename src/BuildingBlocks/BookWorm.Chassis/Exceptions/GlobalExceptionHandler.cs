using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.Buffering;
using Microsoft.Extensions.Logging;

namespace BookWorm.Chassis.Exceptions;

internal sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    PerRequestLogBuffer logBuffer
) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        var traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;

        logger.LogError(
            exception,
            "[{Handler}] Could not process a request on machine {MachineName}. TraceId: {TraceId}",
            nameof(GlobalExceptionHandler),
            Environment.MachineName,
            traceId
        );

        logBuffer.Flush();

        var (statusCode, title) = MapException(exception);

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
            InvalidOperationException or NotSupportedException => (
                StatusCodes.Status409Conflict,
                "The request conflicts with the current state of the resource."
            ),
            _ when IsDbUpdateConcurrencyException(exception) => (
                StatusCodes.Status412PreconditionFailed,
                "The resource was modified by another request. Please retry with the latest version."
            ),
            _ => (StatusCodes.Status500InternalServerError, "We made a mistake but we are on it!"),
        };
    }

    private static bool IsDbUpdateConcurrencyException(Exception exception)
    {
        for (var type = exception.GetType(); type is not null; type = type.BaseType)
        {
            if (
                string.Equals(
                    type.FullName,
                    "Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException",
                    StringComparison.Ordinal
                )
            )
            {
                return true;
            }
        }

        return false;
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
    }
}
