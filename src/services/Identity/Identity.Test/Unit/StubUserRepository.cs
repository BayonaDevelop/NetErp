using Identity.Domain.Entities;
using Identity.Domain.Repositories;

namespace Identity.Test.Unit;

public sealed class StubUserRepository : IUserRepository
{
  public List<User> Added { get; } = [];

  public async Task AddAsync(User user, CancellationToken cancellationToken)
  {
    Added.Add(user);
    await Task.CompletedTask.ConfigureAwait(false);
  }

  public Task<bool> DeleteAsync(Guid id, long companyId, CancellationToken cancellationToken) =>
    throw new NotSupportedException();

  public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken) =>
    throw new NotSupportedException();

  public Task<User?> FindByEmailAsync(string email, long companyId, CancellationToken cancellationToken) =>
    throw new NotSupportedException();

  public Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
    throw new NotSupportedException();

  public Task<SessionState?> GetSessionStateAsync(Guid id, CancellationToken cancellationToken) =>
    throw new NotSupportedException();

  public Task LogoutAsync(Guid id, DateTime loggedOutAt, CancellationToken cancellationToken) =>
    throw new NotSupportedException();

  public Task<PagedResult<User>> ListByCompanyAsync(
    long companyId, int page, int pageSize, CancellationToken cancellationToken) =>
    throw new NotSupportedException();
}
