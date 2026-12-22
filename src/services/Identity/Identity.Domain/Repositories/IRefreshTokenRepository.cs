using Identity.Domain.Entities;

namespace Identity.Domain.Repositories;

public interface IRefreshTokenRepository
{
  Task AddAsync(RefreshToken token, CancellationToken cancellationToken);

  Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken);

  Task RevokeAllAsync(Guid userId, DateTime revokedAt, CancellationToken cancellationToken);

  Task<bool> RotateAsync(int usedTokenId, RefreshToken newToken, CancellationToken cancellationToken);
}
