using Commons.ExceptionHandlers;
using Commons.Mediator;
using Identity.Application.Dto.Responses;
using Identity.Application.Resources;
using Identity.Application.Security;
using Identity.Domain.Entities;
using Identity.Domain.Repositories;
using Microsoft.Extensions.Logging;

namespace Identity.Application.Commands;

public sealed partial class LoginCommandHandler(
  IUserRepository users,
  ILoginAttemptRepository attempts,
  IRefreshTokenRepository refreshTokens,
  IPasswordHashService passwords,
  IClientAddressAccessor client,
  ISessionTokenFactory sessionTokens,
  TimeProvider clock,
  ILogger<LoginCommandHandler> logger)
  : ICommandHandler<LoginCommand, LoginResponseDTO>
{
  public async Task<LoginResponseDTO> HandleAsync(LoginCommand command, CancellationToken cancellationToken)
  {
    var credentials = command.Credentials;
    var email = credentials.Email!;
    var now = clock.GetUtcNow().UtcDateTime;
    var ipAddress = client.IpAddress;
    var user = await users.FindByEmailAsync(email, cancellationToken).ConfigureAwait(false);

    var failures = await attempts
      .GetFailuresAfterLastSuccessAsync(user?.Id, email, ipAddress, now - LockoutPolicy.Window, cancellationToken)
      .ConfigureAwait(false);
    if (LockoutPolicy.IsLocked(failures, now))
    {
      LogBlockedAttempt(logger, user?.Id);
      throw new TooManyRequestsException(IdentityMessages.AccountLocked);
    }

    var succeeded = IsValidPassword(user, credentials.Password!) && user!.IsActive;
    var attempt = new LoginAttempt
    {
      UserId = user?.Id,
      Email = email,
      Success = succeeded,
      AttemptedAt = now,
      IpAddress = ipAddress
    };
    await attempts.AddAsync(attempt, cancellationToken).ConfigureAwait(false);
    if (!succeeded)
    {
      throw new UnauthorizedException(IdentityMessages.InvalidCredentials);
    }

    var session = sessionTokens.Create(user!);
    await refreshTokens.AddAsync(session.Stored, cancellationToken).ConfigureAwait(false);
    var tokens = session.Tokens;
    return new LoginResponseDTO(
      user!.Id, tokens.AccessToken, tokens.TokenType, tokens.ExpiresIn, tokens.RefreshToken);
  }

  private bool IsValidPassword(User? user, string password)
  {
    if (user is null)
    {
      passwords.VerifyWithoutAccount(password);
      return false;
    }

    return passwords.Verify(user.PasswordHash, password);
  }

  [LoggerMessage(Level = LogLevel.Warning, Message = "Login blocked by lockout for user {UserId}")]
  private static partial void LogBlockedAttempt(ILogger logger, Guid? userId);
}
