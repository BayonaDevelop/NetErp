using Addresses.Domain.Repositories;
using Commons.Mediator;

namespace Addresses.Application.Catalogs.Exists;

public sealed class LocalityExistsQueryHandler(ICatalogRepository repository)
  : IQueryHandler<LocalityExistsQuery, bool>
{
  public async Task<bool> HandleAsync(LocalityExistsQuery query, CancellationToken cancellationToken) =>
    await repository.LocalityExistsAsync(query.LocalityId, cancellationToken).ConfigureAwait(false);
}
