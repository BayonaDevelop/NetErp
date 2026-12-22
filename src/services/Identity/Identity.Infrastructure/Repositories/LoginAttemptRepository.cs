using Identity.Domain.Entities;
using Identity.Domain.Repositories;
using Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure.Repositories;

public sealed class LoginAttemptRepository(IdentityDbContext context) : ILoginAttemptRepository
{
  public async Task<IReadOnlyList<DateTime>> GetFailuresAfterLastSuccessAsync(
    Guid? userId, string email, string? ipAddress, DateTime since, CancellationToken cancellationToken)
  {
    var attempts = await FromAddress(ForAccount(userId, email), ipAddress)
      .Where(attempt => attempt.AttemptedAt >= since)
      .Select(attempt => new { attempt.AttemptedAt, attempt.Success })
      .ToListAsync(cancellationToken)
      .ConfigureAwait(false);
    var lastSuccess = attempts.Where(attempt => attempt.Success).Select(attempt => attempt.AttemptedAt)
      .DefaultIfEmpty(DateTime.MinValue).Max();
    return [.. attempts
      .Where(attempt => !attempt.Success && attempt.AttemptedAt > lastSuccess)
      .Select(attempt => attempt.AttemptedAt)];
  }

  public async Task AddAsync(LoginAttempt attempt, CancellationToken cancellationToken)
  {
    context.LoginAttempts.Add(attempt);
    await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
  }

  private IQueryable<LoginAttempt> ForAccount(Guid? userId, string email) =>
    userId is { } id
      ? context.LoginAttempts.Where(attempt => attempt.UserId == id)
      : context.LoginAttempts.Where(attempt => attempt.UserId == null && attempt.Email.CompareTo(email) == 0);

  private static IQueryable<LoginAttempt> FromAddress(IQueryable<LoginAttempt> attempts, string? ipAddress) =>
    ipAddress is null
      ? attempts.Where(attempt => attempt.IpAddress == null)
      : attempts.Where(attempt => attempt.IpAddress!.CompareTo(ipAddress) == 0);
}
