using Commons.Mediator;
using Identity.Domain.Repositories;

namespace Identity.Application.Queries;

public sealed class RoleExistsQueryHandler(IRoleRepository repository) : IQueryHandler<RoleExistsQuery, bool>
{
  public async Task<bool> HandleAsync(RoleExistsQuery query, CancellationToken cancellationToken) =>
    await repository.ExistsAsync(query.RoleId, cancellationToken).ConfigureAwait(false);
}
