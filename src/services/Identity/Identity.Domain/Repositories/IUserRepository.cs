using Identity.Domain.Entities;

namespace Identity.Domain.Repositories;

public interface IUserRepository
{
  Task AddAsync(User user, CancellationToken cancellationToken);

  Task<bool> EmailExistsAsync(string email, long companyId, CancellationToken cancellationToken);

  Task<User?> FindByEmailAsync(string email, long companyId, CancellationToken cancellationToken);

  Task<User?> FindByIdAsync(int id, CancellationToken cancellationToken);

  Task<SessionState?> GetSessionStateAsync(int id, CancellationToken cancellationToken);

  Task LogoutAsync(int id, DateTime loggedOutAt, CancellationToken cancellationToken);

  Task<PagedResult<User>> ListByCompanyAsync(
    long companyId, int page, int pageSize, CancellationToken cancellationToken);
}
