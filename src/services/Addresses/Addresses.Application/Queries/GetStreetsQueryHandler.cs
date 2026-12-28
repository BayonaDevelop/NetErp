using Addresses.Application.Common;
using Addresses.Application.Dto.Responses;
using Addresses.Domain.Repositories;
using Commons.Mediator;

namespace Addresses.Application.Queries;

public sealed class GetStreetsQueryHandler(ICatalogRepository repository)
  : IQueryHandler<GetStreetsQuery, PagedResult<CatalogItemDTO>>
{
  public async Task<PagedResult<CatalogItemDTO>> HandleAsync(
    GetStreetsQuery query, CancellationToken cancellationToken)
  {
    var page = await repository
      .SearchStreetsAsync(ParentIdentifier.Parse<long>(query.SettlementId), query.ToSearch(), cancellationToken)
      .ConfigureAwait(false);
    return page.Map(street => new CatalogItemDTO(street.Id, street.Name));
  }
}
