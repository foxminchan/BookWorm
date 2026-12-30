using BookWorm.Chassis.Exceptions;
using FluentValidation;
using Grpc.Core;
using Grpc.Core.Interceptors;
using Microsoft.Extensions.Logging;

namespace BookWorm.Chassis.Http.Exceptions;

public sealed class GrpcExceptionInterceptor(ILogger<GrpcExceptionInterceptor> logger) : Interceptor
{
    /// <inheritdoc />
    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request,
        ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation
    )
    {
        try
        {
            return await continuation(request, context);
        }
        catch (RpcException)
        {
            throw;
        }
        catch (NotFoundException exception)
        {
            logger.LogWarning(
                exception,
                "Resource not found processing gRPC method {Method}: {Message}",
                context.Method,
                exception.Message
            );
            throw new RpcException(new(StatusCode.NotFound, exception.Message));
        }
        catch (ValidationException exception)
        {
            var failedFields = string.Join(
                ", ",
                exception.Errors.Select(e => $"{e.PropertyName}:{e.ErrorCode}")
            );
            logger.LogWarning(
                exception,
                "Validation failed processing gRPC method {Method} for fields: {Fields}",
                context.Method,
                failedFields
            );

            var detail = string.Join("; ", exception.Errors.Select(e => e.ErrorMessage));
            if (string.IsNullOrWhiteSpace(detail))
            {
                detail = "Validation failed.";
            }

            throw new RpcException(new(StatusCode.InvalidArgument, detail));
        }
        catch (DomainException exception)
        {
            logger.LogWarning(
                exception,
                "Domain rule violation processing gRPC method {Method}: {Message}",
                context.Method,
                exception.Message
            );
            throw new RpcException(new(StatusCode.FailedPrecondition, exception.Message));
        }
        catch (UnauthorizedAccessException exception)
        {
            logger.LogWarning(
                exception,
                "Unauthorized access processing gRPC method {Method}",
                context.Method
            );
            throw new RpcException(new(StatusCode.Unauthenticated, "Authentication required."));
        }
        catch (OperationCanceledException) when (context.CancellationToken.IsCancellationRequested)
        {
            throw new RpcException(new(StatusCode.Cancelled, "Request was cancelled."));
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "Unhandled exception processing gRPC method {Method}",
                context.Method
            );
            throw new RpcException(new(StatusCode.Internal, "An internal error occurred."));
        }
    }
}
