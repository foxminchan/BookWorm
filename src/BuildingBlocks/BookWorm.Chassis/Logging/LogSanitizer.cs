namespace BookWorm.Chassis.Logging;

public static class LogSanitizer
{
    /// <summary>
    ///     Strips newline characters (<see cref="Environment.NewLine" />, <c>\r</c>, and <c>\n</c>) from
    ///     <paramref name="value" /> to prevent log forging.
    /// </summary>
    /// <param name="value">The raw value to sanitize.</param>
    /// <returns>
    ///     The sanitized string, or <see cref="string.Empty" /> when <paramref name="value" /> is <see langword="null" />
    ///     or empty.
    /// </returns>
    public static string Sanitize(string? value)
    {
        return string.IsNullOrEmpty(value)
            ? string.Empty
            : value
                .Replace(Environment.NewLine, string.Empty)
                .Replace("\r", string.Empty)
                .Replace("\n", string.Empty);
    }
}
