using Identity.Domain.Entities;

namespace Identity.Domain.Repositories;

public interface ILoginAttemptRepository
{
  Task<IReadOnlyList<DateTime>> GetFailuresAfterLastSuccessAsync(
    Guid? userId, string email, string? ipAddress, DateTime since, CancellationToken cancellationToken);

  Task AddAsync(LoginAttempt attempt, CancellationToken cancellationToken);
}
