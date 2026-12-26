using Identity.Domain.Entities;

namespace Identity.Domain.Repositories;

public interface IRoleRepository
{
  Task<bool> ExistsAsync(int roleId, CancellationToken cancellationToken);

  /// <summary>
  /// Busca por el nombre o el nombre normalizado, sin distinguir mayúsculas.
  /// </summary>
  Task<int?> FindIdByNameAsync(string name, CancellationToken cancellationToken);

  Task<IReadOnlyList<Role>> ListAsync(CancellationToken cancellationToken);
}
