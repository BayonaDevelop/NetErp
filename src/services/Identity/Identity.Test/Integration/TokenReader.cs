using System.Text;
using System.Text.Json;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Identity.Test.Integration;

internal static class TokenReader
{
  public static JsonWebToken Read(string token) => new(token);

  public static string Payload(string token) =>
    Encoding.UTF8.GetString(Base64UrlDecode(token.Split('.')[1]));

  public static string Tamper(string token)
  {
    var parts = token.Split('.');
    var signature = parts[2];
    var replacement = signature[0] == 'A' ? 'B' : 'A';
    return $"{parts[0]}.{parts[1]}.{replacement}{signature[1..]}";
  }

  public static JsonElement PayloadJson(string token) => JsonSerializer.Deserialize<JsonElement>(Payload(token));

  private static byte[] Base64UrlDecode(string text)
  {
    var padded = text.Replace('-', '+').Replace('_', '/');
    return Convert.FromBase64String(padded.PadRight(padded.Length + ((4 - (padded.Length % 4)) % 4), '='));
  }
}
