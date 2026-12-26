using Identity.Domain.Entities;

namespace Identity.Domain.Repositories;

public interface IUserRepository
{
  Task AddAsync(User user, CancellationToken cancellationToken);

  /// <summary>
  /// Borra el usuario solo si pertenece a la empresa. Devuelve falso si no existe.
  /// </summary>
  Task<bool> DeleteAsync(Guid id, long companyId, CancellationToken cancellationToken);

  Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken);

  Task<User?> FindByEmailAsync(string email, long companyId, CancellationToken cancellationToken);

  Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken);

  Task<SessionState?> GetSessionStateAsync(Guid id, CancellationToken cancellationToken);

  Task LogoutAsync(Guid id, DateTime loggedOutAt, CancellationToken cancellationToken);

  Task<PagedResult<User>> ListByCompanyAsync(
    long companyId, int page, int pageSize, CancellationToken cancellationToken);
}
