using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Identity.Test.Integration;

internal static class TokenForgery
{
  public static string Create(
    Guid userId, DateTime now, string issuer = "neterp-identity", string audience = "neterp", string? signingKey = null,
    string? subject = null)
  {
    var descriptor = new SecurityTokenDescriptor
    {
      Issuer = issuer,
      Audience = audience,
      Claims = new Dictionary<string, object> { ["sub"] = subject ?? $"{userId}", ["company_id"] = 1L },
      IssuedAt = now,
      NotBefore = now,
      Expires = now.AddMinutes(10),
      SigningCredentials = new SigningCredentials(
        new SymmetricSecurityKey(Convert.FromBase64String(signingKey ?? IdentityApiFactory.TestSigningKey)),
        SecurityAlgorithms.HmacSha256)
    };
    return new JsonWebTokenHandler { SetDefaultTimesOnTokenCreation = false }.CreateToken(descriptor);
  }
}
