using System.Security.Claims;
using BookWorm.Chassis.Utilities.Guards;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Identity.Web;

namespace BookWorm.Chassis.Security.Extensions;

public static class ClaimsPrincipalExtensions
{
    extension(ClaimsPrincipal claimsPrincipal)
    {
        /// <summary>
        ///     Gets the value of the first claim that matches the provided claim type.
        /// </summary>
        /// <param name="claimType">
        ///     The claim type to search for.
        /// </param>
        /// <returns>
        ///     The claim value when a matching claim exists; otherwise, <see langword="null" />.
        /// </returns>
        public string? this[string claimType] => claimsPrincipal.FindFirst(claimType)?.Value;

        /// <summary>
        ///     Gets the caller's unique identifier from standard OIDC and Microsoft Entra ID claims
        ///     (<c>nameidentifier</c>, <c>objectidentifier</c>/<c>oid</c>, or <c>sub</c>).
        /// </summary>
        /// <returns>
        ///     The user identifier when present; otherwise, <see langword="null" />.
        /// </returns>
        public string? GetUserId()
        {
            return claimsPrincipal.GetNameIdentifierId()
                ?? claimsPrincipal.GetObjectId()
                ?? claimsPrincipal[ClaimConstants.Sub];
        }

        /// <summary>
        ///     Gets the caller's unique identifier from standard OIDC and Microsoft Entra ID claims,
        ///     throwing an <see cref="UnauthorizedAccessException" /> when missing.
        /// </summary>
        /// <returns>The authenticated user identifier.</returns>
        public string GetRequiredUserId()
        {
            return Guard.Against.NotAuthenticated(claimsPrincipal.GetUserId());
        }

        /// <summary>
        ///     Determines whether the current principal has the specified role.
        /// </summary>
        /// <param name="role">
        ///     The role value to match.
        /// </param>
        /// <returns>
        ///     <see langword="true" /> if a matching role claim exists; otherwise, <see langword="false" />.
        /// </returns>
        public bool HasRole(string role)
        {
            return claimsPrincipal.IsInRole(role)
                || claimsPrincipal.FindAll(ClaimTypes.Role).Any(c => c.Value == role)
                || claimsPrincipal.FindAll("roles").Any(c => c.Value == role);
        }
    }

    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Registers a transient <see cref="ClaimsPrincipal" /> resolved from the current <see cref="HttpContext" />,
        ///     falling back to an empty principal when outside an HTTP request scope.
        /// </summary>
        /// <returns>The service collection for chaining.</returns>
        public IServiceCollection AddClaimsPrincipal()
        {
            services.TryAddTransient(s =>
                s.GetRequiredService<IHttpContextAccessor>().HttpContext?.User
                ?? new ClaimsPrincipal()
            );
            return services;
        }
    }
}
