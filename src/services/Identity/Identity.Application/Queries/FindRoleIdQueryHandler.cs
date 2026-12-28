using Commons.Mediator;
using Identity.Domain.Repositories;

namespace Identity.Application.Queries;

public sealed class FindRoleIdQueryHandler(IRoleRepository repository) : IQueryHandler<FindRoleIdQuery, int?>
{
  public async Task<int?> HandleAsync(FindRoleIdQuery query, CancellationToken cancellationToken) =>
    await repository.FindIdByNameAsync(query.Name, cancellationToken).ConfigureAwait(false);
}
