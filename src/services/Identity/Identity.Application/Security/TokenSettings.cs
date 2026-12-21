namespace Identity.Application.Security;

public sealed class TokenSettings
{
  public const int DefaultTimeOut = 10;
  public const int MinimumTimeOut = 1;
  public const int MaximumTimeOut = 1440;
  public const int MinimumKeyBytes = 32;

  public int TokenTimeOut { get; set; } = DefaultTimeOut;

  public string TokenSigningKey { get; set; } = string.Empty;

  public TimeSpan AccessTokenLifetime => TimeSpan.FromMinutes(TokenTimeOut);

  public byte[] SigningKeyBytes => Convert.FromBase64String(TokenSigningKey);

  public bool HasValidTimeOut => TokenTimeOut is >= MinimumTimeOut and <= MaximumTimeOut;

  public bool HasValidSigningKey
  {
    get
    {
      Span<byte> buffer = new byte[TokenSigningKey.Length];
      return Convert.TryFromBase64String(TokenSigningKey, buffer, out var length) && length >= MinimumKeyBytes;
    }
  }
}
