using Addresses.Domain.Entities;
using Addresses.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Addresses.Infrastructure.Repositories;

internal static class CatalogQueryExtensions
{
  // Ignora mayúsculas y acentos, pero distingue la "ñ" de la "n".
  private const string SearchCollation = "Modern_Spanish_CI_AI";

  public static IQueryable<T> FilterByName<T>(this IQueryable<T> source, string? name)
    where T : class, ICatalogEntity =>
    name is null
      ? source
      : source.Where(item => EF.Functions.Collate(item.Name, SearchCollation).Contains(name));

  public static async Task<PagedResult<T>> ToPageAsync<T>(
    this IOrderedQueryable<T> source, CatalogSearch search, CancellationToken cancellationToken)
  {
    var totalCount = await source.CountAsync(cancellationToken).ConfigureAwait(false);
    var offset = (search.Page - 1L) * search.PageSize;
    if (offset >= totalCount)
    {
      return new PagedResult<T>([], totalCount);
    }

    var items = await source
      .Skip((int)offset)
      .Take(search.PageSize)
      .ToListAsync(cancellationToken)
      .ConfigureAwait(false);
    return new PagedResult<T>(items, totalCount);
  }
}
