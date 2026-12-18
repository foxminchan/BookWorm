using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;

namespace BookWorm.SharedKernel.Results;

public interface IPagedResult
{
    int PageIndex { get; }
    int PageSize { get; }
    long TotalItems { get; }
    long TotalPages { get; }
    bool HasPreviousPage { get; }
    bool HasNextPage { get; }
}

[CollectionBuilder(typeof(PagedResultBuilder), nameof(PagedResultBuilder.Create))]
public sealed class PagedResult<T>(
    IReadOnlyList<T> items,
    int pageIndex,
    int pageSize,
    long totalItems
) : ReadOnlyCollection<T>(items is IList<T> list ? list : [.. items]), IPagedResult
{
    public int PageIndex { get; } = pageIndex;

    public int PageSize { get; } =
        pageSize > 0
            ? pageSize
            : throw new ArgumentOutOfRangeException(
                nameof(pageSize),
                pageSize,
                "Page size must be greater than zero."
            );

    public long TotalItems { get; } =
        totalItems >= 0
            ? totalItems
            : throw new ArgumentOutOfRangeException(
                nameof(totalItems),
                totalItems,
                "Total items cannot be negative."
            );

    public long TotalPages { get; } = (long)Math.Ceiling((double)totalItems / pageSize);
    public bool HasPreviousPage => PageIndex > 1;
    public bool HasNextPage => PageIndex < TotalPages;
}

public static class PagedResultBuilder
{
    public static PagedResult<T> Create<T>(
        IReadOnlyList<T> items,
        int pageIndex,
        int pageSize,
        long totalItems,
        ReadOnlySpan<T> additionalItems
    )
    {
        return additionalItems.IsEmpty
            ? new(items, pageIndex, pageSize, totalItems)
            : new([.. items, .. additionalItems], pageIndex, pageSize, totalItems);
    }

    public static PagedResult<T> Create<T>(
        int pageIndex,
        int pageSize,
        long totalItems,
        ReadOnlySpan<T> items
    )
    {
        return new([.. items], pageIndex, pageSize, totalItems);
    }
}
