namespace Masar.Application.Common.Models;

/// <summary>Offset pagination envelope (docs/07-api-contract.md §1).</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public bool HasNextPage => (long)Page * PageSize < TotalCount;
}
