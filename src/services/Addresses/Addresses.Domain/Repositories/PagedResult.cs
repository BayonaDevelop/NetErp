namespace Addresses.Domain.Repositories;

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount)
{
  public PagedResult<TResult> Map<TResult>(Func<T, TResult> selector) =>
    new([.. Items.Select(selector)], TotalCount);
}
