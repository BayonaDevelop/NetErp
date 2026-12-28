using Addresses.Application.Common;
using Addresses.Application.Dto.Responses;
using Addresses.Domain.Repositories;
using Commons.Mediator;

namespace Addresses.Application.Queries;

public sealed class GetSettlementsQueryHandler(ICatalogRepository repository)
  : IQueryHandler<GetSettlementsQuery, PagedResult<CatalogItemDTO>>
{
  public async Task<PagedResult<CatalogItemDTO>> HandleAsync(
    GetSettlementsQuery query, CancellationToken cancellationToken)
  {
    var page = await repository
      .SearchSettlementsAsync(ParentIdentifier.Parse<long>(query.LocalityId), query.ToSearch(), cancellationToken)
      .ConfigureAwait(false);
    return page.Map(settlement => new CatalogItemDTO(settlement.Id, settlement.Name));
  }
}
