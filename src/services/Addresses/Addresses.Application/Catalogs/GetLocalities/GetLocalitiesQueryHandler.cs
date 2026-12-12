using Addresses.Domain.Repositories;
using Commons.Mediator;

namespace Addresses.Application.Catalogs.GetLocalities;

public sealed class GetLocalitiesQueryHandler(ICatalogRepository repository)
  : IQueryHandler<GetLocalitiesQuery, PagedResult<CatalogItemDTO>>
{
  public async Task<PagedResult<CatalogItemDTO>> HandleAsync(
    GetLocalitiesQuery query, CancellationToken cancellationToken)
  {
    var page = await repository
      .SearchLocalitiesAsync(ParentIdentifier.Parse<long>(query.MunicipalityId), query.ToSearch(), cancellationToken)
      .ConfigureAwait(false);
    return page.Map(locality => new CatalogItemDTO(locality.Id, locality.Name));
  }
}
