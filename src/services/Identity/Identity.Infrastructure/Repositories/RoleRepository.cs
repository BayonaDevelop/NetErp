using Identity.Domain.Entities;
using Identity.Domain.Repositories;
using Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure.Repositories;

public sealed class RoleRepository(IdentityDbContext context) : IRoleRepository
{
  public async Task<bool> ExistsAsync(int roleId, CancellationToken cancellationToken) =>
    await context.Roles.AnyAsync(role => role.Id == roleId, cancellationToken).ConfigureAwait(false);

  public async Task<IReadOnlyList<Role>> ListAsync(CancellationToken cancellationToken) =>
    await context.Roles.AsNoTracking().OrderBy(role => role.Name).ThenBy(role => role.Id)
      .ToListAsync(cancellationToken).ConfigureAwait(false);
}
