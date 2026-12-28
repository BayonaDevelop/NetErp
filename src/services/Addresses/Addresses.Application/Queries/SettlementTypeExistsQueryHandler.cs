using Addresses.Domain.Repositories;
using Commons.Mediator;

namespace Addresses.Application.Queries;

public sealed class SettlementTypeExistsQueryHandler(ICatalogRepository repository)
  : IQueryHandler<SettlementTypeExistsQuery, bool>
{
  public async Task<bool> HandleAsync(SettlementTypeExistsQuery query, CancellationToken cancellationToken) =>
    await repository.SettlementTypeExistsAsync(query.SettlementTypeId, cancellationToken).ConfigureAwait(false);
}
