using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace BookWorm.Ordering.Infrastructure.Filters;

internal sealed class IdempotencyEndpointFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next
    )
    {
        var request = context.HttpContext.Request;
        var requestMethod = request.Method;
        var requestPath = request.Path;
        var requestId = request.Headers[HeaderNames.RequestId].FirstOrDefault();
        var requestManager =
            context.HttpContext.RequestServices.GetRequiredService<IRequestManager>();
        var logger = context.HttpContext.RequestServices.GetService<
            ILogger<IdempotencyEndpointFilter>
        >();

        if (IsIdempotentMethod(requestMethod))
        {
            return await next(context);
        }

        if (string.IsNullOrWhiteSpace(requestId))
        {
            var error = new ValidationFailure(
                HeaderNames.RequestId,
                $"{HeaderNames.RequestId} header is required for {HttpMethods.Post} and {HttpMethods.Patch} requests."
            );
            throw new ValidationException([error]);
        }

        var userId = context.HttpContext.User.GetUserId() ?? "anonymous";
        var idempotencyKey = $"{userId}:{requestMethod}:{requestPath}:{requestId}";
        var cancellationToken = context.HttpContext.RequestAborted;

        var clientRequest = new ClientRequest
        {
            Id = idempotencyKey,
            Name = $"{requestMethod}:{requestPath}",
            Time = DateTime.UtcNow,
        };

        if (!await requestManager.TryCreateAsync(clientRequest, cancellationToken))
        {
            logger?.LogWarning(
                "Duplicate idempotent request rejected for {Method} {Path} with RequestId {RequestId}",
                LogSanitizer.Sanitize(requestMethod),
                LogSanitizer.Sanitize(requestPath.Value),
                LogSanitizer.Sanitize(requestId)
            );

            return TypedResults.Conflict(
                new ProblemDetails
                {
                    Detail = "Duplicate request: this Request-Id was already processed.",
                }
            );
        }

        try
        {
            var response = await next(context);

            if (
                response
                    is IStatusCodeHttpResult
                    {
                        StatusCode: >= StatusCodes.Status500InternalServerError
                    }
                || context.HttpContext.Response.StatusCode
                    >= StatusCodes.Status500InternalServerError
            )
            {
                await requestManager.DeleteAsync(idempotencyKey, CancellationToken.None);
            }

            return response;
        }
        catch
        {
            try
            {
                await requestManager.DeleteAsync(idempotencyKey, CancellationToken.None);
            }
            catch (Exception cleanupEx)
            {
                logger?.LogError(
                    cleanupEx,
                    "Failed to release idempotency key for {Method} {Path} (RequestId: {RequestId}) after handler failure",
                    LogSanitizer.Sanitize(requestMethod),
                    LogSanitizer.Sanitize(requestPath.Value),
                    LogSanitizer.Sanitize(requestId)
                );
            }

            throw;
        }
    }

    private static bool IsIdempotentMethod(string method)
    {
        return HttpMethods.IsGet(method)
            || HttpMethods.IsDelete(method)
            || HttpMethods.IsPut(method)
            || HttpMethods.IsHead(method)
            || HttpMethods.IsOptions(method);
    }
}

internal static class IdempotencyEndpointFilterExtensions
{
    extension<TBuilder>(TBuilder builder)
        where TBuilder : IEndpointConventionBuilder
    {
        public TBuilder WithIdempotency()
        {
            builder.AddEndpointFilter(new IdempotencyEndpointFilter());
            return builder;
        }
    }
}
