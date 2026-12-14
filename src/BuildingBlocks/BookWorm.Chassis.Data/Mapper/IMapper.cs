namespace BookWorm.Chassis.Data.Mapper;

public interface IMapper<in TSource, out TDestination>
    where TSource : class
    where TDestination : notnull
{
    /// <summary>
    ///     Maps a source model to a destination object.
    /// </summary>
    /// <param name="source">The source model to map from.</param>
    /// <returns>The mapped destination object.</returns>
    TDestination Map(TSource source);

    /// <summary>
    ///     Maps a collection of source models to a collection of destination objects.
    /// </summary>
    /// <param name="sources">The collection of source models to map from.</param>
    /// <returns>A read-only collection of mapped destination objects.</returns>
    IReadOnlyList<TDestination> Map(IReadOnlyList<TSource> sources)
    {
        return [.. sources.Select(Map)];
    }
}

public interface IAsyncMapper<in TSource, TDestination>
    where TSource : class
    where TDestination : notnull
{
    /// <summary>
    ///     Asynchronously maps a source model to a destination object.
    /// </summary>
    /// <param name="source">The source model to map from.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A <see cref="ValueTask{TResult}" /> representing the mapped destination object.</returns>
    ValueTask<TDestination> MapAsync(TSource source, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Asynchronously maps a collection of source models to a collection of destination objects.
    /// </summary>
    /// <param name="sources">The collection of source models to map from.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask{TResult}" /> representing a read-only collection of mapped destination objects.
    /// </returns>
    async ValueTask<IReadOnlyList<TDestination>> MapAsync(
        IReadOnlyList<TSource> sources,
        CancellationToken cancellationToken = default
    )
    {
        if (sources.Count == 0)
        {
            return [];
        }

        List<TDestination> results = [with(sources.Count)];
        foreach (var source in sources)
        {
            results.Add(await MapAsync(source, cancellationToken));
        }

        return results;
    }
}
