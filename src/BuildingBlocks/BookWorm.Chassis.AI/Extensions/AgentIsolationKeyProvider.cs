using BookWorm.Chassis.Security.Extensions;
using Microsoft.Agents.AI.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BookWorm.Chassis.AI.Extensions;

internal sealed class AgentIsolationKeyProvider(IHttpContextAccessor httpContextAccessor)
    : IsolationKeyProvider
{
    /// <summary>
    ///     Gets the isolation key for the current authenticated caller.
    /// </summary>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>
    ///     The caller's unique identifier from <see cref="ClaimsPrincipalExtensions.GetUserId" />, or
    ///     <see langword="null" /> when no authenticated caller or identifier claim is present.
    /// </returns>
    /// <remarks>
    ///     Supports unmapped Microsoft Entra ID <c>oid</c> and <c>sub</c> claims in addition to
    ///     <c>ClaimTypes.NameIdentifier</c>.
    /// </remarks>
    public override ValueTask<string?> GetIsolationKeyAsync(
        CancellationToken cancellationToken = default
    )
    {
        var user = httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
        {
            return new((string?)null);
        }

        var userId = user.GetUserId();
        return new(string.IsNullOrWhiteSpace(userId) ? null : userId);
    }
}

public static class AgentIsolationServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Registers <see cref="AgentIsolationKeyProvider" /> as the <see cref="IsolationKeyProvider" />
        ///     for isolating agent sessions and MCP skill caches by authenticated caller identity.
        /// </summary>
        /// <returns>The <see cref="IServiceCollection" /> for chaining.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="services" /> is <see langword="null" />.</exception>
        /// <remarks>
        ///     Ensures <see cref="IHttpContextAccessor" /> is registered and uses <c>TryAddSingleton</c>
        ///     so an existing <see cref="IsolationKeyProvider" /> registration is preserved.
        /// </remarks>
        public IServiceCollection UseAgentIsolation()
        {
            ArgumentNullException.ThrowIfNull(services);

            services.AddHttpContextAccessor();
            services.TryAddSingleton<IsolationKeyProvider, AgentIsolationKeyProvider>();

            return services;
        }
    }
}
