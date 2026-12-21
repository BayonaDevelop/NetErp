using System.Globalization;
using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Identity.Api.Authentication;

internal static class SessionClaims
{
  public static bool TryGetUserId(ClaimsPrincipal? principal, out int userId) =>
    int.TryParse(
      principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, NumberStyles.Integer, CultureInfo.InvariantCulture,
      out userId);
}
