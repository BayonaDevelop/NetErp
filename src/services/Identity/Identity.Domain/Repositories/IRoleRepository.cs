using Identity.Domain.Entities;

namespace Identity.Domain.Repositories;

public interface IRoleRepository
{
  Task<bool> ExistsAsync(int roleId, CancellationToken cancellationToken);

  Task<IReadOnlyList<Role>> ListAsync(CancellationToken cancellationToken);
}
