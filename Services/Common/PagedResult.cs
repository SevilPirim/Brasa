// File: Services/Common/PagedResult.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Brasa.Services.Common;

/// <summary>
/// Generic paginated result wrapper shared across Admin API and MVC list endpoints.
/// </summary>
/// <typeparam name="T">Projected row DTO type.</typeparam>
public sealed class PagedResult<T>
{
    /// <summary>Current 1-based page number.</summary>
    public int Page { get; init; } = 1;

    /// <summary>Configured maximum items per page.</summary>
    public int PageSize { get; init; } = 15;

    /// <summary>Total matching items across all pages.</summary>
    public int TotalCount { get; init; }

    /// <summary>Total available pages computed from <see cref="TotalCount"/> and <see cref="PageSize"/>.</summary>
    public int TotalPages => PageSize <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));

    /// <summary>Current page items.</summary>
    public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();
}

/// <summary>
/// Reusable pagination, sorting, and filtering helpers for EF Core queries.
/// </summary>
public static class PagingQueryExtensions
{
    /// <summary>Normalizes a 1-based page number.</summary>
    public static int NormalizePage(int page) => Math.Max(1, page);

    /// <summary>Clamps requested page size cleanly between 1 and <paramref name="maxPageSize"/>.</summary>
    public static int NormalizePageSize(int pageSize, int maxPageSize = 100) =>
        Math.Clamp(pageSize, 1, Math.Max(1, maxPageSize));

    /// <summary>Determines whether sort direction specifies descending order.</summary>
    public static bool IsDescending(string? sortDir) =>
        string.Equals(sortDir?.Trim(), "desc", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Materializes a paginated <see cref="PagedResult{TResult}"/> from an ordered <see cref="IQueryable{TSource}"/>.
    /// </summary>
    public static async Task<PagedResult<TResult>> ToPagedResultAsync<TSource, TResult>(
        this IQueryable<TSource> query,
        int page,
        int pageSize,
        Func<TSource, TResult> selector,
        int maxPageSize = 100,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(selector);

        int safePage = NormalizePage(page);
        int safePageSize = NormalizePageSize(pageSize, maxPageSize);

        int totalCount = await query.CountAsync(cancellationToken);
        List<TSource> rows = await query
            .Skip((safePage - 1) * safePageSize)
            .Take(safePageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<TResult>
        {
            Page = safePage,
            PageSize = safePageSize,
            TotalCount = totalCount,
            Items = rows.Select(selector).ToList()
        };
    }
}
