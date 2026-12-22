using Identity.Domain.Entities;
using Identity.Domain.Repositories;
using Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure.Repositories;

public sealed class RefreshTokenRepository(IdentityDbContext context) : IRefreshTokenRepository
{
  public async Task AddAsync(RefreshToken token, CancellationToken cancellationToken)
  {
    context.RefreshTokens.Add(token);
    await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
  }

  public async Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken) =>
    await context.RefreshTokens
      .Include(token => token.User)
      .ThenInclude(user => user.UserRoles)
      .ThenInclude(userRole => userRole.Role)
      .FirstOrDefaultAsync(token => token.TokenHash.CompareTo(tokenHash) == 0, cancellationToken)
      .ConfigureAwait(false);

  public async Task RevokeAllAsync(Guid userId, DateTime revokedAt, CancellationToken cancellationToken) =>
    await context.RefreshTokens
      .Where(token => token.UserId == userId && token.RevokedAt == null)
      .ExecuteUpdateAsync(setters => setters.SetProperty(token => token.RevokedAt, revokedAt), cancellationToken)
      .ConfigureAwait(false);

  public async Task<bool> RotateAsync(int usedTokenId, RefreshToken newToken, CancellationToken cancellationToken)
  {
    var transaction = await context.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
    await using (transaction.ConfigureAwait(false))
    {
      var revoked = await context.RefreshTokens
        .Where(token => token.Id == usedTokenId && token.RevokedAt == null)
        .ExecuteUpdateAsync(
          setters => setters.SetProperty(token => token.RevokedAt, newToken.CreatedAt), cancellationToken)
        .ConfigureAwait(false);
      if (revoked == 0)
      {
        return false;
      }

      context.RefreshTokens.Add(newToken);
      await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
      await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
      return true;
    }
  }
}
