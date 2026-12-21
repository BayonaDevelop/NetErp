using System.Security.Cryptography;
using System.Text;
using Identity.Application.Security;
using Microsoft.IdentityModel.Tokens;

namespace Identity.Infrastructure.Security;

public sealed class RefreshTokenGenerator : IRefreshTokenGenerator
{
  private const int TokenBytes = 32;

  public GeneratedRefreshToken Generate()
  {
    var token = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(TokenBytes));
    return new GeneratedRefreshToken(token, Hash(token));
  }

  public string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
