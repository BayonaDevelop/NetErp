using Identity.Domain.Entities;
using Identity.Domain.Repositories;

namespace Identity.Test.Integration;

/// <summary>
/// Repositorio real que, tras leer el token, espera a que las demás peticiones también lo hayan leído.
/// </summary>
internal sealed class SimultaneousRefreshTokenRepository(IRefreshTokenRepository repository, MeetingPoint meetingPoint)
  : IRefreshTokenRepository
{
  public async Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken)
  {
    var token = await repository.FindByHashAsync(tokenHash, cancellationToken).ConfigureAwait(false);
    await meetingPoint.WaitForEveryoneAsync(cancellationToken).ConfigureAwait(false);
    return token;
  }

  public async Task AddAsync(RefreshToken token, CancellationToken cancellationToken) =>
    await repository.AddAsync(token, cancellationToken).ConfigureAwait(false);

  public async Task RevokeAllAsync(Guid userId, DateTime revokedAt, CancellationToken cancellationToken) =>
    await repository.RevokeAllAsync(userId, revokedAt, cancellationToken).ConfigureAwait(false);

  public async Task<bool> RotateAsync(int usedTokenId, RefreshToken newToken, CancellationToken cancellationToken) =>
    await repository.RotateAsync(usedTokenId, newToken, cancellationToken).ConfigureAwait(false);
}
