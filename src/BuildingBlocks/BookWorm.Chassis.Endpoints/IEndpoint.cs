using Microsoft.AspNetCore.Routing;

namespace BookWorm.Chassis.Endpoints;

public interface IEndpoint
{
    /// <summary>
    ///     Maps the endpoint route and metadata onto the route builder.
    /// </summary>
    /// <param name="app">The endpoint route builder.</param>
    void MapEndpoint(IEndpointRouteBuilder app);
}

public interface IEndpoint<TResult> : IEndpoint
{
    /// <summary>
    ///     Handles the endpoint request.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The endpoint result.</returns>
    Task<TResult> HandleAsync(CancellationToken cancellationToken = default);
}

public interface IEndpoint<TResult, in TRequest> : IEndpoint
{
    /// <summary>
    ///     Handles the endpoint request.
    /// </summary>
    /// <param name="request">The request parameter.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The endpoint result.</returns>
    Task<TResult> HandleAsync(TRequest request, CancellationToken cancellationToken = default);
}

public interface IEndpoint<TResult, in TRequest1, in TRequest2> : IEndpoint
{
    /// <summary>
    ///     Handles the endpoint request.
    /// </summary>
    /// <param name="request1">The first request parameter.</param>
    /// <param name="request2">The second request parameter.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The endpoint result.</returns>
    Task<TResult> HandleAsync(
        TRequest1 request1,
        TRequest2 request2,
        CancellationToken cancellationToken = default
    );
}

public interface IEndpoint<TResult, in TRequest1, in TRequest2, in TRequest3> : IEndpoint
{
    /// <summary>
    ///     Handles the endpoint request.
    /// </summary>
    /// <param name="request1">The first request parameter.</param>
    /// <param name="request2">The second request parameter.</param>
    /// <param name="request3">The third request parameter.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The endpoint result.</returns>
    Task<TResult> HandleAsync(
        TRequest1 request1,
        TRequest2 request2,
        TRequest3 request3,
        CancellationToken cancellationToken = default
    );
}
