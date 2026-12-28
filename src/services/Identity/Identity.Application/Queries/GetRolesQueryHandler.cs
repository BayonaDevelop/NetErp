using Commons.Mediator;
using Identity.Application.Dto.Responses;
using Identity.Domain.Repositories;

namespace Identity.Application.Queries;

public sealed class GetRolesQueryHandler(IRoleRepository repository) : IQueryHandler<GetRolesQuery, IReadOnlyList<RoleDTO>>
{
  public async Task<IReadOnlyList<RoleDTO>> HandleAsync(GetRolesQuery query, CancellationToken cancellationToken)
  {
    var roles = await repository.ListAsync(cancellationToken).ConfigureAwait(false);
    return [.. roles.Select(role => new RoleDTO(role.Id, role.Name))];
  }
}
