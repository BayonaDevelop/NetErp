using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Identity.Api.Authentication;

internal static class SessionClaims
{
  public static bool TryGetUserId(ClaimsPrincipal? principal, out Guid userId) =>
    Guid.TryParse(principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out userId);
}
