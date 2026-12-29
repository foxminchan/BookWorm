using BookWorm.Chassis.Logging;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BookWorm.Chassis.Exceptions;

public sealed class NotFoundException(string message) : Exception(message)
{
    public static NotFoundException For<T>(Guid id)
    {
        return For<T>(id.ToString());
    }

    public static NotFoundException For<T>(string id)
    {
        return new($"{typeof(T).Name} with id {id} not found.");
    }
}

internal sealed class NotFoundExceptionHandler(ILogger<NotFoundExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        if (exception is not NotFoundException notFoundException)
        {
            return false;
        }

        logger.LogWarning(
            "Resource not found for {Method} {Path}: {Message}",
            LogSanitizer.Sanitize(httpContext.Request.Method),
            LogSanitizer.Sanitize(httpContext.Request.Path.Value),
            LogSanitizer.Sanitize(notFoundException.Message)
        );

        await TypedResults
            .Problem(
                title: "Resource not found.",
                detail: "The requested resource was not found.",
                statusCode: StatusCodes.Status404NotFound
            )
            .ExecuteAsync(httpContext);

        return true;
    }
}

public static class NotFoundExceptionHandlerExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Registers the <see cref="NotFoundExceptionHandler" /> in the ASP.NET Core exception handling pipeline.
        /// </summary>
        public void AddNotFoundExceptionHandler()
        {
            services.AddExceptionHandler<NotFoundExceptionHandler>();
        }
    }
}
