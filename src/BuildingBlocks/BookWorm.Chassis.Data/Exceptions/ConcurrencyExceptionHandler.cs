using System.Diagnostics;
using BookWorm.Chassis.Logging;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BookWorm.Chassis.Data.Exceptions;

internal sealed class ConcurrencyExceptionHandler(ILogger<ConcurrencyExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        if (exception is not DbUpdateConcurrencyException concurrencyException)
        {
            return false;
        }

        var traceId =
            Activity.Current is { TraceId: var currentTraceId } && currentTraceId != default
                ? currentTraceId.ToString()
                : httpContext.TraceIdentifier;

        var entityTypes = string.Join(
            ", ",
            concurrencyException.Entries.Select(static e => e.Metadata.ClrType.Name).Distinct()
        );

        logger.LogWarning(
            concurrencyException,
            "Concurrency conflict for {Method} {Path} on entities [{EntityTypes}]",
            LogSanitizer.Sanitize(httpContext.Request.Method),
            LogSanitizer.Sanitize(httpContext.Request.Path.Value),
            entityTypes
        );

        await TypedResults
            .Problem(
                title: "The resource was modified by another request. Please retry with the latest version.",
                statusCode: StatusCodes.Status412PreconditionFailed,
                extensions: [new(nameof(traceId), traceId)]
            )
            .ExecuteAsync(httpContext);

        return true;
    }
}

public static class ConcurrencyExceptionHandlerExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Registers the <see cref="ConcurrencyExceptionHandler" /> in the ASP.NET Core exception handling pipeline
        ///     to map EF Core concurrency conflicts to 412 Precondition Failed responses.
        /// </summary>
        public void AddConcurrencyExceptionHandler()
        {
            services.AddExceptionHandler<ConcurrencyExceptionHandler>();
        }
    }
}
