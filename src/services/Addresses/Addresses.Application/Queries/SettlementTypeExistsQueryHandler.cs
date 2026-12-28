using Addresses.Domain.Repositories;
using Commons.Mediator;

namespace Addresses.Application.Catalogs.Exists;

public sealed class SettlementTypeExistsQueryHandler(ICatalogRepository repository)
  : IQueryHandler<SettlementTypeExistsQuery, bool>
{
  public async Task<bool> HandleAsync(SettlementTypeExistsQuery query, CancellationToken cancellationToken) =>
    await repository.SettlementTypeExistsAsync(query.SettlementTypeId, cancellationToken).ConfigureAwait(false);
}
