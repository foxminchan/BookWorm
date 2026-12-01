using System.Runtime.CompilerServices;

namespace BookWorm.Chassis.Utilities.Guards;

public static class GuardAgainstGuidExtensions
{
    extension(Guard guard)
    {
        /// <summary>
        ///     Validates that the provided string can be parsed as a <see cref="Guid" />.
        /// </summary>
        /// <param name="input">The string to parse.</param>
        /// <param name="message">Optional custom error message.</param>
        /// <param name="parameterName">The name of the parameter being validated.</param>
        /// <returns>The parsed <see cref="Guid" />.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="input" /> is not a valid <see cref="Guid" />.</exception>
        public Guid InvalidGuid(
            string? input,
            string? message = null,
            [CallerArgumentExpression(nameof(input))] string? parameterName = null
        )
        {
            return Guid.TryParse(input, out var parsed)
                ? parsed
                : throw new ArgumentException(
                    message ?? $"Invalid GUID format for '{parameterName}'.",
                    parameterName
                );
        }
    }
}
