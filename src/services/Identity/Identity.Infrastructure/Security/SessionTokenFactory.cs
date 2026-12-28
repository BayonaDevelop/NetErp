using Identity.Application.Dto.Responses;
using Identity.Application.Security;
using Identity.Domain.Entities;

namespace Identity.Infrastructure.Security;

public sealed class SessionTokenFactory(
  IAccessTokenIssuer accessTokens, IRefreshTokenGenerator refreshTokens, IClientAddressAccessor client,
  TimeProvider clock)
  : ISessionTokenFactory
{
  public static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(7);

  public SessionTokensDTO Create(User user)
  {
    var now = clock.GetUtcNow().UtcDateTime;
    var roleName = user.UserRoles
      .OrderBy(userRole => userRole.RoleId)
      .Select(userRole => userRole.Role.Name)
      .FirstOrDefault();
    var access = accessTokens.Issue(user, roleName);
    var refresh = refreshTokens.Generate();
    var stored = new RefreshToken
    {
      UserId = user.Id,
      TokenHash = refresh.Hash,
      CreatedAt = now,
      ExpiresAt = now + RefreshTokenLifetime,
      CreatedByIp = client.IpAddress
    };
    return new SessionTokensDTO(new TokensDTO(access.Token, TokenNames.BearerType, access.ExpiresIn, refresh.Token), stored);
  }
}
