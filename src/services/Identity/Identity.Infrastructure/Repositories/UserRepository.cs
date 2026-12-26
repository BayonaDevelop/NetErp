using Commons.I18n;
using FluentValidation;
using FluentValidation.Results;
using Identity.Application.Resources;
using Identity.Domain.Entities;
using Identity.Domain.Repositories;
using Identity.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure.Repositories;

public sealed class UserRepository(IdentityDbContext context, TimeProvider clock, ResxLocalizer localizer)
  : IUserRepository
{
  private static readonly int[] DuplicateKeyErrors = [2601, 2627];

  public async Task AddAsync(User user, CancellationToken cancellationToken)
  {
    user.Email = user.Email.Trim();
    user.CreatedAt = clock.GetUtcNow().UtcDateTime;
    context.Users.Add(user);
    try
    {
      await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
    catch (DbUpdateException exception) when (IsDuplicateKey(exception))
    {
      throw new ValidationException(
        [new ValidationFailure(nameof(User.Email), localizer[IdentityMessages.EmailAlreadyExists])]);
    }
  }

  public async Task<bool> DeleteAsync(Guid id, long companyId, CancellationToken cancellationToken) =>
    await context.Users
      .Where(user => user.Id == id && user.CompanyId == companyId)
      .ExecuteDeleteAsync(cancellationToken)
      .ConfigureAwait(false) > 0;

  public async Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken) =>
    await context.Users
      .AnyAsync(user => user.Email.CompareTo(email.Trim()) == 0, cancellationToken)
      .ConfigureAwait(false);

  public async Task<User?> FindByEmailAsync(string email, long companyId, CancellationToken cancellationToken) =>
    await context.Users
      .Include(user => user.UserRoles)
      .ThenInclude(userRole => userRole.Role)
      .FirstOrDefaultAsync(
        user => user.CompanyId == companyId && user.Email.CompareTo(email.Trim()) == 0, cancellationToken)
      .ConfigureAwait(false);

  public async Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
    await context.Users.AsNoTracking().FirstOrDefaultAsync(user => user.Id == id, cancellationToken)
      .ConfigureAwait(false);

  public async Task<PagedResult<User>> ListByCompanyAsync(
    long companyId, int page, int pageSize, CancellationToken cancellationToken)
  {
    var users = context.Users.AsNoTracking().Where(user => user.CompanyId == companyId);
    var total = await users.CountAsync(cancellationToken).ConfigureAwait(false);
    var items = await users
      .OrderBy(user => user.Email)
      .ThenBy(user => user.Id)
      .Skip((page - 1) * pageSize)
      .Take(pageSize)
      .Include(user => user.UserRoles)
      .ThenInclude(userRole => userRole.Role)
      .ToListAsync(cancellationToken)
      .ConfigureAwait(false);
    return new PagedResult<User>(items, total);
  }

  public async Task<SessionState?> GetSessionStateAsync(Guid id, CancellationToken cancellationToken) =>
    await context.Users
      .Where(user => user.Id == id)
      .Select(user => new SessionState(user.LoggedOutAt))
      .FirstOrDefaultAsync(cancellationToken)
      .ConfigureAwait(false);

  public async Task LogoutAsync(Guid id, DateTime loggedOutAt, CancellationToken cancellationToken)
  {
    var transaction = await context.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
    await using (transaction.ConfigureAwait(false))
    {
      await context.Users
        .Where(user => user.Id == id)
        .ExecuteUpdateAsync(setters => setters.SetProperty(user => user.LoggedOutAt, loggedOutAt), cancellationToken)
        .ConfigureAwait(false);
      await context.RefreshTokens
        .Where(token => token.UserId == id && token.RevokedAt == null)
        .ExecuteUpdateAsync(setters => setters.SetProperty(token => token.RevokedAt, loggedOutAt), cancellationToken)
        .ConfigureAwait(false);
      await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }
  }

  private static bool IsDuplicateKey(DbUpdateException exception) =>
    exception.InnerException is SqlException sqlException && DuplicateKeyErrors.Contains(sqlException.Number);
}
