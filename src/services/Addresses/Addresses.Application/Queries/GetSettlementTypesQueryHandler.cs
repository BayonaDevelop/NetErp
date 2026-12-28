using Addresses.Application.Common;
using Addresses.Application.Dto.Responses;
using Addresses.Domain.Repositories;
using Commons.Mediator;

namespace Addresses.Application.Queries;

public sealed class GetSettlementTypesQueryHandler(ICatalogRepository repository)
  : IQueryHandler<GetSettlementTypesQuery, IReadOnlyList<CatalogItemDTO>>
{
  public async Task<IReadOnlyList<CatalogItemDTO>> HandleAsync(
    GetSettlementTypesQuery query, CancellationToken cancellationToken)
  {
    var types = await repository
      .SearchSettlementTypesAsync(query.Name.TrimToNull(), cancellationToken)
      .ConfigureAwait(false);
    return [.. types.Select(type => new CatalogItemDTO(type.Id, type.Name))];
  }
}
