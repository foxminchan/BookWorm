using System.Security.Claims;

namespace BookWorm.Chassis.Utilities.Guards;

public static class GuardAgainstAuthorizationExtensions
{
    extension(Guard guard)
    {
        /// <summary>
        ///     Validates that the provided <see cref="ClaimsPrincipal" /> has the specified <paramref name="role" />.
        /// </summary>
        /// <param name="claimsPrincipal">The claims principal to validate.</param>
        /// <param name="role">The required role name.</param>
        /// <param name="message">Optional custom error message.</param>
        /// <exception cref="UnauthorizedAccessException">
        ///     Thrown when the claims principal is null or does not have the required role.
        /// </exception>
        public void NotInRole(ClaimsPrincipal? claimsPrincipal, string role, string? message = null)
        {
            var hasRole =
                claimsPrincipal is not null
                && claimsPrincipal
                    .FindAll(ClaimTypes.Role)
                    .Any(c => string.Equals(c.Value, role, StringComparison.OrdinalIgnoreCase));

            if (!hasRole)
            {
                throw new UnauthorizedAccessException(
                    message ?? $"User does not have the required '{role}' role."
                );
            }
        }
    }
}
