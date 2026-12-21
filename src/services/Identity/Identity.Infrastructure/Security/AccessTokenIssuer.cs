using System.Globalization;
using Identity.Application.Security;
using Identity.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Identity.Infrastructure.Security;

public sealed class AccessTokenIssuer(IOptions<TokenSettings> options, TimeProvider clock) : IAccessTokenIssuer
{
  private static readonly JsonWebTokenHandler Handler = new() { SetDefaultTimesOnTokenCreation = false };

  public IssuedAccessToken Issue(User user, string? roleName)
  {
    var settings = options.Value;
    var now = clock.GetUtcNow().UtcDateTime;
    Dictionary<string, object> claims = new()
    {
      [JwtRegisteredClaimNames.Sub] = user.Id.ToString(CultureInfo.InvariantCulture),
      [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString(),
      [TokenNames.CompanyIdClaim] = user.CompanyId
    };
    if (roleName is not null)
    {
      claims[TokenNames.RoleClaim] = roleName;
    }

    var descriptor = new SecurityTokenDescriptor
    {
      Issuer = TokenNames.Issuer,
      Audience = TokenNames.Audience,
      Claims = claims,
      IssuedAt = now,
      NotBefore = now,
      Expires = now + settings.AccessTokenLifetime,
      SigningCredentials = new SigningCredentials(
        new SymmetricSecurityKey(settings.SigningKeyBytes), SecurityAlgorithms.HmacSha256)
    };
    return new IssuedAccessToken(Handler.CreateToken(descriptor), (int)settings.AccessTokenLifetime.TotalSeconds);
  }
}
