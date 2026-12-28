using Addresses.Application.Common;
using Addresses.Application.Dto.Responses;
using Addresses.Domain.Repositories;
using Commons.Mediator;

namespace Addresses.Application.Queries;

public sealed class GetMunicipalitiesQueryHandler(ICatalogRepository repository)
  : IQueryHandler<GetMunicipalitiesQuery, PagedResult<CatalogItemDTO>>
{
  public async Task<PagedResult<CatalogItemDTO>> HandleAsync(
    GetMunicipalitiesQuery query, CancellationToken cancellationToken)
  {
    var page = await repository
      .SearchMunicipalitiesAsync(ParentIdentifier.Parse<long>(query.StateId), query.ToSearch(), cancellationToken)
      .ConfigureAwait(false);
    return page.Map(municipality => new CatalogItemDTO(municipality.Id, municipality.Name));
  }
}
