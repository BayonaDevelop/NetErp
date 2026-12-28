using Commons.ExceptionHandlers;
using Commons.Mediator;
using Identity.Application.Dto.Responses;
using Identity.Application.Resources;
using Identity.Application.Security;
using Identity.Domain.Repositories;

namespace Identity.Application.Commands;

public sealed class RefreshTokenCommandHandler(
  IRefreshTokenRepository repository,
  IRefreshTokenGenerator generator,
  ISessionTokenFactory sessionTokens,
  TimeProvider clock)
  : ICommandHandler<RefreshTokenCommand, TokensDTO>
{
  public async Task<TokensDTO> HandleAsync(RefreshTokenCommand command, CancellationToken cancellationToken)
  {
    var presented = command.Request.RefreshToken;
    if (string.IsNullOrEmpty(presented))
    {
      throw Rejected();
    }

    var now = clock.GetUtcNow().UtcDateTime;
    var stored = await repository.FindByHashAsync(generator.Hash(presented), cancellationToken).ConfigureAwait(false);
    if (stored is null || stored.ExpiresAt <= now)
    {
      throw Rejected();
    }

    if (stored.RevokedAt is not null)
    {
      await repository.RevokeAllAsync(stored.UserId, now, cancellationToken).ConfigureAwait(false);
      throw Rejected();
    }

    if (!stored.User.IsActive)
    {
      throw Rejected();
    }

    var session = sessionTokens.Create(stored.User);
    if (!await repository.RotateAsync(stored.Id, session.Stored, cancellationToken).ConfigureAwait(false))
    {
      await repository.RevokeAllAsync(stored.UserId, now, cancellationToken).ConfigureAwait(false);
      throw Rejected();
    }

    return session.Tokens;
  }

  private static UnauthorizedException Rejected() => new(IdentityMessages.InvalidRefreshToken);
}
