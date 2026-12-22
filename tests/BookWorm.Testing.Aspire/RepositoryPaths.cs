namespace BookWorm.Testing.Aspire;

/// <summary>
///     Resolves absolute paths relative to the BookWorm repository root.
/// </summary>
public static class RepositoryPaths
{
    private static readonly Lazy<string> RootDirectory = new(FindRepositoryRoot);

    public static string Root => RootDirectory.Value;

    public static string GetPath(params string[] segments)
    {
        return Path.Combine([Root, .. segments]);
    }

    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);

        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "BookWorm.slnx")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new InvalidOperationException(
            $"Could not locate BookWorm.slnx starting from '{AppContext.BaseDirectory}'."
        );
    }
}
